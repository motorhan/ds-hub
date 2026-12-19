<div align="center">

# DS Hub

**PlayStation DualShock 4 & DualSense Controller-Manager für Windows**

[![Website](https://img.shields.io/badge/Website-dshub.orhanunal.com.tr-4F8CFF?style=flat-square)](https://dshub.orhanunal.com.tr/)
[![Release](https://img.shields.io/github/v/release/motorhan/ds-hub?style=flat-square&color=4F8CFF)](https://github.com/motorhan/ds-hub/releases/latest)
[![Plattform](https://img.shields.io/badge/Plattform-Windows%2010%2F11%20x64-0078D6?style=flat-square)](https://github.com/motorhan/ds-hub/releases/latest)
[![.NET](https://img.shields.io/badge/.NET-10.0%20WPF-512BD4?style=flat-square)](https://dotnet.microsoft.com/)
[![Lizenz](https://img.shields.io/badge/Lizenz-GPL--3.0-blue?style=flat-square)](../LICENSE)

🌐 [**Offizielle Website**](https://dshub.orhanunal.com.tr/) · [English](../README.md) · [Türkçe](README.tr.md) · **Deutsch** · [Español](README.es.md) · [日本語](README.ja.md)

</div>

---

## Überblick

**DS Hub** ist eine schlanke, moderne Windows-Desktop-App zur Verwaltung von **PlayStation DualShock 4 (v1 / v2)** und **DualSense / DualSense Edge (PS5)** Controllern über USB und Bluetooth — bis zu **4 Controller gleichzeitig** in einer einzigen eigenständigen EXE.

## Funktionen

- **Integrierter Offline-Controllertreiber** — **ViGEmBus v1.22.0** ist in `DSHub.exe` eingebettet und wird beim ersten Start mit einer einzigen UAC-Abfrage offline installiert. Wird es übersprungen, fragt DS Hub beim nächsten Start erneut (oder jederzeit unter *Einstellungen*).
- **Hardwarebewusste Oberfläche** — Erkennt **DualShock 4 v1**, **DualShock 4 v2**, **DualSense** und **DualSense Edge** per USB oder Bluetooth und zeigt nur die Tabs und Einstellungen, die Hardware und Verbindung unterstützen.
- **Dynamische Multi-Controller-Leiste (4 Slots)** — Verbundene Controller mit Slot-Nummer, Modell, Verbindungsart, Live-Akku, Ladezustand und Lightbar-Farbe.
- **Virtuelle Controller-Emulation** — Wechsel zwischen **Xbox 360 (XInput)** und **DualShock 4** über ViGEmBus.
- **DualSense (PS5)** — Echtzeit-**Adaptive Trigger** (`Aus`, `Widerstand`, `Waffe`, `Vibration`, `Bogen`) mit getrennter L2/R2-Stärke, Spieler-LED-Anzahl & -Helligkeit, Mute-LED-Modi und Präzise/Klassische Haptik. *(Der DualSense-Tab erscheint automatisch, wenn ein DualSense / Edge verbunden ist.)*
- **Lightbar & 5-stufiger Akkumodus** — HSV-Farbwähler, letzte Farben, Helligkeit, LED aus und **automatische Akkufarben in 20-%-Stufen** (`81–100 %`, `61–80 %`, `41–60 %`, `21–40 %`, `0–20 %` plus Ladefarbe).
- **Touchpad-Maus** — 1-Finger-Tippen = Linksklick (Doppelklick möglich), 2-Finger-Tippen = Rechtsklick, einstellbare Empfindlichkeit.
- **Audio & Mikrofon**
  - Natives USB-Audio bei **DS4 v2** und **DualSense / Edge** (inkl. DualSense-Mikrofon, 3,5-mm-AUX-Mikrofon und Echo-/Rauschunterdrückung). DualSense-Audio und -Mikrofon funktionieren **nur über USB** (Windows-Bluetooth überträgt sie nicht); DS4 v1 hat kein USB-Audio.
  - **DS4-Bluetooth-Audio** zur 3,5-mm-Buchse über den kostenlosen **VB-CABLE**-Treiber (siehe unten). Das **DS4-Bluetooth-Mikrofon wird von Windows-Bluetooth-HID nicht unterstützt** — für das Mikrofon per USB verbinden.
  - *PC-Audio zurück*, *Windows-Soundeinstellungen* und die Audio-Automatik sind immer verfügbar, auch ohne Controller-Audio.
- **Profile & Live-Test** — 5 integrierte Profile (**Standard**, **FPS**, **Rennen**, **Story (PS)**, **Akkusparmodus**) plus eigene Profile (*Enter* speichert), getrennte Totzonen links/rechts und ein modellbewusster Live-Test für Sticks, Trigger, Tasten & Vibration.
- **5 Sprachen** — **English**, **Türkçe**, **Deutsch**, **Español**, **日本語**. Beim ersten Start wird die Windows-Anzeigesprache übernommen; jederzeit in den *Einstellungen* oder im Installer änderbar.
- **Verifizierte automatische Updates** — Prüft beim Start GitHub Releases und bietet ein 1-Klick-Update. Der Download wird vor dem Anwenden gegen den **SHA-256**-Wert des Releases geprüft; die App startet danach als normaler (nicht-Admin-)Benutzer neu und temporäre Dateien werden entfernt.
- **Robust & barrierearm** — Atomares Speichern der Einstellungen mit Sicherungskopie, Absturzprotokoll unter `%LOCALAPPDATA%\DS Hub\crash.log` (PC-Lautsprecher werden bei einem Absturz während Bluetooth-Audio wieder eingeschaltet), skalierbares Fenster mit scrollbaren Seiten bei kleinen Bildschirmen / hoher DPI, volle Tastaturbedienung und Screenreader-Namen für Schalter und Regler.
- **Einzeldatei & Infobereich** — Optionale 1-Klick-Installation nach `C:\DS Hub`, portabler Modus, Autostart und Steuerung über den Infobereich.

## Neu in v1.1

- **5-sprachige Oberfläche & Auto-Erkennung** — Vollständige Lokalisierung von App und Installer (`EN`, `TR`, `DE`, `ES`, `JA`) mit automatischer Erkennung der Windows-Anzeigesprache.
- **SHA-256-verifizierter Auto-Updater** — Prüft GitHub Releases beim Start und in den *Einstellungen*, verifiziert SHA-256 vor dem Anwenden, startet nach UAC ohne Adminrechte neu und bereinigt temporäre Dateien.
- **Sicherheit & Stabilität** — Gehärtete UAC-Pfade für Installer/Treiber/Updater, behobene WinMM- & HID-Overlapped-I/O-Races, stabilere Bluetooth-Audio-Steuerung, atomares Speichern der Einstellungen und Absturzwiederherstellung.
- **UI, Barrierefreiheit & Lizenz** — Scrollbare, skalierbare Fenster, tastaturbedienbarer HSV-Farbwähler & Regler, verbessertes Touchpad-Tippen, GPL-3.0 `LICENSE` + `THIRD_PARTY_NOTICES.md` sowie offizieller VB-CABLE-Link.

## Download & Installation

1. **`DSHub.exe`** vom [**neuesten Release**](https://github.com/motorhan/ds-hub/releases/latest) oder der [**offiziellen Website**](https://dshub.orhanunal.com.tr/) laden und optional die SHA-256-Prüfsumme vergleichen.
2. `DSHub.exe` starten — keine separate .NET-Runtime nötig.
3. **In `C:\DS Hub` installieren** (Desktop-/Startmenü-Verknüpfungen, optional Autostart) oder **Portabel starten** wählen.
4. Beim ersten Start installiert DS Hub den integrierten **ViGEmBus**-Treiber offline (eine UAC-Abfrage).
5. *(Optional, nur für DS4-Bluetooth-Audio)* In DS Hub auf **VB-CABLE laden** klicken. Die offizielle [VB-Audio-Seite](https://vb-audio.com/Cable/) öffnet sich; nach der Installation (ggf. Neustart) erkennt DS Hub den Treiber automatisch.

> **Warum ist VB-CABLE nicht enthalten?** VB-CABLE ist Donationware von VB-Audio Software; die Lizenz erlaubt keine Weitergabe innerhalb fremder Anwendungen. DS Hub verweist daher auf den offiziellen Download.

## Tastenkürzel & Parameter

| Kürzel / Parameter | Aktion |
| :--- | :--- |
| `Options + PS` (Controller) | Bluetooth-Controller sofort ausschalten / trennen |
| `DSHub.exe --portable` | Ohne Installationsdialog starten |
| `DSHub.exe --minimized` | Minimiert im Infobereich starten |
| `DSHub.exe --setup` | Installationsdialog öffnen |
| `DSHub.exe --uninstall` | DS Hub und Verknüpfungen entfernen (auch über *Windows-Einstellungen → Apps*) |

## Aus dem Quellcode bauen

Benötigt das **.NET 10 SDK** unter Windows x64:

```powershell
dotnet publish DS4Hub.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o publish
```

Die eigenständige EXE (mit integriertem Offline-**ViGEmBus**-Installer) liegt danach unter `publish/DSHub.exe`.

### Release veröffentlichen

1. `publish/DSHub.exe` an ein GitHub-Release anhängen (GitHub veröffentlicht den SHA-256-`digest`, den der In-App-Updater prüft). Optional zusätzlich `DSHub.exe.sha256` anhängen.
2. Für die Website die EXE nach `website/downloads/` kopieren und `website/update-sha.ps1` ausführen — das Skript schreibt `downloads/DSHub.exe.sha256` und aktualisiert die angezeigte Prüfsumme.

## Lizenz

DS Hub ist freie Software unter der **[GNU General Public License v3.0](../LICENSE)**. Drittanbieter-Komponenten und deren Lizenzen stehen in [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md).
