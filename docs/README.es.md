<div align="center">

# DS Hub

**Gestor de mandos PlayStation DualShock 4 y DualSense para Windows**

[![Sitio web](https://img.shields.io/badge/Sitio%20web-dshub.orhanunal.com.tr-4F8CFF?style=flat-square)](https://dshub.orhanunal.com.tr/)
[![Versión](https://img.shields.io/github/v/release/motorhan/ds-hub?style=flat-square&color=4F8CFF)](https://github.com/motorhan/ds-hub/releases/latest)
[![Plataforma](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6?style=flat-square)](https://github.com/motorhan/ds-hub/releases/latest)
[![.NET](https://img.shields.io/badge/.NET-10.0%20WPF-512BD4?style=flat-square)](https://dotnet.microsoft.com/)

🌐 [**Sitio web oficial**](https://dshub.orhanunal.com.tr/) · [English](../README.md) · [Türkçe](README.tr.md) · [Deutsch](README.de.md) · **Español** · [日本語](README.ja.md)

</div>

---

## Descripción general

**DS Hub** es una aplicación de escritorio ligera y moderna para Windows diseñada para gestionar mandos **PlayStation DualShock 4 (PS4)** y **DualSense / DualSense Edge (PS5)** por USB y Bluetooth, con soporte para hasta **4 mandos simultáneos** en un único ejecutable independiente.

## Características

- **Soporte multimando (Hasta 4 ranuras)** — Conecta mandos DualShock 4 (v1/v2), DualSense y DualSense Edge por USB o Bluetooth con monitorización en tiempo real de batería, carga y latencia.
- **Emulación de mando virtual** — Cambia al instante entre salida virtual **Xbox 360 (XInput)** y **DualShock 4** mediante ViGEmBus.
- **Controles DualSense (PS5)** — **Gatillos adaptativos** en tiempo real (`Desactivado`, `Resistencia`, `Arma`, `Vibración`, `Arco`) con intensidad independiente para L2/R2, LEDs de jugador, LED de silencio y modos de vibración.
- **Personalización de la barra de luz** — Selector de color HSV completo, colores recientes, brillo, apagado de LED y modo automático según nivel de batería.
- **Panel táctil como ratón** — Usa el touchpad como ratón en Windows con toque simple (clic izquierdo), doble toque (clic derecho) y sensibilidad ajustable.
- **Audio y micrófono** — Enrutamiento de auriculares 3.5 mm AUX y altavoz interno, audio inalámbrico Bluetooth para DS4 mediante el **controlador virtual VB-CABLE integrado sin conexión** (instalación en 1 clic; el menú de audio permanece bloqueado hasta instalarlo), ganancia/silencio de micrófono, cancelación de eco y ruido, medidor VU en vivo y cambio rápido de dispositivo predeterminado en Windows. *(El micrófono Bluetooth requiere auriculares de 3.5 mm con micrófono.)*
- **Atajo de apagado rápido** — Pulsa **`Options + PS`** en un mando Bluetooth para apagarlo inmediatamente.
- **Perfiles y probador en vivo** — Perfiles integrados (`Predeterminado`, `FPS`, `Carreras`) y personalizados, ajuste radial de zona muerta y probador en tiempo real de joysticks, gatillos, botones y vibración.
- **Archivo único y bandeja del sistema** — Ejecutable independiente `DSHub.exe` sin necesidad de instalar .NET, instalación en 1 clic en `C:\DS Hub`, modo portátil (`--portable`), inicio con Windows y menú en la bandeja del sistema.

## Descarga e instalación

1. Descarga **`DSHub.exe`** desde la [**última versión**](https://github.com/motorhan/ds-hub/releases/latest).
2. Ejecuta `DSHub.exe` directamente — no requiere instalar el entorno de ejecución de `.NET`.
3. Elige **Instalación en 1 clic** (`C:\DS Hub` + accesos directos) o **Modo portátil**.
4. *(Para salida de mando virtual)* Instala [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases) si aún no lo tienes instalado.
5. *(Para funciones de audio y micrófono)* Abre la pestaña de **Audio y micrófono** e instala el controlador VB-CABLE incluido en un clic sin conexión.

## Atajos y parámetros CLI

| Atajo / Parámetro | Acción |
| :--- | :--- |
| `Options + PS` (Mando) | Apaga / desconecta al instante el mando Bluetooth |
| `DSHub.exe --portable` | Ejecuta sin mostrar el asistente de instalación |
| `DSHub.exe --minimized` | Inicia minimizado en la bandeja del sistema |
| `DSHub.exe --setup` | Abre la ventana de instalación |
| `DSHub.exe --uninstall` | Desinstala DS Hub y elimina sus accesos directos |

## Compilar desde el código fuente

Requiere **.NET 10 SDK** en Windows x64:

```powershell
dotnet publish DS4Hub.csproj -c Release -r win-x64 --self-contained true `
  -p:RestoreConfigFile=NuGet\NuGet.Config `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o publish
```
