using System.Drawing.Drawing2D;
using ActiveDisplaySwitcher.Display;

namespace ActiveDisplaySwitcher.UI;

/// <summary>
/// Interactive monitor arrangement: click to select, drag to move (snaps to neighbouring edges).
/// Displays that are switched off are shown in a strip at the bottom.
/// </summary>
internal sealed class DisplayLayoutEditor : Control
{
    private const int OffStripHeight = 56;

    private IReadOnlyList<DisplayDevice> _displays = Array.Empty<DisplayDevice>();
    private DisplayDevice? _selected;

    // transform from desktop pixels to control pixels (frozen while dragging)
    private float _scale = 0.1f;
    private PointF _offset;

    private DisplayDevice? _dragging;
    private Point _dragStartMouse;
    private Point _dragStartPos;

    private readonly Dictionary<DisplayDevice, RectangleF> _offChips = new();

    public event EventHandler? SelectionChanged;
    public event EventHandler? LayoutChanged;

    public DisplayLayoutEditor()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(243, 243, 243);
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
    }

    public IReadOnlyList<DisplayDevice> Displays
    {
        get => _displays;
        set
        {
            _displays = value;
            if (_selected == null || !_displays.Contains(_selected))
                _selected = _displays.FirstOrDefault(d => d.IsPrimary) ?? _displays.FirstOrDefault();
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public DisplayDevice? Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private IEnumerable<DisplayDevice> EnabledDisplays => _displays.Where(d => d.Enabled);

    // ---------------------------------------------------------------- geometry

    private void ComputeTransform()
    {
        var area = new Rectangle(16, 16, Width - 32, Height - 32 - (HasOff ? OffStripHeight : 0));
        var list = EnabledDisplays.ToList();
        if (list.Count == 0 || area.Width < 10 || area.Height < 10) return;

        var b = list[0].LayoutBounds;
        foreach (var d in list.Skip(1)) b = Rectangle.Union(b, d.LayoutBounds);
        // leave room around the layout so displays can be dragged to any side
        int padX = Math.Max(b.Width / 3, 800), padY = Math.Max(b.Height / 3, 500);
        b.Inflate(padX, padY);
        _scale = Math.Min(area.Width / (float)b.Width, area.Height / (float)b.Height);
        _offset = new PointF(
            area.X + (area.Width - b.Width * _scale) / 2 - b.X * _scale,
            area.Y + (area.Height - b.Height * _scale) / 2 - b.Y * _scale);
    }

    private bool HasOff => _displays.Any(d => !d.Enabled);

    private RectangleF ToScreen(Rectangle r) =>
        new(_offset.X + r.X * _scale, _offset.Y + r.Y * _scale, r.Width * _scale, r.Height * _scale);

    private DisplayDevice? HitTest(Point p)
    {
        foreach (var kv in _offChips)
            if (kv.Value.Contains(p)) return kv.Key;
        // topmost = drawn last
        return EnabledDisplays.Reverse().FirstOrDefault(d => ToScreen(d.LayoutBounds).Contains(p));
    }

    // ---------------------------------------------------------------- painting

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (_dragging == null) ComputeTransform();

        foreach (var d in EnabledDisplays.Where(d => d != _dragging))
            DrawMonitor(g, d, ToScreen(d.LayoutBounds));
        if (_dragging != null)
            DrawMonitor(g, _dragging, ToScreen(_dragging.LayoutBounds), dragging: true);

        if (!EnabledDisplays.Any())
            TextRenderer.DrawText(g, "All displays are off", Font, ClientRectangle, Color.Gray,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        _offChips.Clear();
        if (HasOff)
        {
            int y = Height - OffStripHeight;
            using var linePen = new Pen(Color.Silver);
            g.DrawLine(linePen, 8, y, Width - 8, y);
            TextRenderer.DrawText(g, "Off:", Font, new Point(10, y + 20), Color.DimGray);
            float x = 50;
            foreach (var d in _displays.Where(d => !d.Enabled))
            {
                var label = $"{d.Number}  {d.Name}";
                var size = TextRenderer.MeasureText(label, Font);
                var r = new RectangleF(x, y + 12, size.Width + 20, 32);
                _offChips[d] = r;
                using var pen = new Pen(d == _selected ? Color.FromArgb(0, 95, 184) : Color.Gray, d == _selected ? 2.5f : 1f)
                    { DashStyle = d == _selected ? DashStyle.Solid : DashStyle.Dash };
                g.FillRectangle(Brushes.Gainsboro, r);
                g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                TextRenderer.DrawText(g, label, Font, Rectangle.Round(r), Color.DimGray,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                x += r.Width + 8;
            }
        }
    }

    private void DrawMonitor(Graphics g, DisplayDevice d, RectangleF r, bool dragging = false)
    {
        r.Inflate(-2, -2);
        var fill = d.IsPrimary ? Color.FromArgb(0, 103, 192) : Color.FromArgb(76, 140, 204);
        if (dragging) fill = Color.FromArgb(200, fill);
        using var brush = new SolidBrush(fill);
        g.FillRectangle(brush, r);

        bool sel = d == _selected;
        using var pen = new Pen(sel ? Color.FromArgb(255, 185, 0) : Color.FromArgb(20, 40, 70), sel ? 3f : 1.5f);
        g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);

        using var big = new Font(Font.FontFamily, Math.Clamp(r.Height / 4, 10, 36), FontStyle.Bold);
        var rr = Rectangle.Round(r);
        var numberRect = new Rectangle(rr.X, rr.Y, rr.Width, rr.Height * 3 / 5);
        TextRenderer.DrawText(g, d.Number.ToString(), big, numberRect, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom);

        var details = d.Name;
        if (d.Width > 0) details += $"\n{d.Width}×{d.Height}";
        if (d.IsPrimary) details += "  ★";
        var textRect = new Rectangle(rr.X + 2, rr.Y + rr.Height * 3 / 5, rr.Width - 4, rr.Height * 2 / 5);
        TextRenderer.DrawText(g, details, Font, textRect, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
    }

    // ---------------------------------------------------------------- mouse

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        var hit = HitTest(e.Location);
        if (hit != null) Selected = hit;
        if (e.Button == MouseButtons.Left && hit is { Enabled: true } && EnabledDisplays.Count() > 1)
        {
            _dragging = hit;
            _dragStartMouse = e.Location;
            _dragStartPos = new Point(hit.X, hit.Y);
            Capture = true;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging == null)
        {
            Cursor = HitTest(e.Location) is { Enabled: true } ? Cursors.SizeAll : Cursors.Default;
            return;
        }
        _dragging.X = _dragStartPos.X + (int)((e.X - _dragStartMouse.X) / _scale);
        _dragging.Y = _dragStartPos.Y + (int)((e.Y - _dragStartMouse.Y) / _scale);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_dragging == null) return;
        var d = _dragging;
        _dragging = null;
        Capture = false;

        if (d.X != _dragStartPos.X || d.Y != _dragStartPos.Y)
        {
            var others = EnabledDisplays.Where(o => o != d).Select(o => o.LayoutBounds).ToList();
            var p = LayoutMath.Snap(d.LayoutBounds, others);
            d.X = p.X;
            d.Y = p.Y;
            LayoutMath.Repair(_displays);
            LayoutChanged?.Invoke(this, EventArgs.Empty);
        }
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        // Arrow keys / Tab-like cycling through displays
        if (e.KeyCode is Keys.Left or Keys.Up or Keys.Right or Keys.Down && _displays.Count > 0)
        {
            int i = _selected == null ? -1 : IndexOf(_selected);
            int delta = e.KeyCode is Keys.Left or Keys.Up ? -1 : 1;
            Selected = _displays[(i + delta + _displays.Count) % _displays.Count];
            e.Handled = true;
        }
    }

    private int IndexOf(DisplayDevice d)
    {
        for (int i = 0; i < _displays.Count; i++) if (_displays[i] == d) return i;
        return -1;
    }
}
