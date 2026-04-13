using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using NAudio.Wave;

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
    public string? TempWavPath;
}

/// <summary>
/// Ядро записи экрана и звука.
///
/// Архитектура (v3 — раздельная запись + склейка):
///   Видео: GDI+ → JPEG → temp-файл (length-prefixed frames).
///   Аудио: NAudio → WAV-файл.
///   После остановки: склейка temp + WAV → финальный AVI (SimpleAviWriter).
///
/// Почему так:
///   1. SharpAvi терял аудиоданные (WriteBlock не попадал в файл).
///   2. Прямая запись через SimpleAviWriter давала рассинхрон
///      (аудио в реальном времени, видеокадры — медленнее).
///   3. Раздельная запись + постобработка гарантирует синхронизацию:
///      каждому видеокадру соответствует точное количество аудиосэмплов.
/// </summary>
public sealed class ScreenRecorder : IDisposable
{
    // Видео: temp-файл с length-prefixed JPEG кадрами
    private FileStream? _videoTempFs;
    private BinaryWriter? _videoTempBw;
    private string? _videoTempPath;
    private int _frameCount;

    // Аудио: WAV-файл
    private WaveFileWriter? _wavWriter;
    private readonly object _wavLock = new();
    private string? _wavPath;

    // NAudio
    private WaveInEvent? _waveIn;

    // Параметры записи (для склейки)
    private int _width, _height, _fps;
    private int _aCh, _aRate, _aBits;
    private string? _filePath;

    // Управление
    private Thread? _recordingThread;
    private volatile bool _isRecording;
    private ManualResetEventSlim? _stopSignal;
    private DateTime _startTime;

    // Диагностика
    private int _audioCallbackCount;
    private float _audioPeakLevel;
    private string _audioStatus = "";

    public bool IsRecording => _isRecording;
    public TimeSpan Duration => _isRecording ? DateTime.UtcNow - _startTime : TimeSpan.Zero;
    public int FrameCount => _frameCount;
    public int AudioCallbackCount => _audioCallbackCount;
    public float AudioPeakLevel => _audioPeakLevel;
    public string AudioStatus => _audioStatus;

    public long FileSize
    {
        get
        {
            try
            {
                // Во время записи — размер temp-файла
                if (_videoTempPath != null && File.Exists(_videoTempPath))
                    return new FileInfo(_videoTempPath).Length;
                // После склейки — размер финального AVI
                if (_filePath != null && File.Exists(_filePath))
                    return new FileInfo(_filePath).Length;
            }
            catch { }
            return 0;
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

    /// <summary>
    /// Проверяет формат аудио (запуск/остановка WaveInEvent).
    /// </summary>
    private WaveFormat? ProbeAudioFormat(int deviceIndex)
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
                    BufferMilliseconds = 50,
                    NumberOfBuffers = 3
                };
                wi.StartRecording();
                Thread.Sleep(30);
                wi.StopRecording();
                wi.Dispose();
                return fmt;
            }
            catch
            {
                wi?.Dispose();
            }
        }

        return null;
    }

    public void StartRecording(
        string filePath,
        int fps,
        int quality,
        Rectangle captureArea,
        int micDeviceIndex,
        Func<Rectangle>? dynamicCaptureAreaProvider = null)
    {
        if (_isRecording) return;

        _width = captureArea.Width - (captureArea.Width % 2);
        _height = captureArea.Height - (captureArea.Height % 2);
        _fps = fps;
        _filePath = filePath;
        _frameCount = 0;

        // Сброс диагностики
        _audioCallbackCount = 0;
        _audioPeakLevel = 0;
        _audioStatus = "";

        // Temp-файл для видеокадров (length-prefixed JPEG)
        _videoTempPath = filePath + ".tmp";
        _videoTempFs = new FileStream(_videoTempPath, FileMode.Create, FileAccess.Write,
            FileShare.None, 65536);
        _videoTempBw = new BinaryWriter(_videoTempFs);

        // Аудио: проба формата → WAV
        WaveFormat? audioFmt = null;
        if (micDeviceIndex >= 0)
        {
            audioFmt = ProbeAudioFormat(micDeviceIndex);
            if (audioFmt != null)
            {
                _aCh = audioFmt.Channels;
                _aRate = audioFmt.SampleRate;
                _aBits = audioFmt.BitsPerSample;
                _wavPath = Path.ChangeExtension(filePath, ".wav");
                try { _wavWriter = new WaveFileWriter(_wavPath, audioFmt); }
                catch { _wavWriter = null; _wavPath = null; }
            }
            else
            {
                _audioStatus = Strings.IsEnglish
                    ? "No supported audio format"
                    : "Нет поддерживаемого формата";
            }
        }

        _stopSignal = new ManualResetEventSlim(false);
        _startTime = DateTime.UtcNow;
        _isRecording = true;

        // Запуск захвата аудио
        if (audioFmt != null && micDeviceIndex >= 0)
            StartAudioCapture(micDeviceIndex, audioFmt);

        _recordingThread = new Thread(() =>
            RecordLoop(captureArea, _width, _height, fps, quality, dynamicCaptureAreaProvider))
        {
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal,
            Name = "ScreenRecorderThread"
        };
        _recordingThread.Start();
    }

    private void StartAudioCapture(int deviceIndex, WaveFormat fmt)
    {
        try
        {
            var wi = new WaveInEvent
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
            _audioStatus = $"OK: {fmt.SampleRate} Hz, {fmt.Channels}ch, {fmt.BitsPerSample}bit";
        }
        catch (Exception ex)
        {
            _audioStatus = $"Start error: {ex.Message}";
        }
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception != null)
            _audioStatus = $"Audio error: {e.Exception.Message}";
    }

    /// <summary>
    /// Цикл захвата экрана.
    /// Кадры пишутся в temp-файл как [4 байта длина][JPEG данные].
    /// </summary>
    private void RecordLoop(
        Rectangle captureArea,
        int width,
        int height,
        int fps,
        int quality,
        Func<Rectangle>? dynamicCaptureAreaProvider)
    {
        var frameInterval = TimeSpan.FromMilliseconds(1000.0 / fps);
        var sw = new Stopwatch();

        var jpegCodec = ImageCodecInfo.GetImageEncoders()
            .First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        var jpegParams = new EncoderParameters(1);
        jpegParams.Param[0] = new EncoderParameter(
            System.Drawing.Imaging.Encoder.Quality, (long)quality);

        using var bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using var ms = new MemoryStream(width * height);

        while (!_stopSignal!.IsSet)
        {
            sw.Restart();

            try
            {
                Rectangle frameArea = captureArea;
                if (dynamicCaptureAreaProvider != null)
                {
                    try
                    {
                        var dynamicArea = dynamicCaptureAreaProvider();
                        if (dynamicArea.Width > 1 && dynamicArea.Height > 1)
                            frameArea = dynamicArea;
                    }
                    catch
                    {
                        // ignore provider errors and use last known area
                    }
                }

                using (var g = Graphics.FromImage(bitmap))
                {
                    g.CopyFromScreen(
                        frameArea.Left, frameArea.Top,
                        0, 0,
                        new Size(width, height),
                        CopyPixelOperation.SourceCopy);

                    DrawCursorOnGraphics(g, frameArea.Left, frameArea.Top);
                }

                ms.SetLength(0);
                bitmap.Save(ms, jpegCodec, jpegParams);

                int len = (int)ms.Length;
                _videoTempBw!.Write(len);
                _videoTempBw.Write(ms.GetBuffer(), 0, len);
                _frameCount++;
            }
            catch
            {
                // Пропуск кадра (UAC, lock screen и т.д.)
            }

            var elapsed = sw.Elapsed;
            if (elapsed < frameInterval)
            {
                int waitMs = (int)(frameInterval - elapsed).TotalMilliseconds;
                if (waitMs > 0)
                    _stopSignal.Wait(waitMs);
            }
        }

        jpegParams.Dispose();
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

    private void OnAudioData(object? sender, WaveInEventArgs e)
    {
        if (!_isRecording || e.BytesRecorded == 0) return;
        try
        {
            // Пишем напрямую в WAV (потокобезопасно)
            lock (_wavLock)
            {
                _wavWriter?.Write(e.Buffer, 0, e.BytesRecorded);
            }

            Interlocked.Increment(ref _audioCallbackCount);

            for (int i = 0; i < e.BytesRecorded - 1; i += 2)
            {
                float level = Math.Abs(BitConverter.ToInt16(e.Buffer, i)) / 32768f;
                if (level > _audioPeakLevel) _audioPeakLevel = level;
            }
        }
        catch { }
    }

    /// <summary>
    /// Останавливает запись. После вызова нужно вызвать MergeToAvi().
    /// </summary>
    public void StopRecording()
    {
        if (!_isRecording) return;

        // Сначала останавливаем микрофон
        try { _waveIn?.StopRecording(); } catch { }
        Thread.Sleep(200);

        _isRecording = false;
        _stopSignal?.Set();
        _recordingThread?.Join(5000);

        // Закрываем WAV
        lock (_wavLock)
        {
            _wavWriter?.Close();
            _wavWriter = null;
        }

        _waveIn?.Dispose();
        _waveIn = null;

        // Закрываем temp видео
        _videoTempBw?.Close();
        _videoTempBw = null;
        _videoTempFs = null;

        _stopSignal?.Dispose();
        _stopSignal = null;
    }

    /// <summary>
    /// Склеивает temp-видео + WAV-аудио → финальный AVI.
    /// Вызывать ПОСЛЕ StopRecording(). Можно из фонового потока.
    /// Возвращает true при успехе.
    /// </summary>
    public bool MergeToAvi()
    {
        if (_videoTempPath == null || !File.Exists(_videoTempPath))
        {
            _audioStatus = "Merge: temp video not found";
            return false;
        }

        bool hasAudio = _wavPath != null && File.Exists(_wavPath)
            && new FileInfo(_wavPath).Length > 44; // > WAV header only

        bool success = false;
        WaveFileReader? wavReader = null;

        try
        {
            using var writer = hasAudio
                ? new SimpleAviWriter(_filePath!, _width, _height, _fps, _aCh, _aRate, _aBits)
                : new SimpleAviWriter(_filePath!, _width, _height, _fps);

            // Открываем temp видео
            using var videoFs = new FileStream(_videoTempPath, FileMode.Open, FileAccess.Read,
                FileShare.Read, 65536);
            using var videoBr = new BinaryReader(videoFs);

            // Открываем WAV (вне using, чтобы гарантировать Dispose в finally)
            byte[]? audioChunk = null;
            int audioBytesPerFrame = 0;

            if (hasAudio)
            {
                wavReader = new WaveFileReader(_wavPath!);
                int blockAlign = wavReader.WaveFormat.BlockAlign;
                audioBytesPerFrame = wavReader.WaveFormat.AverageBytesPerSecond / _fps;
                // Выравнивание по BlockAlign
                audioBytesPerFrame -= audioBytesPerFrame % blockAlign;
                if (audioBytesPerFrame < blockAlign) audioBytesPerFrame = blockAlign;
                audioChunk = new byte[audioBytesPerFrame];
            }

            int mergedFrames = 0;
            int mergedAudioChunks = 0;

            // Читаем кадры и пишем interleaved AVI
            while (videoFs.Position < videoFs.Length - 4)
            {
                int frameSize = videoBr.ReadInt32();
                if (frameSize <= 0 || frameSize > 50_000_000) break;

                byte[] frameData = videoBr.ReadBytes(frameSize);
                if (frameData.Length < frameSize) break;

                writer.WriteVideoFrame(frameData, 0, frameData.Length);
                mergedFrames++;

                // Аудиочанк, пропорциональный одному видеокадру
                if (wavReader != null && audioChunk != null)
                {
                    int audioRead = wavReader.Read(audioChunk, 0, audioBytesPerFrame);
                    if (audioRead > 0)
                    {
                        writer.WriteAudioBlock(audioChunk, 0, audioRead);
                        mergedAudioChunks++;
                    }
                }
            }

            writer.Close();
            success = true;

            _audioStatus = hasAudio
                ? $"Merged: {mergedFrames}f + {mergedAudioChunks}a"
                : $"Merged: {mergedFrames}f (no audio)";
        }
        catch (Exception ex)
        {
            _audioStatus = $"Merge error: {ex.Message}";
        }
        finally
        {
            // Гарантированно закрываем WAV reader
            wavReader?.Dispose();
        }

        // Удаляем temp файлы только при успехе
        if (success)
        {
            try { File.Delete(_videoTempPath); } catch { }
            if (hasAudio)
            {
                try { File.Delete(_wavPath!); } catch { }
            }
        }

        return success;
    }

    public void Dispose()
    {
        if (_isRecording)
            StopRecording();

        // Очистка temp файлов при аварийном завершении
        if (_videoTempPath != null)
            try { File.Delete(_videoTempPath); } catch { }
        if (_wavPath != null)
            try { File.Delete(_wavPath); } catch { }
    }

    /// <summary>
    /// Тестирование микрофона с записью WAV для прослушивания.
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
                Thread.Sleep(2500);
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
