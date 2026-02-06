using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using SharpAvi;
using SharpAvi.Codecs;

namespace FreeScreenRecorder;

/// <summary>
/// MJPEG-энкодер на базе System.Drawing (без зависимости от WPF).
/// Принимает сырые BGR32 пиксели (top-down), сжимает в JPEG.
/// Используется через SharpAvi AddEncodingVideoStream для формирования
/// корректной структуры AVI-файла.
/// </summary>
internal sealed class MjpegEncoder : IVideoEncoder, IDisposable
{
    private readonly int _width;
    private readonly int _height;
    private readonly Bitmap _bitmap;
    private readonly MemoryStream _buffer;
    private readonly ImageCodecInfo _jpegCodec;
    private readonly EncoderParameters _encoderParams;

    public FourCC Codec => CodecIds.MotionJpeg;
    public BitsPerPixel BitsPerPixel => BitsPerPixel.Bpp24;
    public int MaxEncodedSize { get; }

    public MjpegEncoder(int width, int height, int quality)
    {
        _width = width;
        _height = height;
        MaxEncodedSize = Math.Max(width * height * 4, 65536);

        _bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        _buffer = new MemoryStream(width * height);

        _jpegCodec = ImageCodecInfo.GetImageEncoders()
            .First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        _encoderParams = new EncoderParameters(1);
        _encoderParams.Param[0] = new EncoderParameter(
            System.Drawing.Imaging.Encoder.Quality, (long)quality);
    }

    public int EncodeFrame(byte[] source, int srcOffset, byte[] destination, int destOffset, out bool isKeyFrame)
    {
        isKeyFrame = true;

        // Копируем BGR32 пиксели в bitmap
        var bits = _bitmap.LockBits(
            new Rectangle(0, 0, _width, _height),
            ImageLockMode.WriteOnly,
            PixelFormat.Format32bppArgb);
        Marshal.Copy(source, srcOffset, bits.Scan0, bits.Stride * _height);
        _bitmap.UnlockBits(bits);

        // JPEG-кодирование
        _buffer.SetLength(0);
        _bitmap.Save(_buffer, _jpegCodec, _encoderParams);

        int length = (int)_buffer.Length;
        Buffer.BlockCopy(_buffer.GetBuffer(), 0, destination, destOffset, length);
        return length;
    }

    public int EncodeFrame(ReadOnlySpan<byte> source, Span<byte> destination, out bool isKeyFrame)
    {
        var srcArray = source.ToArray();
        var destArray = new byte[destination.Length];
        int result = EncodeFrame(srcArray, 0, destArray, 0, out isKeyFrame);
        destArray.AsSpan(0, result).CopyTo(destination);
        return result;
    }

    public void Dispose()
    {
        _bitmap.Dispose();
        _buffer.Dispose();
        _encoderParams.Dispose();
    }
}
