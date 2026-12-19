using System.Text.Json.Serialization;
using ActiveDisplaySwitcher.Hotkeys;

namespace ActiveDisplaySwitcher.Display;

/// <summary>
/// A saved display layout: which monitors are active, their resolution, refresh rate,
/// orientation and position on the virtual desktop, plus an optional global hotkey.
/// </summary>
public sealed class DisplayProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public HotkeyDefinition? Hotkey { get; set; }
    public DateTime SavedAt { get; set; } = DateTime.Now;

    /// <summary>Raw CCD paths (one per active monitor), with stable identifiers to re-map them later.</summary>
    public List<SavedPath> Paths { get; set; } = new();

    /// <summary>Raw CCD mode entries referenced by <see cref="Paths"/>.</summary>
    public List<SavedMode> Modes { get; set; } = new();

    /// <summary>Human-readable description of the monitors in this layout (for the UI only).</summary>
    public List<MonitorInfo> Monitors { get; set; } = new();

    public string Describe()
    {
        if (Monitors.Count == 0) return "(no displays)";
        return string.Join(", ", Monitors.Select(m => m.ShortLabel));
    }
}

public sealed class SavedPath
{
    /// <summary>Base64 of the raw DISPLAYCONFIG_PATH_INFO structure.</summary>
    public string Data { get; set; } = "";
    public string SourceAdapterPath { get; set; } = "";
    public string TargetAdapterPath { get; set; } = "";
    /// <summary>Stable device path of the monitor (survives reboots and port changes).</summary>
    public string MonitorDevicePath { get; set; } = "";
    public string MonitorName { get; set; } = "";
    /// <summary>HDR state; null when the monitor doesn't support HDR.</summary>
    public bool? Hdr { get; set; }
    /// <summary>Windows scaling in percent (e.g. 150); null if unknown.</summary>
    public int? ScalePercent { get; set; }
}

public sealed class SavedMode
{
    /// <summary>Base64 of the raw DISPLAYCONFIG_MODE_INFO structure.</summary>
    public string Data { get; set; } = "";
    public string AdapterPath { get; set; } = "";
}

public sealed class MonitorInfo
{
    public string FriendlyName { get; set; } = "";
    public string GdiName { get; set; } = "";
    public string MonitorDevicePath { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double RefreshRate { get; set; }
    public int RotationDegrees { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;
    public bool? Hdr { get; set; }
    public int ScalePercent { get; set; }

    [JsonIgnore]
    public string DisplayNumber
    {
        get
        {
            // "\\.\DISPLAY3" -> "3"
            const string prefix = @"\\.\DISPLAY";
            return GdiName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? GdiName[prefix.Length..] : "";
        }
    }

    [JsonIgnore]
    public string Name => string.IsNullOrWhiteSpace(FriendlyName) ? "Unknown monitor" : FriendlyName;

    [JsonIgnore]
    public string ShortLabel => IsActive
        ? $"{Name} {Width}x{Height}{(IsPrimary ? " (primary)" : "")}"
        : $"{Name} (off)";

    [JsonIgnore]
    public string LongLabel => IsActive
        ? $"{Name}: {Width}x{Height} @ {RefreshRate:0.##} Hz at ({X}, {Y})" +
          (RotationDegrees != 0 ? $", rotated {RotationDegrees}°" : "") +
          (ScalePercent > 0 ? $", {ScalePercent}% scaling" : "") +
          (Hdr == true ? ", HDR" : "") +
          (IsPrimary ? ", primary" : "")
        : $"{Name}: off";
}
