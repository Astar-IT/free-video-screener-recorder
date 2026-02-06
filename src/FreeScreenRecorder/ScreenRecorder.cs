using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using NAudio.Wave;
using SharpAvi;
using SharpAvi.Output;

namespace FreeScreenRecorder;

/// <summary>
/// Ядро записи экрана и звука.
/// Видео: захват GDI+ → BGR32 пиксели → MjpegEncoder → AVI (SharpAvi).
/// Аудио: NAudio WaveInEvent → ConcurrentQueue → запись из потока видео.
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

    private readonly ConcurrentQueue<byte[]> _audioQueue = new();

    public bool IsRecording => _isRecording;
    public TimeSpan Duration => _isRecording ? DateTime.UtcNow - _startTime : TimeSpan.Zero;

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

        _writer = new AviWriter(filePath)
        {
            FramesPerSecond = fps,
            EmitIndex1 = true
        };

        // Encoding stream: MjpegEncoder формирует правильные заголовки AVI
        // и сжимает BGR32 → JPEG внутри. Без этого AVI-файл будет corrupt.
        var encoder = new MjpegEncoder(width, height, quality);
        _videoStream = _writer.AddEncodingVideoStream(encoder, true, width, height);

        // Аудио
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
        _startTime = DateTime.UtcNow;
        _isRecording = true;

        _recordingThread = new Thread(() => RecordLoop(captureArea, width, height, fps))
        {
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal,
            Name = "ScreenRecorderThread"
        };
        _recordingThread.Start();

        try { _waveIn?.StartRecording(); }
        catch { _waveIn?.Dispose(); _waveIn = null; }
    }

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
            catch { /* формат не поддерживается */ }
        }
        return null;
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

                // BGR32 пиксели из bitmap → frameBuffer
                var bits = bitmap.LockBits(
                    new Rectangle(0, 0, width, height),
                    ImageLockMode.ReadOnly,
                    PixelFormat.Format32bppArgb);
                Marshal.Copy(bits.Scan0, frameBuffer, 0, frameBuffer.Length);
                bitmap.UnlockBits(bits);

                // Encoding stream: encoder сжимает в JPEG и пишет в AVI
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
            try { _audioStream.WriteBlock(data, 0, data.Length); }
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

    private void OnAudioData(object? sender, WaveInEventArgs e)
    {
        if (!_isRecording || e.BytesRecorded == 0) return;
        try
        {
            var copy = new byte[e.BytesRecorded];
            Buffer.BlockCopy(e.Buffer, 0, copy, 0, e.BytesRecorded);
            _audioQueue.Enqueue(copy);
        }
        catch { /* не ронять поток NAudio */ }
    }

    public void StopRecording()
    {
        if (!_isRecording) return;
        _isRecording = false;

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

    public void Dispose() => StopRecording();
}
