using ActiveDisplaySwitcher.Display;

namespace ActiveDisplaySwitcher.UI;

/// <summary>Shows each display's number in large type on that display for a few seconds.</summary>
internal sealed class IdentifyOverlay : Form
{
    public static void ShowAll(IEnumerable<DisplayDevice> displays)
    {
        foreach (var d in displays.Where(d => d.Enabled && !string.IsNullOrEmpty(d.GdiName)))
        {
            var screen = Screen.AllScreens.FirstOrDefault(s =>
                string.Equals(s.DeviceName, d.GdiName, StringComparison.OrdinalIgnoreCase));
            if (screen == null) continue;
            new IdentifyOverlay(d, screen.Bounds).Show();
        }
    }

    private IdentifyOverlay(DisplayDevice d, Rectangle screen)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(0, 103, 192);
        ForeColor = Color.White;
        int size = Math.Min(screen.Width, screen.Height) / 4;
        Bounds = new Rectangle(screen.X + 40, screen.Y + 40, size, size);

        var label = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", size / 3f, FontStyle.Bold, GraphicsUnit.Pixel),
            Text = d.Number.ToString(),
        };
        var caption = new Label
        {
            Dock = DockStyle.Bottom,
            Height = size / 5,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", size / 16f, GraphicsUnit.Pixel),
            Text = d.Name,
        };
        Controls.Add(label);
        Controls.Add(caption);

        var timer = new System.Windows.Forms.Timer { Interval = 3000 };
        timer.Tick += (_, _) => { timer.Dispose(); Close(); };
        timer.Start();
        label.Click += (_, _) => Close();
    }

    protected override bool ShowWithoutActivation => true;
}
