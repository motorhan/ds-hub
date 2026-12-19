<div align="center">

# DS Hub

**Gestor de mandos PlayStation DualShock 4 y DualSense para Windows**

[![Sitio web](https://img.shields.io/badge/Sitio%20web-dshub.orhanunal.com.tr-4F8CFF?style=flat-square)](https://dshub.orhanunal.com.tr/)
[![Versión](https://img.shields.io/github/v/release/motorhan/ds-hub?style=flat-square&color=4F8CFF)](https://github.com/motorhan/ds-hub/releases/latest)
[![Plataforma](https://img.shields.io/badge/Plataforma-Windows%2010%2F11%20x64-0078D6?style=flat-square)](https://github.com/motorhan/ds-hub/releases/latest)
[![.NET](https://img.shields.io/badge/.NET-10.0%20WPF-512BD4?style=flat-square)](https://dotnet.microsoft.com/)
[![Licencia](https://img.shields.io/badge/Licencia-GPL--3.0-blue?style=flat-square)](../LICENSE)

🌐 [**Sitio web oficial**](https://dshub.orhanunal.com.tr/) · [English](../README.md) · [Türkçe](README.tr.md) · [Deutsch](README.de.md) · **Español** · [日本語](README.ja.md)

</div>

---

## Descripción general

**DS Hub** es una aplicación de escritorio para Windows, ligera y moderna, que gestiona mandos **PlayStation DualShock 4 (v1 / v2)** y **DualSense / DualSense Edge (PS5)** por USB y Bluetooth — hasta **4 mandos a la vez** en un único ejecutable autónomo.

## Características

- **Controlador de mando integrado sin conexión** — **ViGEmBus v1.22.0** está incluido en `DSHub.exe` y se instala sin conexión con una sola solicitud UAC en el primer inicio. Si lo omites, DS Hub vuelve a preguntar en el siguiente inicio (o instálalo cuando quieras desde *Ajustes*).
- **Interfaz adaptada al hardware** — Detecta **DualShock 4 v1**, **DualShock 4 v2**, **DualSense** y **DualSense Edge** por USB o Bluetooth y muestra solo las pestañas y ajustes compatibles con ese hardware y conexión.
- **Barra dinámica multimando (4 ranuras)** — Muestra los mandos conectados con número de ranura, modelo, tipo de conexión, batería en vivo, estado de carga y color de la barra de luz.
- **Emulación de mando virtual** — Cambia entre salidas virtuales **Xbox 360 (XInput)** y **DualShock 4** mediante ViGEmBus.
- **Controles DualSense (PS5)** — **Gatillos adaptativos** en tiempo real (`Desactivado`, `Resistencia`, `Arma`, `Vibración`, `Arco`) con fuerza L2/R2 independiente, número y brillo de LED de jugador, modos del LED de silencio y háptica Precisa/Clásica. *(La pestaña DualSense aparece automáticamente al conectar un DualSense / Edge.)*
- **Barra de luz y modo de batería en 5 niveles** — Selector HSV, colores recientes, brillo, LED apagado y **colores automáticos de batería en pasos del 20 %** (`81–100 %`, `61–80 %`, `41–60 %`, `21–40 %`, `0–20 %` y color de carga).
- **Ratón con panel táctil** — Toque con 1 dedo = clic izquierdo (admite doble clic), toque con 2 dedos = clic derecho, sensibilidad ajustable.
- **Audio y micrófono**
  - Audio USB nativo en **DS4 v2** y **DualSense / Edge** (incluye micrófono integrado del DualSense, micrófono AUX de 3,5 mm y cancelación de eco/ruido). El audio y el micrófono del DualSense funcionan **solo por USB** (el Bluetooth de Windows no los transporta); el DS4 v1 no tiene audio USB.
  - **Audio inalámbrico Bluetooth del DS4** al conector de 3,5 mm mediante el controlador gratuito **VB-CABLE** (ver abajo). El **micrófono Bluetooth del DS4 no es compatible** con el HID Bluetooth de Windows — conéctalo por USB para usar el micrófono.
  - *Volver al audio del PC*, *Ajustes de sonido de Windows* y los interruptores de automatización de audio están siempre disponibles, incluso sin audio del mando.
- **Perfiles y prueba en vivo** — 5 perfiles integrados (**Predeterminado**, **FPS**, **Carreras**, **Historia (PS)**, **Ahorro de batería**) y tus perfiles propios (*Intro* para guardar), zonas muertas izquierda/derecha independientes y un probador en vivo de sticks, gatillos, botones y vibración según el modelo.
- **5 idiomas** — **English**, **Türkçe**, **Deutsch**, **Español**, **日本語**. En el primer inicio se usa el idioma de Windows; cámbialo cuando quieras en *Ajustes* o en el instalador.
- **Actualizaciones automáticas verificadas** — Comprueba GitHub Releases al iniciar y ofrece actualizar con 1 clic. La descarga se verifica con el **SHA-256** de la versión antes de aplicarse; la app se reinicia como usuario normal (sin administrador) y se eliminan los archivos temporales.
- **Robusta y accesible** — Guardado atómico de ajustes con copia de seguridad, registro de errores en `%LOCALAPPDATA%\DS Hub\crash.log` (si la app falla durante el audio Bluetooth se reactivan los altavoces del PC), ventana redimensionable con páginas desplazables en pantallas pequeñas / DPI alto, navegación completa por teclado y nombres para lectores de pantalla en interruptores y deslizadores.
- **Archivo único y bandeja del sistema** — Instalación opcional en 1 clic en `C:\DS Hub`, modo portátil, inicio con Windows y controles en la bandeja del sistema.

## Novedades de v1.1

- **Interfaz en 5 idiomas y detección automática** — Localización completa de la app y el instalador (`EN`, `TR`, `DE`, `ES`, `JA`) según el idioma de Windows al primer inicio.
- **Actualizador automático con verificación SHA-256** — Comprueba GitHub Releases al iniciar y desde *Ajustes*, verifica el SHA-256 antes de aplicar, reinicia sin privilegios elevados tras UAC y limpia archivos temporales.
- **Seguridad y estabilidad** — Rutas elevadas endurecidas para instalador/controlador/actualizador, corrección de condiciones de carrera en WinMM y HID overlapped I/O, mejoras en audio Bluetooth, guardado atómico y recuperación ante fallos.
- **Interfaz, accesibilidad y licencia** — Ventanas redimensionables con desplazamiento, selector HSV y deslizadores accesibles por teclado, mejora de toques en el panel táctil, `LICENSE` GPL-3.0 + `THIRD_PARTY_NOTICES.md` y enlace oficial a VB-CABLE.

## Descarga e instalación

1. Descarga **`DSHub.exe`** desde la [**última versión**](https://github.com/motorhan/ds-hub/releases/latest) o el [**sitio web oficial**](https://dshub.orhanunal.com.tr/) y, si quieres, compara su SHA-256 con el valor publicado.
2. Ejecuta `DSHub.exe` — no necesitas instalar .NET por separado.
3. Elige **Instalar en `C:\DS Hub`** (accesos directos en Escritorio / menú Inicio, inicio automático opcional) o **Modo portátil**.
4. En el primer inicio, DS Hub instala sin conexión el controlador **ViGEmBus** incluido (una solicitud UAC).
5. *(Opcional, solo para audio Bluetooth del DS4)* Pulsa **Obtener VB-CABLE** en DS Hub. Se abre la [página oficial de VB-Audio](https://vb-audio.com/Cable/); tras instalarlo (puede pedir reiniciar), DS Hub lo detecta automáticamente.

> **¿Por qué VB-CABLE no viene incluido?** VB-CABLE es donationware de VB-Audio Software y su licencia no permite redistribuirlo dentro de aplicaciones de terceros, por eso DS Hub enlaza a la descarga oficial.

## Atajos y parámetros

| Atajo / Parámetro | Acción |
| :--- | :--- |
| `Options + PS` (mando) | Apaga / desconecta al instante un mando Bluetooth |
| `DSHub.exe --portable` | Ejecuta sin mostrar el instalador |
| `DSHub.exe --minimized` | Inicia minimizado en la bandeja del sistema |
| `DSHub.exe --setup` | Abre el instalador |
| `DSHub.exe --uninstall` | Desinstala DS Hub y elimina los accesos directos (también desde *Configuración de Windows → Aplicaciones*) |

## Compilar desde el código fuente

Requiere el **SDK de .NET 10** en Windows x64:

```powershell
dotnet publish DS4Hub.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o publish
```

El ejecutable autónomo (con el instalador de **ViGEmBus** incluido) se genera en `publish/DSHub.exe`.

### Publicar una versión

1. Adjunta `publish/DSHub.exe` a una release de GitHub (GitHub publica el `digest` SHA-256 que verifica el actualizador integrado). Opcionalmente adjunta también `DSHub.exe.sha256`.
2. Para el sitio web, copia el exe a `website/downloads/` y ejecuta `website/update-sha.ps1`: escribe `downloads/DSHub.exe.sha256` y actualiza el resumen mostrado en el sitio.

## Licencia

DS Hub es software libre bajo la **[Licencia Pública General de GNU v3.0](../LICENSE)**. Los componentes de terceros y sus licencias se indican en [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md).
