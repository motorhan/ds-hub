<div align="center">

# DS Hub

**Windows için PlayStation DualShock 4 & DualSense Denetleyici Yöneticisi**

[![Web Sitesi](https://img.shields.io/badge/Web%20Sitesi-dshub.orhanunal.com.tr-4F8CFF?style=flat-square)](https://dshub.orhanunal.com.tr/)
[![Sürüm](https://img.shields.io/github/v/release/motorhan/ds-hub?style=flat-square&color=4F8CFF)](https://github.com/motorhan/ds-hub/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6?style=flat-square)](https://github.com/motorhan/ds-hub/releases/latest)
[![.NET](https://img.shields.io/badge/.NET-10.0%20WPF-512BD4?style=flat-square)](https://dotnet.microsoft.com/)

🌐 [**Resmi Web Sitesi**](https://dshub.orhanunal.com.tr/) · [English](../README.md) · **Türkçe** · [Deutsch](README.de.md) · [Español](README.es.md) · [日本語](README.ja.md)

</div>

---

## Genel Bakış

**DS Hub**, **PlayStation DualShock 4 (PS4)** ve **DualSense / DualSense Edge (PS5)** denetleyicilerini Windows üzerinde USB ve Bluetooth ile yönetmek için tasarlanmış, tek dosya halinde çalışan modern bir masaüstü uygulamasıdır. Aynı anda **4 denetleyiciye kadar** destek sunar.

## Özellikler

- **Çoklu Denetleyici Desteği (4 Slota Kadar)** — DualShock 4 (v1/v2), DualSense ve DualSense Edge kollarını USB veya Bluetooth ile bağlayın; pil yüzdesi, şarj durumu ve gecikme bilgilerini canlı izleyin.
- **Sanal Denetleyici Modları** — ViGEmBus altyapısıyla **Xbox 360 (XInput)** ve **DualShock 4** sanal çıkışları arasında anında geçiş yapın.
- **DualSense (PS5) Kontrolleri** — Bağımsız L2/R2 güç ayarlı **Uyarlanabilir Tetikler** (`Kapalı`, `Direnç`, `Silah`, `Titreşim`, `Yay`), Oyuncu LED sayısı & parlaklığı, Mute LED modları ve titreşim modu seçimi.
- **Işık Çubuğu Özelleştirme** — Tam HSV renk paleti, son kullanılan renkler, parlaklık ayarı, LED kapatma ve pil durumuna göre otomatik renk modu.
- **Dokunmatik Yüzey (Fare Modu)** — Touchpad'i Windows faresi olarak kullanın; tek dokunuş sol tık, çift dokunuş sağ tık ve ayarlanabilir hassasiyet.
- **Ses & Mikrofon Yönetimi** — 3.5mm AUX kulaklık ve dahili hoparlör yönlendirmesi, `DSHub.exe` içine gömülü **çevrimdışı VB-CABLE sanal ses sürücüsü** ile DS4 Bluetooth kablosuz ses (tek tıkla kurulum; sürücü kurulmadan ses menüsü kilitlidir), mikrofon kazancı/susturma, yankı ve gürültü önleme, canlı seviye göstergesi ve hızlı Windows varsayılan cihaz geçişi. *(Bluetooth mikrofon için 3.5mm mikrofonlu kulaklık gerektirir.)*
- **Hızlı Kapatma Kısayolu** — Bluetooth ile bağlı kontrolcüyü anında kapatmak için **`Options + PS`** tuşlarına basın.
- **Profiller & Canlı Test** — Hazır (`Varsayılan`, `FPS`, `Yarış`) ve özel kullanıcı profilleri, ölü bölge (deadzone) ayarı, canlı analog/tetik/tuş ve motor titreşim testi.
- **Tek Dosya & Sistem Tepsisi** — Ek .NET kurulumu gerektirmeyen tek dosya `DSHub.exe`, `C:\DS Hub` dizinine tek tıkla kurulum, taşınabilir mod (`--portable`), Windows başlangıcında çalışma ve sistem tepsisi kısayolları.

## İndirme ve Kurulum

1. [**Son Sürüm**](https://github.com/motorhan/ds-hub/releases/latest) sayfasından **`DSHub.exe`** dosyasını indirin.
2. `DSHub.exe` dosyasını doğrudan çalıştırın — ek bir `.NET` kurulumu gerekmez.
3. **Tek tıkla kurulum** (`C:\DS Hub` + Masaüstü/Başlat Menüsü kısayolları) veya **Taşınabilir Çalıştır** seçeneğini seçin.
4. *(Sanal denetleyici çıkışı için)* Bilgisayarınızda kurulu değilse [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases) sürücüsünü kurun.
5. *(Ses & Mikrofon özellikleri için)* **Ses & Mikrofon** sekmesini açıp **Ses Sürücüsünü Kur** düğmesiyle dahili VB-CABLE sürücüsünü tek tıkla çevrimdışı kurun.

## Kısayollar ve Komut Satırı Parametreleri

| Kısayol / Parametre | İşlev |
| :--- | :--- |
| `Options + PS` (Kontrolcü) | Bluetooth ile bağlı kontrolcüyü anında kapatır |
| `DSHub.exe --portable` | Kurulum ekranını göstermeden taşınabilir olarak başlatır |
| `DSHub.exe --minimized` | Sistem tepsisinde küçültülmüş başlatır |
| `DSHub.exe --setup` | Kurulum penceresini açar |
| `DSHub.exe --uninstall` | DS Hub'ı ve kısayollarını kaldırır |

## Kaynaktan Derleme

Windows x64 üzerinde **.NET 10 SDK** gerektirir:

```powershell
dotnet publish DS4Hub.csproj -c Release -r win-x64 --self-contained true `
  -p:RestoreConfigFile=NuGet\NuGet.Config `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o publish
```

Derlenen tek dosya `publish/DSHub.exe` konumunda oluşturulur.
