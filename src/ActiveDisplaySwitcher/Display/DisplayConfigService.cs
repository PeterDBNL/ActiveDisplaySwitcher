using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ActiveDisplaySwitcher.Native;
using static ActiveDisplaySwitcher.Native.DisplayConfigApi;

namespace ActiveDisplaySwitcher.Display;

public sealed record ApplyResult(bool Success, string Message, IReadOnlyList<string> MissingMonitors);

/// <summary>
/// Captures the current Windows display configuration into a <see cref="DisplayProfile"/>
/// and applies a saved profile again.
/// </summary>
public static class DisplayConfigService
{
    internal sealed record Config(DISPLAYCONFIG_PATH_INFO[] Paths, DISPLAYCONFIG_MODE_INFO[] Modes);

    // ---------------------------------------------------------------- capture

    public static DisplayProfile Capture(string name)
    {
        var config = Query(QDC_ONLY_ACTIVE_PATHS);
        var profile = new DisplayProfile { Name = name, SavedAt = DateTime.Now };

        foreach (var mode in config.Modes)
        {
            profile.Modes.Add(new SavedMode
            {
                Data = ToBase64(mode),
                AdapterPath = GetAdapterPath(mode.adapterId),
            });
        }

        foreach (var path in config.Paths)
        {
            var target = GetTargetName(path.targetInfo.adapterId, path.targetInfo.id);
            profile.Paths.Add(new SavedPath
            {
                Data = ToBase64(path),
                SourceAdapterPath = GetAdapterPath(path.sourceInfo.adapterId),
                TargetAdapterPath = GetAdapterPath(path.targetInfo.adapterId),
                MonitorDevicePath = target?.monitorDevicePath ?? "",
                MonitorName = target?.monitorFriendlyDeviceName ?? "",
                Hdr = DisplayControlService.GetHdr(path.targetInfo.adapterId, path.targetInfo.id) is { Supported: true } hdr
                    ? hdr.Enabled : null,
                ScalePercent = DisplayControlService.GetScale(path.sourceInfo.adapterId, path.sourceInfo.id)?.Current,
            });
        }

        profile.Monitors = Describe(config);
        return profile;
    }

    /// <summary>Lists the active monitors right now, plus connected monitors that are switched off.</summary>
    public static List<MonitorInfo> GetCurrentMonitors()
    {
        var active = Describe(Query(QDC_ONLY_ACTIVE_PATHS));
        var activePaths = new HashSet<string>(active.Select(m => m.MonitorDevicePath), StringComparer.OrdinalIgnoreCase);

        var all = Query(QDC_ALL_PATHS);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in all.Paths)
        {
            if (path.targetInfo.targetAvailable == 0) continue;
            var target = GetTargetName(path.targetInfo.adapterId, path.targetInfo.id);
            if (target is null || string.IsNullOrEmpty(target.Value.monitorDevicePath)) continue;
            var devicePath = target.Value.monitorDevicePath;
            if (activePaths.Contains(devicePath) || !seen.Add(devicePath)) continue;
            active.Add(new MonitorInfo
            {
                FriendlyName = target.Value.monitorFriendlyDeviceName,
                MonitorDevicePath = devicePath,
                IsActive = false,
            });
        }
        return active;
    }

    private static List<MonitorInfo> Describe(Config config)
    {
        var result = new List<MonitorInfo>();
        foreach (var path in config.Paths)
        {
            var target = GetTargetName(path.targetInfo.adapterId, path.targetInfo.id);
            var info = new MonitorInfo
            {
                FriendlyName = target?.monitorFriendlyDeviceName ?? "",
                MonitorDevicePath = target?.monitorDevicePath ?? "",
                GdiName = GetSourceGdiName(path.sourceInfo.adapterId, path.sourceInfo.id) ?? "",
                RotationDegrees = path.targetInfo.rotation switch { 2 => 90, 3 => 180, 4 => 270, _ => 0 },
                Hdr = DisplayControlService.GetHdr(path.targetInfo.adapterId, path.targetInfo.id) is { Supported: true } hdr
                    ? hdr.Enabled : null,
                ScalePercent = DisplayControlService.GetScale(path.sourceInfo.adapterId, path.sourceInfo.id)?.Current ?? 0,
            };

            var rr = path.targetInfo.refreshRate;
            if (rr.Denominator != 0) info.RefreshRate = (double)rr.Numerator / rr.Denominator;

            var idx = path.sourceInfo.modeInfoIdx;
            if (idx != DISPLAYCONFIG_PATH_MODE_IDX_INVALID && idx < config.Modes.Length &&
                config.Modes[idx].infoType == DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE)
            {
                var sm = config.Modes[idx].sourceMode;
                info.X = sm.position.x;
                info.Y = sm.position.y;
                info.Width = (int)sm.width;
                info.Height = (int)sm.height;
                info.IsPrimary = sm.position.x == 0 && sm.position.y == 0;
            }
            result.Add(info);
        }
        return result.OrderBy(m => m.X).ThenBy(m => m.Y).ToList();
    }

    // ---------------------------------------------------------------- apply

    public static ApplyResult Apply(DisplayProfile profile)
    {
        if (profile.Paths.Count == 0)
            return new ApplyResult(false, "This profile contains no displays.", Array.Empty<string>());

        // Map stable identifiers (adapter device path / monitor device path) to the
        // LUIDs and target IDs Windows uses right now. Adapter LUIDs change on every
        // reboot or driver update, so raw saved values cannot be used as-is.
        var current = Query(QDC_ALL_PATHS);
        var adapterLuids = new Dictionary<string, LUID>(StringComparer.OrdinalIgnoreCase);
        var monitorTargets = new Dictionary<string, (LUID Adapter, uint TargetId)>(StringComparer.OrdinalIgnoreCase);

        foreach (var p in current.Paths)
        {
            AddAdapter(adapterLuids, p.sourceInfo.adapterId);
            AddAdapter(adapterLuids, p.targetInfo.adapterId);
            if (p.targetInfo.targetAvailable == 0) continue;
            var t = GetTargetName(p.targetInfo.adapterId, p.targetInfo.id);
            if (t is { } tn && !string.IsNullOrEmpty(tn.monitorDevicePath))
                monitorTargets.TryAdd(tn.monitorDevicePath, (p.targetInfo.adapterId, p.targetInfo.id));
        }

        var savedModes = profile.Modes.Select(m => FromBase64<DISPLAYCONFIG_MODE_INFO>(m.Data)).ToArray();
        for (int i = 0; i < savedModes.Length; i++)
        {
            if (adapterLuids.TryGetValue(profile.Modes[i].AdapterPath, out var luid))
                savedModes[i].adapterId = luid;
        }

        var paths = new List<DISPLAYCONFIG_PATH_INFO>();
        var missing = new List<string>();
        var keptSaved = new List<SavedPath>();

        foreach (var saved in profile.Paths)
        {
            var path = FromBase64<DISPLAYCONFIG_PATH_INFO>(saved.Data);

            if (adapterLuids.TryGetValue(saved.SourceAdapterPath, out var srcLuid))
                path.sourceInfo.adapterId = srcLuid;

            if (!string.IsNullOrEmpty(saved.MonitorDevicePath))
            {
                if (monitorTargets.TryGetValue(saved.MonitorDevicePath, out var target))
                {
                    path.targetInfo.adapterId = target.Adapter;
                    path.targetInfo.id = target.TargetId;
                }
                else
                {
                    // Monitor is not connected right now: skip it instead of failing the whole profile.
                    missing.Add(string.IsNullOrEmpty(saved.MonitorName) ? "Unknown monitor" : saved.MonitorName);
                    continue;
                }
            }
            else if (adapterLuids.TryGetValue(saved.TargetAdapterPath, out var tgtLuid))
            {
                path.targetInfo.adapterId = tgtLuid;
            }

            path.flags |= DISPLAYCONFIG_PATH_ACTIVE;
            paths.Add(path);
            keptSaved.Add(saved);
        }

        if (paths.Count == 0)
            return new ApplyResult(false, "None of the displays in this profile are connected.", missing);

        // Rebuild the mode array with only the modes the remaining paths use, and keep
        // the mode entries' adapter/target IDs consistent with the (re-mapped) paths.
        var modes = new List<DISPLAYCONFIG_MODE_INFO>();
        var remap = new Dictionary<uint, uint>();
        uint Remap(uint oldIdx, LUID adapter, uint id)
        {
            if (oldIdx == DISPLAYCONFIG_PATH_MODE_IDX_INVALID || oldIdx >= savedModes.Length)
                return DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
            if (!remap.TryGetValue(oldIdx, out var newIdx))
            {
                var m = savedModes[oldIdx];
                m.adapterId = adapter;
                m.id = id;
                newIdx = (uint)modes.Count;
                modes.Add(m);
                remap[oldIdx] = newIdx;
            }
            return newIdx;
        }

        var pathArray = paths.ToArray();
        for (int i = 0; i < pathArray.Length; i++)
        {
            ref var p = ref pathArray[i];
            p.sourceInfo.modeInfoIdx = Remap(p.sourceInfo.modeInfoIdx, p.sourceInfo.adapterId, p.sourceInfo.id);
            p.targetInfo.modeInfoIdx = Remap(p.targetInfo.modeInfoIdx, p.targetInfo.adapterId, p.targetInfo.id);
        }
        var modeArray = modes.ToArray();

        const uint baseFlags = SDC_APPLY | SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_SAVE_TO_DATABASE;

        int rc = SetDisplayConfig((uint)pathArray.Length, pathArray, (uint)modeArray.Length, modeArray,
            baseFlags | SDC_ALLOW_CHANGES);
        if (rc == ERROR_SUCCESS)
        {
            var problems = ApplyColorAndScale(keptSaved, pathArray);
            return new ApplyResult(true, Summary(profile, missing, problems, exact: true), missing);
        }

        // Fallback: let Windows pick modes and positions itself, but still enable exactly
        // the requested set of monitors.
        var loosePaths = (DISPLAYCONFIG_PATH_INFO[])pathArray.Clone();
        for (int i = 0; i < loosePaths.Length; i++)
        {
            loosePaths[i].sourceInfo.modeInfoIdx = DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
            loosePaths[i].targetInfo.modeInfoIdx = DISPLAYCONFIG_PATH_MODE_IDX_INVALID;
        }
        int rc2 = SetDisplayConfig((uint)loosePaths.Length, loosePaths, 0, null,
            baseFlags | SDC_ALLOW_CHANGES);
        if (rc2 == ERROR_SUCCESS)
        {
            var problems = ApplyColorAndScale(keptSaved, loosePaths);
            return new ApplyResult(true, Summary(profile, missing, problems, exact: false), missing);
        }

        return new ApplyResult(false,
            $"Windows refused the display configuration: {new Win32Exception(rc).Message} (code {rc}).",
            missing);
    }

    /// <summary>Restores HDR on/off and scaling saved in the profile (newer profiles only).</summary>
    private static List<string> ApplyColorAndScale(List<SavedPath> saved, DISPLAYCONFIG_PATH_INFO[] applied)
    {
        var problems = new List<string>();
        for (int i = 0; i < saved.Count && i < applied.Length; i++)
        {
            var s = saved[i];
            var p = applied[i];
            if (s.Hdr is bool hdr &&
                DisplayControlService.GetHdr(p.targetInfo.adapterId, p.targetInfo.id) is { Supported: true } now &&
                now.Enabled != hdr &&
                !DisplayControlService.SetHdr(p.targetInfo.adapterId, p.targetInfo.id, hdr))
                problems.Add($"HDR on {s.MonitorName}");
            if (s.ScalePercent is int scale && scale > 0 &&
                !DisplayControlService.SetScale(p.sourceInfo.adapterId, p.sourceInfo.id, scale))
                problems.Add($"scaling on {s.MonitorName}");
        }
        return problems;
    }

    private static string Summary(DisplayProfile profile, List<string> missing, List<string> problems, bool exact)
    {
        var msg = $"Switched to \"{profile.Name}\".";
        if (!exact) msg += " Windows chose the resolution/positions itself because the saved ones could not be applied.";
        if (missing.Count > 0) msg += " Not connected: " + string.Join(", ", missing) + ".";
        if (problems.Count > 0) msg += " Could not restore " + string.Join(", ", problems) + ".";
        return msg;
    }

    // ---------------------------------------------------------------- helpers

    internal static Config Query(uint flags)
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            int rc = GetDisplayConfigBufferSizes(flags, out var numPaths, out var numModes);
            if (rc != ERROR_SUCCESS) throw new Win32Exception(rc);

            var paths = new DISPLAYCONFIG_PATH_INFO[numPaths];
            var modes = new DISPLAYCONFIG_MODE_INFO[numModes];
            rc = QueryDisplayConfig(flags, ref numPaths, paths, ref numModes, modes, IntPtr.Zero);
            if (rc == ERROR_INSUFFICIENT_BUFFER) continue; // configuration changed between calls
            if (rc != ERROR_SUCCESS) throw new Win32Exception(rc);

            Array.Resize(ref paths, (int)numPaths);
            Array.Resize(ref modes, (int)numModes);
            return new Config(paths, modes);
        }
        throw new InvalidOperationException("The display configuration kept changing while it was being read.");
    }

    private static void AddAdapter(Dictionary<string, LUID> map, LUID luid)
    {
        var path = GetAdapterPath(luid);
        if (!string.IsNullOrEmpty(path)) map.TryAdd(path, luid);
    }

    internal static string GetAdapterPath(LUID adapterId)
    {
        var info = new DISPLAYCONFIG_ADAPTER_NAME();
        info.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_ADAPTER_NAME;
        info.header.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_ADAPTER_NAME>();
        info.header.adapterId = adapterId;
        return DisplayConfigGetDeviceInfo(ref info) == ERROR_SUCCESS ? info.adapterDevicePath ?? "" : "";
    }

    internal static DISPLAYCONFIG_TARGET_DEVICE_NAME? GetTargetName(LUID adapterId, uint targetId)
    {
        var info = new DISPLAYCONFIG_TARGET_DEVICE_NAME();
        info.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
        info.header.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_TARGET_DEVICE_NAME>();
        info.header.adapterId = adapterId;
        info.header.id = targetId;
        return DisplayConfigGetDeviceInfo(ref info) == ERROR_SUCCESS ? info : null;
    }

    internal static string? GetSourceGdiName(LUID adapterId, uint sourceId)
    {
        var info = new DISPLAYCONFIG_SOURCE_DEVICE_NAME();
        info.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME;
        info.header.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_SOURCE_DEVICE_NAME>();
        info.header.adapterId = adapterId;
        info.header.id = sourceId;
        return DisplayConfigGetDeviceInfo(ref info) == ERROR_SUCCESS ? info.viewGdiDeviceName : null;
    }

    private static string ToBase64<T>(T value) where T : unmanaged
    {
        var bytes = MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value));
        return Convert.ToBase64String(bytes);
    }

    private static T FromBase64<T>(string data) where T : unmanaged
    {
        var bytes = Convert.FromBase64String(data);
        if (bytes.Length != Unsafe.SizeOf<T>())
            throw new InvalidDataException($"Saved {typeof(T).Name} has the wrong size ({bytes.Length} bytes).");
        return MemoryMarshal.Read<T>(bytes);
    }
}
