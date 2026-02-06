// Генерация app.ico — простая иконка для Free Screen Recorder
// Запуск: dotnet script tools/generate-icon.csx
// Или: dotnet run tools/GenerateIcon (если есть проект)

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

void GenerateIcon(string outputPath)
{
    int[] sizes = { 16, 32, 48, 256 };
    using var ms = new MemoryStream();
    using var writer = new BinaryWriter(ms);

    // ICONDIR
    writer.Write((short)0);   // Reserved
    writer.Write((short)1);   // ICO type
    writer.Write((short)sizes.Length); // Count

    var imageDataList = new List<byte[]>();

    foreach (int size in sizes)
    {
        using var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            // Красный круг (как кнопка записи)
            using var bgBrush = new SolidBrush(Color.FromArgb(220, 53, 69));
            g.FillEllipse(bgBrush, 1, 1, size - 2, size - 2);

            // Белый прямоугольник REC-индикатор по центру
            int rectSize = size / 3;
            int offset = (size - rectSize) / 2;
            using var rectBrush = new SolidBrush(Color.White);
            g.FillRectangle(rectBrush, offset, offset, rectSize, rectSize);
        }

        // Конвертируем в PNG
        using var pngMs = new MemoryStream();
        bmp.Save(pngMs, ImageFormat.Png);
        imageDataList.Add(pngMs.ToArray());
    }

    // ICONDIRENTRY для каждого размера
    int dataOffset = 6 + sizes.Length * 16; // После header + entries
    for (int i = 0; i < sizes.Length; i++)
    {
        writer.Write((byte)(sizes[i] == 256 ? 0 : sizes[i])); // Width
        writer.Write((byte)(sizes[i] == 256 ? 0 : sizes[i])); // Height
        writer.Write((byte)0);    // Colors
        writer.Write((byte)0);    // Reserved
        writer.Write((short)1);   // Color planes
        writer.Write((short)32);  // Bits per pixel
        writer.Write(imageDataList[i].Length); // Size
        writer.Write(dataOffset);  // Offset
        dataOffset += imageDataList[i].Length;
    }

    // Image data
    foreach (var data in imageDataList)
        writer.Write(data);

    File.WriteAllBytes(outputPath, ms.ToArray());
    Console.WriteLine($"Icon saved: {outputPath} ({ms.Length} bytes)");
}

GenerateIcon(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "src", "FreeScreenRecorder", "app.ico"));
