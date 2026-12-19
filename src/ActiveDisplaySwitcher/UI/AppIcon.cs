using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace ActiveDisplaySwitcher.UI;

/// <summary>Draws the app icon (two monitors) at runtime so no binary assets are needed.</summary>
internal static class AppIcon
{
    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);

    private static Icon? _icon;

    public static Icon Get()
    {
        if (_icon != null) return _icon;

        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            DrawMonitor(g, new Rectangle(1, 4, 18, 13), Color.FromArgb(0, 120, 215));
            DrawMonitor(g, new Rectangle(12, 12, 19, 14), Color.FromArgb(16, 185, 129));
        }

        var handle = bmp.GetHicon();
        using (var tmp = Icon.FromHandle(handle))
            _icon = (Icon)tmp.Clone();
        DestroyIcon(handle);
        return _icon;
    }

    private static void DrawMonitor(Graphics g, Rectangle r, Color fill)
    {
        using var brush = new SolidBrush(fill);
        using var pen = new Pen(Color.FromArgb(30, 30, 30), 2);
        g.FillRectangle(brush, r);
        g.DrawRectangle(pen, r);
        g.FillRectangle(Brushes.DimGray, r.X + r.Width / 2 - 2, r.Bottom + 1, 4, 3);
    }
}
