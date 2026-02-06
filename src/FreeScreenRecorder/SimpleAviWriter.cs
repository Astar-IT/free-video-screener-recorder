using System.Text;

namespace FreeScreenRecorder;

/// <summary>
/// Минималистичный AVI writer: MJPEG видео + PCM аудио.
/// Записывает RIFF/AVI формат напрямую через BinaryWriter.
///
/// idx1 офсеты: АБСОЛЮТНЫЕ позиции в файле.
/// Это поддерживается всеми плеерами (ffmpeg, VLC, WMP, DirectShow).
/// AVI spec допускает как относительные, так и абсолютные.
/// </summary>
internal sealed class SimpleAviWriter : IDisposable
{
    private readonly FileStream _fs;
    private readonly BinaryWriter _bw;
    private readonly int _width, _height, _fps;
    private readonly int _aCh, _aRate, _aBits;
    private readonly bool _hasAudio;

    // Позиции для патчинга при Close()
    private long _riffSizePos;
    private long _avihTotalFramesPos;
    private long _vStrhLengthPos;
    private long _aStrhLengthPos;
    private long _moviSizePos;

    // Индекс (idx1) — абсолютные файловые офсеты
    private readonly List<Idx1Entry> _idx = new();
    private struct Idx1Entry
    {
        public string Id;
        public int Flags;
        public int Offset; // абсолютная позиция в файле
        public int Size;
    }

    // Счётчики
    private int _frames;
    private long _audioBytes;
    private bool _closed;

    public SimpleAviWriter(string path, int w, int h, int fps,
        int audioChannels = 0, int audioSampleRate = 0, int audioBitsPerSample = 0)
    {
        _width = w;
        _height = h;
        _fps = fps;
        _aCh = audioChannels;
        _aRate = audioSampleRate;
        _aBits = audioBitsPerSample;
        _hasAudio = audioChannels > 0 && audioSampleRate > 0 && audioBitsPerSample > 0;

        _fs = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.Read, 65536);
        _bw = new BinaryWriter(_fs, Encoding.ASCII, leaveOpen: false);

        WriteRiffHeader();
    }

    #region Header

    private void WriteRiffHeader()
    {
        // ── RIFF 'AVI ' ──
        FCC("RIFF");
        _riffSizePos = Pos();
        W32(0); // patch at Close
        FCC("AVI ");

        // ── LIST 'hdrl' ──
        FCC("LIST");
        long hdrlSz = Pos();
        W32(0);
        FCC("hdrl");

        // ── avih (AVIMAINHEADER, 56 bytes) ──
        FCC("avih");
        W32(56);
        W32(1_000_000 / _fps);       // dwMicroSecPerFrame
        W32(0);                       // dwMaxBytesPerSec
        W32(0);                       // dwPaddingGranularity
        W32(0x110);                   // AVIF_HASINDEX | AVIF_ISINTERLEAVED
        _avihTotalFramesPos = Pos();
        W32(0);                       // dwTotalFrames (patch)
        W32(0);                       // dwInitialFrames
        W32(_hasAudio ? 2 : 1);       // dwStreams
        W32(_width * _height * 3);    // dwSuggestedBufferSize
        W32(_width);
        W32(_height);
        W32(0); W32(0); W32(0); W32(0); // reserved[4]

        // ── VIDEO stream (strl) ──
        FCC("LIST");
        long vStrlSz = Pos();
        W32(0);
        FCC("strl");

        // strh (AVISTREAMHEADER, 56 bytes)
        FCC("strh");
        W32(56);
        FCC("vids");
        FCC("MJPG");
        W32(0);              // dwFlags
        W16(0); W16(0);      // wPriority, wLanguage
        W32(0);              // dwInitialFrames
        W32(1);              // dwScale
        W32(_fps);           // dwRate
        W32(0);              // dwStart
        _vStrhLengthPos = Pos();
        W32(0);              // dwLength (patch)
        W32(_width * _height * 3); // dwSuggestedBufferSize
        W32(-1);             // dwQuality
        W32(0);              // dwSampleSize
        W16(0); W16(0);      // rcFrame.left, top
        W16((short)_width);
        W16((short)_height); // rcFrame.right, bottom

        // strf (BITMAPINFOHEADER, 40 bytes)
        FCC("strf");
        W32(40);
        W32(40);           // biSize
        W32(_width);       // biWidth
        W32(_height);      // biHeight
        W16(1);            // biPlanes
        W16(24);           // biBitCount
        FCC("MJPG");       // biCompression
        W32(_width * _height * 3); // biSizeImage
        W32(0); W32(0);    // biXPelsPerMeter, biYPelsPerMeter
        W32(0); W32(0);    // biClrUsed, biClrImportant

        PatchSize(vStrlSz);

        // ── AUDIO stream (strl), если есть ──
        if (_hasAudio)
        {
            int blockAlign = _aCh * _aBits / 8;
            int bytesPerSec = _aRate * blockAlign;

            FCC("LIST");
            long aStrlSz = Pos();
            W32(0);
            FCC("strl");

            // strh
            FCC("strh");
            W32(56);
            FCC("auds");
            W32(0);              // fccHandler (0 = PCM)
            W32(0);              // dwFlags
            W16(0); W16(0);      // wPriority, wLanguage
            W32(0);              // dwInitialFrames
            W32(blockAlign);     // dwScale  = nBlockAlign
            W32(bytesPerSec);    // dwRate   = nAvgBytesPerSec
            W32(0);              // dwStart
            _aStrhLengthPos = Pos();
            W32(0);              // dwLength (patch)
            W32(bytesPerSec);    // dwSuggestedBufferSize (1 sec)
            W32(-1);             // dwQuality
            W32(blockAlign);     // dwSampleSize
            W16(0); W16(0);
            W16(0); W16(0);      // rcFrame

            // strf (WAVEFORMATEX, 16 bytes — без cbSize для PCM)
            FCC("strf");
            W32(16);             // chunk size = 16 (WAVEFORMAT без cbSize)
            W16(1);              // wFormatTag = WAVE_FORMAT_PCM
            W16((short)_aCh);    // nChannels
            W32(_aRate);         // nSamplesPerSec
            W32(bytesPerSec);    // nAvgBytesPerSec
            W16((short)blockAlign); // nBlockAlign
            W16((short)_aBits);  // wBitsPerSample
            // Без cbSize — для PCM это стандартный формат (16 байт)

            PatchSize(aStrlSz);
        }

        PatchSize(hdrlSz);

        // ── JUNK padding (выравнивание movi до 2048 байт) ──
        // Некоторые плееры лучше работают, когда movi выровнен
        long curPos = Pos();
        int junkSize = (int)(2048 - (curPos + 8) % 2048);
        if (junkSize < 8) junkSize += 2048;
        FCC("JUNK");
        W32(junkSize);
        for (int i = 0; i < junkSize; i++) _bw.Write((byte)0);

        // ── LIST 'movi' ──
        FCC("LIST");
        _moviSizePos = Pos();
        W32(0);
        FCC("movi");
    }

    #endregion

    #region Data

    /// <summary>
    /// Записывает один JPEG-кадр.
    /// </summary>
    public void WriteVideoFrame(byte[] data, int offset, int length)
    {
        if (_closed) return;

        // idx1: абсолютная позиция чанка в файле
        int absOffset = (int)Pos();

        FCC("00dc");
        W32(length);
        _bw.Write(data, offset, length);
        if (length % 2 != 0) _bw.Write((byte)0); // word-align

        _idx.Add(new Idx1Entry
        {
            Id = "00dc",
            Flags = 0x10, // AVIIF_KEYFRAME
            Offset = absOffset,
            Size = length
        });

        _frames++;
    }

    /// <summary>
    /// Записывает блок PCM-аудио.
    /// </summary>
    public void WriteAudioBlock(byte[] data, int offset, int length)
    {
        if (_closed || !_hasAudio || length == 0) return;

        // idx1: абсолютная позиция чанка в файле
        int absOffset = (int)Pos();

        FCC("01wb");
        W32(length);
        _bw.Write(data, offset, length);
        if (length % 2 != 0) _bw.Write((byte)0);

        _idx.Add(new Idx1Entry
        {
            Id = "01wb",
            Flags = 0x10,
            Offset = absOffset,
            Size = length
        });

        _audioBytes += length;
    }

    #endregion

    #region Close

    public void Close()
    {
        if (_closed) return;
        _closed = true;

        _bw.Flush();

        // Патчим размер movi LIST
        PatchSize(_moviSizePos);

        // ── idx1 ──
        FCC("idx1");
        W32(_idx.Count * 16);
        foreach (var e in _idx)
        {
            FCC(e.Id);
            W32(e.Flags);
            W32(e.Offset);
            W32(e.Size);
        }

        // ── Патчим заголовки ──
        long endPos = Pos();

        // RIFF size
        _fs.Position = _riffSizePos;
        W32((int)(endPos - _riffSizePos - 4));

        // avih.dwTotalFrames
        _fs.Position = _avihTotalFramesPos;
        W32(_frames);

        // video strh.dwLength
        _fs.Position = _vStrhLengthPos;
        W32(_frames);

        // audio strh.dwLength
        if (_hasAudio)
        {
            int blockAlign = _aCh * _aBits / 8;
            _fs.Position = _aStrhLengthPos;
            W32(blockAlign > 0 ? (int)(_audioBytes / blockAlign) : 0);
        }

        _bw.Flush();
        _bw.Close(); // закрывает и FileStream
    }

    public void Dispose()
    {
        if (!_closed) Close();
    }

    #endregion

    #region Helpers

    private long Pos() => _fs.Position;

    private void FCC(string s)
    {
        byte b0 = s.Length > 0 ? (byte)s[0] : (byte)' ';
        byte b1 = s.Length > 1 ? (byte)s[1] : (byte)' ';
        byte b2 = s.Length > 2 ? (byte)s[2] : (byte)' ';
        byte b3 = s.Length > 3 ? (byte)s[3] : (byte)' ';
        _bw.Write(b0);
        _bw.Write(b1);
        _bw.Write(b2);
        _bw.Write(b3);
    }

    private void W32(int v) => _bw.Write(v);
    private void W16(int v) => _bw.Write((short)v);

    /// <summary>
    /// Патчит размер чанка: size = currentPos - sizeFieldPos - 4.
    /// </summary>
    private void PatchSize(long sizeFieldPos)
    {
        long cur = Pos();
        _fs.Position = sizeFieldPos;
        W32((int)(cur - sizeFieldPos - 4));
        _fs.Position = cur;
    }

    #endregion
}
