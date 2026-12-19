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

**DS Hub** is a lightweight, modern Windows desktop application for managing **PlayStation DualShock 4 (PS4)** and **DualSense / DualSense Edge (PS5)** controllers over USB and Bluetooth — supporting up to **4 simultaneous controllers** in a single self-contained executable.

## Features

- **Multi-Controller Support (Up to 4 Slots)** — Connect DualShock 4 (v1/v2), DualSense, and DualSense Edge controllers over USB or Bluetooth with live battery, charging status, and latency tracking.
- **Virtual Controller Emulation** — Switch effortlessly between **Xbox 360 (XInput)** and **DualShock 4** virtual outputs powered by ViGEmBus.
- **DualSense (PS5) Controls** — Real-time **Adaptive Triggers** (`Off`, `Resistance`, `Weapon`, `Vibration`, `Bow`) with independent L2/R2 strength, Player LED count & brightness, Mute LED modes, and Accurate/Legacy rumble modes.
- **Lightbar Customization** — Full HSV color picker, recent colors, brightness control, LED off toggle, and automatic battery-level color mode.
- **Touchpad Mouse** — Use the controller touchpad as a Windows mouse with single-tap left click, double-tap right click, and adjustable sensitivity.
- **Audio & Microphone Suite** — 3.5mm AUX headphone & internal speaker routing, DS4 Bluetooth wireless audio via the **bundled offline VB-CABLE virtual audio driver** (1-click installation; audio features remain locked until installed), microphone gain/mute, echo & noise cancellation, live VU meter, and quick Windows default audio switching. *(Bluetooth microphone requires a 3.5mm headset with mic.)*
- **Quick Power-Off Shortcut** — Press **`Options + PS`** on a Bluetooth controller to power it off immediately.
- **Profiles & Live Tester** — Built-in (`Default`, `FPS`, `Racing`) and custom profiles, radial deadzone tuning, and a real-time stick/trigger/button/rumble tester.
- **Single-File App & Tray Integration** — Self-contained `DSHub.exe` with optional 1-click installation to `C:\DS Hub`, portable mode (`--portable`), startup launch, and system tray controls.

## Download & Installation

1. Download **`DSHub.exe`** from the [**Latest Release**](https://github.com/motorhan/ds-hub/releases/latest).
2. Run `DSHub.exe` directly — no separate `.NET` runtime installation is required.
3. Choose **1-click install** (`C:\DS Hub` + Desktop/Start Menu shortcuts) or **Run Portable**.
4. *(Optional — for virtual controller output)* Install [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases) if not already installed on your PC.
5. *(Optional — for Audio & Microphone features)* Open the **Audio & Microphone** tab and click **Install Audio Driver** to install the bundled VB-CABLE driver offline in one click.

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

The standalone executable will be generated at `publish/DSHub.exe`.
