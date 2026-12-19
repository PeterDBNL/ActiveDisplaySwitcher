using ActiveDisplaySwitcher.Hotkeys;

namespace ActiveDisplaySwitcher.UI;

/// <summary>Asks for a profile name and (optional) hotkey.</summary>
internal sealed class ProfileDialog : Form
{
    private readonly TextBox _name = new() { Width = 300 };
    private readonly HotkeyBox _hotkey = new() { Width = 300 };

    public string ProfileName => _name.Text.Trim();
    public HotkeyDefinition? Hotkey => _hotkey.Hotkey;

    public ProfileDialog(string title, string name, HotkeyDefinition? hotkey)
    {
        Text = title;
        Icon = AppIcon.Get();
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);
        ShowInTaskbar = false;

        _name.Text = name;
        _hotkey.Hotkey = hotkey;

        var clear = new Button { Text = "Clear", AutoSize = true };
        clear.Click += (_, _) => _hotkey.Hotkey = null;

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        AcceptButton = ok;
        CancelButton = cancel;

        var hotkeyRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        hotkeyRow.Controls.AddRange(new Control[] { _hotkey, clear });

        var buttons = new FlowLayoutPanel
        {
            AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill,
            Margin = new Padding(0, 12, 0, 0),
        };
        buttons.Controls.AddRange(new Control[] { cancel, ok });

        var table = new TableLayoutPanel { AutoSize = true, ColumnCount = 2 };
        table.Controls.Add(new Label { Text = "Name:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        table.Controls.Add(_name, 1, 0);
        table.Controls.Add(new Label { Text = "Hotkey:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        table.Controls.Add(hotkeyRow, 1, 1);
        table.Controls.Add(new Label
        {
            Text = "Click the hotkey box and press a combination, e.g. Ctrl + Alt + 1.",
            AutoSize = true, ForeColor = SystemColors.GrayText,
        }, 1, 2);
        table.Controls.Add(buttons, 0, 3);
        table.SetColumnSpan(buttons, 2);
        Controls.Add(table);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (DialogResult == DialogResult.OK && ProfileName.Length == 0)
        {
            MessageBox.Show(this, "Please enter a name.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            e.Cancel = true;
        }
        base.OnFormClosing(e);
    }
}
