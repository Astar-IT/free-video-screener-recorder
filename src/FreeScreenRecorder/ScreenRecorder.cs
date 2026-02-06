using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using NAudio.Wave;
using SharpAvi;
using SharpAvi.Output;

namespace FreeScreenRecorder;

/// <summary>
/// Ядро записи экрана и звука. Захватывает экран через GDI+,
/// кодирует кадры в MJPEG, записывает в AVI через SharpAvi.
/// Звук с микрофона захватывается через NAudio.
///
/// Аудио буферизуется в ConcurrentQueue и записывается из потока видео
/// после каждого кадра — это исключает deadlock на внутреннем lock SharpAvi
/// между потоком видео (WriteFrame) и callback NAudio (WriteBlock).
/// </summary>
public sealed class ScreenRecorder : IDisposable
{
    private AviWriter? _writer;
    private IAviVideoStream? _videoStream;
    private IAviAudioStream? _audioStream;
    private WaveInEvent? _waveIn;
    private Thread? _recordingThread;
    private volatile bool _isRecording;
    private ManualResetEventSlim? _stopSignal;
    private DateTime _startTime;
    private long _totalBytes;

    // Аудио буферизуется в очередь, пишется из потока видео —
    // предотвращает блокировку callback NAudio на lock SharpAvi.
    private readonly ConcurrentQueue<byte[]> _audioQueue = new();

    public bool IsRecording => _isRecording;
    public TimeSpan Duration => _isRecording ? DateTime.UtcNow - _startTime : TimeSpan.Zero;
    public long FileSize => Interlocked.Read(ref _totalBytes);

    #region Win32 Cursor API

    [StructLayout(LayoutKind.Sequential)]
    private struct CURSORINFO
    {
        public int cbSize;
        public int flags;
        public IntPtr hCursor;
        public POINT ptScreenPos;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ICONINFO
    {
        public bool fIcon;
        public int xHotspot;
        public int yHotspot;
        public IntPtr hbmMask;
        public IntPtr hbmColor;
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorInfo(ref CURSORINFO pci);

    [DllImport("user32.dll")]
    private static extern bool DrawIcon(IntPtr hdc, int x, int y, IntPtr hIcon);

    [DllImport("user32.dll")]
    private static extern bool GetIconInfo(IntPtr hIcon, out ICONINFO piconinfo);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    private const int CURSOR_SHOWING = 0x00000001;

    #endregion

    /// <summary>
    /// Начинает запись экрана.
    /// </summary>
    public void StartRecording(string filePath, int fps, int quality, Rectangle captureArea, int micDeviceIndex)
    {
        if (_isRecording) return;

        int width = captureArea.Width - (captureArea.Width % 2);
        int height = captureArea.Height - (captureArea.Height % 2);

        _writer = new AviWriter(filePath)
        {
            FramesPerSecond = fps,
            EmitIndex1 = true
        };

        _videoStream = _writer.AddVideoStream(width, height, BitsPerPixel.Bpp24);
        _videoStream.Codec = CodecIds.MotionJpeg;

        // Инициализация микрофона с автоподбором формата
        if (micDeviceIndex >= 0)
        {
            var waveFormat = InitAudioCapture(micDeviceIndex);
            if (waveFormat != null)
            {
                _audioStream = _writer.AddAudioStream(
                    waveFormat.Channels,
                    waveFormat.SampleRate,
                    waveFormat.BitsPerSample);
            }
        }

        _stopSignal = new ManualResetEventSlim(false);
        _totalBytes = 0;
        _startTime = DateTime.UtcNow;
        _isRecording = true;

        _recordingThread = new Thread(() => RecordLoop(captureArea, width, height, fps, quality))
        {
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal,
            Name = "ScreenRecorderThread"
        };
        _recordingThread.Start();

        try
        {
            _waveIn?.StartRecording();
        }
        catch
        {
            // Микрофон не удалось запустить — продолжаем без звука
            _waveIn?.Dispose();
            _waveIn = null;
        }
    }

    /// <summary>
    /// Подбирает поддерживаемый формат и создаёт WaveInEvent.
    /// Пробует: 44100/mono, 48000/mono, 44100/stereo, 48000/stereo, 16000/mono.
    /// </summary>
    private WaveFormat? InitAudioCapture(int deviceIndex)
    {
        WaveFormat[] candidates =
        [
            new(44100, 16, 1),
            new(48000, 16, 1),
            new(44100, 16, 2),
            new(48000, 16, 2),
            new(16000, 16, 1),
        ];

        foreach (var fmt in candidates)
        {
            try
            {
                using var probe = new WaveInEvent
                {
                    DeviceNumber = deviceIndex,
                    WaveFormat = fmt,
                    BufferMilliseconds = 100
                };
                probe.StartRecording();
                probe.StopRecording();

                // Формат поддерживается — создаём рабочий экземпляр
                _waveIn = new WaveInEvent
                {
                    DeviceNumber = deviceIndex,
                    WaveFormat = fmt,
                    BufferMilliseconds = 100,
                    NumberOfBuffers = 8
                };
                _waveIn.DataAvailable += OnAudioData;
                return fmt;
            }
            catch
            {
                // Формат не поддерживается — следующий
            }
        }

        return null;
    }

    /// <summary>
    /// Основной цикл захвата кадров.
    /// Аудиоданные из очереди записываются ЗДЕСЬ, из этого же потока,
    /// что исключает конкуренцию за lock SharpAvi.
    /// </summary>
    private void RecordLoop(Rectangle captureArea, int width, int height, int fps, int quality)
    {
        var frameInterval = TimeSpan.FromMilliseconds(1000.0 / fps);
        var sw = new Stopwatch();

        var jpegCodec = GetJpegCodecInfo();
        if (jpegCodec == null)
            throw new InvalidOperationException("JPEG encoder not found.");

        var encoderParams = new EncoderParameters(1);
        encoderParams.Param[0] = new EncoderParameter(
            System.Drawing.Imaging.Encoder.Quality, (long)quality);

        using var bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using var ms = new MemoryStream(width * height);

        while (!_stopSignal!.IsSet)
        {
            sw.Restart();

            try
            {
                // Захват экрана
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.CopyFromScreen(
                        captureArea.Left, captureArea.Top,
                        0, 0,
                        new Size(width, height),
                        CopyPixelOperation.SourceCopy);

                    DrawCursorOnGraphics(g, captureArea.Left, captureArea.Top);
                }

                // Кодирование в JPEG и запись видеокадра
                ms.SetLength(0);
                bitmap.Save(ms, jpegCodec, encoderParams);
                var buffer = ms.GetBuffer();
                int length = (int)ms.Length;

                _videoStream!.WriteFrame(true, buffer, 0, length);
                Interlocked.Add(ref _totalBytes, length);
            }
            catch (Exception)
            {
                // Пропускаем кадр при ошибке захвата
                // (UAC-экран, заблокированный рабочий стол и т.д.)
            }

            // Записываем накопленные аудиоданные из очереди
            FlushAudioQueue();

            // Ожидание до следующего кадра
            var elapsed = sw.Elapsed;
            if (elapsed < frameInterval)
            {
                int waitMs = (int)(frameInterval - elapsed).TotalMilliseconds;
                if (waitMs > 0)
                    _stopSignal.Wait(waitMs);
            }
        }

        // Финальный сброс оставшихся аудиоданных
        FlushAudioQueue();
    }

    /// <summary>
    /// Записывает все аудиоблоки из очереди в AVI.
    /// Вызывается из потока видео — без конкуренции за lock.
    /// </summary>
    private void FlushAudioQueue()
    {
        if (_audioStream == null) return;

        while (_audioQueue.TryDequeue(out var data))
        {
            try
            {
                _audioStream.WriteBlock(data, 0, data.Length);
                Interlocked.Add(ref _totalBytes, data.Length);
            }
            catch
            {
                // Ошибка записи аудиоблока — пропускаем
            }
        }
    }

    /// <summary>
    /// Рисует курсор мыши на захваченном кадре.
    /// </summary>
    private void DrawCursorOnGraphics(Graphics g, int offsetX, int offsetY)
    {
        var ci = new CURSORINFO { cbSize = Marshal.SizeOf<CURSORINFO>() };
        if (!GetCursorInfo(ref ci) || (ci.flags & CURSOR_SHOWING) == 0)
            return;

        int x = ci.ptScreenPos.x - offsetX;
        int y = ci.ptScreenPos.y - offsetY;

        if (GetIconInfo(ci.hCursor, out var iconInfo))
        {
            x -= iconInfo.xHotspot;
            y -= iconInfo.yHotspot;
            if (iconInfo.hbmMask != IntPtr.Zero) DeleteObject(iconInfo.hbmMask);
            if (iconInfo.hbmColor != IntPtr.Zero) DeleteObject(iconInfo.hbmColor);
        }

        var hdc = g.GetHdc();
        try
        {
            DrawIcon(hdc, x, y, ci.hCursor);
        }
        finally
        {
            g.ReleaseHdc(hdc);
        }
    }

    /// <summary>
    /// Callback NAudio. Копирует данные в очередь (быстро, без блокировок).
    /// Реальная запись в AVI происходит в потоке видео через FlushAudioQueue.
    /// </summary>
    private void OnAudioData(object? sender, WaveInEventArgs e)
    {
        if (!_isRecording || e.BytesRecorded == 0) return;

        try
        {
            var copy = new byte[e.BytesRecorded];
            Buffer.BlockCopy(e.Buffer, 0, copy, 0, e.BytesRecorded);
            _audioQueue.Enqueue(copy);
        }
        catch
        {
            // Не должно произойти, но если произойдёт — не ронять поток NAudio
        }
    }

    /// <summary>
    /// Останавливает запись и финализирует AVI-файл.
    /// </summary>
    public void StopRecording()
    {
        if (!_isRecording) return;
        _isRecording = false;

        // Останавливаем микрофон ДО сигнала потоку — чтобы последние буферы попали в очередь
        _waveIn?.StopRecording();

        _stopSignal?.Set();
        _recordingThread?.Join(5000);

        _waveIn?.Dispose();
        _waveIn = null;

        _writer?.Close();
        _writer = null;

        _stopSignal?.Dispose();
        _stopSignal = null;
    }

    private static ImageCodecInfo? GetJpegCodecInfo()
    {
        return ImageCodecInfo.GetImageEncoders()
            .FirstOrDefault(c => c.FormatID == ImageFormat.Jpeg.Guid);
    }

    public void Dispose()
    {
        StopRecording();
    }
}
