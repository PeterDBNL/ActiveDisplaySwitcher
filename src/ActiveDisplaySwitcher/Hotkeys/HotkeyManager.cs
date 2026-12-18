using System.Runtime.InteropServices;

namespace ActiveDisplaySwitcher.Hotkeys;

/// <summary>
/// Registers system-wide hotkeys with RegisterHotKey and raises <see cref="HotkeyPressed"/>
/// with the tag that was supplied at registration time.
/// </summary>
public sealed class HotkeyManager : NativeWindow, IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_NOREPEAT = 0x4000;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private readonly Dictionary<int, string> _registered = new();
    private int _nextId = 1;

    public event EventHandler<string>? HotkeyPressed;

    public HotkeyManager()
    {
        // Message-only window: receives WM_HOTKEY but is never shown.
        CreateHandle(new CreateParams { Parent = new IntPtr(-3) /* HWND_MESSAGE */ });
    }

    /// <summary>Registers a hotkey. Returns false if another application already owns it.</summary>
    public bool Register(HotkeyDefinition hotkey, string tag)
    {
        if (!hotkey.IsValid) return false;
        int id = _nextId++;
        if (!RegisterHotKey(Handle, id, (uint)hotkey.Modifiers | MOD_NOREPEAT, (uint)hotkey.Key))
            return false;
        _registered[id] = tag;
        return true;
    }

    public void UnregisterAll()
    {
        foreach (var id in _registered.Keys)
            UnregisterHotKey(Handle, id);
        _registered.Clear();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && _registered.TryGetValue((int)m.WParam, out var tag))
        {
            HotkeyPressed?.Invoke(this, tag);
            return;
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        UnregisterAll();
        DestroyHandle();
    }
}
