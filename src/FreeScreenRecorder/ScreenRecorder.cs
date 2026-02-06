using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using NAudio.Wave;
using SharpAvi;
using SharpAvi.Output;

namespace FreeScreenRecorder;

/// <summary>
/// Результат тестирования микрофона.
/// </summary>
public sealed class MicTestResult
{
    public bool Success;
    public string Format = "";
    public int BytesRecorded;
    public float PeakLevel;
    public bool HasSignal => PeakLevel > 0.005f;
    public List<string> Errors = new();
    /// <summary>Путь к temp WAV для прослушивания.</summary>
    public string? TempWavPath;
}

/// <summary>
/// Ядро записи экрана и звука.
/// Видео: захват GDI+ → BGR32 пиксели → MjpegEncoder → AVI (SharpAvi).
/// Аудио: NAudio WaveInEvent → ConcurrentQueue → запись из потока видео.
/// Параллельно пишется WAV-сайдкар для верификации аудио.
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
    private string? _filePath;

    // WAV-сайдкар: пишем аудио параллельно в отдельный .wav файл
    // для независимой верификации (AVI может не воспроизводить аудио,
    // а WAV — гарантированный формат).
    private WaveFileWriter? _wavSidecar;
    private readonly object _wavLock = new();

    private readonly ConcurrentQueue<byte[]> _audioQueue = new();

    // Диагностика аудио
    private int _audioCallbackCount;
    private int _audioBlocksWritten;
    private float _audioPeakLevel;
    private string _audioStatus = "";
    private string? _wavSidecarPath;

    public bool IsRecording => _isRecording;
    public TimeSpan Duration => _isRecording ? DateTime.UtcNow - _startTime : TimeSpan.Zero;

    // Публичные свойства диагностики
    public int AudioCallbackCount => _audioCallbackCount;
    public int AudioBlocksWritten => _audioBlocksWritten;
    public float AudioPeakLevel => _audioPeakLevel;
    public string AudioStatus => _audioStatus;
    public string? WavSidecarPath => _wavSidecarPath;

    public long FileSize
    {
        get
        {
            if (_filePath == null) return 0;
            try { return new FileInfo(_filePath).Length; }
            catch { return 0; }
        }
    }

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
    private struct POINT { public int x, y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct ICONINFO
    {
        public bool fIcon;
        public int xHotspot, yHotspot;
        public IntPtr hbmMask, hbmColor;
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

    public void StartRecording(string filePath, int fps, int quality, Rectangle captureArea, int micDeviceIndex)
    {
        if (_isRecording) return;

        int width = captureArea.Width - (captureArea.Width % 2);
        int height = captureArea.Height - (captureArea.Height % 2);

        _filePath = filePath;

        // Сброс диагностики
        _audioCallbackCount = 0;
        _audioBlocksWritten = 0;
        _audioPeakLevel = 0;
        _audioStatus = "";
        _wavSidecarPath = null;

        // Очистка очереди от предыдущих записей
        while (_audioQueue.TryDequeue(out _)) { }

        _writer = new AviWriter(filePath)
        {
            FramesPerSecond = fps,
            EmitIndex1 = true
        };

        var encoder = new MjpegEncoder(width, height, quality);
        _videoStream = _writer.AddEncodingVideoStream(encoder, true, width, height);

        _stopSignal = new ManualResetEventSlim(false);
        _startTime = DateTime.UtcNow;

        // КРИТИЧНО: _isRecording = true ДО старта микрофона,
        // иначе OnAudioData отбросит первые буферы.
        _isRecording = true;

        // Аудио: прямой старт без probe.
        if (micDeviceIndex >= 0)
        {
            StartAudioCapture(micDeviceIndex);
        }

        _recordingThread = new Thread(() => RecordLoop(captureArea, width, height, fps))
        {
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal,
            Name = "ScreenRecorderThread"
        };
        _recordingThread.Start();
    }

    /// <summary>
    /// Прямой старт аудиозахвата — без probe.
    /// Создаём WaveInEvent, StartRecording, AddAudioStream + WAV-сайдкар.
    /// </summary>
    private void StartAudioCapture(int deviceIndex)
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
            WaveInEvent? wi = null;
            try
            {
                wi = new WaveInEvent
                {
                    DeviceNumber = deviceIndex,
                    WaveFormat = fmt,
                    BufferMilliseconds = 100,
                    NumberOfBuffers = 8
                };
                wi.DataAvailable += OnAudioData;
                wi.RecordingStopped += OnRecordingStopped;

                wi.StartRecording();

                _waveIn = wi;
                _audioStream = _writer!.AddAudioStream(
                    fmt.Channels, fmt.SampleRate, fmt.BitsPerSample);

                // WAV-сайдкар: независимая копия аудио для верификации.
                // Если AVI не содержит звука — WAV покажет, что данные были.
                _wavSidecarPath = Path.ChangeExtension(_filePath!, ".wav");
                try
                {
                    _wavSidecar = new WaveFileWriter(_wavSidecarPath, fmt);
                }
                catch
                {
                    _wavSidecar = null;
                }

                _audioStatus = $"OK: {fmt.SampleRate} Hz, {fmt.Channels}ch, {fmt.BitsPerSample}bit";
                return;
            }
            catch (Exception ex)
            {
                _audioStatus = ex.Message;
                wi?.Dispose();
            }
        }

        _audioStatus = Strings.IsEnglish
            ? "No supported audio format"
            : "Нет поддерживаемого формата";
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception != null)
        {
            _audioStatus = $"Audio error: {e.Exception.Message}";
        }
    }

    /// <summary>
    /// Цикл захвата. Кадры: Bitmap 32bpp → LockBits → raw BGR32 → encoding stream.
    /// Аудио из ConcurrentQueue пишется здесь же, без конкуренции за lock SharpAvi.
    /// </summary>
    private void RecordLoop(Rectangle captureArea, int width, int height, int fps)
    {
        var frameInterval = TimeSpan.FromMilliseconds(1000.0 / fps);
        var sw = new Stopwatch();

        using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var frameBuffer = new byte[width * height * 4];

        while (!_stopSignal!.IsSet)
        {
            sw.Restart();

            try
            {
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.CopyFromScreen(
                        captureArea.Left, captureArea.Top,
                        0, 0,
                        new Size(width, height),
                        CopyPixelOperation.SourceCopy);

                    DrawCursorOnGraphics(g, captureArea.Left, captureArea.Top);
                }

                var bits = bitmap.LockBits(
                    new Rectangle(0, 0, width, height),
                    ImageLockMode.ReadOnly,
                    PixelFormat.Format32bppArgb);
                Marshal.Copy(bits.Scan0, frameBuffer, 0, frameBuffer.Length);
                bitmap.UnlockBits(bits);

                _videoStream!.WriteFrame(true, frameBuffer, 0, frameBuffer.Length);
            }
            catch
            {
                // Пропуск кадра (UAC, lock screen и т.д.)
            }

            FlushAudioQueue();

            var elapsed = sw.Elapsed;
            if (elapsed < frameInterval)
            {
                int waitMs = (int)(frameInterval - elapsed).TotalMilliseconds;
                if (waitMs > 0)
                    _stopSignal.Wait(waitMs);
            }
        }

        FlushAudioQueue();
    }

    private void FlushAudioQueue()
    {
        if (_audioStream == null) return;
        while (_audioQueue.TryDequeue(out var data))
        {
            try
            {
                _audioStream.WriteBlock(data, 0, data.Length);
                Interlocked.Increment(ref _audioBlocksWritten);
            }
            catch { /* пропуск блока */ }
        }
    }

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
        try { DrawIcon(hdc, x, y, ci.hCursor); }
        finally { g.ReleaseHdc(hdc); }
    }

    /// <summary>
    /// Callback NAudio. Копирует данные в очередь + пишет в WAV-сайдкар.
    /// </summary>
    private void OnAudioData(object? sender, WaveInEventArgs e)
    {
        if (!_isRecording || e.BytesRecorded == 0) return;
        try
        {
            var copy = new byte[e.BytesRecorded];
            Buffer.BlockCopy(e.Buffer, 0, copy, 0, e.BytesRecorded);
            _audioQueue.Enqueue(copy);

            Interlocked.Increment(ref _audioCallbackCount);

            // WAV-сайдкар (потокобезопасно)
            lock (_wavLock)
            {
                _wavSidecar?.Write(e.Buffer, 0, e.BytesRecorded);
            }

            // Пиковый уровень (16-bit PCM samples)
            for (int i = 0; i < e.BytesRecorded - 1; i += 2)
            {
                float level = Math.Abs(BitConverter.ToInt16(e.Buffer, i)) / 32768f;
                if (level > _audioPeakLevel) _audioPeakLevel = level;
            }
        }
        catch { /* не ронять поток NAudio */ }
    }

    public void StopRecording()
    {
        if (!_isRecording) return;

        // ИСПРАВЛЕНИЕ: сначала останавливаем микрофон, ПОТОМ сбрасываем флаг.
        // Иначе OnAudioData отбросит последние буферы от waveInReset.
        try { _waveIn?.StopRecording(); } catch { }

        // Даём NAudio время обработать финальные буферы
        Thread.Sleep(200);

        _isRecording = false;
        _stopSignal?.Set();
        _recordingThread?.Join(5000);

        // Закрываем WAV-сайдкар
        lock (_wavLock)
        {
            _wavSidecar?.Close();
            _wavSidecar = null;
        }

        _waveIn?.Dispose();
        _waveIn = null;

        _writer?.Close();
        _writer = null;

        _stopSignal?.Dispose();
        _stopSignal = null;
    }

    public void Dispose() => StopRecording();

    /// <summary>
    /// Тестирование микрофона: записывает ~2 сек, сохраняет WAV
    /// для прослушивания. Пользователь может послушать себя.
    /// </summary>
    public static MicTestResult TestMicrophone(int deviceIndex)
    {
        var result = new MicTestResult();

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
                int totalBytes = 0;
                float maxLevel = 0;

                string tempWav = Path.Combine(Path.GetTempPath(),
                    $"mic_test_{Guid.NewGuid():N}.wav");

                using var wavWriter = new WaveFileWriter(tempWav, fmt);

                using var wi = new WaveInEvent
                {
                    DeviceNumber = deviceIndex,
                    WaveFormat = fmt,
                    BufferMilliseconds = 100,
                    NumberOfBuffers = 8
                };

                wi.DataAvailable += (_, e) =>
                {
                    totalBytes += e.BytesRecorded;
                    wavWriter.Write(e.Buffer, 0, e.BytesRecorded);

                    for (int i = 0; i < e.BytesRecorded - 1; i += 2)
                    {
                        float level = Math.Abs(BitConverter.ToInt16(e.Buffer, i)) / 32768f;
                        if (level > maxLevel) maxLevel = level;
                    }
                };

                wi.StartRecording();
                Thread.Sleep(2500); // 2.5 сек — чтобы пользователь успел что-то сказать
                wi.StopRecording();

                wavWriter.Flush();
                wavWriter.Close();

                result.Success = true;
                result.Format = $"{fmt.SampleRate} Hz, {fmt.BitsPerSample} bit, " +
                    (fmt.Channels == 1 ? "mono" : "stereo");
                result.BytesRecorded = totalBytes;
                result.PeakLevel = maxLevel;
                result.TempWavPath = tempWav;
                return result;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"{fmt.SampleRate}/{fmt.Channels}ch: {ex.Message}");
            }
        }

        result.Success = false;
        return result;
    }
}
