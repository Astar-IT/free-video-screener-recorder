// Standalone icon generator — run with: dotnet run tools/GenerateIcon.cs
// or compile inline. Used by build-release.ps1.

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

string outputPath = args.Length > 0 ? args[0] : "app.ico";
int[] sizes = { 16, 32, 48, 256 };

using var ms = new MemoryStream();
using var writer = new BinaryWriter(ms);

writer.Write((short)0);
writer.Write((short)1);
writer.Write((short)sizes.Length);

var imageDataList = new List<byte[]>();

foreach (int size in sizes)
{
    using var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
    using (var g = Graphics.FromImage(bmp))
    {
        g.SmoothingMode = SmoothingMode.HighQuality;

        // Красный круг (запись)
        using var bgBrush = new SolidBrush(Color.FromArgb(220, 53, 69));
        g.FillEllipse(bgBrush, 1, 1, size - 2, size - 2);

        // Белый квадрат по центру (стоп/REC)
        int rectSize = size / 3;
        int offset = (size - rectSize) / 2;
        using var rectBrush = new SolidBrush(Color.White);
        g.FillRectangle(rectBrush, offset, offset, rectSize, rectSize);
    }

    using var pngMs = new MemoryStream();
    bmp.Save(pngMs, ImageFormat.Png);
    imageDataList.Add(pngMs.ToArray());
}

int dataOffset = 6 + sizes.Length * 16;
for (int i = 0; i < sizes.Length; i++)
{
    writer.Write((byte)(sizes[i] == 256 ? 0 : sizes[i]));
    writer.Write((byte)(sizes[i] == 256 ? 0 : sizes[i]));
    writer.Write((byte)0);
    writer.Write((byte)0);
    writer.Write((short)1);
    writer.Write((short)32);
    writer.Write(imageDataList[i].Length);
    writer.Write(dataOffset);
    dataOffset += imageDataList[i].Length;
}

foreach (var data in imageDataList)
    writer.Write(data);

File.WriteAllBytes(outputPath, ms.ToArray());
Console.WriteLine($"Icon: {outputPath} ({ms.Length} bytes)");
