# iOS Lockscreen Clock & macOS Widgets (Windows WPF)

<p align="center">
  <img src="assets/app-icon.jpg" alt="iOS Clock & macOS Widgets Icon" width="128" />
</p>

<p align="center">
  <img src="assets/screenshot.jpg" alt="iOS Lockscreen Clock & macOS Widgets Desktop Showcase" width="100%" />
</p>

A lightweight, floating desktop widget suite for Windows inspired by the iOS Lock Screen and macOS Desktop Widgets. Built with WPF on `.NET 10`, it renders a layered "liquid glass" clock face plus 6 macOS-style desktop widgets with live customization, acrylic blur support, and persistent settings.

---

## Features

- **iOS-Style Layered Clock Face**: Displays the current date (`DDDD, MMMM D`) above a large clock with under-glass glow, top specular highlight, and bottom refraction shadow layers.
- **6 macOS-Style Desktop Widgets** (draggable, transparent, theme-synced, persistent positions):
  - **Calendar**: Month grid with prev/next navigation, today highlight, and Monday/Sunday start toggle.
  - **System & Battery Monitor**: Live CPU %, RAM usage (GB), and battery % / charging status with toggleable bars.
  - **Weather**: Live weather via `wttr.in` with custom city setting, `°C / °F` toggle, humidity, wind speed, and refresh button.
  - **World Clock**: Multi-timezone clock list with `Today` / `Tomorrow` / `Yesterday` offset and preset city toggles.
  - **Notes & Reminders**: Quick checklist card with add, complete, delete, and clear completed actions saved to `settings.json`.
  - **Focus / Pomodoro Timer**: Configurable Focus & Break durations, Start/Pause/Reset, progress bar, and completion chime.
- **Borderless & Draggable**: Every widget runs as a transparent, taskbar-free floating card with saved screen coordinates.
- **Live Customization & Widget Control Drawer**: Double-click the clock face (or right-click any widget → **Customize...**) to expand the scrollable settings drawer:
  - **Font Style**: Choose from 6 built-in styles (`Segoe UI Semibold`, `Georgia`, `Arial Rounded MT Bold`, `Impact`, `Consolas`, `Segoe Script`).
  - **Color Tint**: Shared accent color (`WelcomeGradient`, `ClearGlass`, presets, or custom 6-digit hex).
  - **Clock Font Size**: Adjust between `48pt` and `96pt`.
  - **Backdrop Style**: Switch all widgets between `Clear`, `Translucent`, and `Acrylic` (Win32 `ACCENT_ENABLE_ACRYLICBLURBEHIND`).
  - **Background Opacity**: Fine-tune card opacity from `0%` to `100%`.
  - **Widget Toggles & Controls**: Show/hide each widget, configure Calendar week start, CPU/RAM/Battery bars, Weather city & unit, Timer durations, and World Clock cities.
  - **Display & Window Options**: Toggle `24-Hour Format`, `Show Seconds`, `Always on Top`, or click `Reset All Positions`.
- **Persistent Settings & Crash Logging**:
  - Preferences and window coordinates are stored in `settings.json` in the application folder.
  - Unhandled exceptions are logged to `crash_log.txt` in the application folder.

---

## Requirements

- **OS**: Windows 10 / Windows 11
- **SDK**: [.NET 10 SDK](https://dotnet.microsoft.com/download) (`net10.0-windows` with WPF)

---

## Getting Started (Build & Run from Source)

```powershell
git clone https://github.com/tejasdhakate/IOSClockWidget.git
cd IOSClockWidget
dotnet run
```

To produce a single-file Windows `.exe`:

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

*(Or download the pre-built **`IOSClockWidget-EXE`** artifact from the **GitHub Actions** tab.)*

---

## Usage

- **Move**: Click and drag anywhere on the widget.
- **Customize**: Double-click the clock face, or right-click the widget and select **Customize...**. Click **Done** to collapse the drawer and save changes.
- **Exit**: Right-click the widget and select **Exit Widget**.

---

## Windows Smart App Control & SmartScreen Notice

Because this project is open-source and its binaries are **not digitally code-signed**, Windows security features may block or warn when running compiled `.exe` builds:

- **Windows 11 Smart App Control ("Smart App Control blocked an app")**:
  - When Smart App Control is set to **On**, Windows 11 blocks unsigned executables that lack a trusted digital signature or cloud reputation—even if you build them locally.
  - Unlike SmartScreen, Smart App Control does not offer a per-app *"Run anyway"* prompt. To run an unsigned build on a machine with Smart App Control enabled, you must either **code-sign the executable** with a trusted certificate, or disable Smart App Control under **Windows Security → App & browser control → Smart App Control settings** *(note: Windows does not allow re-enabling Smart App Control after turning it off without reinstalling/resetting Windows)*.
- **Microsoft Defender SmartScreen ("Windows protected your PC")**:
  - If SmartScreen flags a downloaded build, click **More info** → **Run anyway** (only if you built it yourself or trust the source), or right-click the `.exe` → **Properties** → check **Unblock** → **Apply**.
- **Recommended**: Clone the repository, inspect the source code, and run it directly via `dotnet run` or Visual Studio.
