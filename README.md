# Active Display Switcher

A small Windows tray app that lets you set up your monitors, save the layouts as profiles and switch between them with global hotkeys.

A profile records:

- which displays are **on** and which are **off**
- each display's **position** on the desktop
- resolution, refresh rate, orientation and which display is the main display
- HDR on/off and Windows scaling (e.g. 150%)

Examples:

| Profile  | Hotkey           | Layout                          |
|----------|------------------|---------------------------------|
| Focus    | `Ctrl + Alt + 1` | Display 2 on; 1, 3 and 4 off    |
| Work     | `Ctrl + Alt + 2` | Displays 1–4 on; 5 off          |
| Gaming   | `Ctrl + Alt + 3` | Display 3 only, at 144 Hz       |

## Download

Every push builds the app with GitHub Actions. Open the **Actions** tab, select the latest **Build** run and download:

- **ActiveDisplaySwitcher-win-x64**: a single `.exe` that runs with nothing else installed (larger file).
- **ActiveDisplaySwitcher-win-x64-small**: a small `.exe` that needs the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0).

Pushing a tag such as `v1.0.0` also creates a GitHub Release with both zips attached.

Requires Windows 10 or 11 (x64). No administrator rights needed.

## How to use

1. Start `ActiveDisplaySwitcher.exe`. The manager window opens, and an icon appears in the notification area (system tray).
2. Click **Display settings…** and set up a layout (see below). You can also use Windows' own
   **Settings › System › Display** instead.
3. Click **Save current layout…** (or **Save as profile…** in Display settings) and give the profile a name and a hotkey (e.g. `Ctrl + Alt + 1`).
4. Repeat steps 2 and 3 for each layout you want.
5. Press a hotkey (or pick the profile from the tray menu) to switch.

Closing the window keeps the app running in the tray, so the hotkeys keep working. Use **Exit** in the tray menu to quit.
Tick **Start with Windows** to have it start in the tray at login.

Other features:

- **Overwrite with current**: replaces a profile's stored layout with what's on screen now.
- **Rename / hotkey…**: changes the name or hotkey (Backspace in the hotkey box clears it).
- The preview shows the selected profile's arrangement, and which of the connected displays it turns off.
- If a display in a profile isn't connected, the rest of the profile is still applied and you get a notification.

### Display settings

The **Display settings** window (also in the tray menu) changes your displays directly, much like the Windows display settings page:

- **Arrange displays**: drag them around; they snap to each other's edges and can't overlap.
- **Turn displays on or off**: displays that are off are listed at the bottom of the layout.
- **Main display**: choose which display is the main display (taskbar clock, new windows).
- **Resolution, refresh rate and orientation** (landscape / portrait / flipped).
- **Scale** (100%, 125%, 150%…), with the recommended value marked.
- **HDR** on/off, for displays that support it.
- **Identify**: shows each display's number on the screen itself.

Nothing changes until you click **Apply**. Then you get 15 seconds to click **Keep changes**. If you don't (for example because
a screen went black), the previous settings come back automatically.

A display that was off has no resolution list yet. Switch it on, click Apply, and then choose its resolution.

Not included: settings that only exist in the NVIDIA/AMD control panels (color depth, digital vibrance, G-Sync/FreeSync,
DSR/VSR, custom resolutions), and duplicate (mirror) mode.

### Command line

```bash
ActiveDisplaySwitcher.exe --apply "Work"   # apply a profile and exit (for shortcuts / Task Scheduler)
ActiveDisplaySwitcher.exe --minimized      # start in the tray only
ActiveDisplaySwitcher.exe --list           # show saved profiles
```

Profiles are stored in `%APPDATA%\ActiveDisplaySwitcher\profiles.json`.

## How it works

The app uses the Windows CCD API (`QueryDisplayConfig` / `SetDisplayConfig`), the same API the Windows display settings page uses.
Saving a profile records the active display paths and modes. Applying one passes those paths back with
`SDC_USE_SUPPLIED_DISPLAY_CONFIG`, so every display that isn't in the profile is turned off.

Windows gives graphics adapters a new ID (LUID) after a reboot or driver update, so profiles also store each adapter's and monitor's
device path. These paths don't change, so a saved profile is re-mapped to the current IDs before it is applied. This also covers a monitor
that has been moved to a different port on the same graphics card. If Windows rejects the saved modes (for example, a resolution the
monitor no longer supports), the app applies the same set of displays and lets Windows choose modes and positions.

The Display settings window applies changes in three steps: it switches displays on/off with `SetDisplayConfig`, sets
resolution, refresh rate, orientation, position and main display with `ChangeDisplaySettingsEx`, and then sets HDR
(`DisplayConfigSetDeviceInfo`) and scaling. Scaling uses an undocumented part of `DisplayConfigSetDeviceInfo`, the
same one Windows Settings uses. It could stop working in a future Windows version; if it does, the rest of the app is not affected.

## Building from source

Needs the .NET 8 SDK on Windows (or Visual Studio 2022 with the *.NET desktop development* workload).

```bash
dotnet build -c Release
```

```bash
dotnet publish src/ActiveDisplaySwitcher/ActiveDisplaySwitcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Code layout (`src/ActiveDisplaySwitcher`):

| Folder / file | Purpose |
|---|---|
| `Native/DisplayConfigApi.cs` | P/Invoke declarations for the CCD API |
| `Display/DisplayConfigService.cs` | Capture and apply profiles |
| `Display/DisplayControlService.cs` | Read and change individual display settings (on/off, main, modes, HDR, scaling) |
| `Display/LayoutMath.cs` | Snapping and overlap rules for arranging displays |
| `Display/DisplayProfile.cs` | Profile data model |
| `Hotkeys/` | Global hotkey registration (`RegisterHotKey`) |
| `Storage/ProfileStore.cs` | JSON persistence |
| `UI/` | Tray icon, manager window, display settings window, layout editor, dialogs |
