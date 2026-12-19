using System.Runtime.InteropServices;
using ActiveDisplaySwitcher.Hotkeys;

namespace ActiveDisplaySwitcher.UI;

/// <summary>A text box that records a key combination such as Ctrl + Alt + 1.</summary>
internal sealed class HotkeyBox : TextBox
{
    [DllImport("user32.dll")]
    private static extern short GetKeyState(int nVirtKey);

    private HotkeyDefinition? _hotkey;

    public HotkeyBox()
    {
        ReadOnly = true;
        BackColor = SystemColors.Window;
        ShortcutsEnabled = false;
        UpdateText();
    }

    public HotkeyDefinition? Hotkey
    {
        get => _hotkey;
        set { _hotkey = value; UpdateText(); }
    }

    protected override bool IsInputKey(Keys keyData) => true;

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Let Tab move focus as usual; capture everything else (including Alt combos).
        if (keyData is Keys.Tab or (Keys.Tab | Keys.Shift)) return base.ProcessCmdKey(ref msg, keyData);
        HandleKey(keyData);
        return true;
    }

    private void HandleKey(Keys keyData)
    {
        var key = keyData & Keys.KeyCode;

        if (key is Keys.Back or Keys.Delete or Keys.Escape && (keyData & Keys.Modifiers) == 0)
        {
            Hotkey = null;
            return;
        }

        var mods = HotkeyModifiers.None;
        if (keyData.HasFlag(Keys.Control)) mods |= HotkeyModifiers.Control;
        if (keyData.HasFlag(Keys.Alt)) mods |= HotkeyModifiers.Alt;
        if (keyData.HasFlag(Keys.Shift)) mods |= HotkeyModifiers.Shift;
        if (IsDown(Keys.LWin) || IsDown(Keys.RWin)) mods |= HotkeyModifiers.Win;

        bool isModifierOnly = key is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin
            or Keys.LControlKey or Keys.RControlKey or Keys.LShiftKey or Keys.RShiftKey or Keys.LMenu or Keys.RMenu;

        if (isModifierOnly)
        {
            Text = new HotkeyDefinition(mods, Keys.None).ToString().TrimEnd() + "…";
            return;
        }

        if (mods == HotkeyModifiers.None)
        {
            Text = "Use at least one of Ctrl, Alt, Shift or Win";
            return;
        }

        Hotkey = new HotkeyDefinition(mods, key);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (Text.EndsWith('…') || Text.StartsWith("Use at least")) UpdateText();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        UpdateText();
    }

    private static bool IsDown(Keys key) => (GetKeyState((int)key) & 0x8000) != 0;

    private void UpdateText() => Text = _hotkey?.ToString() ?? "None (click and press keys)";
}
