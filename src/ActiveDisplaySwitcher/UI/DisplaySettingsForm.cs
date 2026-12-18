using ActiveDisplaySwitcher.Display;
using Microsoft.Win32;

namespace ActiveDisplaySwitcher.UI;

/// <summary>
/// Change the displays directly: arrange them, turn them on/off, pick the main display, and set
/// resolution, refresh rate, orientation, scaling and HDR.
/// </summary>
internal sealed class DisplaySettingsForm : Form
{
    private static readonly string[] OrientationNames =
        { "Landscape", "Portrait", "Landscape (flipped)", "Portrait (flipped)" };

    private readonly TrayApplicationContext _app;
    private readonly DisplayLayoutEditor _editor = new() { Dock = DockStyle.Fill, MinimumSize = new Size(300, 250) };

    private readonly Label _title = new() { AutoSize = true, Margin = new Padding(0, 0, 0, 10) };
    private readonly CheckBox _chkEnabled = new() { Text = "Display on", AutoSize = true };
    private readonly CheckBox _chkPrimary = new() { Text = "Make this my main display", AutoSize = true };
    private readonly ComboBox _cboResolution = MakeCombo();
    private readonly ComboBox _cboRefresh = MakeCombo();
    private readonly ComboBox _cboOrientation = MakeCombo();
    private readonly ComboBox _cboScale = MakeCombo();
    private readonly CheckBox _chkHdr = new() { Text = "Use HDR", AutoSize = true };
    private readonly Label _note = new()
    {
        AutoSize = true, MaximumSize = new Size(280, 0), ForeColor = SystemColors.GrayText,
        Margin = new Padding(0, 10, 0, 0),
    };
    private readonly Label _status = new() { AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = SystemColors.GrayText };
    private readonly Button _btnApply = new() { Text = "&Apply", AutoSize = true, MinimumSize = new Size(90, 30) };

    private List<DisplayDevice> _displays = new();
    private bool _updating;
    private bool _dirty;
    private bool _applying;

    public DisplaySettingsForm(TrayApplicationContext app)
    {
        _app = app;
        Text = "Display settings - Active Display Switcher";
        Icon = AppIcon.Get();
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1000, 640);
        MinimumSize = new Size(800, 520);
        Font = SystemFonts.MessageBoxFont ?? Font;
        _title.Font = new Font(Font.FontFamily, 11f, FontStyle.Bold);

        foreach (var o in OrientationNames) _cboOrientation.Items.Add(o);

        // ---- right-hand settings panel
        var panel = new TableLayoutPanel
        {
            ColumnCount = 1, Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(12, 0, 0, 0),
        };
        void Add(Control c) => panel.Controls.Add(c);
        Add(_title);
        Add(_chkEnabled);
        Add(_chkPrimary);
        Add(Caption("Display resolution"));
        Add(_cboResolution);
        Add(Caption("Refresh rate"));
        Add(_cboRefresh);
        Add(Caption("Display orientation"));
        Add(_cboOrientation);
        Add(Caption("Scale (text, apps and other items)"));
        Add(_cboScale);
        _chkHdr.Margin = new Padding(3, 12, 3, 3);
        Add(_chkHdr);
        Add(_note);

        // ---- bottom buttons
        var btnIdentify = new Button { Text = "&Identify", AutoSize = true, MinimumSize = new Size(90, 30) };
        var btnReload = new Button { Text = "Re&load", AutoSize = true, MinimumSize = new Size(90, 30) };
        var btnSave = new Button { Text = "&Save as profile…", AutoSize = true, MinimumSize = new Size(90, 30) };
        var btnClose = new Button { Text = "Close", AutoSize = true, MinimumSize = new Size(90, 30), DialogResult = DialogResult.Cancel };
        btnIdentify.Click += (_, _) => IdentifyOverlay.ShowAll(_displays);
        btnReload.Click += (_, _) => Reload();
        btnSave.Click += (_, _) => SaveAsProfile();
        btnClose.Click += (_, _) => Close();
        _btnApply.Click += (_, _) => ApplyChanges();
        CancelButton = btnClose;

        var left = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        left.Controls.AddRange(new Control[] { btnIdentify, btnReload, _status });
        var right = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        right.Controls.AddRange(new Control[] { btnClose, btnSave, _btnApply });

        var hint = new Label
        {
            AutoSize = true, ForeColor = SystemColors.GrayText, Padding = new Padding(0, 0, 0, 6),
            Text = "Drag displays to arrange them; they snap to each other's edges. Click a display to change its settings. " +
                   "Nothing changes until you click Apply, and Windows will ask you to confirm.",
        };

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(10) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(hint, 0, 0);
        layout.SetColumnSpan(hint, 2);
        layout.Controls.Add(_editor, 0, 1);
        layout.Controls.Add(panel, 1, 1);
        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 8, 0, 0) };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bottom.Controls.Add(left, 0, 0);
        bottom.Controls.Add(right, 1, 0);
        layout.Controls.Add(bottom, 0, 2);
        layout.SetColumnSpan(bottom, 2);
        Controls.Add(layout);

        // ---- events
        _editor.SelectionChanged += (_, _) => ShowSelected();
        _editor.LayoutChanged += (_, _) => MarkDirty();
        _chkEnabled.CheckedChanged += (_, _) => OnEnabledChanged();
        _chkPrimary.CheckedChanged += (_, _) => OnPrimaryChanged();
        _cboResolution.SelectedIndexChanged += (_, _) => OnResolutionChanged();
        _cboRefresh.SelectedIndexChanged += (_, _) => Edit(d => d.RefreshHz = (_cboRefresh.SelectedItem as Item<int>)?.Value ?? d.RefreshHz);
        _cboOrientation.SelectedIndexChanged += (_, _) => Edit(d => d.Orientation = Math.Max(_cboOrientation.SelectedIndex, 0), relayout: true);
        _cboScale.SelectedIndexChanged += (_, _) => Edit(d => d.ScalePercent = (_cboScale.SelectedItem as Item<int>)?.Value ?? d.ScalePercent);
        _chkHdr.CheckedChanged += (_, _) => Edit(d => d.HdrEnabled = _chkHdr.Checked);

        SystemEvents.DisplaySettingsChanged += OnSystemDisplaysChanged;
        FormClosed += (_, _) => SystemEvents.DisplaySettingsChanged -= OnSystemDisplaysChanged;

        Reload();
    }

    private DisplayDevice? Current => _editor.Selected;

    // ---------------------------------------------------------------- load / show

    private void Reload()
    {
        var selectedKey = Current?.Key;
        try
        {
            _displays = DisplayControlService.Enumerate();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not read the display configuration: " + ex.Message, Text,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            _displays = new List<DisplayDevice>();
        }
        _editor.Displays = _displays;
        var again = _displays.FirstOrDefault(d => d.Key == selectedKey);
        if (again != null) _editor.Selected = again;
        SetDirty(false);
        ShowSelected();
    }

    private void OnSystemDisplaysChanged(object? sender, EventArgs e)
    {
        if (_applying || IsDisposed) return;
        BeginInvoke(() =>
        {
            if (_dirty) _status.Text = "Displays changed outside this window. Click Reload to see the changes.";
            else Reload();
        });
    }

    private void ShowSelected()
    {
        _updating = true;
        try
        {
            var d = Current;
            bool has = d != null;
            foreach (Control c in new Control[] { _chkEnabled, _chkPrimary, _cboResolution, _cboRefresh, _cboOrientation, _cboScale, _chkHdr })
                c.Enabled = has;
            if (d == null)
            {
                _title.Text = "No displays found";
                _note.Text = "";
                return;
            }

            _title.Text = $"{d.Number}. {d.Name}";
            _chkEnabled.Checked = d.Enabled;
            _chkEnabled.Enabled = !(d.Enabled && _displays.Count(x => x.Enabled) == 1);
            _chkPrimary.Checked = d.IsPrimary;
            _chkPrimary.Enabled = d.Enabled && !d.IsPrimary;

            // resolution
            _cboResolution.Items.Clear();
            var sizes = d.Modes.Select(m => (m.Width, m.Height)).Distinct().ToList();
            for (int i = 0; i < sizes.Count; i++)
            {
                var (w, h) = sizes[i];
                _cboResolution.Items.Add(new Item<(int, int)>((w, h), $"{w} × {h}{(i == 0 ? " (recommended)" : "")}"));
            }
            SelectWhere(_cboResolution, (Item<(int W, int H)> it) => it.Value == (d.ModeWidth, d.ModeHeight));

            // refresh
            FillRefresh(d);

            _cboOrientation.SelectedIndex = Math.Clamp(d.Orientation, 0, 3);

            // scale
            _cboScale.Items.Clear();
            foreach (var s in d.ScaleOptions)
                _cboScale.Items.Add(new Item<int>(s, $"{s}%{(s == d.RecommendedScalePercent ? " (recommended)" : "")}"));
            SelectWhere(_cboScale, (Item<int> it) => it.Value == d.ScalePercent);

            _chkHdr.Checked = d.HdrEnabled;
            _chkHdr.Text = d.HdrSupported ? "Use HDR" : "Use HDR (not supported by this display)";

            bool knownModes = d.Modes.Count > 0;
            _cboResolution.Enabled = d.Enabled && knownModes;
            _cboRefresh.Enabled = d.Enabled && knownModes;
            _cboOrientation.Enabled = d.Enabled;
            _cboScale.Enabled = d.Enabled && d.ScaleOptions.Count > 0;
            _chkHdr.Enabled = d.Enabled && d.HdrSupported;

            _note.Text = !d.Enabled
                ? "This display is off. Tick \"Display on\" and click Apply to switch it on."
                : !knownModes
                    ? "Windows picks the resolution when this display is switched on. Click Apply, then choose a resolution."
                    : "";
        }
        finally
        {
            _updating = false;
        }
    }

    private void FillRefresh(DisplayDevice d)
    {
        _cboRefresh.Items.Clear();
        foreach (var hz in d.Modes.Where(m => m.Width == d.ModeWidth && m.Height == d.ModeHeight)
                     .Select(m => m.RefreshHz).Distinct().OrderByDescending(r => r))
            _cboRefresh.Items.Add(new Item<int>(hz, hz <= 1 ? "Default" : $"{hz} Hz"));
        SelectWhere(_cboRefresh, (Item<int> it) => it.Value == d.RefreshHz);
    }

    // ---------------------------------------------------------------- editing

    private void Edit(Action<DisplayDevice> change, bool relayout = false)
    {
        if (_updating || Current is not { } d) return;
        change(d);
        if (relayout) LayoutMath.Repair(_displays);
        MarkDirty();
        _editor.Invalidate();
    }

    private void OnEnabledChanged()
    {
        if (_updating || Current is not { } d) return;
        bool on = _chkEnabled.Checked;
        if (!on && _displays.Count(x => x.Enabled) <= 1)
        {
            _updating = true;
            _chkEnabled.Checked = true;
            _updating = false;
            return;
        }

        d.Enabled = on;
        if (on)
        {
            // place it to the right of the current arrangement
            var others = _displays.Where(x => x.Enabled && x != d).ToList();
            if (others.Count > 0)
            {
                d.X = others.Max(x => x.LayoutBounds.Right);
                d.Y = (others.FirstOrDefault(x => x.IsPrimary) ?? others[0]).Y;
            }
            else
            {
                d.X = d.Y = 0;
                d.IsPrimary = true;
            }
        }
        else if (d.IsPrimary)
        {
            d.IsPrimary = false;
            var next = _displays.First(x => x.Enabled);
            next.IsPrimary = true;
        }
        LayoutMath.Repair(_displays);
        MarkDirty();
        _editor.Invalidate();
        ShowSelected();
    }

    private void OnPrimaryChanged()
    {
        if (_updating || Current is not { Enabled: true } d || !_chkPrimary.Checked) return;
        foreach (var x in _displays) x.IsPrimary = x == d;
        MarkDirty();
        _editor.Invalidate();
        ShowSelected();
    }

    private void OnResolutionChanged()
    {
        if (_updating || Current is not { } d || _cboResolution.SelectedItem is not Item<(int W, int H)> item) return;
        d.ModeWidth = item.Value.W;
        d.ModeHeight = item.Value.H;
        var rates = d.Modes.Where(m => m.Width == d.ModeWidth && m.Height == d.ModeHeight).Select(m => m.RefreshHz).ToList();
        if (!rates.Contains(d.RefreshHz) && rates.Count > 0) d.RefreshHz = rates.Max();
        LayoutMath.Repair(_displays);
        MarkDirty();
        _editor.Invalidate();
        _updating = true;
        FillRefresh(d);
        _updating = false;
    }

    private void MarkDirty() => SetDirty(true);

    private void SetDirty(bool dirty)
    {
        _dirty = dirty;
        _btnApply.Enabled = dirty;
        _status.Text = dirty ? "Changes not applied yet." : "";
    }

    // ---------------------------------------------------------------- apply

    private bool ApplyChanges()
    {
        DisplayProfile backup;
        try
        {
            backup = DisplayConfigService.Capture("Previous settings");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not read the current configuration: " + ex.Message, Text,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }

        _applying = true;
        Cursor = Cursors.WaitCursor;
        try
        {
            ApplyResult result;
            try
            {
                result = DisplayControlService.Apply(_displays);
            }
            catch (Exception ex)
            {
                result = new ApplyResult(false, ex.Message, Array.Empty<string>());
            }

            if (!result.Success)
            {
                TryRevert(backup);
                MessageBox.Show(this, result.Message + "\n\nThe previous settings have been restored.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                Reload();
                return false;
            }

            Cursor = Cursors.Default;
            using var confirm = new KeepChangesDialog();
            if (confirm.ShowDialog(this) != DialogResult.OK)
            {
                TryRevert(backup);
                Reload();
                _status.Text = "Reverted to the previous settings.";
                return false;
            }

            Reload();
            _status.Text = result.Message;
            return true;
        }
        finally
        {
            Cursor = Cursors.Default;
            _applying = false;
        }
    }

    private static void TryRevert(DisplayProfile backup)
    {
        try { DisplayConfigService.Apply(backup); } catch { /* best effort */ }
    }

    private void SaveAsProfile()
    {
        if (_dirty)
        {
            var answer = MessageBox.Show(this, "Apply your changes first, then save them as a profile?", Text,
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.Cancel) return;
            if (answer == DialogResult.Yes && !ApplyChanges()) return;
        }
        if (_app.SaveCurrentAsNew(this) is { } p)
            _status.Text = $"Saved as profile \"{p.Name}\".";
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_dirty && e.CloseReason == CloseReason.UserClosing &&
            MessageBox.Show(this, "Discard the changes you haven't applied?", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            e.Cancel = true;
        base.OnFormClosing(e);
    }

    // ---------------------------------------------------------------- helpers

    private sealed record Item<T>(T Value, string Text)
    {
        public override string ToString() => Text;
    }

    private static void SelectWhere<T>(ComboBox combo, Func<T, bool> match)
    {
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is T t && match(t))
            {
                combo.SelectedIndex = i;
                return;
            }
        }
        combo.SelectedIndex = -1;
    }

    private static ComboBox MakeCombo() => new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList, Width = 280, Margin = new Padding(3, 2, 3, 8),
    };

    private static Label Caption(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(3, 6, 3, 0) };
}
