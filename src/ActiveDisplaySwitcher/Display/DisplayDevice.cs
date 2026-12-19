namespace ActiveDisplaySwitcher.Display;

/// <summary>A supported video mode, in the monitor's landscape (unrotated) orientation.</summary>
public readonly record struct VideoMode(int Width, int Height, int RefreshHz);

/// <summary>
/// One connected monitor and its settings. Used both for the state read from Windows and for
/// the edited (desired) state in the display settings window.
/// </summary>
public sealed class DisplayDevice
{
    // ---- identity
    public int Number { get; set; }
    public string Key { get; set; } = "";              // monitor device path (or adapter/target fallback)
    public string FriendlyName { get; set; } = "";
    public Native.LUID TargetAdapter { get; set; }
    public uint TargetId { get; set; }

    // ---- desktop state
    public bool Enabled { get; set; }
    public string GdiName { get; set; } = "";
    public Native.LUID SourceAdapter { get; set; }
    public uint SourceId { get; set; }
    public bool IsPrimary { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    /// <summary>Landscape (unrotated) resolution; 0 = let Windows choose.</summary>
    public int ModeWidth { get; set; }
    public int ModeHeight { get; set; }
    public int RefreshHz { get; set; }
    /// <summary>0 = landscape, 1 = portrait (90°), 2 = landscape flipped, 3 = portrait flipped.</summary>
    public int Orientation { get; set; }

    public List<VideoMode> Modes { get; set; } = new();

    // ---- color / scaling
    public bool HdrSupported { get; set; }
    public bool HdrEnabled { get; set; }
    public int ScalePercent { get; set; }               // 0 = unknown
    public int RecommendedScalePercent { get; set; }
    public List<int> ScaleOptions { get; set; } = new();

    public string Name => string.IsNullOrWhiteSpace(FriendlyName) ? "Unknown monitor" : FriendlyName;

    /// <summary>Size on the desktop (width/height swapped in portrait).</summary>
    public int Width => Rotated ? ModeHeight : ModeWidth;
    public int Height => Rotated ? ModeWidth : ModeHeight;
    private bool Rotated => Orientation is 1 or 3;

    /// <summary>Size used for drawing/layout even when the resolution isn't known yet.</summary>
    public Rectangle LayoutBounds => new(X, Y, Width > 0 ? Width : 1920, Height > 0 ? Height : 1080);

    public DisplayDevice Clone()
    {
        var c = (DisplayDevice)MemberwiseClone();
        c.Modes = new List<VideoMode>(Modes);
        c.ScaleOptions = new List<int>(ScaleOptions);
        return c;
    }

    public static readonly int[] DpiScaleSteps = { 100, 125, 150, 175, 200, 225, 250, 300, 350, 400, 450, 500 };
}
