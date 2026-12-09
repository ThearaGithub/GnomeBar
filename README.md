# GnomeBar

A standalone Windows 11 top bar inspired by GNOME Shell. It is **not** a YASB config.

Built with C# WPF on the .NET Framework included with Windows. Rust was not used because the Rust toolchain and MSVC C++ Build Tools aren't installed on this machine; this avoids a multi-GB setup while keeping the app native and light (about 100 MB working set).

## Features

- Full-width bar on every monitor, always on top
- Reserves desktop work area so maximized windows start below the bar
- Hides automatically while a fullscreen app is focused, then returns
- `Activities` opens Task View
- Centered live clock in 12-hour format
- Calendar popover with month navigation and today highlight
- Quick settings popover:
  - Wi-Fi, Bluetooth, Night light, and Airplane tiles (open the relevant Windows Settings page)
  - Volume slider and mute toggle
  - Battery or AC status
  - "Start with Windows" toggle
  - Settings and power buttons
- Power menu: Lock, Sleep, Restart, Shut down
- App-owned system-tray icon with show/hide bar, quick settings, calendar, autostart, restart, and exit
- Autostart via `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (disabled by default)
- Acrylic blur behind the bar, with a solid fallback when acrylic is unavailable
- Per-monitor DPI awareness (PerMonitorV2)
- Single instance and hidden from Alt+Tab
- Catppuccin-style palette: `#0d0d1e` background, `#cdd6f4` text, `#89b4fa` accent

## Download

Grab the latest `GnomeBar.exe` from [Releases](https://github.com/ThearaGithub/GnomeBar/releases/latest). It is a single self-contained executable; nothing to install.

## Run

1. Stop YASB first so the bars don't overlap:
   ```powershell
   & 'C:\Program Files\YASB\yasbc.exe' stop
   ```
2. Double-click `GnomeBar.exe` (or run it from a terminal).
3. To close it: right-click the bar or the tray icon, then choose **Exit**.
4. Restart YASB afterwards if you want it back:
   ```powershell
   & 'C:\Program Files\YASB\yasbc.exe' start
   ```

Closing the bar restores the reserved desktop work area. **Hide bar** only hides the windows; the tray icon stays available so you can show the bar again.

## Using it

| UI | Action |
| --- | --- |
| Left-click **Activities** | Opens Task View |
| Left-click the clock | Opens the calendar |
| Left-click the status area | Opens quick settings |
| Left-click the power icon | Opens the power menu |
| Right-click anywhere on the bar | Bar menu (calendar, quick settings, autostart, hide, restart, exit) |
| Double-click tray icon | Toggles the bar |
| Right-click tray icon | Menu with show/hide, quick settings, calendar, autostart, restart, and exit |

The tray icon may be in the taskbar overflow area. Drag it onto the taskbar if you want it always visible.

## Autostart

Turn on **Start with Windows** in quick settings or the bar menu. This writes a `GnomeBar` value under:

```
HKCU\Software\Microsoft\Windows\CurrentVersion\Run
```

Toggling it off removes the value. It is off by default, so the app only runs when you launch it.

## Fullscreen behavior

Every 500 ms the app checks whether the foreground window covers an entire monitor. If it does, the bar on that monitor is hidden. When the fullscreen window closes or loses focus, the bar comes back. Popovers are dismissed while a fullscreen app is active.

Some exclusive-fullscreen games and launchers may not report their window bounds normally. If a particular game leaves the bar visible, switch it to borderless windowed mode.

## Multi-monitor

The app creates one bar per display and registers it as a separate AppBar, so each monitor reserves its own work area. Bars follow the monitor's DPI scaling and reposition when the display configuration changes.

The multi-monitor code path is implemented but was only tested on this machine's single 1920x1080 display.

## Architecture

| File | Purpose |
| --- | --- |
| `Program.cs` | Entry point, single-instance mutex, DPI setup, error logging |
| `BarManager.cs` | Owns bars and popovers, fullscreen polling, display changes, restart/exit |
| `BarWindow.cs` | One bar per monitor: layout, AppBar registration, clock/status updates |
| `Native.cs` | Win32 interop: AppBar, DPI, fullscreen detection, acrylic, media/power helpers |
| `Theme.cs` | Palette, fonts, shared controls and menu styling |
| `PopupWindow.cs` | Shared rounded, shadowed popup window and positioning |
| `CalendarPopup.cs` | Month grid and calendar navigation |
| `QuickSettingsPopup.cs` | Tiles, volume, battery, autostart, settings/power entry points |
| `PowerPopup.cs` | Lock, Sleep, Restart, Shut down |
| `VolumeSlider.cs` | Custom volume slider |
| `Audio.cs` | COM wrapper for the default audio endpoint |
| `TrayIcon.cs` | NotifyIcon, generated icon, dark context menu |
| `StartupManager.cs` | HKCU Run-key handling |
| `app.manifest` | PerMonitorV2 DPI awareness and Windows compatibility |
| `build.ps1` | Compiles all sources with `csc.exe` |

The bar uses the Windows AppBar protocol (`SHAppBarMessage`) to reserve work area. Popovers are separate borderless top-level windows so they can extend beyond the bar and receive focus. Fullscreen detection compares the foreground window's rectangle against the monitor bounds.

## Build

```powershell
.\build.ps1
```

Output: `GnomeBar.exe`

Requirements: Windows 11 with .NET Framework 4.8 (included). No Visual Studio, MSBuild, or NuGet packages are needed. The source is kept C# 5 compatible because it is compiled with the in-box `csc.exe`.

## Troubleshooting

- If the bar doesn't appear, check `%LOCALAPPDATA%\GnomeBar\error.log`.
- If YASB and GnomeBar overlap, stop one of them.
- If the bar is hidden, right-click the tray icon and choose **Show bar**.
- To reset autostart, toggle it off or delete the `GnomeBar` value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.

## Known limitations

- **Third-party tray icons are not hosted.** Windows has no public API for a small standalone app to take over other applications' notification-area icons, so the bar only shows its own tray icon in the taskbar. Full tray hosting would require a much larger shell-replacement architecture.
- Wi-Fi, Bluetooth, Night light, and Airplane tiles open the matching Windows Settings page rather than toggling the radios directly.
- Calendar shows the current month only; it does not read Outlook or other calendars.
- No GNOME extensions, workspaces, or dash.
- Multi-monitor behavior was not physically tested on a multi-monitor setup here.

## Preview

![GnomeBar at the top of a 1920x1080 desktop with the quick settings popover open](preview.png)

