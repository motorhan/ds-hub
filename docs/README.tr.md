<div align="center">

# DS Hub

**Windows için PlayStation DualShock 4 & DualSense Denetleyici Yöneticisi**

[![Web Sitesi](https://img.shields.io/badge/Web%20Sitesi-dshub.orhanunal.com.tr-4F8CFF?style=flat-square)](https://dshub.orhanunal.com.tr/)
[![Sürüm](https://img.shields.io/github/v/release/motorhan/ds-hub?style=flat-square&color=4F8CFF)](https://github.com/motorhan/ds-hub/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6?style=flat-square)](https://github.com/motorhan/ds-hub/releases/latest)
[![.NET](https://img.shields.io/badge/.NET-10.0%20WPF-512BD4?style=flat-square)](https://dotnet.microsoft.com/)
[![Lisans](https://img.shields.io/badge/Lisans-GPL--3.0-blue?style=flat-square)](../LICENSE)

🌐 [**Resmi Web Sitesi**](https://dshub.orhanunal.com.tr/) · [English](../README.md) · **Türkçe** · [Deutsch](README.de.md) · [Español](README.es.md) · [日本語](README.ja.md)

</div>

---

## Genel Bakış

**DS Hub**, **PlayStation DualShock 4 (v1 / v2)** ve **DualSense / DualSense Edge (PS5)** kontrolcülerini USB ve Bluetooth üzerinden yöneten hafif ve modern bir Windows masaüstü uygulamasıdır. Tek bir bağımsız exe ile **aynı anda 4 kontrolcüye** kadar destekler.

## Özellikler

- **Dahili Çevrimdışı Kontrolcü Sürücüsü** — **ViGEmBus v1.22.0**, `DSHub.exe` içine gömülüdür ve ilk açılışta tek bir UAC onayıyla çevrimdışı kurulur. Atlarsanız sonraki açılışta tekrar sorulur (veya *Ayarlar*'dan istediğiniz zaman kurabilirsiniz).
- **Donanıma Duyarlı Arayüz** — **DualShock 4 v1**, **DualShock 4 v2**, **DualSense** ve **DualSense Edge**'i USB veya Bluetooth üzerinden algılar; yalnızca o donanım ve bağlantının desteklediği sekme ve ayarları gösterir.
- **Dinamik Çoklu Kontrolcü Çubuğu (4 yuva)** — Bağlı kontrolcüleri yuva numarası, model, bağlantı türü, canlı pil, şarj durumu ve ışık çubuğu rengiyle gösterir.
- **Sanal Kontrolcü Emülasyonu** — ViGEmBus ile **Xbox 360 (XInput)** ve **DualShock 4** sanal çıkışları arasında geçiş.
- **DualSense (PS5) Kontrolleri** — L2/R2 için bağımsız güçte gerçek zamanlı **Uyarlanabilir Tetikler** (`Kapalı`, `Direnç`, `Silah`, `Titreşim`, `Yay`), oyuncu LED sayısı & parlaklığı, susturma LED modları ve Hassas/Klasik haptik titreşim. *(DualSense sekmesi bir DualSense / Edge bağlandığında otomatik görünür.)*
- **Işık Çubuğu & 5 Kademeli Pil Modu** — HSV renk seçici, son renkler, parlaklık, LED kapatma ve **%20 adımlı otomatik pil renkleri** (`%81–100`, `%61–80`, `%41–60`, `%21–40`, `%0–20` ve şarj rengi).
- **Dokunmatik Fare** — Dokunmatik yüzeyi Windows faresi olarak kullanın: tek parmak dokunma = sol tık (çift tıklama destekli), iki parmak dokunma = sağ tık, ayarlanabilir hassasiyet.
- **Ses & Mikrofon**
  - **DS4 v2** ve **DualSense / Edge** üzerinde yerel USB ses (DualSense dahili mikrofonu, 3.5 mm AUX mikrofon ve Yankı/Gürültü engelleme dahil). DualSense ses ve mikrofonu **yalnızca USB** ile çalışır (Windows Bluetooth bunları taşımaz); DS4 v1'de USB ses yoktur.
  - Ücretsiz **VB-CABLE** sanal ses sürücüsüyle kontrolcünün 3.5 mm jakına **DS4 Bluetooth kablosuz ses** (aşağıya bakın). DS4 Bluetooth **mikrofonu Windows Bluetooth HID tarafından desteklenmez** — mikrofon için USB ile bağlayın.
  - *PC Sesine Dön*, *Windows Ses Ayarları* ve ses otomasyonu anahtarları, kontrolcü sesi olmasa bile her zaman kullanılabilir.
- **Profiller & Canlı Test** — 5 yerleşik profil (**Varsayılan**, **FPS**, **Yarış**, **Hikaye (PS)**, **Pil Tasarrufu**) ve kendi özel profilleriniz (*Enter* ile kaydedin), ayrı sol/sağ ölü bölge ve modele duyarlı canlı analog/tetik/tuş & titreşim testi.
- **5 Dil** — **English**, **Türkçe**, **Deutsch**, **Español**, **日本語**. İlk açılışta Windows görüntüleme dili otomatik seçilir; *Ayarlar*'dan veya kurulum penceresinden istediğiniz zaman değiştirin.
- **Doğrulamalı Otomatik Güncelleme** — Açılışta GitHub Releases'ı kontrol eder ve tek tıkla uygulama içi güncelleme sunar. İndirilen dosya uygulanmadan önce sürümün **SHA-256** özetiyle doğrulanır; güncellenen uygulama normal (yönetici olmayan) kullanıcıyla yeniden başlatılır ve geçici dosyalar temizlenir.
- **Sağlam & Erişilebilir** — Yedekli atomik ayar kaydı, `%LOCALAPPDATA%\DS Hub\crash.log` çökme günlüğü (Bluetooth ses sırasında çökme olursa PC hoparlörünün sesi geri açılır), küçük ekran / yüksek DPI'da kaydırılabilen yeniden boyutlandırılabilir pencere, tam klavye gezintisi ve anahtar/kaydırıcılar için ekran okuyucu adları.
- **Tek Dosya & Sistem Tepsisi** — İsteğe bağlı tek tıkla `C:\DS Hub` kurulumu, taşınabilir mod, Windows başlangıç seçeneği ve sistem tepsisi kontrolleri.

## v1.1 Yenilikleri

- **5 Dilli Arayüz & Otomatik Dil Algılama** — İlk açılışta Windows dilini tanıyan tam uygulama içi ve kurulum yerelleştirmesi (`EN`, `TR`, `DE`, `ES`, `JA`).
- **SHA-256 Doğrulamalı Otomatik Güncelleyici** — Açılışta ve *Ayarlar*'dan GitHub Releases kontrolü, uygulamadan önce SHA-256 doğrulaması, UAC sonrası yönetici olmayan yeniden başlatma ve geçici dosya temizliği.
- **Güvenlik & Kararlılık Sertleştirmesi** — Yükseltilmiş kurulum/sürücü/güncelleme yollarının güvenliği, WinMM ses & HID overlapped I/O yarış düzeltmeleri, Bluetooth ses/sessize alma kenar durumları, atomik ayar kaydı ve çökme koruması.
- **Arayüz, Erişilebilirlik & Lisans** — Kaydırılabilir/boyutlandırılabilir pencereler, klavye erişimli HSV renk seçici & kaydırıcılar, iyileştirilmiş dokunmatik tık algılama, GPL-3.0 `LICENSE` + `THIRD_PARTY_NOTICES.md` ve resmi VB-CABLE yönlendirmesi.

## İndirme & Kurulum

1. **`DSHub.exe`**'yi [**Son Sürüm**](https://github.com/motorhan/ds-hub/releases/latest) sayfasından veya [**Resmi Web Sitesi**](https://dshub.orhanunal.com.tr/)'nden indirin; isterseniz SHA-256 özetini sürüm / sitedeki değerle karşılaştırın.
2. `DSHub.exe`'yi çalıştırın — ayrıca .NET çalışma zamanı gerekmez.
3. **`C:\DS Hub`'a Kur** (Masaüstü / Başlat menüsü kısayolları, isteğe bağlı otomatik başlatma) veya **Kurmadan Aç** seçin.
4. İlk açılışta DS Hub dahili **ViGEmBus** sürücüsünü çevrimdışı kurar (tek UAC onayı).
5. *(İsteğe bağlı, yalnızca DS4 Bluetooth ses için)* DS Hub'da **VB-CABLE'ı İndir**'e tıklayın. Resmi [VB-Audio sayfası](https://vb-audio.com/Cable/) açılır; kurulumdan sonra (yeniden başlatma istenebilir) DS Hub sürücüyü otomatik algılar.

> **VB-CABLE neden gömülü değil?** VB-CABLE, VB-Audio Software'in bağış tabanlı (donationware) yazılımıdır ve lisansı üçüncü taraf uygulamaların içinde yeniden dağıtılmasına izin vermez; bu yüzden DS Hub resmi indirme sayfasına yönlendirir.

## Kısayollar & Komut Satırı

| Kısayol / Parametre | İşlev |
| :--- | :--- |
| `Options + PS` (kontrolcü) | Bluetooth kontrolcüyü anında kapatır / bağlantısını keser |
| `DSHub.exe --portable` | Kurulum penceresini göstermeden çalıştırır |
| `DSHub.exe --minimized` | Sistem tepsisinde küçültülmüş başlatır |
| `DSHub.exe --setup` | Kurulum penceresini açar |
| `DSHub.exe --uninstall` | DS Hub'ı ve kısayolları kaldırır (*Windows Ayarlar → Uygulamalar*'dan da yapılabilir) |

## Kaynaktan Derleme

Windows x64 üzerinde **.NET 10 SDK** gerekir:

```powershell
dotnet publish DS4Hub.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o publish
```

Dahili çevrimdışı **ViGEmBus** kurucusunu içeren bağımsız exe `publish/DSHub.exe` konumuna yazılır.

### Sürüm yayınlama

1. `publish/DSHub.exe`'yi GitHub sürümüne ekleyin (GitHub, uygulama içi güncelleyicinin doğruladığı SHA-256 `digest` değerini yayınlar). İsterseniz `DSHub.exe.sha256` dosyasını da ekleyin.
2. Web sitesi için exe'yi `website/downloads/` klasörüne kopyalayıp `website/update-sha.ps1`'i çalıştırın — `downloads/DSHub.exe.sha256` dosyasını yazar ve sitede gösterilen özeti günceller.

## Lisans

DS Hub, **[GNU Genel Kamu Lisansı v3.0](../LICENSE)** ile lisanslanmış özgür bir yazılımdır. Üçüncü taraf bileşenler ve lisansları [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md) dosyasında listelenmiştir.
