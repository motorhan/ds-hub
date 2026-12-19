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

**DS Hub**, **PlayStation DualShock 4 (v1 / v2)** ve **DualSense / DualSense Edge (PS5)** denetleyicilerini Windows üzerinde USB ve Bluetooth ile yönetmek için tasarlanmış, **dahili çevrimdışı sürücü paketlerine** sahip tek dosya modern bir masaüstü uygulamasıdır. Aynı anda **4 denetleyiciye kadar** destek sunar.

## Özellikler

- **Çevrimdışı Otomatik Sürücü Kurulumu** — Hem **ViGEmBus v1.22.0** hem de **VB-CABLE** sürücüleri `DSHub.exe` içine gömülüdür; ilk açılışta eksik sürücüler tek yönetici (UAC) onayıyla çevrimdışı otomatik kurulur.
- **Donanıma Duyarlı Dinamik Arayüz** — **DualShock 4 v1**, **DualShock 4 v2**, **DualSense** ve **DualSense Edge** modellerini ve USB/Bluetooth bağlantısını otomatik tanır; yalnızca ilgili kolun desteklediği sekme ve ayarları açar.
- **Dinamik Çoklu Kol Çubuğu (4 Kola Kadar)** — Kaydırma çubuğu olmayan sabit boyutlu pencerede yalnızca bağlı kontrolcüleri; model revizyonu, bağlantı türü, canlı pil durumu ve ışık çubuğu rengiyle gösterir.
- **Sanal Denetleyici Modları** — ViGEmBus altyapısıyla **Xbox 360 (XInput)** ve **DualShock 4** sanal çıkışları arasında anında geçiş yapın.
- **DualSense (PS5) Kontrolleri** — Bağımsız L2/R2 güç ayarlı **Uyarlanabilir Tetikler** (`Kapalı`, `Direnç`, `Silah`, `Titreşim`, `Yay`), Oyuncu LED sayısı & parlaklığı, Mute LED modları ve haptik titreşim modu seçimi. *(DualSense sekmesi yalnızca DualSense / Edge bağlıyken açılır.)*
- **Işık Çubuğu & %20'lik 5 Kademeli Pil Rengi** — Tam HSV renk paleti, son kullanılan renkler, parlaklık ayarı, LED kapatma ve **%20'lik dilimlerle otomatik pil rengi** (`%81–100`, `%61–80`, `%41–60`, `%21–40`, `%0–20` ve şarj göstergesi).
- **Dokunmatik Yüzey (Fare Modu)** — Touchpad'i Windows faresi olarak kullanın; tek dokunuş sol tık, çift dokunuş sağ tık ve ayarlanabilir hassasiyet.
- **Ses & Mikrofon Yönetimi** — **DS4 v2** ve **DualSense / Edge** üzerinde yerel USB ses kartı desteği (DualSense dahili mikrofon, 3.5mm AUX mikrofon, Yankı & Gürültü önleme DSP), ayrıca dahili **VB-CABLE** ile DS4 Bluetooth kablosuz ses çıkışı (Bluetooth ses menüsü sürücü kurulmadan kilitlidir; Bluetooth mikrofon için 3.5mm mikrofonlu kulaklık gerektirir).
- **Hızlı Kapatma Kısayolu** — Bluetooth ile bağlı kontrolcüyü anında kapatmak için **`Options + PS`** tuşlarına basın.
- **Profiller & Canlı Test** — Hazır (`Varsayılan`, `FPS`, `Yarış`) ve özel kullanıcı profilleri, ölü bölge (deadzone) ayarı ve modele uyumlu canlı analog/tetik/tuş & titreşim testi.
- **5 Dilde Arayüz & Kurulum** — Kurulum sırasında veya Ayarlar üzerinden **Türkçe**, **English**, **Deutsch**, **Español** ve **日本語** dilleri arasında anlık geçiş yapın.
- **Otomatik Güncelleme Kontrolü** — Açılışta GitHub Releases üzerinden son sürümü sessizce kontrol eder; yeni sürüm varsa kompakt pencereden tek tıkla günceller.
- **Tek Dosya & Sistem Tepsisi** — Ek .NET kurulumu gerektirmeyen tek dosya `DSHub.exe`, `C:\DS Hub` dizinine tek tıkla kurulum, taşınabilir mod (`--portable`), Windows başlangıcında çalışma, klavye odak desteği ve sistem tepsisi kısayolları.

## İndirme ve Kurulum

1. [**Son Sürüm**](https://github.com/motorhan/ds-hub/releases/latest) sayfasından veya [**Resmi Web Sitesinden**](https://dshub.orhanunal.com.tr/) **`DSHub.exe`** dosyasını indirin.
2. `DSHub.exe` dosyasını doğrudan çalıştırın — ek bir `.NET` kurulumu veya harici sürücü indirmesi gerekmez.
3. **Tek tıkla kurulum** (`C:\DS Hub` + Masaüstü/Başlat Menüsü kısayolları) veya **Kurmadan Aç (Taşınabilir)** seçeneğini seçin.
4. İlk açılışta DS Hub eksik sürücüleri otomatik algılar ve dahili **ViGEmBus** ile **VB-CABLE** sürücülerini tek UAC onayıyla çevrimdışı kurar.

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

Derlenen tek dosya (dahili çevrimdışı `ViGEmBus` ve `VB-CABLE` sürücü paketleriyle birlikte) `publish/DSHub.exe` konumunda oluşturulur.
