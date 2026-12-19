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

**DS Hub** es una aplicación de escritorio ligera y moderna para Windows diseñada para gestionar mandos **PlayStation DualShock 4 (v1 / v2)** y **DualSense / DualSense Edge (PS5)** por USB y Bluetooth, con soporte para hasta **4 mandos simultáneos** y **controladores sin conexión integrados** en un único ejecutable independiente.

## Características

- **Instalación automática de controladores sin conexión** — Tanto **ViGEmBus v1.22.0** como **VB-CABLE** vienen integrados dentro de `DSHub.exe` y se instalan automáticamente sin internet en el primer inicio con un solo aviso UAC.
- **Interfaz adaptativa según el hardware** — Detecta **DualShock 4 v1**, **DualShock 4 v2**, **DualSense** y **DualSense Edge** por USB o Bluetooth, mostrando solo las pestañas y ajustes compatibles con cada mando y conexión.
- **Barra multimando dinámica (Hasta 4 ranuras)** — Muestra únicamente los mandos conectados (revisión, USB/BT, batería y color de la barra de luz) en una ventana de tamaño fijo sin barras de desplazamiento.
- **Emulación de mando virtual** — Cambia al instante entre salida virtual **Xbox 360 (XInput)** y **DualShock 4** mediante ViGEmBus.
- **Controles DualSense (PS5)** — **Gatillos adaptativos** en tiempo real (`Desactivado`, `Resistencia`, `Arma`, `Vibración`, `Arco`) con intensidad independiente para L2/R2, LEDs de jugador, LED de silencio y modos de vibración. *(La pestaña DualSense aparece automáticamente al conectar un DualSense / Edge.)*
- **Barra de luz y modo batería en 5 niveles (20 %)** — Selector de color HSV completo, colores recientes, brillo, apagado de LED y **colores automáticos por tramos del 20 %** (`81–100 %`, `61–80 %`, `41–60 %`, `21–40 %`, `0–20 %` e indicador de carga).
- **Panel táctil como ratón** — Usa el touchpad como ratón en Windows con toque simple (clic izquierdo), doble toque (clic derecho) y sensibilidad ajustable.
- **Audio y micrófono** — Audio USB nativo en **DS4 v2** y **DualSense / Edge** (incluye micrófono integrado DualSense, micrófono 3.5 mm AUX y cancelación de eco/ruido DSP), además de audio inalámbrico Bluetooth para DS4 con el controlador integrado **VB-CABLE**. *(El micrófono Bluetooth requiere auriculares de 3.5 mm con micrófono.)*
- **Atajo de apagado rápido** — Pulsa **`Options + PS`** en un mando Bluetooth para apagarlo inmediatamente.
- **Perfiles y probador en vivo** — Perfiles integrados (`Predeterminado`, `FPS`, `Carreras`) y personalizados, ajuste radial de zona muerta y probador en vivo de botones y vibración adaptado a cada modelo.
- **Interfaz e instalador en 5 idiomas** — Elige entre **English**, **Türkçe**, **Deutsch**, **Español** y **日本語** al instalar o cámbialo al instante en Ajustes.
- **Comprobación automática de actualizaciones** — Verifica GitHub Releases al iniciar y muestra una ventana compacta para actualizar en 1 clic si hay una versión más reciente.
- **Archivo único y bandeja del sistema** — Ejecutable independiente `DSHub.exe` sin necesidad de instalar .NET, instalación en 1 clic en `C:\DS Hub`, modo portátil (`--portable`), inicio con Windows, indicadores de foco de teclado y menú en la bandeja del sistema.

## Descarga e instalación

1. Descarga **`DSHub.exe`** desde la [**última versión**](https://github.com/motorhan/ds-hub/releases/latest) o el [**sitio web oficial**](https://dshub.orhanunal.com.tr/).
2. Ejecuta `DSHub.exe` directamente — no requiere instalar `.NET` ni descargar controladores manualmente.
3. Elige **Instalación en 1 clic** (`C:\DS Hub` + accesos directos) o **Modo portátil**.
4. En el primer inicio, DS Hub detecta automáticamente los controladores faltantes e instala **ViGEmBus** y **VB-CABLE** sin conexión en un solo paso UAC.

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
