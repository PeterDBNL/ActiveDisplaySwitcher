using System.Text.Json;
using System.Text.Json.Serialization;
using ActiveDisplaySwitcher.Display;

namespace ActiveDisplaySwitcher.Storage;

public sealed class AppSettings
{
    public List<DisplayProfile> Profiles { get; set; } = new();
    public bool ShowNotifications { get; set; } = true;
}

/// <summary>Loads and saves profiles to %APPDATA%\ActiveDisplaySwitcher\profiles.json.</summary>
public sealed class ProfileStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ActiveDisplaySwitcher");

    public static string FilePath { get; } = Path.Combine(Folder, "profiles.json");

    public AppSettings Settings { get; private set; } = new();

    public List<DisplayProfile> Profiles => Settings.Profiles;

    public void Load()
    {
        if (!File.Exists(FilePath))
        {
            Settings = new AppSettings();
            return;
        }
        var json = File.ReadAllText(FilePath);
        Settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(Settings, JsonOptions));
        File.Move(tmp, FilePath, overwrite: true);
    }

    public DisplayProfile? Find(string idOrName) =>
        Profiles.FirstOrDefault(p => p.Id == idOrName) ??
        Profiles.FirstOrDefault(p => string.Equals(p.Name, idOrName, StringComparison.OrdinalIgnoreCase));
}
