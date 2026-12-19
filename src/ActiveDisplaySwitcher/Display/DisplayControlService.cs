using System.ComponentModel;
using System.Runtime.InteropServices;
using ActiveDisplaySwitcher.Native;
using static ActiveDisplaySwitcher.Native.DisplayConfigApi;

namespace ActiveDisplaySwitcher.Display;

/// <summary>
/// Reads and changes individual display settings: on/off, main display, position, resolution,
/// refresh rate, orientation, HDR and scaling.
/// </summary>
public static class DisplayControlService
{
    // ================================================================ read

    /// <summary>Lists all connected monitors, active or not, with their current settings.</summary>
    public static List<DisplayDevice> Enumerate()
    {
        var active = DisplayConfigService.Query(QDC_ONLY_ACTIVE_PATHS);
        var all = DisplayConfigService.Query(QDC_ALL_PATHS);
        var result = new List<DisplayDevice>();
        var byKey = new Dictionary<string, DisplayDevice>(StringComparer.OrdinalIgnoreCase);

        // Connected targets, in the order Windows reports them (gives stable numbering).
        foreach (var path in all.Paths)
        {
            if (path.targetInfo.targetAvailable == 0) continue;
            var key = TargetKey(path.targetInfo.adapterId, path.targetInfo.id, out var friendly);
            if (byKey.ContainsKey(key)) continue;
            var d = new DisplayDevice
            {
                Key = key,
                FriendlyName = friendly,
                TargetAdapter = path.targetInfo.adapterId,
                TargetId = path.targetInfo.id,
                Number = result.Count + 1,
            };
            byKey[key] = d;
            result.Add(d);
        }

        foreach (var path in active.Paths)
        {
            var key = TargetKey(path.targetInfo.adapterId, path.targetInfo.id, out var friendly);
            if (!byKey.TryGetValue(key, out var d))
            {
                d = new DisplayDevice { Key = key, FriendlyName = friendly, Number = result.Count + 1 };
                byKey[key] = d;
                result.Add(d);
            }
            if (d.Enabled) continue; // clone: second path to the same monitor

            d.Enabled = true;
            d.TargetAdapter = path.targetInfo.adapterId;
            d.TargetId = path.targetInfo.id;
            d.SourceAdapter = path.sourceInfo.adapterId;
            d.SourceId = path.sourceInfo.id;
            d.GdiName = DisplayConfigService.GetSourceGdiName(path.sourceInfo.adapterId, path.sourceInfo.id) ?? "";
            ReadGdiSettings(d);
            ReadScale(d);
        }

        foreach (var d in result) ReadHdr(d);
        return result;
    }

    private static string TargetKey(LUID adapter, uint targetId, out string friendlyName)
    {
        var t = DisplayConfigService.GetTargetName(adapter, targetId);
        friendlyName = t?.monitorFriendlyDeviceName ?? "";
        var path = t?.monitorDevicePath;
        return string.IsNullOrEmpty(path) ? $"{adapter}/{targetId}" : path;
    }

    private static void ReadGdiSettings(DisplayDevice d)
    {
        if (string.IsNullOrEmpty(d.GdiName)) return;

        var cur = DEVMODE.Create();
        if (EnumDisplaySettingsEx(d.GdiName, ENUM_CURRENT_SETTINGS, ref cur, 0))
        {
            d.X = cur.dmPositionX;
            d.Y = cur.dmPositionY;
            d.Orientation = (int)cur.dmDisplayOrientation;
            (d.ModeWidth, d.ModeHeight) = Unrotate((int)cur.dmPelsWidth, (int)cur.dmPelsHeight, d.Orientation);
            d.RefreshHz = (int)cur.dmDisplayFrequency;
            d.IsPrimary = d.X == 0 && d.Y == 0;
        }

        var modes = new HashSet<VideoMode>();
        var dm = DEVMODE.Create();
        for (int i = 0; EnumDisplaySettingsEx(d.GdiName, i, ref dm, 0); i++)
        {
            if (dm.dmBitsPerPel != 32 && dm.dmBitsPerPel != 0) continue;
            var (w, h) = Unrotate((int)dm.dmPelsWidth, (int)dm.dmPelsHeight, (int)dm.dmDisplayOrientation);
            modes.Add(new VideoMode(w, h, (int)dm.dmDisplayFrequency));
            dm = DEVMODE.Create();
        }
        d.Modes = modes.OrderByDescending(m => m.Width * m.Height).ThenByDescending(m => m.Width)
            .ThenByDescending(m => m.RefreshHz).ToList();
    }

    private static (int, int) Unrotate(int w, int h, int orientation) => orientation is 1 or 3 ? (h, w) : (w, h);

    // ---------------------------------------------------------------- HDR

    private static void ReadHdr(DisplayDevice d)
    {
        var state = GetHdr(d.TargetAdapter, d.TargetId);
        d.HdrSupported = state?.Supported ?? false;
        d.HdrEnabled = state?.Enabled ?? false;
    }

    internal static (bool Supported, bool Enabled)? GetHdr(LUID adapter, uint targetId)
    {
        // Windows 11 24H2+ reports HDR separately from SDR "auto color management".
        var info2 = new DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO_2();
        info2.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_ADVANCED_COLOR_INFO_2;
        info2.header.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO_2>();
        info2.header.adapterId = adapter;
        info2.header.id = targetId;
        if (DisplayConfigGetDeviceInfo(ref info2) == ERROR_SUCCESS)
            return ((info2.value & 0x10) != 0, (info2.value & 0x20) != 0 || info2.activeColorMode == 2);

        var info = new DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO();
        info.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_ADVANCED_COLOR_INFO;
        info.header.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO>();
        info.header.adapterId = adapter;
        info.header.id = targetId;
        if (DisplayConfigGetDeviceInfo(ref info) == ERROR_SUCCESS)
            return ((info.value & 0x1) != 0, (info.value & 0x2) != 0);
        return null;
    }

    internal static bool SetHdr(LUID adapter, uint targetId, bool enable)
    {
        var hdr = new DISPLAYCONFIG_SET_HDR_STATE();
        hdr.header.type = DISPLAYCONFIG_DEVICE_INFO_SET_HDR_STATE;
        hdr.header.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_SET_HDR_STATE>();
        hdr.header.adapterId = adapter;
        hdr.header.id = targetId;
        hdr.value = enable ? 1u : 0u;
        if (DisplayConfigSetDeviceInfo(ref hdr) == ERROR_SUCCESS) return true;

        var ac = new DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE();
        ac.header.type = DISPLAYCONFIG_DEVICE_INFO_SET_ADVANCED_COLOR_STATE;
        ac.header.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE>();
        ac.header.adapterId = adapter;
        ac.header.id = targetId;
        ac.value = enable ? 1u : 0u;
        return DisplayConfigSetDeviceInfo(ref ac) == ERROR_SUCCESS;
    }

    // ---------------------------------------------------------------- scaling (DPI)

    private static void ReadScale(DisplayDevice d)
    {
        var s = GetScale(d.SourceAdapter, d.SourceId);
        if (s == null) return;
        d.ScalePercent = s.Value.Current;
        d.RecommendedScalePercent = s.Value.Recommended;
        d.ScaleOptions = s.Value.Options;
    }

    internal static (int Current, int Recommended, List<int> Options)? GetScale(LUID adapter, uint sourceId)
    {
        var info = new DISPLAYCONFIG_SOURCE_DPI_SCALE_GET();
        info.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_DPI_SCALE;
        info.header.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_SOURCE_DPI_SCALE_GET>();
        info.header.adapterId = adapter;
        info.header.id = sourceId;
        if (DisplayConfigGetDeviceInfo(ref info) != ERROR_SUCCESS) return null;

        var steps = DisplayDevice.DpiScaleSteps;
        int rec = Math.Abs(info.minScaleRel);
        int Clamp(int i) => Math.Clamp(i, 0, steps.Length - 1);
        var options = new List<int>();
        for (int i = Clamp(rec + info.minScaleRel); i <= Clamp(rec + info.maxScaleRel); i++) options.Add(steps[i]);
        return (steps[Clamp(rec + info.curScaleRel)], steps[Clamp(rec)], options);
    }

    internal static bool SetScale(LUID adapter, uint sourceId, int percent)
    {
        var current = GetScale(adapter, sourceId);
        if (current == null) return false;
        if (current.Value.Current == percent) return true;

        var steps = DisplayDevice.DpiScaleSteps;
        int target = Array.IndexOf(steps, percent);
        int rec = Array.IndexOf(steps, current.Value.Recommended);
        if (target < 0 || rec < 0) return false;

        var info = new DISPLAYCONFIG_SOURCE_DPI_SCALE_SET();
        info.header.type = DISPLAYCONFIG_DEVICE_INFO_SET_DPI_SCALE;
        info.header.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_SOURCE_DPI_SCALE_SET>();
        info.header.adapterId = adapter;
        info.header.id = sourceId;
        info.scaleRel = target - rec;
        return DisplayConfigSetDeviceInfo(ref info) == ERROR_SUCCESS;
    }

    // ================================================================ apply

    /// <summary>
    /// Applies the desired settings. Three steps: (1) switch the right displays on/off with the CCD API,
    /// (2) set resolution, refresh rate, orientation, position and main display with ChangeDisplaySettingsEx,
    /// (3) set HDR and scaling.
    /// </summary>
    public static ApplyResult Apply(IReadOnlyList<DisplayDevice> desired)
    {
        var enabled = desired.Where(d => d.Enabled).ToList();
        if (enabled.Count == 0)
            return new ApplyResult(false, "At least one display must stay on.", Array.Empty<string>());

        var warnings = new List<string>();
        var current = Enumerate();
        var currentByKey = current.ToDictionary(d => d.Key, StringComparer.OrdinalIgnoreCase);

        // ---- step 1: topology
        bool topologyChanged = current.Any(c =>
            c.Enabled != (desired.FirstOrDefault(d => Same(d, c))?.Enabled ?? false));
        if (topologyChanged)
        {
            var error = SetActiveDisplays(enabled.Select(d => d.Key).ToHashSet(StringComparer.OrdinalIgnoreCase));
            if (error != null) return new ApplyResult(false, error, Array.Empty<string>());
            current = Enumerate();
            currentByKey = current.ToDictionary(d => d.Key, StringComparer.OrdinalIgnoreCase);
        }

        // ---- step 2: modes, positions, main display
        var plan = new List<(DisplayDevice Desired, DisplayDevice Now)>();
        foreach (var d in enabled)
        {
            if (!currentByKey.TryGetValue(d.Key, out var now) || !now.Enabled || string.IsNullOrEmpty(now.GdiName))
            {
                warnings.Add($"{d.Name} could not be turned on.");
                continue;
            }
            plan.Add((d, now));
        }
        if (plan.Count == 0)
            return new ApplyResult(false, "None of the selected displays could be turned on.", warnings);

        // Displays switched on just now have no chosen resolution: use what Windows picked.
        var layout = plan.Select(p =>
        {
            var x = p.Desired.Clone();
            if (x.ModeWidth == 0 || x.ModeHeight == 0)
            {
                x.ModeWidth = p.Now.ModeWidth;
                x.ModeHeight = p.Now.ModeHeight;
                x.RefreshHz = p.Now.RefreshHz;
            }
            return x;
        }).ToList();

        var primary = layout.FirstOrDefault(x => x.IsPrimary) ?? layout[0];
        foreach (var x in layout) x.IsPrimary = x == primary;
        LayoutMath.Repair(layout);
        int ox = primary.X, oy = primary.Y;
        foreach (var x in layout) { x.X -= ox; x.Y -= oy; }

        bool gdiChanged = false;
        foreach (var x in layout.OrderByDescending(x => x.IsPrimary))
        {
            var now = currentByKey[x.Key];
            if (now.X == x.X && now.Y == x.Y && now.ModeWidth == x.ModeWidth && now.ModeHeight == x.ModeHeight &&
                now.RefreshHz == x.RefreshHz && now.Orientation == x.Orientation && now.IsPrimary == x.IsPrimary)
                continue;

            var dm = DEVMODE.Create();
            dm.dmFields = DM_POSITION | DM_PELSWIDTH | DM_PELSHEIGHT | DM_DISPLAYORIENTATION;
            dm.dmPositionX = x.X;
            dm.dmPositionY = x.Y;
            dm.dmPelsWidth = (uint)x.Width;
            dm.dmPelsHeight = (uint)x.Height;
            dm.dmDisplayOrientation = (uint)x.Orientation;
            if (x.RefreshHz > 0)
            {
                dm.dmFields |= DM_DISPLAYFREQUENCY;
                dm.dmDisplayFrequency = (uint)x.RefreshHz;
            }

            uint flags = CDS_UPDATEREGISTRY | CDS_NORESET | (x.IsPrimary ? CDS_SET_PRIMARY : 0);
            int rc = ChangeDisplaySettingsEx(now.GdiName, ref dm, IntPtr.Zero, flags, IntPtr.Zero);
            if (rc != DISP_CHANGE_SUCCESSFUL && rc != DISP_CHANGE_RESTART)
                return new ApplyResult(false, $"{x.Name}: {DispChangeMessage(rc)}", warnings);
            gdiChanged = true;
        }
        if (gdiChanged)
        {
            int rc = ChangeDisplaySettingsEx(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero);
            if (rc != DISP_CHANGE_SUCCESSFUL && rc != DISP_CHANGE_RESTART)
                return new ApplyResult(false, DispChangeMessage(rc), warnings);
        }

        // ---- step 3: HDR and scaling (needs the final source IDs)
        if (gdiChanged) currentByKey = Enumerate().ToDictionary(d => d.Key, StringComparer.OrdinalIgnoreCase);
        foreach (var (d, _) in plan)
        {
            if (!currentByKey.TryGetValue(d.Key, out var now)) continue;
            if (now.HdrSupported && now.HdrEnabled != d.HdrEnabled && !SetHdr(now.TargetAdapter, now.TargetId, d.HdrEnabled))
                warnings.Add($"Could not turn HDR {(d.HdrEnabled ? "on" : "off")} for {d.Name}.");
            if (d.ScalePercent > 0 && now.ScalePercent > 0 && now.ScalePercent != d.ScalePercent &&
                !SetScale(now.SourceAdapter, now.SourceId, d.ScalePercent))
                warnings.Add($"Could not set scaling to {d.ScalePercent}% for {d.Name}.");
        }

        var msg = "Display settings applied.";
        if (warnings.Count > 0) msg += " " + string.Join(" ", warnings);
        return new ApplyResult(true, msg, warnings);
    }

    private static bool Same(DisplayDevice a, DisplayDevice b) =>
        string.Equals(a.Key, b.Key, StringComparison.OrdinalIgnoreCase);

    /// <summary>Turns on exactly the monitors whose keys are given, keeping current modes where possible.</summary>
    private static string? SetActiveDisplays(HashSet<string> keys)
    {
        var active = DisplayConfigService.Query(QDC_ONLY_ACTIVE_PATHS);
        var all = DisplayConfigService.Query(QDC_ALL_PATHS);

        var paths = new List<DISPLAYCONFIG_PATH_INFO>();
        var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var usedSources = new HashSet<(long, uint)>();

        foreach (var p in active.Paths)
        {
            var key = TargetKey(p.targetInfo.adapterId, p.targetInfo.id, out _);
            if (!keys.Contains(key) || !done.Add(key)) continue;
            paths.Add(p);
            usedSources.Add((p.sourceInfo.adapterId.Value, p.sourceInfo.id));
        }

        foreach (var p in all.Paths)
        {
            if (p.targetInfo.targetAvailable == 0) continue;
            var key = TargetKey(p.targetInfo.adapterId, p.targetInfo.id, out _);
            if (!keys.Contains(key) || done.Contains(key)) continue;
            if (usedSources.Contains((p.sourceInfo.adapterId.Value, p.sourceInfo.id))) continue;

            var np = p;
            np.flags = DISPLAYCONFIG_PATH_ACTIVE;
            np.sourceInfo.modeInfoIdx = DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
            np.targetInfo.modeInfoIdx = DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
            paths.Add(np);
            done.Add(key);
            usedSources.Add((p.sourceInfo.adapterId.Value, p.sourceInfo.id));
        }

        if (paths.Count == 0) return "None of the selected displays are connected.";

        // First try: keep the modes of displays that stay on.
        var modes = new List<DISPLAYCONFIG_MODE_INFO>();
        var remap = new Dictionary<uint, uint>();
        uint Remap(uint idx)
        {
            if (idx == DISPLAYCONFIG_PATH_MODE_IDX_INVALID || idx >= active.Modes.Length) return DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
            if (!remap.TryGetValue(idx, out var n)) { n = (uint)modes.Count; modes.Add(active.Modes[idx]); remap[idx] = n; }
            return n;
        }
        var withModes = paths.ToArray();
        for (int i = 0; i < withModes.Length; i++)
        {
            withModes[i].sourceInfo.modeInfoIdx = Remap(withModes[i].sourceInfo.modeInfoIdx);
            withModes[i].targetInfo.modeInfoIdx = Remap(withModes[i].targetInfo.modeInfoIdx);
        }

        const uint flags = SDC_APPLY | SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_ALLOW_CHANGES | SDC_SAVE_TO_DATABASE;
        var modeArray = modes.ToArray();
        int rc = SetDisplayConfig((uint)withModes.Length, withModes, (uint)modeArray.Length, modeArray, flags);
        if (rc == ERROR_SUCCESS) return null;

        // Second try: let Windows choose all modes (step 2 sets them afterwards anyway).
        var noModes = paths.ToArray();
        for (int i = 0; i < noModes.Length; i++)
        {
            noModes[i].sourceInfo.modeInfoIdx = DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
            noModes[i].targetInfo.modeInfoIdx = DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
        }
        rc = SetDisplayConfig((uint)noModes.Length, noModes, 0, null, flags);
        return rc == ERROR_SUCCESS
            ? null
            : $"Windows refused to switch these displays on/off: {new Win32Exception(rc).Message} (code {rc}).";
    }

    private static string DispChangeMessage(int rc) => rc switch
    {
        -1 => "The display driver failed the requested mode.",
        -2 => "That resolution / refresh rate is not supported.",
        -3 => "Windows could not save the settings.",
        -4 => "Invalid set of flags.",
        -5 => "Invalid display settings.",
        -6 => "Invalid display parameters.",
        -8 => "The graphics mode is not supported.",
        _ => $"Display change failed (code {rc}).",
    };
}
