<div align="center">

# DS Hub

**PlayStation DualShock 4 & DualSense Controller Manager for Windows**

[![Website](https://img.shields.io/badge/Website-dshub.orhanunal.com.tr-4F8CFF?style=flat-square)](https://dshub.orhanunal.com.tr/)
[![Release](https://img.shields.io/github/v/release/motorhan/ds-hub?style=flat-square&color=4F8CFF)](https://github.com/motorhan/ds-hub/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6?style=flat-square)](https://github.com/motorhan/ds-hub/releases/latest)
[![.NET](https://img.shields.io/badge/.NET-10.0%20WPF-512BD4?style=flat-square)](https://dotnet.microsoft.com/)

🌐 [**Official Website**](https://dshub.orhanunal.com.tr/) · **English** · [Türkçe](docs/README.tr.md) · [Deutsch](docs/README.de.md) · [Español](docs/README.es.md) · [日本語](docs/README.ja.md)

</div>

---

## Overview

**DS Hub** is a lightweight, modern Windows desktop application for managing **PlayStation DualShock 4 (v1 / v2)** and **DualSense / DualSense Edge (PS5)** controllers over USB and Bluetooth — supporting up to **4 simultaneous controllers** in a single self-contained executable with **bundled offline drivers**.

## Features

- **Zero-Config Offline Drivers** — Both **ViGEmBus v1.22.0** and **VB-CABLE** are embedded directly inside `DSHub.exe` and automatically installed offline with a single UAC prompt on first launch.
- **Hardware-Aware Adaptive UI** — Automatically detects **DualShock 4 v1**, **DualShock 4 v2**, **DualSense**, and **DualSense Edge** over USB or Bluetooth and exposes only the tabs and settings supported by that hardware and connection.
- **Dynamic Multi-Controller Bar (Up to 4 Slots)** — Displays only connected controllers with model revision, connection type, live battery, charging status, and lightbar color in a clean fixed-size window with zero scrollbars.
- **Virtual Controller Emulation** — Switch effortlessly between **Xbox 360 (XInput)** and **DualShock 4** virtual outputs powered by ViGEmBus.
- **DualSense (PS5) Controls** — Real-time **Adaptive Triggers** (`Off`, `Resistance`, `Weapon`, `Vibration`, `Bow`) with independent L2/R2 strength, Player LED count & brightness, Mute LED modes, and Accurate/Legacy haptic rumble modes. *(DualSense tab appears automatically when a DualSense / Edge is connected.)*
- **Lightbar & 5-Tier Battery Mode** — Full HSV color picker, recent colors, brightness control, LED off toggle, and **20%-step automatic battery colors** (`81–100%`, `61–80%`, `41–60%`, `21–40%`, `0–20%`, plus charging indicator).
- **Touchpad Mouse** — Use the controller touchpad as a Windows mouse with single-tap left click, double-tap right click, and adjustable sensitivity.
- **Audio & Microphone Suite** — Native USB audio on **DS4 v2** and **DualSense / Edge** (including DualSense built-in mic, 3.5mm AUX mic, and Echo/Noise cancellation DSP), plus DS4 Bluetooth wireless audio via the bundled **VB-CABLE** driver (Bluetooth audio menu stays locked until VB-CABLE is installed; Bluetooth mic requires a 3.5mm headset with mic).
- **Quick Power-Off Shortcut** — Press **`Options + PS`** on a Bluetooth controller to power it off immediately.
- **Profiles & Live Tester** — Built-in (`Default`, `FPS`, `Racing`) and custom profiles, radial deadzone tuning, and a model-aware live stick/trigger/button & vibration tester.
- **5-Language UI & Installer** — Choose between **English**, **Türkçe**, **Deutsch**, **Español**, and **日本語** during installation or switch live anytime in Settings.
- **Automatic Update Checker** — Checks GitHub Releases silently on startup and offers a compact 1-click in-app updater whenever a newer version is available.
- **Single-File App & Tray Integration** — Self-contained `DSHub.exe` with optional 1-click installation to `C:\DS Hub`, portable mode (`--portable`), Windows startup option, keyboard focus navigation, and system tray controls.

## Download & Installation

1. Download **`DSHub.exe`** from the [**Latest Release**](https://github.com/motorhan/ds-hub/releases/latest) or the [**Official Website**](https://dshub.orhanunal.com.tr/).
2. Run `DSHub.exe` directly — no separate `.NET` runtime or manual driver download is required.
3. Choose **1-click install** (`C:\DS Hub` + Desktop/Start Menu shortcuts) or **Run Portable**.
4. On first launch, DS Hub automatically checks for missing drivers and installs the bundled **ViGEmBus** and **VB-CABLE** drivers offline in a single UAC step.

## Shortcuts & CLI Flags

| Shortcut / Flag | Action |
| :--- | :--- |
| `Options + PS` (Controller) | Immediately power off / disconnect a Bluetooth controller |
| `DSHub.exe --portable` | Run without showing the installer dialog |
| `DSHub.exe --minimized` | Start minimized in the system tray |
| `DSHub.exe --setup` | Open the installation dialog |
| `DSHub.exe --uninstall` | Uninstall DS Hub and remove shortcuts |

## Building from Source

Requires the **.NET 10 SDK** on Windows x64:

```powershell
dotnet publish DS4Hub.csproj -c Release -r win-x64 --self-contained true `
  -p:RestoreConfigFile=NuGet\NuGet.Config `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o publish
```

The standalone executable (including bundled offline `ViGEmBus` and `VB-CABLE` driver packs) will be generated at `publish/DSHub.exe`.
