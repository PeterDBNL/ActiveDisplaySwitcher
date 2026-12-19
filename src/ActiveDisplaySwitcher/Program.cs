using ActiveDisplaySwitcher.Display;
using ActiveDisplaySwitcher.Storage;
using ActiveDisplaySwitcher.UI;

namespace ActiveDisplaySwitcher;

internal static class Program
{
    private const string MutexName = @"Local\ActiveDisplaySwitcher.SingleInstance";
    private const string ShowEventName = @"Local\ActiveDisplaySwitcher.Show";

    /// <summary>
    /// Usage:
    ///   ActiveDisplaySwitcher.exe                 start (or bring the running instance to front)
    ///   ActiveDisplaySwitcher.exe --minimized     start in the notification area only
    ///   ActiveDisplaySwitcher.exe --apply "Name"  apply a saved profile and exit
    ///   ActiveDisplaySwitcher.exe --list          list saved profiles
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        var store = new ProfileStore();
        try
        {
            store.Load();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not read {ProfileStore.FilePath}:\n\n{ex.Message}\n\nStarting with no profiles.",
                "Active Display Switcher", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        int applyIdx = Array.FindIndex(args, a => a.Equals("--apply", StringComparison.OrdinalIgnoreCase));
        if (applyIdx >= 0)
            return ApplyFromCommandLine(store, applyIdx + 1 < args.Length ? args[applyIdx + 1] : null);

        if (args.Any(a => a.Equals("--list", StringComparison.OrdinalIgnoreCase)))
        {
            var text = store.Profiles.Count == 0
                ? "No profiles saved."
                : string.Join("\n", store.Profiles.Select(p => $"{p.Name}  [{p.Hotkey?.ToString() ?? "no hotkey"}]  {p.Describe()}"));
            MessageBox.Show(text, "Saved display profiles");
            return 0;
        }

        using var mutex = new Mutex(true, MutexName, out bool firstInstance);
        using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        if (!firstInstance)
        {
            showEvent.Set(); // ask the running instance to open its window
            return 0;
        }

        bool minimized = args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));
        var context = new TrayApplicationContext(store, minimized);

        // Wait for "show" requests from later instances.
        var sync = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        var registration = ThreadPool.RegisterWaitForSingleObject(showEvent,
            (_, _) => sync.Post(_ => context.ShowManager(), null), null, Timeout.Infinite, executeOnlyOnce: false);

        Application.Run(context);
        registration.Unregister(null);
        return 0;
    }

    private static int ApplyFromCommandLine(ProfileStore store, string? name)
    {
        var profile = name == null ? null : store.Find(name);
        if (profile == null)
        {
            MessageBox.Show($"No saved profile named \"{name}\".", "Active Display Switcher",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 2;
        }
        var result = DisplayConfigService.Apply(profile);
        if (!result.Success)
        {
            MessageBox.Show(result.Message, "Active Display Switcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
        return 0;
    }
}
