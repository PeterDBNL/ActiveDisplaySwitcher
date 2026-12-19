# Active Display Switcher

A small Windows tray app that sets up your monitors, saves the layouts as profiles, and switches between them with global hotkeys.

Press `Ctrl + Alt + 1` and only your middle monitor is on. Press `Ctrl + Alt + 2` and all four are on again, in the same positions,
at the same resolutions, with HDR and scaling the way you left them.

> **Status:** early release. It builds automatically on GitHub Actions, but hasn't been tried on many different PCs and
> monitor setups yet. If something doesn't work on yours, please [open an issue](../../issues) (see [Reporting problems](#reporting-problems)).

---

## Contents

- [Features](#features)
- [Requirements](#requirements)
- [Download and install](#download-and-install)
- [Quick start](#quick-start)
- [The tray icon](#the-tray-icon)
- [The profiles window](#the-profiles-window)
- [The Display settings window](#the-display-settings-window)
- [Hotkeys](#hotkeys)
- [What a profile saves](#what-a-profile-saves)
- [Command line](#command-line)
- [Settings and files](#settings-and-files)
- [Limitations](#limitations)
- [Troubleshooting](#troubleshooting)
- [Uninstalling](#uninstalling)
- [Privacy](#privacy)
- [How it works](#how-it-works)
- [Building from source](#building-from-source)
- [Reporting problems](#reporting-problems)
- [Code signing policy](#code-signing-policy)
- [License](#license)

---

## Features

**Profiles and hotkeys**

- Save the current monitor setup as a named profile, and give it a global hotkey such as `Ctrl + Alt + 1`.
- Switch profiles with the hotkey, from the tray menu, or from the command line.
- A profile turns on exactly the displays it contains, and turns every other connected display off.
- Displays keep their positions, resolution, refresh rate, orientation, main-display setting, HDR and scaling.
- Profiles keep working after reboots, driver updates, and moving a monitor to a different port on the same graphics card.
- If a monitor in a profile is unplugged, the rest of the profile is still applied and you get a notification.

**Display control** (like the Windows display settings page)

- Drag-and-drop layout editor. Displays snap to each other's edges and can't overlap.
- Turn displays on or off.
- Choose the main display.
- Set resolution, refresh rate and orientation (landscape, portrait, flipped).
- Set Windows scaling (100%, 125%, 150%…), with the recommended value marked.
- Turn HDR on or off on displays that support it.
- **Identify** shows each display's number on the screen itself.
- After you apply changes, you have 15 seconds to confirm them, or they are reverted automatically.

**Everyday use**

- Runs quietly in the notification area (system tray). Closing the window doesn't stop the hotkeys.
- Optional start with Windows.
- Optional notification after each switch.
- Single portable `.exe`: no installer, and no administrator rights needed.

## Requirements

- Windows 10 or Windows 11, 64-bit (x64).
- HDR switching needs a display that supports HDR, and a recent Windows 10 or Windows 11.
- For the small download only: the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (x64).
  The standard download includes everything it needs.

## Download and install

1. Go to the [**Releases**](../../releases) page and download the latest zip:
   - **`ActiveDisplaySwitcher-win-x64.zip`**: recommended. Runs on any Windows 10/11 x64 PC with nothing else installed (about 55 MB).
   - **`ActiveDisplaySwitcher-win-x64-small.zip`**: much smaller, but needs the .NET 8 Desktop Runtime installed.
2. Unzip it and put `ActiveDisplaySwitcher.exe` wherever you like, for example `C:\Tools\ActiveDisplaySwitcher\`.
3. Double-click it to start.

Windows SmartScreen may say *"Windows protected your PC"* the first time. Click **More info → Run anyway**. You only
have to do this once. Code signing through the SignPath Foundation is being set up (see [Code signing policy](#code-signing-policy));
until a release is signed, its `.exe` shows *Unknown publisher*. Even signed apps can show this warning for a while,
until Windows has seen enough people run them.

**Latest development build:** every push is also built on GitHub Actions. Open the [**Actions**](../../actions) tab, pick the
latest successful **Build** run, and download an artifact from the bottom of the page. You need to be signed in to GitHub to download artifacts.

## Quick start

1. **Start the app.** The profiles window opens, and an icon with two monitors appears in the notification area
   (you may need to click the **^** arrow next to the clock to see it).
2. **Set up your first layout.** Click **Display settings…**, turn displays on or off, drag them into place, and click **Apply**,
   then **Keep changes**. (Windows' own *Settings › System › Display* works too.)
3. **Save it.** Click **Save current layout…**, type a name such as *Focus*, click in the hotkey box, press `Ctrl + Alt + 1`, and click **OK**.
4. **Repeat** for each layout you want, for example *All screens* on `Ctrl + Alt + 2`.
5. **Switch** by pressing a hotkey, or by right-clicking the tray icon and choosing a profile.
6. Optional: tick **Start with Windows** so the hotkeys are always available.

Example profiles:

| Profile      | Hotkey           | Layout                                   |
|--------------|------------------|------------------------------------------|
| Focus        | `Ctrl + Alt + 1` | Display 2 on; displays 1, 3 and 4 off    |
| All screens  | `Ctrl + Alt + 2` | Displays 1–4 on; display 5 (TV) off      |
| Gaming       | `Ctrl + Alt + 3` | Display 3 only, 144 Hz, HDR on           |
| Movie        | `Ctrl + Alt + 4` | TV only, HDR on, 200% scaling            |

## The tray icon

- **Double-click** the icon to open the profiles window.
- **Right-click** for the menu:
  - **Your profiles**, with their hotkeys. Click one to switch to it. Hover to see which displays it uses.
  - **Display settings…**: opens the [Display settings window](#the-display-settings-window).
  - **Save current layout as new profile…**
  - **Manage profiles…**: opens the profiles window.
  - **Start with Windows**: start the app in the tray when you sign in.
  - **Exit**: closes the app. Hotkeys stop working until you start it again.

Only one copy of the app runs at a time. Starting it again opens the window of the copy that's already running.

## The profiles window

The list shows your profiles with their hotkeys and displays. The preview underneath shows the selected profile's
arrangement, and which of your currently connected displays it would turn off. With nothing selected, the preview shows
your current layout.

| Button | What it does |
|---|---|
| **Save current layout…** | Saves what's on your screens right now as a new profile, with a name and an optional hotkey. |
| **Apply** | Switches to the selected profile. (Double-click or Enter does the same.) |
| **Overwrite with current** | Replaces the selected profile's layout with what's on your screens now. The name and hotkey stay. |
| **Rename / hotkey…** | Changes the name or hotkey. |
| **Move up / Move down** | Changes the order, which is also the order in the tray menu. |
| **Delete** | Deletes the selected profile (or press the Delete key). |
| **Display settings…** | Opens the Display settings window. |
| **Show current layout** | Clears the selection so the preview shows your current layout. |

Options at the bottom:

- **Start with Windows**: same as in the tray menu.
- **Show a notification after switching**: shows a small notification each time a profile is applied. Errors and
  unplugged monitors are always reported, even with this turned off.
- **Open profiles folder**: opens the folder that holds `profiles.json`.

Closing this window keeps the app running in the tray.

## The Display settings window

Use this window to change your displays directly, like the Windows display settings page.

**Arranging displays**

- Drag a display to move it. When you let go, it snaps against the nearest edge of another display. If it's close to
  lining up with a neighbour's top, bottom, left or right edge, it lines up exactly.
- Displays can't overlap, and every display has to touch at least one other. If a change (for example a new resolution)
  would cause an overlap or a gap, the other displays are moved to fix it. The main display never moves.
- Click a display to select it. The arrow keys also move the selection.
- Displays that are off are listed in the **Off:** strip at the bottom. Click one to select it.
- The big number on each display matches the number shown by **Identify**. The ★ marks the main display.

**Settings for the selected display**

| Setting | Notes |
|---|---|
| **Display on** | Turns the display on or off. The last display that's on can't be turned off. Turning off the main display makes another display the main one. |
| **Make this my main display** | The main display has the taskbar clock, and is where most new windows open. |
| **Display resolution** | All resolutions the display supports. The highest is marked *(recommended)*. |
| **Refresh rate** | The refresh rates available at the chosen resolution. |
| **Display orientation** | Landscape, Portrait, Landscape (flipped) or Portrait (flipped). |
| **Scale** | Windows scaling for text, apps and other items. Windows' recommended value is marked. |
| **Use HDR** | Turns HDR on or off. Greyed out if the display doesn't support HDR. |

**Buttons**

- **Identify**: shows a large number on each screen for 3 seconds.
- **Reload**: throws away unapplied changes and reads the current settings again.
- **Apply**: applies all changes at once.
- **Save as profile…**: saves the current setup as a profile. If you have unapplied changes, it offers to apply them first.
- **Close**: asks before throwing away unapplied changes.

**Confirming changes.** After **Apply**, a *"Keep these display settings?"* box appears on the main display. Click
**Keep changes** within 15 seconds, or everything goes back to how it was. So if a screen goes black, just wait.
If applying fails partway, the previous settings are restored straight away.

If display settings are changed outside this window (for example in Windows Settings, or by a hotkey), the window refreshes
by itself. If you have unapplied changes, it tells you instead, and you can click **Reload**.

**Switching on a display that was off.** Windows only reports a display's resolutions while it is on. Tick **Display on**,
click **Apply** (Windows picks a resolution), and then choose the resolution you want.

## Hotkeys

- A hotkey needs at least one of `Ctrl`, `Alt`, `Shift` or `Win`, plus another key. For example `Ctrl + Alt + 1`,
  `Win + Shift + F1` or `Ctrl + Alt + Num 3`.
- To set one, click the hotkey box and press the combination. To clear it, press Backspace, Delete or Escape, or click **Clear**.
- Hotkeys work everywhere, in any app, while Active Display Switcher is running.
- Holding a hotkey down switches only once.
- If you give a hotkey to a second profile, the app offers to move it from the first one.
- If Windows or another program already uses a combination, you'll be told which profile's hotkey couldn't be registered.
  Pick a different one. Combinations with `Ctrl + Alt` are usually free; many `Win + …` combinations are taken by Windows.

## What a profile saves

| Saved | Restored when you switch |
|---|---|
| Which displays are on (all others are turned off) | ✔ |
| Position of each display | ✔ |
| Main display | ✔ |
| Resolution, refresh rate, orientation | ✔ |
| HDR on/off (displays that support HDR) | ✔ |
| Scaling (100%, 125%…) | ✔ |
| Name and hotkey | |

Profiles saved with the very first version of the app don't include HDR and scaling. To add them, select the profile
and click **Overwrite with current**.

Profiles recognise monitors by their hardware ID, not by the port or display number, so they keep working after reboots,
driver updates and port changes. Two identical monitors are still told apart. If you replace a monitor, update the
profiles that use it with **Overwrite with current**.

## Command line

```bash
ActiveDisplaySwitcher.exe
```

Starts the app (or opens the window of the copy that's already running).

```bash
ActiveDisplaySwitcher.exe --minimized
```

Starts in the tray without opening the window. *Start with Windows* uses this. If there are no profiles yet, the window opens anyway.

```bash
ActiveDisplaySwitcher.exe --apply "Gaming"
```

Applies a profile and exits. The name isn't case-sensitive. It works whether or not the tray app is running, so you can use it
in desktop shortcuts, Task Scheduler, Stream Deck or scripts. Exit code `0` means success, `1` means Windows refused the
change, and `2` means there's no profile with that name.

```bash
ActiveDisplaySwitcher.exe --list
```

Shows a window listing the saved profiles.

## Settings and files

Everything is stored in a single file:

```text
%APPDATA%\ActiveDisplaySwitcher\profiles.json
```

(usually `C:\Users\<you>\AppData\Roaming\ActiveDisplaySwitcher\profiles.json`). Use **Open profiles folder** in the profiles
window to get there.

- **Back up:** copy the file.
- **Reset:** exit the app and delete the file.
- **Another PC:** you can copy the file, but profiles only work with the same monitors and graphics card, because monitors are
  matched by hardware ID. Make new profiles on the new PC.

The file is JSON. Each profile has a name, an optional hotkey, a readable list of its monitors, and the raw Windows display
data needed to restore it. Shortened example:

```json
{
  "Profiles": [
    {
      "Id": "3f6c0d9e8a2b4c51b7d0e2f4a6c8b1d3",
      "Name": "Focus",
      "Hotkey": { "Modifiers": "Alt, Control", "Key": "D1" },
      "SavedAt": "2026-12-18T21:30:00",
      "Paths": [ { "Data": "…", "MonitorDevicePath": "\\\\?\\DISPLAY#DEL41A8#…", "MonitorName": "DELL U2720Q", "Hdr": false, "ScalePercent": 150 } ],
      "Modes": [ { "Data": "…", "AdapterPath": "\\\\?\\PCI#VEN_10DE&DEV_2684#…" } ],
      "Monitors": [ { "FriendlyName": "DELL U2720Q", "X": 0, "Y": 0, "Width": 3840, "Height": 2160, "RefreshRate": 60, "IsPrimary": true } ]
    }
  ],
  "ShowNotifications": true
}
```

You can edit names and hotkeys by hand while the app isn't running. Don't edit `Data`. The *Start with Windows* setting is stored
in the registry under `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`, not in this file.

## Limitations

- **NVIDIA/AMD control panel settings** aren't included: color depth, output color format, digital vibrance, G-Sync/FreeSync,
  DSR/VSR, custom resolutions, and so on. Those need the vendors' own programming interfaces.
- **Duplicate (mirror) mode** can't be set up in the Display settings window. Set it up in Windows (`Win + P` or Settings) and
  save it as a profile; restoring a saved mirrored layout should work, but hasn't been tested.
- **Refresh rates are whole numbers** in the Display settings window (for example 60 Hz rather than 59.94 Hz). Profiles store and
  restore the exact rate.
- **Scaling** uses an undocumented part of Windows (the same one Windows Settings uses). A future Windows update could break it;
  if that happens, everything else keeps working. Some apps only pick up a new scale after you restart them, or sign out
  and back in, just as when you change it in Windows Settings.
- **A display that's off** has no resolution list until it's switched on (see [above](#the-display-settings-window)).
- Built for **x64** only. Windows on ARM isn't supported yet.

## Troubleshooting

**A hotkey does nothing.**
Check that the app is running (tray icon visible). If Windows or another program already uses the combination, you'll have been
told when you saved it. Pick another, for example `Ctrl + Alt + <number>`.

**"Windows refused the display configuration".**
Usually the graphics driver doesn't accept the saved combination any more, for example after a driver update or a new monitor.
Set the layout up again and click **Overwrite with current** on the profile.

**"Not connected: …" after switching.**
That monitor wasn't found (unplugged, switched off at the wall, or a different monitor on that cable). The rest of the profile
was applied. Some monitors disappear from Windows when you turn them off with their power button.

**The positions or resolutions aren't exactly what I saved.**
If Windows rejects the saved resolutions, the app still turns on the right displays and lets Windows choose resolutions and
positions, and says so in the notification. Fix the layout and use **Overwrite with current**.

**HDR or scaling didn't change.**
Make sure the display supports HDR (the checkbox is greyed out if Windows says it doesn't). Older profiles don't contain HDR and
scaling until you use **Overwrite with current**. With *Show a notification after switching* turned on, the notification lists
anything that couldn't be restored.

**A screen went black after Apply.**
Wait 15 seconds without clicking anything. The previous settings come back automatically.

**Windows says "Windows protected your PC".**
Click **More info → Run anyway**. Windows shows this for new apps it hasn't seen many people run yet, signed or not.

**I can't find the tray icon.**
Click the **^** arrow next to the clock. To keep the icon visible, drag it onto the taskbar, or turn it on in
*Settings › Personalization › Taskbar › Other system tray icons*.

## Uninstalling

1. Untick **Start with Windows**.
2. Right-click the tray icon and choose **Exit**.
3. Delete `ActiveDisplaySwitcher.exe` and the folder `%APPDATA%\ActiveDisplaySwitcher`.

There's no installer, so there's nothing else to remove.

## Privacy

This program will not transfer any information to other networked systems. It doesn't connect to the internet, has no
telemetry, and doesn't collect anything. Everything stays in `profiles.json` on your PC.

## How it works

**Saving and applying profiles.** The app uses the Windows CCD API (`QueryDisplayConfig` / `SetDisplayConfig`), the same API the
Windows display settings page uses. Saving a profile records the active display paths and modes. Applying one passes them back with
`SDC_USE_SUPPLIED_DISPLAY_CONFIG`, so every display that isn't in the profile is turned off.

Windows gives graphics adapters a new ID (LUID) after every reboot or driver update, so the raw data can't be reused as-is. Each profile
also stores every adapter's and monitor's device path, which don't change. Before applying, the app maps those to the current IDs.
This also handles a monitor that has moved to another port on the same card. Monitors that aren't connected are left out. If Windows
rejects the saved modes, the app tries again with just the set of displays and lets Windows choose the modes.

**Display settings window.** Changes are applied in three steps:

1. Displays are switched on or off with `SetDisplayConfig`.
2. Resolution, refresh rate, orientation, position and main display are set with `ChangeDisplaySettingsEx` (all displays staged
   with `CDS_NORESET`, then applied together).
3. HDR and scaling are set with `DisplayConfigSetDeviceInfo`. HDR uses the Windows 11 24H2 HDR call where available, and
   falls back to the older advanced-color call. Scaling uses the undocumented scale call that Windows Settings uses.

Before applying, the app saves the current setup in memory, and restores it if you don't confirm within 15 seconds or if a step fails.

**Hotkeys** are registered with `RegisterHotKey` on a hidden message-only window, so they work in any app.

## Building from source

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) on Windows, or Visual Studio 2022 with the
*.NET desktop development* workload (open `ActiveDisplaySwitcher.sln`).

```bash
git clone https://github.com/PeterDBNL/ActiveDisplaySwitcher.git
```

```bash
cd ActiveDisplaySwitcher
```

```bash
dotnet build -c Release
```

To make the same single-file `.exe` as the release:

```bash
dotnet publish src/ActiveDisplaySwitcher/ActiveDisplaySwitcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o publish
```

**Releases.** `.github/workflows/build.yml` builds both versions on every push and pull request. Pushing a tag that starts
with `v` (for example `v1.0.0`) also creates a GitHub Release with both zips attached. Release builds are code-signed
through SignPath once it's set up; see [`docs/code-signing.md`](docs/code-signing.md).

**Code layout** (`src/ActiveDisplaySwitcher`):

| Folder / file | Purpose |
|---|---|
| `Program.cs` | Entry point, command-line options, single-instance handling |
| `Native/DisplayConfigApi.cs` | P/Invoke declarations (CCD API, `ChangeDisplaySettingsEx`, HDR, scaling) |
| `Display/DisplayConfigService.cs` | Save and apply profiles |
| `Display/DisplayControlService.cs` | Read and change individual display settings (on/off, main, modes, HDR, scaling) |
| `Display/LayoutMath.cs` | Snapping and overlap rules for arranging displays |
| `Display/DisplayProfile.cs`, `DisplayDevice.cs` | Data models |
| `Hotkeys/` | Global hotkey registration |
| `Storage/ProfileStore.cs` | Reading and writing `profiles.json` |
| `StartupManager.cs` | *Start with Windows* (registry Run key) |
| `UI/` | Tray icon, profiles window, Display settings window, layout editor, dialogs |

## Reporting problems

Please [open an issue](../../issues) and include:

- your Windows version (*Settings › System › About*), and graphics card(s);
- how many monitors you have and how they're connected (HDMI, DisplayPort, USB-C, dock…);
- what you did, what you expected, and the exact message the app showed.

To help with profile problems, you can attach your `profiles.json`. It contains monitor model names and hardware IDs, but nothing personal.

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- **Committers and reviewers:** [PeterDBNL](https://github.com/PeterDBNL)
- **Approvers:** [PeterDBNL](https://github.com/PeterDBNL)

Only release builds are signed. They are built from this repository's source code by GitHub Actions
([`.github/workflows/build.yml`](.github/workflows/build.yml)) and sent to SignPath for signing; nothing is signed
from a developer's own PC. Every signing request is for a tagged release (`v…`) on `main`, and is approved by an approver
listed above. Signing only starts once the SignPath Foundation has accepted the project; until then, releases are unsigned.

See also [Privacy](#privacy).

## License

[MIT](LICENSE). You may use, copy, change and share this software, including commercially, as long as you keep the
copyright notice. It comes with no warranty.
