# Third-Party Notices

DS Hub is licensed under the GNU General Public License v3.0 (see [LICENSE](LICENSE)).
It uses or interoperates with the following third-party components.

## Redistributed with DS Hub

### ViGEmBus (v1.22.0) — `Assets/ViGEmBus_Setup.exe`

- Virtual gamepad emulation bus driver by **Nefarius Software Solutions e.U.**
- Project: <https://github.com/nefarius/ViGEmBus>
- License: **BSD 3-Clause License** — see <https://github.com/nefarius/ViGEmBus/blob/master/LICENSE>
- The unmodified official signed installer is embedded in `DSHub.exe` and installed on the user's request.

### Nefarius.ViGEm.Client — `Libs/Nefarius.ViGEm.Client.dll`

- .NET client library for ViGEmBus by **Nefarius Software Solutions e.U.**
- Project: <https://github.com/nefarius/ViGEm.NET>
- License: **MIT License** — see <https://github.com/nefarius/ViGEm.NET/blob/master/LICENSE>

### Inter & JetBrains Mono fonts — `website/fonts/`

- Inter by Rasmus Andersson — <https://rsms.me/inter/>
- JetBrains Mono by JetBrains — <https://www.jetbrains.com/lp/mono/>
- License: **SIL Open Font License 1.1** — <https://openfontlicense.org/>
- Self-hosted on the website (latin and latin-ext subsets) instead of loading them from Google Fonts.

## Not redistributed (downloaded by the user)

### VB-CABLE Virtual Audio Device

- By **VB-Audio Software** (Vincent Burel) — <https://vb-audio.com/Cable/>
- License: donationware; redistribution inside third-party software requires permission from VB-Audio.
- DS Hub does **not** bundle VB-CABLE. It only opens the official download page and detects the driver
  after the user has installed it. VB-CABLE is only needed for DS4 Bluetooth wireless audio.

## Trademarks

PlayStation, DualShock and DualSense are trademarks of Sony Interactive Entertainment Inc.
Xbox is a trademark of Microsoft Corporation. DS Hub is an independent project and is not
affiliated with or endorsed by Sony or Microsoft.
