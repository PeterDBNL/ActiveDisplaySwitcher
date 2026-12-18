using ActiveDisplaySwitcher.Display;
using ActiveDisplaySwitcher.Hotkeys;
using ActiveDisplaySwitcher.Storage;

namespace ActiveDisplaySwitcher.UI;

/// <summary>
/// The application core: lives in the notification area, owns the profile store and the global
/// hotkeys, and opens the manager window on demand.
/// </summary>
internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly ProfileStore _store;
    private readonly HotkeyManager _hotkeys = new();
    private readonly NotifyIcon _tray;
    private MainForm? _mainForm;
    private DisplaySettingsForm? _settingsForm;

    public event EventHandler? ProfilesChanged;

    public ProfileStore Store => _store;

    public TrayApplicationContext(ProfileStore store, bool startMinimized)
    {
        _store = store;
        _hotkeys.HotkeyPressed += (_, id) =>
        {
            var profile = _store.Find(id);
            if (profile != null) ApplyProfile(profile, owner: null);
        };

        _tray = new NotifyIcon
        {
            Icon = AppIcon.Get(),
            Text = "Active Display Switcher",
            Visible = true,
            ContextMenuStrip = new ContextMenuStrip(),
        };
        _tray.ContextMenuStrip.Opening += (_, _) => BuildMenu();
        _tray.MouseDoubleClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowManager(); };

        BuildMenu();
        var failed = RegisterHotkeys();

        if (!startMinimized || _store.Profiles.Count == 0)
            ShowManager();
        else if (failed.Count > 0)
            Notify("Some hotkeys could not be registered", HotkeyFailureText(failed), ToolTipIcon.Warning);
    }

    // ---------------------------------------------------------------- profiles

    public void ApplyProfile(DisplayProfile profile, IWin32Window? owner)
    {
        ApplyResult result;
        try
        {
            result = DisplayConfigService.Apply(profile);
        }
        catch (Exception ex)
        {
            result = new ApplyResult(false, ex.Message, Array.Empty<string>());
        }

        if (owner != null && !result.Success)
            MessageBox.Show(owner, result.Message, "Apply profile", MessageBoxButtons.OK, MessageBoxIcon.Error);
        else if (!result.Success || result.MissingMonitors.Count > 0 || _store.Settings.ShowNotifications)
            Notify(result.Success ? profile.Name : "Could not switch displays", result.Message,
                result.Success ? (result.MissingMonitors.Count > 0 ? ToolTipIcon.Warning : ToolTipIcon.Info) : ToolTipIcon.Error);

        ProfilesChanged?.Invoke(this, EventArgs.Empty); // refresh "current layout" preview
    }

    public DisplayProfile? SaveCurrentAsNew(IWin32Window? owner)
    {
        using var dlg = new ProfileDialog("Save current display layout", SuggestName(), null);
        if (dlg.ShowDialog(owner) != DialogResult.OK) return null;
        if (!ConfirmHotkey(owner, dlg.Hotkey, null)) return null;

        DisplayProfile profile;
        try
        {
            profile = DisplayConfigService.Capture(dlg.ProfileName);
        }
        catch (Exception ex)
        {
            ShowError(owner, "Could not read the current display configuration: " + ex.Message);
            return null;
        }
        profile.Hotkey = dlg.Hotkey;
        _store.Profiles.Add(profile);
        Commit(owner);
        return profile;
    }

    public void UpdateFromCurrent(DisplayProfile profile, IWin32Window? owner)
    {
        DisplayProfile captured;
        try
        {
            captured = DisplayConfigService.Capture(profile.Name);
        }
        catch (Exception ex)
        {
            ShowError(owner, "Could not read the current display configuration: " + ex.Message);
            return;
        }
        profile.Paths = captured.Paths;
        profile.Modes = captured.Modes;
        profile.Monitors = captured.Monitors;
        profile.SavedAt = captured.SavedAt;
        Commit(owner);
    }

    public void Edit(DisplayProfile profile, IWin32Window? owner)
    {
        using var dlg = new ProfileDialog("Edit profile", profile.Name, profile.Hotkey);
        if (dlg.ShowDialog(owner) != DialogResult.OK) return;
        if (!ConfirmHotkey(owner, dlg.Hotkey, profile)) return;
        profile.Name = dlg.ProfileName;
        profile.Hotkey = dlg.Hotkey;
        Commit(owner);
    }

    public void Delete(DisplayProfile profile, IWin32Window? owner)
    {
        if (MessageBox.Show(owner, $"Delete the profile \"{profile.Name}\"?", "Delete profile",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        _store.Profiles.Remove(profile);
        Commit(owner);
    }

    public void Move(DisplayProfile profile, int delta, IWin32Window? owner)
    {
        int i = _store.Profiles.IndexOf(profile), j = i + delta;
        if (i < 0 || j < 0 || j >= _store.Profiles.Count) return;
        (_store.Profiles[i], _store.Profiles[j]) = (_store.Profiles[j], _store.Profiles[i]);
        Commit(owner);
    }

    public void SetShowNotifications(bool value, IWin32Window? owner)
    {
        _store.Settings.ShowNotifications = value;
        Commit(owner);
    }

    /// <summary>Saves to disk, re-registers hotkeys and refreshes the UI.</summary>
    private void Commit(IWin32Window? owner)
    {
        try
        {
            _store.Save();
        }
        catch (Exception ex)
        {
            ShowError(owner, $"Could not save profiles to {ProfileStore.FilePath}: {ex.Message}");
        }

        var failed = RegisterHotkeys();
        if (failed.Count > 0)
            MessageBox.Show(owner, HotkeyFailureText(failed), "Hotkey unavailable",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);

        BuildMenu();
        ProfilesChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool ConfirmHotkey(IWin32Window? owner, HotkeyDefinition? hotkey, DisplayProfile? self)
    {
        if (hotkey == null) return true;
        var clash = _store.Profiles.FirstOrDefault(p => p != self && hotkey.SameAs(p.Hotkey));
        if (clash == null) return true;
        if (MessageBox.Show(owner, $"{hotkey} is already used by \"{clash.Name}\". Move it to this profile?",
                "Hotkey in use", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return false;
        clash.Hotkey = null;
        return true;
    }

    private List<DisplayProfile> RegisterHotkeys()
    {
        _hotkeys.UnregisterAll();
        var failed = new List<DisplayProfile>();
        foreach (var p in _store.Profiles)
        {
            if (p.Hotkey is { IsValid: true } hk && !_hotkeys.Register(hk, p.Id))
                failed.Add(p);
        }
        return failed;
    }

    private static string HotkeyFailureText(List<DisplayProfile> failed) =>
        "These hotkeys are already in use by Windows or another program. Pick a different combination:\n\n" +
        string.Join("\n", failed.Select(p => $"• {p.Hotkey} ({p.Name})"));

    private string SuggestName()
    {
        for (int i = _store.Profiles.Count + 1; ; i++)
        {
            var name = $"Profile {i}";
            if (_store.Find(name) == null) return name;
        }
    }

    // ---------------------------------------------------------------- UI

    public void ShowManager()
    {
        if (_mainForm == null || _mainForm.IsDisposed)
        {
            _mainForm = new MainForm(this);
            _mainForm.FormClosed += (_, _) => _mainForm = null;
        }
        _mainForm.Show();
        if (_mainForm.WindowState == FormWindowState.Minimized) _mainForm.WindowState = FormWindowState.Normal;
        _mainForm.Activate();
    }

    public void ShowDisplaySettings()
    {
        if (_settingsForm == null || _settingsForm.IsDisposed)
        {
            _settingsForm = new DisplaySettingsForm(this);
            _settingsForm.FormClosed += (_, _) => _settingsForm = null;
        }
        _settingsForm.Show();
        if (_settingsForm.WindowState == FormWindowState.Minimized) _settingsForm.WindowState = FormWindowState.Normal;
        _settingsForm.Activate();
    }

    private void BuildMenu()
    {
        var menu = _tray.ContextMenuStrip!;
        menu.Items.Clear();

        if (_store.Profiles.Count == 0)
            menu.Items.Add(new ToolStripMenuItem("No profiles saved yet") { Enabled = false });

        foreach (var profile in _store.Profiles)
        {
            var p = profile;
            var item = new ToolStripMenuItem(p.Name, null, (_, _) => ApplyProfile(p, null))
            {
                ShortcutKeyDisplayString = p.Hotkey?.ToString(),
                ToolTipText = p.Describe(),
            };
            menu.Items.Add(item);
        }

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Display settings…", null, (_, _) => ShowDisplaySettings());
        menu.Items.Add("Save current layout as new profile…", null, (_, _) => SaveCurrentAsNew(null));
        menu.Items.Add(new ToolStripMenuItem("Manage profiles…", null, (_, _) => ShowManager())
            { Font = new Font(menu.Font, FontStyle.Bold) });
        menu.Items.Add(new ToolStripMenuItem("Start with Windows", null, (_, _) => ToggleStartup())
            { Checked = StartupManager.IsEnabled });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
    }

    public void ToggleStartup()
    {
        try
        {
            StartupManager.SetEnabled(!StartupManager.IsEnabled);
        }
        catch (Exception ex)
        {
            ShowError(null, "Could not change the startup setting: " + ex.Message);
        }
        BuildMenu();
        ProfilesChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Notify(string title, string text, ToolTipIcon icon) =>
        _tray.ShowBalloonTip(3000, title, text, icon);

    private static void ShowError(IWin32Window? owner, string text) =>
        MessageBox.Show(owner, text, "Active Display Switcher", MessageBoxButtons.OK, MessageBoxIcon.Error);

    protected override void ExitThreadCore()
    {
        _settingsForm?.Close();
        _mainForm?.Close();
        _hotkeys.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        base.ExitThreadCore();
    }
}
