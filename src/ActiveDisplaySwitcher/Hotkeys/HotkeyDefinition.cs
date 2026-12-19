using System.Text;
using System.Text.Json.Serialization;

namespace ActiveDisplaySwitcher.Hotkeys;

[Flags]
public enum HotkeyModifiers : uint
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Win = 0x0008,
}

public sealed class HotkeyDefinition
{
    public HotkeyModifiers Modifiers { get; set; }
    public Keys Key { get; set; }

    public HotkeyDefinition() { }

    public HotkeyDefinition(HotkeyModifiers modifiers, Keys key)
    {
        Modifiers = modifiers;
        Key = key;
    }

    [JsonIgnore]
    public bool IsValid => Key != Keys.None && Modifiers != HotkeyModifiers.None;

    public bool SameAs(HotkeyDefinition? other) =>
        other is not null && other.Modifiers == Modifiers && other.Key == Key;

    public override string ToString()
    {
        var sb = new StringBuilder();
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) sb.Append("Ctrl + ");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) sb.Append("Alt + ");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) sb.Append("Shift + ");
        if (Modifiers.HasFlag(HotkeyModifiers.Win)) sb.Append("Win + ");
        sb.Append(KeyName(Key));
        return sb.ToString();
    }

    private static string KeyName(Keys key) => key switch
    {
        >= Keys.D0 and <= Keys.D9 => ((int)(key - Keys.D0)).ToString(),
        >= Keys.NumPad0 and <= Keys.NumPad9 => "Num " + (int)(key - Keys.NumPad0),
        Keys.Oemplus => "+",
        Keys.OemMinus => "-",
        Keys.Oemcomma => ",",
        Keys.OemPeriod => ".",
        _ => key.ToString(),
    };
}
