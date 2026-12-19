using ActiveDisplaySwitcher.Display;
using ActiveDisplaySwitcher.Storage;

namespace ActiveDisplaySwitcher.UI;

/// <summary>Window for creating, editing, applying and deleting display profiles.</summary>
internal sealed class MainForm : Form
{
    private readonly TrayApplicationContext _app;
    private readonly ListView _list = new()
    {
        View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false,
        Dock = DockStyle.Fill,
    };
    private readonly LayoutPreview _preview = new() { Dock = DockStyle.Fill, MinimumSize = new Size(200, 220) };
    private readonly Button _btnApply = MakeButton("&Apply");
    private readonly Button _btnUpdate = MakeButton("Over&write with current");
    private readonly Button _btnEdit = MakeButton("&Rename / hotkey…");
    private readonly Button _btnUp = MakeButton("Move &up");
    private readonly Button _btnDown = MakeButton("Move do&wn");
    private readonly Button _btnDelete = MakeButton("&Delete");
    private readonly CheckBox _chkStartup = new() { Text = "Start with Windows", AutoSize = true };
    private readonly CheckBox _chkNotify = new() { Text = "Show a notification after switching", AutoSize = true };

    public MainForm(TrayApplicationContext app)
    {
        _app = app;
        Text = "Active Display Switcher";
        Icon = AppIcon.Get();
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(900, 640);
        MinimumSize = new Size(700, 500);
        Font = SystemFonts.MessageBoxFont ?? Font;

        _list.Columns.Add("Profile", 180);
        _list.Columns.Add("Hotkey", 130);
        _list.Columns.Add("Displays", 420);
        _list.SelectedIndexChanged += (_, _) => UpdateSelection();
        _list.DoubleClick += (_, _) => { if (Selected is { } p) _app.ApplyProfile(p, this); };
        _list.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete && Selected is { } p) _app.Delete(p, this);
            if (e.KeyCode == Keys.Enter && Selected is { } q) _app.ApplyProfile(q, this);
        };

        var btnNew = MakeButton("&Save current layout…");
        btnNew.Font = new Font(Font, FontStyle.Bold);
        btnNew.Click += (_, _) =>
        {
            var p = _app.SaveCurrentAsNew(this);
            if (p != null) Select(p);
        };
        _btnApply.Click += (_, _) => { if (Selected is { } p) _app.ApplyProfile(p, this); };
        _btnUpdate.Click += (_, _) =>
        {
            if (Selected is not { } p) return;
            if (MessageBox.Show(this, $"Replace the layout stored in \"{p.Name}\" with your current display layout?",
                    "Overwrite profile", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                _app.UpdateFromCurrent(p, this);
        };
        _btnEdit.Click += (_, _) => { if (Selected is { } p) _app.Edit(p, this); };
        _btnUp.Click += (_, _) => { if (Selected is { } p) { _app.Move(p, -1, this); Select(p); } };
        _btnDown.Click += (_, _) => { if (Selected is { } p) { _app.Move(p, +1, this); Select(p); } };
        _btnDelete.Click += (_, _) => { if (Selected is { } p) _app.Delete(p, this); };

        var btnSettings = MakeButton("Display se&ttings…");
        btnSettings.Click += (_, _) => _app.ShowDisplaySettings();

        var btnCurrent = MakeButton("Show &current layout");
        btnCurrent.Click += (_, _) => { _list.SelectedItems.Clear(); UpdateSelection(); };

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, Dock = DockStyle.Fill, AutoSize = true, WrapContents = false,
            Padding = new Padding(6, 0, 0, 0),
        };
        buttons.Controls.AddRange(new Control[]
        {
            btnNew, Spacer(), _btnApply, _btnUpdate, _btnEdit, _btnUp, _btnDown, _btnDelete, Spacer(), btnSettings, btnCurrent,
        });

        var help = new Label
        {
            AutoSize = true, Dock = DockStyle.Fill, ForeColor = SystemColors.GrayText,
            Text = "How to use: set up your displays in \"Display settings…\" (turn displays on or off, drag them into " +
                   "position, choose the main display, resolution, HDR…), then click \"Save current layout\" and give it " +
                   "a hotkey. Repeat for each layout you want. The app keeps running in the notification area; " +
                   "closing this window does not stop the hotkeys.",
            Padding = new Padding(0, 0, 0, 6),
        };

        _chkStartup.Checked = StartupManager.IsEnabled;
        _chkStartup.Click += (_, _) => _app.ToggleStartup();
        _chkNotify.Checked = _app.Store.Settings.ShowNotifications;
        _chkNotify.Click += (_, _) => _app.SetShowNotifications(_chkNotify.Checked, this);

        var folderLink = new LinkLabel { Text = "Open profiles folder", AutoSize = true };
        folderLink.LinkClicked += (_, _) =>
        {
            Directory.CreateDirectory(ProfileStore.Folder);
            System.Diagnostics.Process.Start("explorer.exe", ProfileStore.Folder);
        };

        var options = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        options.Controls.AddRange(new Control[] { _chkStartup, _chkNotify, folderLink });

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(10) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(help, 0, 0);
        layout.SetColumnSpan(help, 2);
        layout.Controls.Add(_list, 0, 1);
        layout.Controls.Add(buttons, 1, 1);
        layout.SetRowSpan(buttons, 2);
        layout.Controls.Add(_preview, 0, 2);
        layout.Controls.Add(options, 0, 3);
        layout.SetColumnSpan(options, 2);
        Controls.Add(layout);

        _app.ProfilesChanged += OnProfilesChanged;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaysChanged;
        FormClosed += (_, _) =>
        {
            _app.ProfilesChanged -= OnProfilesChanged;
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaysChanged;
        };

        RefreshList();
    }

    private DisplayProfile? Selected =>
        _list.SelectedItems.Count == 1 ? _list.SelectedItems[0].Tag as DisplayProfile : null;

    private void OnDisplaysChanged(object? sender, EventArgs e)
    {
        if (!IsDisposed) BeginInvoke(UpdateSelection);
    }

    private void OnProfilesChanged(object? sender, EventArgs e)
    {
        var selected = Selected;
        _chkStartup.Checked = StartupManager.IsEnabled;
        _chkNotify.Checked = _app.Store.Settings.ShowNotifications;
        RefreshList();
        if (selected != null && _app.Store.Profiles.Contains(selected)) Select(selected);
    }

    private void RefreshList()
    {
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var p in _app.Store.Profiles)
        {
            var item = new ListViewItem(p.Name) { Tag = p };
            item.SubItems.Add(p.Hotkey?.ToString() ?? "—");
            item.SubItems.Add(p.Describe());
            item.ToolTipText = string.Join("\n", p.Monitors.Select(m => m.LongLabel));
            _list.Items.Add(item);
        }
        _list.ShowItemToolTips = true;
        _list.EndUpdate();
        UpdateSelection();
    }

    private void Select(DisplayProfile profile)
    {
        foreach (ListViewItem item in _list.Items)
        {
            if (item.Tag == profile)
            {
                item.Selected = true;
                item.Focused = true;
                item.EnsureVisible();
            }
        }
    }

    private void UpdateSelection()
    {
        var p = Selected;
        foreach (var b in new[] { _btnApply, _btnUpdate, _btnEdit, _btnUp, _btnDown, _btnDelete })
            b.Enabled = p != null;

        List<MonitorInfo> current;
        try
        {
            current = DisplayConfigService.GetCurrentMonitors();
        }
        catch
        {
            current = new List<MonitorInfo>();
        }

        if (p == null)
        {
            _preview.Show("Current layout", current.Where(m => m.IsActive), current.Where(m => !m.IsActive));
        }
        else
        {
            var inProfile = new HashSet<string>(p.Monitors.Select(m => m.MonitorDevicePath), StringComparer.OrdinalIgnoreCase);
            var off = current.Where(m => !inProfile.Contains(m.MonitorDevicePath));
            _preview.Show($"Profile: {p.Name}" + (p.Hotkey != null ? $"   ({p.Hotkey})" : ""), p.Monitors, off);
        }
    }

    private static Button MakeButton(string text) =>
        new() { Text = text, Width = 190, Height = 30, Margin = new Padding(0, 0, 0, 6) };

    private static Control Spacer() => new Panel { Height = 8, Width = 1, Margin = Padding.Empty };

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _list.Focus();
    }
}
