namespace ActiveDisplaySwitcher.Display;

/// <summary>
/// Snapping rules for arranging monitors, similar to Windows Settings: displays must not overlap,
/// and every display must touch at least one other along an edge.
/// </summary>
public static class LayoutMath
{
    /// <summary>
    /// Returns the position closest to <paramref name="moving"/> where it touches one of
    /// <paramref name="others"/> along an edge without overlapping any of them.
    /// </summary>
    public static Point Snap(Rectangle moving, IReadOnlyList<Rectangle> others)
    {
        if (others.Count == 0) return moving.Location;

        int w = moving.Width, h = moving.Height;
        int alignTolerance = Math.Max(w, h) / 10;
        var candidates = new List<Point>();

        // Snap the along-edge coordinate to an aligned edge when it is within tolerance.
        int AlignY(int y, Rectangle o)
        {
            foreach (var a in new[] { o.Top, o.Bottom - h })
                if (Math.Abs(y - a) <= alignTolerance) return a;
            return y;
        }
        int AlignX(int x, Rectangle o)
        {
            foreach (var a in new[] { o.Left, o.Right - w })
                if (Math.Abs(x - a) <= alignTolerance) return a;
            return x;
        }

        foreach (var o in others)
        {
            int y = AlignY(Math.Clamp(moving.Y, o.Top - h + 1, o.Bottom - 1), o);
            int x = AlignX(Math.Clamp(moving.X, o.Left - w + 1, o.Right - 1), o);
            candidates.Add(new Point(o.Left - w, y));
            candidates.Add(new Point(o.Right, y));
            candidates.Add(new Point(x, o.Top - h));
            candidates.Add(new Point(x, o.Bottom));
            // corner-aligned fallbacks in case the clamped spot is blocked by another display
            candidates.Add(new Point(o.Right, o.Top));
            candidates.Add(new Point(o.Left - w, o.Top));
            candidates.Add(new Point(o.Left, o.Bottom));
            candidates.Add(new Point(o.Left, o.Top - h));
        }

        Point best = moving.Location;
        double bestScore = double.MaxValue;
        foreach (var p in candidates)
        {
            var r = new Rectangle(p, moving.Size);
            if (others.Any(o => o.IntersectsWith(r))) continue;
            double dx = p.X - moving.X, dy = p.Y - moving.Y;
            double score = dx * dx + dy * dy;
            if (score < bestScore) { bestScore = score; best = p; }
        }
        return best;
    }

    public static bool Touches(Rectangle a, Rectangle b)
    {
        bool vOverlap = a.Top < b.Bottom && b.Top < a.Bottom;
        bool hOverlap = a.Left < b.Right && b.Left < a.Right;
        return ((a.Right == b.Left || a.Left == b.Right) && vOverlap) ||
               ((a.Bottom == b.Top || a.Top == b.Bottom) && hOverlap);
    }

    /// <summary>
    /// Moves displays (enabled ones only) as little as possible so that none overlap and all are
    /// connected, working outwards from the main display. The main display never moves.
    /// </summary>
    public static void Repair(IEnumerable<DisplayDevice> displays)
    {
        var list = displays.Where(d => d.Enabled).ToList();
        if (list.Count < 2) return;

        var primary = list.FirstOrDefault(d => d.IsPrimary) ?? list[0];
        var center = Center(primary.LayoutBounds);
        var placed = new List<Rectangle> { primary.LayoutBounds };

        foreach (var d in list.Where(d => d != primary)
                     .OrderBy(d => Distance(Center(d.LayoutBounds), center)))
        {
            var r = d.LayoutBounds;
            bool ok = !placed.Any(p => p.IntersectsWith(r)) && placed.Any(p => Touches(p, r));
            if (!ok)
            {
                var pos = Snap(r, placed);
                d.X = pos.X;
                d.Y = pos.Y;
                r = d.LayoutBounds;
            }
            placed.Add(r);
        }
    }

    private static PointF Center(Rectangle r) => new(r.X + r.Width / 2f, r.Y + r.Height / 2f);

    private static double Distance(PointF a, PointF b) =>
        Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
}
