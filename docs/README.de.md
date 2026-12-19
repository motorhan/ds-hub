<div align="center">

# DS Hub

**PlayStation DualShock 4 & DualSense Controller-Manager für Windows**

[![Webseite](https://img.shields.io/badge/Webseite-dshub.orhanunal.com.tr-4F8CFF?style=flat-square)](https://dshub.orhanunal.com.tr/)
[![Release](https://img.shields.io/github/v/release/motorhan/ds-hub?style=flat-square&color=4F8CFF)](https://github.com/motorhan/ds-hub/releases/latest)
[![Plattform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6?style=flat-square)](https://github.com/motorhan/ds-hub/releases/latest)
[![.NET](https://img.shields.io/badge/.NET-10.0%20WPF-512BD4?style=flat-square)](https://dotnet.microsoft.com/)

🌐 [**Offizielle Webseite**](https://dshub.orhanunal.com.tr/) · [English](../README.md) · [Türkçe](README.tr.md) · **Deutsch** · [Español](README.es.md) · [日本語](README.ja.md)

</div>

---

## Überblick

**DS Hub** ist eine schlanke, moderne Windows-Desktop-Anwendung zur Verwaltung von **PlayStation DualShock 4 (PS4)**- und **DualSense / DualSense Edge (PS5)**-Controllern über USB und Bluetooth — mit Unterstützung für bis zu **4 gleichzeitige Controller** in einer einzigen eigenständigen ausführbaren Datei.

## Funktionen

- **Multi-Controller-Unterstützung (Bis zu 4 Slots)** — Verbinden Sie DualShock 4 (v1/v2), DualSense und DualSense Edge über USB oder Bluetooth inklusive Live-Akku-, Lade- und Latenzanzeige.
- **Virtuelle Controller-Emulation** — Wechseln Sie nahtlos zwischen **Xbox 360 (XInput)** und **DualShock 4** über ViGEmBus.
- **DualSense (PS5)-Steuerung** — Echtzeit-**Adaptive Triggers** (`Aus`, `Widerstand`, `Waffe`, `Vibration`, `Bogen`) mit unabhängiger L2/R2-Stärke, Spieler-LEDs, Mute-LED-Modi und Haptik-/Rumble-Modi.
- **Lightbar-Anpassung** — Vollständiger HSV-Farbwähler, zuletzt verwendete Farben, Helligkeitsregler, LED-Aus-Option und automatischer Akkustatus-Farbmodus.
- **Touchpad als Maus** — Nutzen Sie das Touchpad als Windows-Maus mit einfachem Tippen (Linksklick), doppeltem Tippen (Rechtsklick) und einstellbarer Empfindlichkeit.
- **Audio & Mikrofon** — 3,5-mm-AUX-Kopfhörer- und Lautsprecher-Routing, kabelloses DS4-Bluetooth-Audio über den **integrierten Offline-VB-CABLE-Treiber** (1-Klick-Installation; das Audiomenü bleibt bis zur Treiberinstallation gesperrt), Mikrofonverstärkung/-Stummschaltung, Echo- & Rauschunterdrückung, Live-Pegelanzeige und schneller Wechsel des Windows-Standardgeräts. *(Für das Bluetooth-Mikrofon ist ein 3,5-mm-Headset mit Mikrofon erforderlich.)*
- **Schnell-Ausschalt-Kombination** — Drücken Sie **`Options + PS`** auf einem Bluetooth-Controller, um ihn sofort auszuschalten.
- **Profile & Live-Tester** — Integrierte (`Standard`, `FPS`, `Rennen`) und eigene Profile, radiale Deadzone-Einstellung sowie Echtzeit-Tester für Sticks, Trigger, Tasten und Vibration.
- **Einzeldatei & System-Tray** — Eigenständige `DSHub.exe` ohne separate .NET-Installation, optionale 1-Klick-Installation nach `C:\DS Hub`, portabler Modus (`--portable`), Autostart und System-Tray-Menü.

## Download & Installation

1. Laden Sie **`DSHub.exe`** aus dem [**aktuellen Release**](https://github.com/motorhan/ds-hub/releases/latest) herunter.
2. Starten Sie `DSHub.exe` direkt — es ist keine separate `.NET`-Runtime erforderlich.
3. Wählen Sie **1-Klick-Installation** (`C:\DS Hub` + Verknüpfungen) oder **Portabel ausführen**.
4. *(Für virtuelle Controller-Ausgabe)* Installieren Sie [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases), falls noch nicht vorhanden.
5. *(Für Audio & Mikrofon)* Öffnen Sie den Tab **Audio & Mikrofon** und installieren Sie den integrierten VB-CABLE-Treiber offline mit einem Klick.

## Tastenkombinationen & Startparameter

| Kombination / Parameter | Aktion |
| :--- | :--- |
| `Options + PS` (Controller) | Schaltet einen per Bluetooth verbundenen Controller sofort aus |
| `DSHub.exe --portable` | Startet ohne Installationsdialog |
| `DSHub.exe --minimized` | Startet minimiert im System-Tray |
| `DSHub.exe --setup` | Öffnet den Installationsdialog |
| `DSHub.exe --uninstall` | Deinstalliert DS Hub und entfernt Verknüpfungen |

## Aus dem Quellcode erstellen

Benötigt das **.NET 10 SDK** unter Windows x64:

```powershell
dotnet publish DS4Hub.csproj -c Release -r win-x64 --self-contained true `
  -p:RestoreConfigFile=NuGet\NuGet.Config `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o publish
```
