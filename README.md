# iOS Lockscreen Clock Widget (Windows WPF)

A lightweight, floating desktop clock widget for Windows inspired by the iOS Lock Screen. Built with WPF on `.NET 10`, it renders a layered "liquid glass" clock face with live customization, acrylic blur support, and persistent settings.

---

## Features

- **iOS-Style Layered Clock Face**: Displays the current date (`DDDD, MMMM D`) above a large clock with under-glass glow, top specular highlight, and bottom refraction shadow layers.
- **Borderless & Draggable**: Runs as a transparent, taskbar-free floating widget (`380 × 220` when collapsed) that you can drag anywhere on your screen. Your position is automatically saved.
- **Live Customization Drawer**: Double-click the clock face (or right-click → **Customize...**) to expand the settings drawer:
  - **Font Style**: Choose from 6 built-in styles (`Segoe UI Semibold`, `Georgia`, `Arial Rounded MT Bold`, `Impact`, `Consolas`, `Segoe Script`).
  - **Color Tint**: Pick the default `WelcomeGradient`, the `ClearGlass` 3D glass look, 6 quick color presets, or enter any 6-digit hex color.
  - **Font Size**: Adjust between `48pt` and `96pt`.
  - **Backdrop Style**: Switch between `Clear` (transparent), `Translucent` (tinted card), and `Acrylic` (Win32 `ACCENT_ENABLE_ACRYLICBLURBEHIND` blur).
  - **Background Opacity**: Fine-tune card opacity from `0%` to `100%`.
  - **Display & Window Options**: Toggle `24-Hour Format`, `Show Seconds`, `Always on Top`, or click `Reset Position` to re-center the widget on your primary monitor.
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

To produce a Release build:

```powershell
dotnet build -c Release
```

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
