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

**DS Hub** ist eine schlanke, moderne Windows-Desktop-Anwendung zur Verwaltung von **PlayStation DualShock 4 (v1 / v2)**- und **DualSense / DualSense Edge (PS5)**-Controllern über USB und Bluetooth — mit Unterstützung für bis zu **4 gleichzeitige Controller** und **integrierten Offline-Treibern** in einer einzigen eigenständigen ausführbaren Datei.

## Funktionen

- **Automatische Offline-Treiberinstallation** — Sowohl **ViGEmBus v1.22.0** als auch **VB-CABLE** sind direkt in `DSHub.exe` eingebettet und werden beim ersten Start mit nur einer UAC-Bestätigung automatisch offline installiert.
- **Hardware-bewusste adaptive Oberfläche** — Erkennt **DualShock 4 v1**, **DualShock 4 v2**, **DualSense** und **DualSense Edge** per USB oder Bluetooth und zeigt nur die jeweils unterstützten Tabs und Einstellungen an.
- **Dynamische Multi-Controller-Leiste (Bis zu 4 Slots)** — Zeigt in einem festen Fenster ohne Scrollbalken ausschließlich verbundene Controller mit Modellrevision, Verbindungsart, Akkustand und Lightbar-Farbe an.
- **Virtuelle Controller-Emulation** — Wechseln Sie nahtlos zwischen **Xbox 360 (XInput)** und **DualShock 4** über ViGEmBus.
- **DualSense (PS5)-Steuerung** — Echtzeit-**Adaptive Triggers** (`Aus`, `Widerstand`, `Waffe`, `Vibration`, `Bogen`) mit unabhängiger L2/R2-Stärke, Spieler-LEDs, Mute-LED-Modi und Haptik-/Rumble-Modi. *(Der DualSense-Tab erscheint automatisch, sobald ein DualSense / Edge verbunden ist.)*
- **Lightbar & 5-stufiger Akkufarbmodus** — Vollständiger HSV-Farbwähler, zuletzt verwendete Farben, Helligkeitsregler, LED-Aus-Taste und **20-%-Akkufarbstufen** (`81–100 %`, `61–80 %`, `41–60 %`, `21–40 %`, `0–20 %` sowie Ladeanzeige).
- **Touchpad als Maus** — Nutzen Sie das Touchpad als Windows-Maus mit einfachem Tippen (Linksklick), doppeltem Tippen (Rechtsklick) und einstellbarer Empfindlichkeit.
- **Audio & Mikrofon** — Natives USB-Audio für **DS4 v2** und **DualSense / Edge** (inkl. integriertem DualSense-Mikrofon, 3,5-mm-AUX-Mikrofon sowie Echo-/Rauschunterdrückung) und kabelloses DS4-Bluetooth-Audio über den integrierten **VB-CABLE**-Treiber. *(Für das Bluetooth-Mikrofon ist ein 3,5-mm-Headset mit Mikrofon erforderlich.)*
- **Schnell-Ausschalt-Kombination** — Drücken Sie **`Options + PS`** auf einem Bluetooth-Controller, um ihn sofort auszuschalten.
- **Profile & Live-Tester** — Integrierte (`Standard`, `FPS`, `Rennen`) und eigene Profile, radiale Deadzone-Einstellung sowie modellabhängiger Echtzeit-Tester für Sticks, Trigger, Tasten und Vibration.
- **5-sprachige Oberfläche & Installation** — Wählen Sie **English**, **Türkçe**, **Deutsch**, **Español** oder **日本語** bereits bei der Installation oder jederzeit live in den Einstellungen.
- **Automatische Update-Prüfung** — Prüft beim Start im Hintergrund auf neue GitHub-Releases und bietet ein kompaktes 1-Klick-Update direkt in der App.
- **Einzeldatei & System-Tray** — Eigenständige `DSHub.exe` ohne separate .NET-Installation, optionale 1-Klick-Installation nach `C:\DS Hub`, portabler Modus (`--portable`), Autostart, Tastaturfokus-Rahmen und System-Tray-Menü.

## Download & Installation

1. Laden Sie **`DSHub.exe`** aus dem [**aktuellen Release**](https://github.com/motorhan/ds-hub/releases/latest) oder von der [**offiziellen Webseite**](https://dshub.orhanunal.com.tr/) herunter.
2. Starten Sie `DSHub.exe` direkt — es ist weder eine separate `.NET`-Runtime noch ein manueller Treiber-Download nötig.
3. Wählen Sie **1-Klick-Installation** (`C:\DS Hub` + Verknüpfungen) oder **Portabel ausführen**.
4. Beim ersten Start erkennt DS Hub fehlende Treiber automatisch und installiert die eingebetteten **ViGEmBus**- und **VB-CABLE**-Treiber offline mit einer einzigen UAC-Abfrage.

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
