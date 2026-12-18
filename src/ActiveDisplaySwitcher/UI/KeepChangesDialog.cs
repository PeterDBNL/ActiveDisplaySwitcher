namespace ActiveDisplaySwitcher.UI;

/// <summary>"Keep these display settings?" with an automatic revert countdown, like Windows.</summary>
internal sealed class KeepChangesDialog : Form
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };
    private readonly Label _label = new() { AutoSize = true, MaximumSize = new Size(420, 0) };
    private int _remaining;

    public KeepChangesDialog(int seconds = 15)
    {
        _remaining = seconds;
        Text = "Keep these display settings?";
        Icon = AppIcon.Get();
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        TopMost = true;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.Manual;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(16);

        var keep = new Button { Text = "&Keep changes", DialogResult = DialogResult.OK, AutoSize = true };
        var revert = new Button { Text = "&Revert", DialogResult = DialogResult.Cancel, AutoSize = true };
        AcceptButton = keep;
        CancelButton = revert;

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill,
            Margin = new Padding(0, 16, 0, 0),
        };
        buttons.Controls.AddRange(new Control[] { revert, keep });

        var table = new TableLayoutPanel { AutoSize = true, ColumnCount = 1 };
        table.Controls.Add(_label);
        table.Controls.Add(buttons);
        Controls.Add(table);

        _timer.Tick += (_, _) =>
        {
            _remaining--;
            UpdateText();
            if (_remaining <= 0)
            {
                _timer.Stop();
                DialogResult = DialogResult.Cancel;
            }
        };
        UpdateText();
    }

    private void UpdateText() =>
        _label.Text = $"Reverting to the previous display settings in {_remaining} second{(_remaining == 1 ? "" : "s")}.\n\n" +
                      "If you can't see this on any screen, just wait.";

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // The screen layout has just changed: centre on the (new) main display.
        var wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 800, 600);
        Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);
        Activate();
        _timer.Start();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Dispose();
        base.OnFormClosed(e);
    }
}
