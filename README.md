<div align="center">

# DS Hub

**PlayStation DualShock 4 & DualSense Controller Manager for Windows**

[![Website](https://img.shields.io/badge/Website-dshub.orhanunal.com.tr-4F8CFF?style=flat-square)](https://dshub.orhanunal.com.tr/)
[![Release](https://img.shields.io/github/v/release/motorhan/ds-hub?style=flat-square&color=4F8CFF)](https://github.com/motorhan/ds-hub/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6?style=flat-square)](https://github.com/motorhan/ds-hub/releases/latest)
[![.NET](https://img.shields.io/badge/.NET-10.0%20WPF-512BD4?style=flat-square)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/License-GPL--3.0-blue?style=flat-square)](LICENSE)

🌐 [**Official Website**](https://dshub.orhanunal.com.tr/) · **English** · [Türkçe](docs/README.tr.md) · [Deutsch](docs/README.de.md) · [Español](docs/README.es.md) · [日本語](docs/README.ja.md)

</div>

---

## Overview

**DS Hub** is a lightweight, modern Windows desktop application for managing **PlayStation DualShock 4 (v1 / v2)** and **DualSense / DualSense Edge (PS5)** controllers over USB and Bluetooth — up to **4 simultaneous controllers** in a single self-contained executable.

## Features

- **Bundled Offline Controller Driver** — **ViGEmBus v1.22.0** is embedded in `DSHub.exe` and installed offline with a single UAC prompt on first launch. If you skip it, DS Hub asks again on the next start (or install it any time from *Settings*).
- **Hardware-Aware Adaptive UI** — Detects **DualShock 4 v1**, **DualShock 4 v2**, **DualSense** and **DualSense Edge** over USB or Bluetooth and only shows the tabs and settings that hardware and connection support.
- **Dynamic Multi-Controller Bar (up to 4 slots)** — Shows connected controllers with slot number, model, connection type, live battery, charging state and lightbar color.
- **Virtual Controller Emulation** — Switch between **Xbox 360 (XInput)** and **DualShock 4** virtual outputs powered by ViGEmBus.
- **DualSense (PS5) Controls** — Real-time **Adaptive Triggers** (`Off`, `Resistance`, `Weapon`, `Vibration`, `Bow`) with independent L2/R2 strength, Player LED count & brightness, Mute LED modes, and Accurate/Legacy haptic rumble. *(The DualSense tab appears automatically when a DualSense / Edge is connected.)*
- **Lightbar & 5-Tier Battery Mode** — HSV color picker, recent colors, brightness, LED off, and **20 %-step automatic battery colors** (`81–100 %`, `61–80 %`, `41–60 %`, `21–40 %`, `0–20 %`, plus a charging color).
- **Touchpad Mouse** — Use the touchpad as a Windows mouse: 1-finger tap = left click (supports double-click), 2-finger tap = right click, adjustable sensitivity.
- **Audio & Microphone**
  - Native USB audio on **DS4 v2** and **DualSense / Edge** (incl. DualSense built-in mic, 3.5 mm AUX mic and Echo/Noise cancellation). DualSense audio and mic work **over USB only** (Windows Bluetooth does not carry them); DS4 v1 has no USB audio.
  - **DS4 Bluetooth wireless audio** to the controller's 3.5 mm jack via the free **VB-CABLE** virtual audio driver (see below). The DS4 Bluetooth **microphone is not supported** by Windows Bluetooth HID — connect via USB to use the mic.
  - *Restore PC audio*, *Windows sound settings* and the audio automation switches are always available, even when no controller audio is present.
- **Profiles & Live Tester** — 5 built-in profiles (**Default**, **FPS**, **Racing**, **Story (PS)**, **Battery Saver**) plus your own custom profiles (press *Enter* to save), separate left/right deadzones, and a model-aware live stick/trigger/button & vibration tester.
- **5 Languages** — **English**, **Türkçe**, **Deutsch**, **Español**, **日本語**. The Windows display language is used automatically on first launch; switch any time in *Settings* or in the installer.
- **Verified Automatic Updates** — Checks GitHub Releases on startup and offers a 1-click in-app update. The download is verified against the release's **SHA-256** before it is applied; the updated app is restarted as a normal (non-admin) user and the temporary download is cleaned up.
- **Robust & Accessible** — Atomic settings saves with a backup copy, crash log at `%LOCALAPPDATA%\DS Hub\crash.log` (PC speakers are un-muted if the app crashes during Bluetooth audio), resizable window whose pages scroll on small screens / high DPI, full keyboard navigation and screen-reader names for switches and sliders.
- **Single-File App & Tray** — Self-contained `DSHub.exe` with optional 1-click installation to `C:\DS Hub`, portable mode, Windows startup option and system tray controls.

## What's New in v1.1

- **5-Language Interface & Auto-Detection** — Full in-app and installer localization (`EN`, `TR`, `DE`, `ES`, `JA`) matching Windows display language on first launch.
- **Verified In-App Auto-Updater** — Checks GitHub Releases on startup and manually from *Settings*, verifies SHA-256 before applying, relaunches non-elevated after UAC, and cleans temporary files.
- **Security & Stability Hardening** — Hardened elevated installer/driver/updater paths, fixed WinMM audio & HID overlapped I/O races, resolved BT audio session/mute edge cases, and added atomic settings saves + crash recovery.
- **UI, Accessibility & License** — Scrollable resizable windows, keyboard-accessible HSV color picker & sliders, improved touchpad tap handling, GPL-3.0 `LICENSE` + `THIRD_PARTY_NOTICES.md`, and official VB-CABLE link (no third-party redistribution).

## Download & Installation

1. Download **`DSHub.exe`** from the [**Latest Release**](https://github.com/motorhan/ds-hub/releases/latest) or the [**Official Website**](https://dshub.orhanunal.com.tr/) and (optionally) compare its SHA-256 with the value shown on the release / website.
2. Run `DSHub.exe` — no separate .NET runtime is required.
3. Choose **Install to `C:\DS Hub`** (Desktop / Start Menu shortcuts, optional autostart) or **Run Portable**.
4. On first launch DS Hub installs the bundled **ViGEmBus** driver offline (one UAC prompt).
5. *(Optional, DS4 Bluetooth audio only)* Click **Get VB-CABLE** in DS Hub. The official [VB-Audio page](https://vb-audio.com/Cable/) opens; after installing it (a restart may be requested) DS Hub detects the driver automatically.

> **Why is VB-CABLE not bundled?** VB-CABLE is donationware by VB-Audio Software and its license does not allow redistributing it inside third-party applications, so DS Hub links to the official download instead.

## Shortcuts & CLI Flags

| Shortcut / Flag | Action |
| :--- | :--- |
| `Options + PS` (controller) | Immediately power off / disconnect a Bluetooth controller |
| `DSHub.exe --portable` | Run without showing the installer dialog |
| `DSHub.exe --minimized` | Start minimized in the system tray |
| `DSHub.exe --setup` | Open the installation dialog |
| `DSHub.exe --uninstall` | Uninstall DS Hub and remove shortcuts (also available from *Windows Settings → Apps*) |

## Building from Source

Requires the **.NET 10 SDK** on Windows x64:

```powershell
dotnet publish DS4Hub.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o publish
```

The standalone executable (with the bundled offline **ViGEmBus** installer) is written to `publish/DSHub.exe`.

### Publishing a release

1. Attach `publish/DSHub.exe` to a GitHub release (GitHub publishes the asset's SHA-256 `digest`, which the in-app updater verifies). Optionally also attach `DSHub.exe.sha256`.
2. For the website, copy the exe to `website/downloads/` and run `website/update-sha.ps1` — it writes `downloads/DSHub.exe.sha256` and updates the checksum shown on the site.

## License

DS Hub is free software licensed under the **[GNU General Public License v3.0](LICENSE)**. Third-party components and their licenses are listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
