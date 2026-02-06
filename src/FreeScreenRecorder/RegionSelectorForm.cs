using System.Drawing.Imaging;

namespace FreeScreenRecorder;

/// <summary>
/// Полноэкранная форма-оверлей для выбора прямоугольной области записи.
/// Покрывает все мониторы. Drag для выделения, ESC для отмены.
/// </summary>
public sealed class RegionSelectorForm : Form
{
    private Point _startPoint;
    private Point _currentPoint;
    private bool _isDragging;
    private Bitmap? _screenshot;

    /// <summary>
    /// Выбранная область в экранных координатах.
    /// </summary>
    public Rectangle SelectedRegion { get; private set; } = Rectangle.Empty;

    public RegionSelectorForm()
    {
        var virtualScreen = SystemInformation.VirtualScreen;

        // Снимок всех экранов
        _screenshot = new Bitmap(virtualScreen.Width, virtualScreen.Height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(_screenshot))
        {
            g.CopyFromScreen(virtualScreen.Location, Point.Empty, virtualScreen.Size);
        }

        FormBorderStyle = FormBorderStyle.None;
        Bounds = virtualScreen;
        TopMost = true;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        Cursor = Cursors.Cross;
        BackColor = Color.Black;
        KeyPreview = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;

        // Рисуем скриншот как фон
        if (_screenshot != null)
            g.DrawImageUnscaled(_screenshot, 0, 0);

        var rect = _isDragging ? GetSelectionRect() : Rectangle.Empty;

        if (rect is { Width: > 2, Height: > 2 })
        {
            // Затемняем всё кроме выделенной области (4 прямоугольника вокруг)
            using var overlay = new SolidBrush(Color.FromArgb(100, 0, 0, 0));
            g.FillRectangle(overlay, 0, 0, ClientSize.Width, rect.Top);
            g.FillRectangle(overlay, 0, rect.Bottom, ClientSize.Width, ClientSize.Height - rect.Bottom);
            g.FillRectangle(overlay, 0, rect.Top, rect.Left, rect.Height);
            g.FillRectangle(overlay, rect.Right, rect.Top, ClientSize.Width - rect.Right, rect.Height);

            // Рамка выделения
            using var pen = new Pen(Color.FromArgb(0, 120, 215), 2);
            g.DrawRectangle(pen, rect);

            // Размер области
            string text = $"{rect.Width} x {rect.Height}";
            using var font = new Font("Segoe UI", 11, FontStyle.Bold);
            var textSize = g.MeasureString(text, font);

            float labelX = rect.X;
            float labelY = rect.Y - textSize.Height - 6;
            if (labelY < 0) labelY = rect.Bottom + 4;

            using var bgBrush = new SolidBrush(Color.FromArgb(220, 0, 120, 215));
            g.FillRectangle(bgBrush, labelX, labelY, textSize.Width + 10, textSize.Height + 4);

            using var textBrush = new SolidBrush(Color.White);
            g.DrawString(text, font, textBrush, labelX + 5, labelY + 2);
        }
        else
        {
            // Полное затемнение + подсказка
            using var overlay = new SolidBrush(Color.FromArgb(100, 0, 0, 0));
            g.FillRectangle(overlay, ClientRectangle);

            string hint = Strings.RegionHint;
            using var font = new Font("Segoe UI", 18, FontStyle.Bold);
            using var shadow = new SolidBrush(Color.FromArgb(180, 0, 0, 0));
            using var brush = new SolidBrush(Color.White);
            var textSize = g.MeasureString(hint, font);
            float x = (ClientSize.Width - textSize.Width) / 2;
            float y = (ClientSize.Height - textSize.Height) / 2;

            g.DrawString(hint, font, shadow, x + 2, y + 2);
            g.DrawString(hint, font, brush, x, y);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _startPoint = e.Location;
            _currentPoint = e.Location;
            _isDragging = true;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_isDragging)
        {
            _currentPoint = e.Location;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_isDragging && e.Button == MouseButtons.Left)
        {
            _isDragging = false;
            var rect = GetSelectionRect();

            if (rect is { Width: >= 10, Height: >= 10 })
            {
                // Преобразуем координаты формы в экранные координаты
                var vs = SystemInformation.VirtualScreen;
                SelectedRegion = new Rectangle(
                    rect.X + vs.X,
                    rect.Y + vs.Y,
                    rect.Width,
                    rect.Height);

                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                Invalidate();
            }
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
        base.OnKeyDown(e);
    }

    private Rectangle GetSelectionRect()
    {
        return new Rectangle(
            Math.Min(_startPoint.X, _currentPoint.X),
            Math.Min(_startPoint.Y, _currentPoint.Y),
            Math.Abs(_currentPoint.X - _startPoint.X),
            Math.Abs(_currentPoint.Y - _startPoint.Y));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _screenshot?.Dispose();
        }
        base.Dispose(disposing);
    }
}
