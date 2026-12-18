using System.Drawing.Drawing2D;
using ActiveDisplaySwitcher.Display;

namespace ActiveDisplaySwitcher.UI;

/// <summary>Draws a scaled picture of a monitor layout, similar to the Windows display settings page.</summary>
internal sealed class LayoutPreview : Control
{
    private IReadOnlyList<MonitorInfo> _active = Array.Empty<MonitorInfo>();
    private IReadOnlyList<MonitorInfo> _off = Array.Empty<MonitorInfo>();
    private string _caption = "";

    public LayoutPreview()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(243, 243, 243);
    }

    public void Show(string caption, IEnumerable<MonitorInfo> active, IEnumerable<MonitorInfo> off)
    {
        _caption = caption;
        _active = active.ToList();
        _off = off.ToList();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using var captionFont = new Font(Font.FontFamily, 10f, FontStyle.Bold);
        g.DrawString(_caption, captionFont, Brushes.Black, 8, 6);

        int offStripHeight = _off.Count > 0 ? 44 : 0;
        var area = new Rectangle(12, 34, Width - 24, Height - 46 - offStripHeight);
        if (area.Width <= 10 || area.Height <= 10) return;

        if (_active.Count == 0)
        {
            TextRenderer.DrawText(g, "No displays", Font, area, Color.Gray,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        else
        {
            int minX = _active.Min(m => m.X), minY = _active.Min(m => m.Y);
            int maxX = _active.Max(m => m.X + Math.Max(m.Width, 1));
            int maxY = _active.Max(m => m.Y + Math.Max(m.Height, 1));
            float scale = Math.Min(area.Width / (float)(maxX - minX), area.Height / (float)(maxY - minY));
            float offsetX = area.X + (area.Width - (maxX - minX) * scale) / 2;
            float offsetY = area.Y + (area.Height - (maxY - minY) * scale) / 2;

            foreach (var m in _active)
            {
                var r = new RectangleF(
                    offsetX + (m.X - minX) * scale + 2,
                    offsetY + (m.Y - minY) * scale + 2,
                    Math.Max(m.Width * scale - 4, 4),
                    Math.Max(m.Height * scale - 4, 4));
                DrawMonitor(g, r, m);
            }
        }

        if (_off.Count > 0)
        {
            int y = Height - offStripHeight - 4;
            g.DrawString("Off:", Font, Brushes.DimGray, 8, y + 12);
            float x = 40;
            foreach (var m in _off)
            {
                var size = TextRenderer.MeasureText(m.Name, Font);
                var r = new RectangleF(x, y + 6, size.Width + 16, 28);
                using var pen = new Pen(Color.Gray) { DashStyle = DashStyle.Dash };
                g.FillRectangle(Brushes.Gainsboro, r);
                g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                TextRenderer.DrawText(g, m.Name, Font, Rectangle.Round(r), Color.DimGray,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                x += r.Width + 8;
            }
        }
    }

    private void DrawMonitor(Graphics g, RectangleF r, MonitorInfo m)
    {
        var fill = m.IsPrimary ? Color.FromArgb(0, 103, 192) : Color.FromArgb(76, 140, 204);
        using var brush = new SolidBrush(fill);
        using var pen = new Pen(Color.FromArgb(20, 40, 70), 1.5f);
        g.FillRectangle(brush, r);
        g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);

        var number = string.IsNullOrEmpty(m.DisplayNumber) ? "" : m.DisplayNumber + "\n";
        var text = $"{number}{m.Name}\n{m.Width}×{m.Height}{(m.IsPrimary ? "\nPrimary" : "")}";
        TextRenderer.DrawText(g, text, Font, Rectangle.Round(r), Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak |
            TextFormatFlags.EndEllipsis);
    }
}
