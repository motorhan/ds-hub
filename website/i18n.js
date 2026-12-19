(() => {
  'use strict';

  const SUPPORTED = ['en', 'tr', 'de', 'es', 'ja'];

  const TRANSLATIONS = {
    en: {
      meta: {
        title: 'DS Hub — PlayStation Controller Manager for Windows',
        description: 'Manage DualShock 4 and DualSense (PS5 / Edge) controllers on Windows: up to 4 controllers, adaptive triggers, Bluetooth 3.5 mm AUX audio, profiles, and live tester.'
      },
      a11y: {
        menu: 'Menu',
        slots: 'Controller slots',
        sections: 'DS Hub sections',
        colorPresets: 'Color presets',
        colors: { blue: 'Blue', red: 'Red', green: 'Green', purple: 'Purple', orange: 'Orange' },
        face: { cross: 'Cross', circle: 'Circle', square: 'Square', triangle: 'Triangle' },
        stickPad: 'Left stick test area. Use the arrow keys to move the stick.',
        downloadCard: 'Download',
        copyFailedStatus: 'Could not copy automatically. The checksum is selected, press Ctrl+C.',
        skip: 'Skip to main content',
        home: 'DS Hub home',
        nav: 'Main navigation',
        langLabel: 'Select language',
        toLight: 'Switch to light theme',
        toDark: 'Switch to dark theme',
        themeLightOn: 'Light theme enabled.',
        themeDarkOn: 'Dark theme enabled.',
        batteryAria: 'Battery level {n} percent',
        copiedStatus: 'SHA-256 checksum copied to clipboard.',
        driftStatus: 'Slight stick drift simulated.',
        langChanged: 'Language switched to English.'
      },
      nav: {
        preview: 'Preview',
        features: 'Features',
        install: 'Install',
        download: 'Download'
      },
      hero: {
        eyebrow: 'Windows 10 / 11 · Free & Open Source',
        titleLine1: 'Your PlayStation controller,',
        titleLine2: 'reimagined for Windows.',
        desc: 'Manage DualShock 4 and DualSense controllers over USB or Bluetooth from one clean window. Up to 4 controllers, DualSense adaptive triggers, wireless 3.5\u00a0mm AUX audio for DualShock 4, and zero setup clutter.',
        downloadBtn: 'Download DS Hub',
        githubBtn: 'View on GitHub'
      },
      wb: {
        eyebrow: 'Interactive Preview',
        title: 'Try the interface before downloading',
        note: 'Switch between controller slots — tabs and audio controls adapt dynamically to the connected model (DualSense / DualShock 4).',
        stop: 'Stop',
        start: 'Start',
        pausedSub: 'Controller service paused',
        outXboxSub: 'Virtual Xbox 360 (XInput) output active',
        outDs4Sub: 'Virtual DualShock 4 (DS4) output active',
        audioUsbSub: 'Native USB audio ready',
        audioBtSub: 'Bluetooth SBC AUX ready',
        slotPrefix: 'Pad',
        tabs: {
          control: 'Control',
          audio: 'Audio & Mic',
          dualsense: 'DualSense (PS5)',
          test: 'Analog & Test',
          settings: 'Settings'
        },
        modeTitle: 'Virtual Controller Mode',
        xboxDesc: 'Full compatibility with all PC games',
        ds4Desc: 'PlayStation button prompts and native support',
        profilesTitle: 'Profiles',
        profiles: {
          default: { name: 'Default', summary: 'Balanced everyday setup · Deadzone 8% · Rumble 100%' },
          fps: { name: 'FPS', summary: 'Low deadzone, no rumble · Deadzone 3% · Rumble 0%' },
          racing: { name: 'Racing', summary: 'Precise steering & pedal resistance · Deadzone 4% · Rumble 100%' },
          story: { name: 'Story (PS)', summary: 'DS4 mode, rich haptics & triggers · Deadzone 8% · Rumble 100%' },
          eco: { name: 'Battery Saver', summary: 'Dim battery LED, rumble off · Deadzone 8% · Rumble 0%' }
        },
        lightbarTitle: 'Lightbar',
        ledOff: 'LED Off',
        ledOffLabel: 'Off',
        batteryTag: 'Battery',
        hue: 'Hue',
        brightness: 'Brightness',
        batteryAuto: 'Auto color by battery (20% steps)',
        touchpadTitle: 'Touchpad',
        touchpadHint: 'Single: Left click · Double: Right click',
        tpMouse: 'Use as mouse',
        tpTap: 'Tap to click',
        sensitivity: 'Sensitivity',
        audioBannerDs5Usb: 'DualSense USB — Native Windows USB audio, built-in mic, and hardware DSP active.',
        audioBannerEdgeUsb: 'DualSense Edge USB — Native Windows USB audio, built-in mic, and hardware DSP active.',
        audioBannerDs4Bt: 'DualShock 4 v2 Bluetooth — Wireless SBC 3.5 mm AUX audio stream active.',
        audioBannerDs4Usb: 'DualShock 4 v2 USB — Native Windows USB 3.5 mm AUX and headset mic active.',
        auxOutTitle: 'Audio Output (AUX)',
        auxConnected: 'AUX Connected',
        auxVol: 'AUX Headphone',
        spkVol: 'Internal Speaker',
        outPathLabel: 'Output Routing',
        outAuto: 'Auto',
        outAux: '3.5 mm AUX',
        outSpeaker: 'Speaker',
        btAudioTitle: 'Bluetooth Wireless Audio',
        btAudioDesc: 'Streams Windows audio to the DS4 3.5 mm jack over Bluetooth',
        micTitle: 'Microphone',
        micSubDs5: 'Built-in mic array & 3.5 mm AUX Mic',
        micSubDs4Bt: '3.5 mm Headset Mic (Bluetooth)',
        micSubDs4Usb: '3.5 mm TRRS Headset Mic',
        pause: 'Pause',
        resume: 'Resume',
        mute: 'Mute',
        unmute: 'Unmute',
        micLevel: 'Mic Level',
        micGain: 'Mic Gain',
        micSrcLabel: 'Mic Source',
        micAuto: 'Auto',
        micBuiltIn: 'Built-in',
        micAux: 'AUX Mic',
        echoCancel: 'Echo Cancel',
        noiseCancel: 'Noise Cancel',
        btMicTitle: 'Bluetooth Microphone',
        btMicBadge: 'Not supported',
        btMicDesc: 'Windows Bluetooth HID cannot carry DS4 microphone audio. Connect the controller via USB to use the mic.',
        triggersTitle: 'Adaptive Triggers (L2 / R2)',
        strengthBadge: 'Strength {n}%',
        triggerModes: {
          Off: 'Off',
          Resistance: 'Resistance',
          Weapon: 'Weapon',
          Vibration: 'Vibration',
          Bow: 'Bow'
        },
        triggerDesc: {
          Off: 'Off: trigger moves freely with no added resistance',
          Resistance: 'Resistance: steady counter-force across trigger travel',
          Weapon: 'Weapon: crisp break wall followed by trigger release',
          Vibration: 'Vibration: rhythmic tactile feedback while pulling',
          Bow: 'Bow: elastic rising tension toward full draw'
        },
        resistanceReadout: 'Force: {n}%',
        pullTrigger: 'Pull Trigger',
        triggerStrength: 'Trigger Strength',
        pledTitle: 'Player & Mute LED',
        hapticTitle: 'Haptic Rumble',
        hapticAccurate: 'Accurate (Recommended)',
        hapticAccurateDesc: 'Deep, natural haptic feedback for DualSense actuators',
        hapticLegacy: 'Legacy (Sharp)',
        hapticLegacyDesc: 'Firm, classic DS4-style vibration response',
        stickTitle: 'Left Stick & Deadzone',
        driftBtn: 'Simulate Drift',
        centerBtn: 'Center',
        deadzone: 'Deadzone',
        btnTestTitle: 'Trigger & Button Test',
        btnTestHint: 'Every pressed button lights up live. Click chips below to test.',
        btShortcutLabel: 'Bluetooth Shortcut',
        btShortcutDesc: 'Powers off controller immediately',
        appBehaviorTitle: 'App Behavior',
        minToTray: 'Minimize to system tray on close',
        minToTrayDesc: 'Keeps running quietly in the background when closed',
        startMin: 'Start minimized in system tray',
        startMinDesc: 'Launches silently in the background without showing a window',
        runStartup: 'Launch at Windows startup',
        runStartupDesc: 'Starts DS Hub automatically when Windows boots',
        audioAutoTitle: 'Audio Quick Switch & Automation',
        autoUsb: 'Switch to controller audio on USB connect',
        autoUsbDesc: 'Updates the default Windows audio device when plugged in',
        autoAux: 'Switch output when 3.5 mm AUX is plugged in',
        autoAuxDesc: 'Routes audio automatically when headphones connect',
        autoRestore: 'Restore PC audio on disconnect',
        autoRestoreDesc: 'Switches back to your previous speakers when unplugged'
      },
      features: {
        eyebrow: 'Features',
        title: 'Everything you need, nothing in the way',
        lead: 'DS Hub brings the full capabilities of PlayStation hardware directly to Windows without heavy background bloat.',
        cards: [
          {
            title: 'Up to 4 Controllers at Once',
            desc: 'DualShock 4 (v1/v2), DualSense, DualSense Edge, and Sony Wireless Adaptor. Only connected controllers appear dynamically, each with independent settings.'
          },
          {
            title: 'Bluetooth 3.5 mm AUX Audio',
            desc: 'Built-in SBC encoder streams Windows audio to the DS4 headphone jack over Bluetooth. Native USB audio works out of the box; Bluetooth audio uses the free VB-CABLE driver from its official site.'
          },
          {
            title: 'DualSense Adaptive Triggers',
            desc: 'Resistance, Weapon, Vibration, and Bow modes for L2 and R2. Configure 5-dot player LEDs, Mute LED, and Accurate/Legacy haptics in real time.'
          },
          {
            title: 'Xbox 360 & Native DS4 Output',
            desc: 'Switch between XInput (Xbox 360) and native DualShock 4 virtual modes in one click for seamless compatibility across classic and modern PC games.'
          },
          {
            title: 'Touchpad Mouse & Profiles',
            desc: 'Turn the touchpad into a Windows mouse with single/double-tap click. Switch effortlessly between FPS, Racing, Story (PS), and Battery Saver profiles.'
          },
          {
            title: 'Audio Automation & System Tray',
            desc: 'Automatically switches Windows audio when USB or 3.5 mm headphones connect, and restores your PC speakers the moment the controller disconnects.'
          }
        ]
      },
      install: {
        eyebrow: 'Setup',
        title: 'Ready to play in two steps',
        lead: 'Install DS Hub or run it directly without installing.',
        step1Title: 'Run DSHub.exe',
        step1Desc: 'The setup window appears on first launch. Choose to install with desktop and startup shortcuts, or pick <strong>Run Portable</strong> to launch right away.',
        step2Title: 'Allow the driver and connect your controller',
        step2Desc: 'On first launch DS Hub installs the bundled <strong>ViGEmBus</strong> controller driver offline (one Windows UAC prompt). Then plug in over USB or pair via Bluetooth. For DualShock 4 Bluetooth 3.5\u00a0mm AUX audio, click <strong>Get VB-CABLE</strong> under <strong>Audio &amp; Mic</strong>; DS Hub detects it automatically after installation.',
        cardEyebrow: 'Windows',
        shaTitle: 'SHA-256 Verification',
        copy: 'Copy',
        copied: 'Copied',
        copyFailed: 'Copy failed',
        downloadExe: 'Download DSHub.exe'
      },
      footer: {
        tagline: 'PlayStation Controller Manager for Windows',
        download: 'Download'
      }
    },

    tr: {
      meta: {
        title: 'DS Hub — Windows için PlayStation Kontrolcü Yöneticisi',
        description: 'DualShock 4 ve DualSense (PS5 / Edge) kontrolcülerini Windows’ta yönetin: 4 kontrolcü, uyarlanabilir tetikler, Bluetooth 3.5 mm AUX ses akışı, profiller ve canlı test.'
      },
      a11y: {
        menu: 'Menü',
        slots: 'Kontrolcü yuvaları',
        sections: 'DS Hub bölümleri',
        colorPresets: 'Hazır renkler',
        colors: { blue: 'Mavi', red: 'Kırmızı', green: 'Yeşil', purple: 'Mor', orange: 'Turuncu' },
        face: { cross: 'Çarpı', circle: 'Daire', square: 'Kare', triangle: 'Üçgen' },
        stickPad: 'Sol analog test alanı. Analogu hareket ettirmek için ok tuşlarını kullanın.',
        downloadCard: 'İndir',
        copyFailedStatus: 'Otomatik kopyalanamadı. Özet seçildi, Ctrl+C ile kopyalayın.',
        skip: 'Ana içeriğe geç',
        home: 'DS Hub ana sayfa',
        nav: 'Ana gezinme',
        langLabel: 'Dil seçin',
        toLight: 'Açık temaya geç',
        toDark: 'Koyu temaya geç',
        themeLightOn: 'Açık tema etkinleştirildi.',
        themeDarkOn: 'Koyu tema etkinleştirildi.',
        batteryAria: 'Pil seviyesi yüzde {n}',
        copiedStatus: 'SHA-256 doğrulama özeti panoya kopyalandı.',
        driftStatus: 'Hafif analog sapması simüle edildi.',
        langChanged: 'Dil Türkçe olarak değiştirildi.'
      },
      nav: {
        preview: 'Önizleme',
        features: 'Özellikler',
        install: 'Kurulum',
        download: 'İndir'
      },
      hero: {
        eyebrow: 'Windows 10 / 11 · Ücretsiz & Açık Kaynak',
        titleLine1: 'PlayStation kontrolcünüz,',
        titleLine2: 'Windows için yeniden tasarlandı.',
        desc: 'DualShock 4 ve DualSense kontrolcülerini USB ya da Bluetooth üzerinden tek pencereden yönetin. 4 kontrolcü desteği, DualSense uyarlanabilir tetikleri, DualShock 4 için kablosuz 3.5\u00a0mm AUX ses ve sıfır kurulum karmaşası.',
        downloadBtn: 'DS Hub’ı İndir',
        githubBtn: 'GitHub’da İncele'
      },
      wb: {
        eyebrow: 'Etkileşimli Önizleme',
        title: 'İndirmeden önce arayüzü deneyin',
        note: 'Kontrolcü slotları arasında geçin; sekmeler ve ses seçenekleri bağlı modele (DualSense / DualShock 4) göre dinamik olarak uyarlanır.',
        stop: 'Durdur',
        start: 'Başlat',
        pausedSub: 'Denetleyici servisi duraklatıldı',
        outXboxSub: 'Sanal Xbox 360 (XInput) çıkışı etkin',
        outDs4Sub: 'Sanal DualShock 4 (DS4) çıkışı etkin',
        audioUsbSub: 'Doğal USB ses hazır',
        audioBtSub: 'Bluetooth SBC AUX hazır',
        slotPrefix: 'Kol',
        tabs: {
          control: 'Kontrol',
          audio: 'Ses & Mikrofon',
          dualsense: 'DualSense (PS5)',
          test: 'Analog & Test',
          settings: 'Ayarlar'
        },
        modeTitle: 'Sanal Denetleyici Modu',
        xboxDesc: 'Tüm PC oyunlarıyla tam uyumlu',
        ds4Desc: 'PlayStation tuş ikonları ve yerel destek',
        profilesTitle: 'Profiller',
        profiles: {
          default: { name: 'Varsayılan', summary: 'Dengeli genel kullanım · Ölü Bölge %8 · Titreşim %100' },
          fps: { name: 'FPS', summary: 'Hızlı tepki · Ölü Bölge %3 · Titreşim %0' },
          racing: { name: 'Yarış', summary: 'Hassas analog, gaz/fren direnci · Ölü Bölge %4 · Titreşim %100' },
          story: { name: 'Hikaye (PS)', summary: 'DS4 modu, güçlü titreşim & tetik · Ölü Bölge %8 · Titreşim %100' },
          eco: { name: 'Pil Tasarrufu', summary: 'Kısık pil LED’i, kapalı titreşim · Ölü Bölge %8 · Titreşim %0' }
        },
        lightbarTitle: 'Işık Çubuğu',
        ledOff: 'LED Kapat',
        ledOffLabel: 'Kapalı',
        batteryTag: 'Pil',
        hue: 'Renk Tonu',
        brightness: 'Parlaklık',
        batteryAuto: 'Pil durumuna göre otomatik renk (%20 dilimler)',
        touchpadTitle: 'Dokunmatik Yüzey',
        touchpadHint: 'Tek: Sol tık · Çift: Sağ tık',
        tpMouse: 'Fare olarak kullan',
        tpTap: 'Dokunarak tık',
        sensitivity: 'Hassasiyet',
        audioBannerDs5Usb: 'DualSense USB — Doğal Windows USB ses, dahili mikrofon ve donanım DSP etkin.',
        audioBannerEdgeUsb: 'DualSense Edge USB — Doğal Windows USB ses, dahili mikrofon ve donanım DSP etkin.',
        audioBannerDs4Bt: 'DualShock 4 v2 Bluetooth — Kablosuz SBC 3.5 mm AUX ses akışı etkin.',
        audioBannerDs4Usb: 'DualShock 4 v2 USB — Doğal Windows USB 3.5 mm AUX ve mikrofon etkin.',
        auxOutTitle: 'Ses Çıkışı (AUX)',
        auxConnected: 'AUX Takılı',
        auxVol: 'AUX Kulaklık Sesi',
        spkVol: 'Dahili Hoparlör',
        outPathLabel: 'Çıkış Yönlendirme',
        outAuto: 'Otomatik',
        outAux: '3.5 mm AUX',
        outSpeaker: 'Hoparlör',
        btAudioTitle: 'Bluetooth Kablosuz Ses',
        btAudioDesc: 'DS4 Bluetooth üzerinden 3.5 mm AUX çıkışı sağlar',
        micTitle: 'Mikrofon',
        micSubDs5: 'Dahili mikrofon dizisi & 3.5 mm AUX Mic',
        micSubDs4Bt: '3.5 mm Kulaklık Mikrofonu (Bluetooth)',
        micSubDs4Usb: '3.5 mm TRRS Kulaklık Mikrofonu',
        pause: 'Duraklat',
        resume: 'Sürdür',
        mute: 'Sustur',
        unmute: 'Sesi Aç',
        micLevel: 'Mikrofon Seviyesi',
        micGain: 'Mikrofon Kazancı',
        micSrcLabel: 'Mikrofon Kaynağı',
        micAuto: 'Otomatik',
        micBuiltIn: 'Dahili',
        micAux: 'AUX Mic',
        echoCancel: 'Yankı Önleme',
        noiseCancel: 'Gürültü Önleme',
        btMicTitle: 'Bluetooth Mikrofon',
        btMicBadge: 'Desteklenmiyor',
        btMicDesc: 'Windows Bluetooth HID, DS4 mikrofon sesini taşımaz. Mikrofon için kontrolcüyü USB kablosuyla bağlayın.',
        triggersTitle: 'Uyarlanabilir Tetikler (L2 / R2)',
        strengthBadge: 'Güç %{n}',
        triggerModes: {
          Off: 'Kapalı',
          Resistance: 'Direnç',
          Weapon: 'Silah',
          Vibration: 'Titreşim',
          Bow: 'Yay'
        },
        triggerDesc: {
          Off: 'Kapalı: tetik serbest hareket eder, ek direnç yok',
          Resistance: 'Direnç modu: yol boyunca kademeli artan karşı kuvvet',
          Weapon: 'Silah modu: belirgin kırılma duvarı ve tetik boşalması',
          Vibration: 'Titreşim modu: çekiş bölgesinde ritmik geri bildirim',
          Bow: 'Yay modu: yüksek gerilime ulaşan esnek yay direnci'
        },
        resistanceReadout: 'Direnç: %{n}',
        pullTrigger: 'Tetiği Çek',
        triggerStrength: 'Tetik Gücü',
        pledTitle: 'Oyuncu & Mute LED',
        hapticTitle: 'Haptik Titreşim',
        hapticAccurate: 'Hassas (Önerilen)',
        hapticAccurateDesc: 'Derin ve doğal haptik geri bildirim',
        hapticLegacy: 'Klasik (Keskin)',
        hapticLegacyDesc: 'Sert ve geleneksel titreşim tepkisi',
        stickTitle: 'Sol Analog & Ölü Bölge',
        driftBtn: 'Hafif Sapma Testi',
        centerBtn: 'Merkezle',
        deadzone: 'Ölü Bölge',
        btnTestTitle: 'Tetik & Tuş Testi',
        btnTestHint: 'Basılan her tuş anlık yanar. Denemek için tuş çiplerine tıklayın.',
        btShortcutLabel: 'Bluetooth Kısayolu',
        btShortcutDesc: 'Kontrolcüyü anında kapatır',
        appBehaviorTitle: 'Uygulama Davranışı',
        minToTray: 'Kapatınca sistem tepsisine küçült',
        minToTrayDesc: 'Pencere kapatıldığında arka planda çalışmaya devam eder',
        startMin: 'Sistem tepsisinde küçültülmüş başlat',
        startMinDesc: 'Açıldığında pencere göstermeden arka planda başlar',
        runStartup: 'Windows başlangıcında otomatik çalıştır',
        runStartupDesc: 'Bilgisayar açıldığında DS Hub otomatik olarak başlar',
        audioAutoTitle: 'Ses Hızlı Geçiş & Otomasyon',
        autoUsb: 'USB bağlanınca kontrolcü sesine geç',
        autoUsbDesc: 'Kontrolcü takıldığında varsayılan ses cihazını günceller',
        autoAux: 'AUX takılınca ses çıkışına geç',
        autoAuxDesc: '3.5 mm kulaklık takıldığında sesi otomatik aktarır',
        autoRestore: 'Bağlantı kopunca PC sesine dön',
        autoRestoreDesc: 'Kontrolcü kapandığında önceki çıkış cihazını geri yükler'
      },
      features: {
        eyebrow: 'Özellikler',
        title: 'Sadece gerekli olan her şey, eksiksiz',
        lead: 'DS Hub, arka planda ağır servisler çalıştırmadan PlayStation donanımının tüm yeteneklerini doğrudan Windows’a taşır.',
        cards: [
          {
            title: '4 Kontrolcü Aynı Anda',
            desc: 'DualShock 4 (v1/v2), DualSense, DualSense Edge ve Sony kablosuz adaptör. Yalnızca bağlı kollar dinamik olarak görünür ve bağımsız çalışır.'
          },
          {
            title: 'Bluetooth 3.5 mm AUX Ses',
            desc: 'Yerleşik SBC kodlayıcı ile Windows sesini Bluetooth üzerinden DS4 kulaklık jakına aktarır. USB’de doğal ses hazır; Bluetooth ses için ücretsiz VB-CABLE resmi sitesinden kurulur.'
          },
          {
            title: 'DualSense Uyarlanabilir Tetikler',
            desc: 'L2 ve R2 için Direnç, Silah, Titreşim ve Yay efektleri. 5’li oyuncu LED’i, susturma ışığı ve Hassas/Klasik haptik titreşim profilleri anlık uygulanır.'
          },
          {
            title: 'Xbox 360 & Yerel DS4 Çıkışı',
            desc: 'Tek tıkla XInput (Xbox 360) veya yerel DualShock 4 moduna geçin; eski ve yeni tüm PC oyunlarında sorunsuz oynayın.'
          },
          {
            title: 'Dokunmatik Fare & Profiller',
            desc: 'Dokunmatik yüzeyi tek/çift tık destekli fareye dönüştürün. FPS, Yarış, Hikaye (PS) ve Pil Tasarrufu profilleri arasında saniyeler içinde geçiş yapın.'
          },
          {
            title: 'Ses Otomasyonu & Tepsi Modu',
            desc: 'USB veya 3.5 mm kulaklık takıldığında Windows sesini otomatik kontrolcüye geçirir, bağlantı kesildiğinde PC hoparlörüne geri döner.'
          }
        ]
      },
      install: {
        eyebrow: 'Kurulum',
        title: 'İki adımda oyuna hazır',
        lead: 'DS Hub’ı ister kurun, ister kurmadan doğrudan çalıştırın.',
        step1Title: 'DSHub.exe’yi çalıştırın',
        step1Desc: 'İlk açılışta kurulum penceresi gelir. İster kurup masaüstü kısayolu ve başlangıç seçeneklerini ayarlayın, ister <strong>Kurmadan Aç</strong> ile taşınabilir kullanın.',
        step2Title: 'Sürücüye izin verin ve kontrolcüyü bağlayın',
        step2Desc: 'İlk açılışta DS Hub dahili <strong>ViGEmBus</strong> kontrolcü sürücüsünü çevrimdışı kurar (tek Windows UAC onayı). Ardından kontrolcüyü USB ile takın veya Bluetooth ile eşleştirin. DualShock 4 Bluetooth 3.5\u00a0mm AUX ses için <strong>Ses &amp; Mikrofon</strong> sekmesindeki <strong>VB-CABLE&#39;ı İndir</strong> düğmesine tıklayın; kurulumdan sonra otomatik algılanır.',
        cardEyebrow: 'Windows',
        shaTitle: 'SHA-256 Doğrulama',
        copy: 'Kopyala',
        copied: 'Kopyalandı',
        copyFailed: 'Kopyalanamadı',
        downloadExe: 'DSHub.exe İndir'
      },
      footer: {
        tagline: 'Windows için PlayStation Denetleyici Yöneticisi',
        download: 'İndir'
      }
    },

    de: {
      meta: {
        title: 'DS Hub — PlayStation Controller-Manager für Windows',
        description: 'Verwalten Sie DualShock 4 und DualSense (PS5 / Edge) unter Windows: bis zu 4 Controller, Adaptive Triggers, Bluetooth 3,5-mm-AUX-Audio, Profile und Live-Tester.'
      },
      a11y: {
        menu: 'Menü',
        slots: 'Controller-Slots',
        sections: 'DS Hub Bereiche',
        colorPresets: 'Farbvorlagen',
        colors: { blue: 'Blau', red: 'Rot', green: 'Grün', purple: 'Lila', orange: 'Orange' },
        face: { cross: 'Kreuz', circle: 'Kreis', square: 'Quadrat', triangle: 'Dreieck' },
        stickPad: 'Testfläche linker Stick. Mit den Pfeiltasten bewegen.',
        downloadCard: 'Download',
        copyFailedStatus: 'Automatisches Kopieren fehlgeschlagen. Die Prüfsumme ist markiert, mit Strg+C kopieren.',
        skip: 'Zum Hauptinhalt springen',
        home: 'DS Hub Startseite',
        nav: 'Hauptnavigation',
        langLabel: 'Sprache wählen',
        toLight: 'Zum hellen Design wechseln',
        toDark: 'Zum dunklen Design wechseln',
        themeLightOn: 'Helles Design aktiviert.',
        themeDarkOn: 'Dunkles Design aktiviert.',
        batteryAria: 'Akkustand {n} Prozent',
        copiedStatus: 'SHA-256-Prüfsumme in die Zwischenablage kopiert.',
        driftStatus: 'Leichter Stick-Drift simuliert.',
        langChanged: 'Sprache auf Deutsch umgestellt.'
      },
      nav: {
        preview: 'Vorschau',
        features: 'Funktionen',
        install: 'Einrichtung',
        download: 'Download'
      },
      hero: {
        eyebrow: 'Windows 10 / 11 · Kostenlos & Open Source',
        titleLine1: 'Ihr PlayStation-Controller,',
        titleLine2: 'neu gedacht für Windows.',
        desc: 'Verwalten Sie DualShock 4 und DualSense über USB oder Bluetooth in einem klaren Fenster. Bis zu 4 Controller, DualSense Adaptive Triggers, kabelloses 3,5-mm-AUX-Audio für den DualShock 4 und ohne Einrichtungsaufwand.',
        downloadBtn: 'DS Hub herunterladen',
        githubBtn: 'Auf GitHub ansehen'
      },
      wb: {
        eyebrow: 'Interaktive Vorschau',
        title: 'Oberfläche vor dem Download testen',
        note: 'Wechseln Sie zwischen den Controller-Slots — Tabs und Audio-Optionen passen sich dynamisch an das verbundene Modell (DualSense / DualShock 4) an.',
        stop: 'Stoppen',
        start: 'Starten',
        pausedSub: 'Controller-Dienst pausiert',
        outXboxSub: 'Virtueller Xbox 360 (XInput)-Ausgang aktiv',
        outDs4Sub: 'Virtueller DualShock 4 (DS4)-Ausgang aktiv',
        audioUsbSub: 'Natives USB-Audio bereit',
        audioBtSub: 'Bluetooth SBC AUX bereit',
        slotPrefix: 'Pad',
        tabs: {
          control: 'Steuerung',
          audio: 'Audio & Mikrofon',
          dualsense: 'DualSense (PS5)',
          test: 'Analog & Test',
          settings: 'Einstellungen'
        },
        modeTitle: 'Virtueller Controller-Modus',
        xboxDesc: 'Volle Kompatibilität mit allen PC-Spielen',
        ds4Desc: 'PlayStation-Tastensymbole und native Unterstützung',
        profilesTitle: 'Profile',
        profiles: {
          default: { name: 'Standard', summary: 'Ausgewogene Alltagseinstellung · Deadzone 8 % · Vibration 100 %' },
          fps: { name: 'FPS', summary: 'Kleine Deadzone, ohne Vibration · Deadzone 3 % · Vibration 0 %' },
          racing: { name: 'Rennen', summary: 'Präzise Lenkung & Pedalwiderstand · Deadzone 4 % · Vibration 100 %' },
          story: { name: 'Story (PS)', summary: 'DS4-Modus, starke Haptik & Trigger · Deadzone 8 % · Vibration 100 %' },
          eco: { name: 'Akkusparmodus', summary: 'Gedimmte Akku-LED, Vibration aus · Deadzone 8 % · Vibration 0 %' }
        },
        lightbarTitle: 'Lightbar',
        ledOff: 'LED Aus',
        ledOffLabel: 'Aus',
        batteryTag: 'Akku',
        hue: 'Farbton',
        brightness: 'Helligkeit',
        batteryAuto: 'Automatische Akkufarbe (20-%-Stufen)',
        touchpadTitle: 'Touchpad',
        touchpadHint: 'Einfach: Linksklick · Doppelt: Rechtsklick',
        tpMouse: 'Als Maus verwenden',
        tpTap: 'Tippen zum Klicken',
        sensitivity: 'Empfindlichkeit',
        audioBannerDs5Usb: 'DualSense USB — Natives Windows-USB-Audio, integriertes Mikrofon und Hardware-DSP aktiv.',
        audioBannerEdgeUsb: 'DualSense Edge USB — Natives Windows-USB-Audio, integriertes Mikrofon und Hardware-DSP aktiv.',
        audioBannerDs4Bt: 'DualShock 4 v2 Bluetooth — Kabelloser SBC 3,5-mm-AUX-Audiostream aktiv.',
        audioBannerDs4Usb: 'DualShock 4 v2 USB — Natives Windows-USB-3,5-mm-AUX und Headset-Mikrofon aktiv.',
        auxOutTitle: 'Audioausgang (AUX)',
        auxConnected: 'AUX verbunden',
        auxVol: 'AUX-Kopfhörer',
        spkVol: 'Interner Lautsprecher',
        outPathLabel: 'Ausgabe-Routing',
        outAuto: 'Automatisch',
        outAux: '3,5 mm AUX',
        outSpeaker: 'Lautsprecher',
        btAudioTitle: 'Bluetooth-Funkaudio',
        btAudioDesc: 'Überträgt Windows-Audio per Bluetooth an den DS4-AUX-Anschluss',
        micTitle: 'Mikrofon',
        micSubDs5: 'Integriertes Mikrofon & 3,5-mm-AUX-Mikrofon',
        micSubDs4Bt: '3,5-mm-Headset-Mikrofon (Bluetooth)',
        micSubDs4Usb: '3,5-mm-TRRS-Headset-Mikrofon',
        pause: 'Pause',
        resume: 'Fortsetzen',
        mute: 'Stumm',
        unmute: 'Aktivieren',
        micLevel: 'Mikrofonpegel',
        micGain: 'Mikrofonverstärkung',
        micSrcLabel: 'Mikrofonquelle',
        micAuto: 'Automatisch',
        micBuiltIn: 'Integriert',
        micAux: 'AUX-Mikrofon',
        echoCancel: 'Echounterdrückung',
        noiseCancel: 'Rauschunterdrückung',
        btMicTitle: 'Bluetooth-Mikrofon',
        btMicBadge: 'Nicht unterstützt',
        btMicDesc: 'Windows-Bluetooth-HID überträgt kein DS4-Mikrofon. Für das Mikrofon den Controller per USB verbinden.',
        triggersTitle: 'Adaptive Triggers (L2 / R2)',
        strengthBadge: 'Stärke {n} %',
        triggerModes: {
          Off: 'Aus',
          Resistance: 'Widerstand',
          Weapon: 'Waffe',
          Vibration: 'Vibration',
          Bow: 'Bogen'
        },
        triggerDesc: {
          Off: 'Aus: Trigger bewegt sich frei ohne Zusatzwiderstand',
          Resistance: 'Widerstand: gleichmäßiger Gegendruck über den gesamten Weg',
          Weapon: 'Waffe: spürbarer Druckpunkt mit Auslöse-Klick',
          Vibration: 'Vibration: rhythmisches Feedback beim Ziehen',
          Bow: 'Bogen: elastisch ansteigende Spannung bis zum Anschlag'
        },
        resistanceReadout: 'Kraft: {n} %',
        pullTrigger: 'Trigger ziehen',
        triggerStrength: 'Trigger-Stärke',
        pledTitle: 'Spieler- & Mute-LED',
        hapticTitle: 'Haptik & Vibration',
        hapticAccurate: 'Präzise (Empfohlen)',
        hapticAccurateDesc: 'Tiefes, natürliches haptisches Feedback',
        hapticLegacy: 'Klassisch (Direkt)',
        hapticLegacyDesc: 'Kräftige, traditionelle Vibrationsreaktion',
        stickTitle: 'Linker Stick & Deadzone',
        driftBtn: 'Drift testen',
        centerBtn: 'Zentrieren',
        deadzone: 'Deadzone',
        btnTestTitle: 'Trigger- & Tastentest',
        btnTestHint: 'Jede gedrückte Taste leuchtet live auf. Zum Testen anklicken.',
        btShortcutLabel: 'Bluetooth-Kürzel',
        btShortcutDesc: 'Schaltet den Controller sofort aus',
        appBehaviorTitle: 'App-Verhalten',
        minToTray: 'Beim Schließen in den System-Tray minimieren',
        minToTrayDesc: 'Läuft beim Schließen des Fensters unauffällig weiter',
        startMin: 'Minimiert im System-Tray starten',
        startMinDesc: 'Startet im Hintergrund ohne Fensteranzeige',
        runStartup: 'Mit Windows automatisch starten',
        runStartupDesc: 'Startet DS Hub automatisch beim Systemstart',
        audioAutoTitle: 'Audio-Schnellwechsel & Automatik',
        autoUsb: 'Bei USB-Verbindung auf Controller-Audio wechseln',
        autoUsbDesc: 'Aktualisiert das Standard-Audiogerät beim Einstecken',
        autoAux: 'Bei 3,5-mm-AUX-Anschluss automatisch umschalten',
        autoAuxDesc: 'Leitet Audio automatisch an angeschlossene Kopfhörer weiter',
        autoRestore: 'Bei Trennung PC-Audio wiederherstellen',
        autoRestoreDesc: 'Wechselt beim Abschalten zurück zu den PC-Lautsprechern'
      },
      features: {
        eyebrow: 'Funktionen',
        title: 'Alles Wichtige, ohne Ballast',
        lead: 'DS Hub bringt sämtliche Funktionen Ihrer PlayStation-Hardware direkt unter Windows — schlank und ohne schwere Hintergrunddienste.',
        cards: [
          {
            title: 'Bis zu 4 Controller gleichzeitig',
            desc: 'DualShock 4 (v1/v2), DualSense, DualSense Edge und Sony Wireless-Adapter. Es erscheinen nur verbundene Controller mit eigenen Einstellungen.'
          },
          {
            title: 'Bluetooth 3,5-mm-AUX-Audio',
            desc: 'Integrierter SBC-Encoder streamt Windows-Audio per Bluetooth an die DS4-Klinkenbuchse. Natives USB-Audio sofort bereit; für Bluetooth-Audio wird der kostenlose VB-CABLE-Treiber von der offiziellen Seite genutzt.'
          },
          {
            title: 'DualSense Adaptive Triggers',
            desc: 'Widerstand, Waffe, Vibration und Bogen für L2 und R2. 5-Punkt-Spieler-LEDs, Mute-LED sowie präzise oder klassische Haptik in Echtzeit.'
          },
          {
            title: 'Xbox 360 & natives DS4',
            desc: 'Wechseln Sie mit einem Klick zwischen XInput (Xbox 360) und nativem DualShock 4 für volle Kompatibilität mit allen PC-Spielen.'
          },
          {
            title: 'Touchpad-Maus & Profile',
            desc: 'Nutzen Sie das Touchpad als Maus mit Einfach-/Doppeltipp-Klick. Wechseln Sie blitzschnell zwischen FPS-, Renn-, Story- und Akkusparprofilen.'
          },
          {
            title: 'Audio-Automatik & System-Tray',
            desc: 'Schaltet Windows-Audio beim Anschließen von USB oder 3,5-mm-Kopfhörern automatisch um und kehrt beim Trennen zu Ihren PC-Lautsprechern zurück.'
          }
        ]
      },
      install: {
        eyebrow: 'Einrichtung',
        title: 'In zwei Schritten spielbereit',
        lead: 'Installieren Sie DS Hub oder starten Sie es direkt ohne Installation.',
        step1Title: 'DSHub.exe starten',
        step1Desc: 'Beim ersten Start öffnet sich der Einrichtungsdialog. Wählen Sie eine Installation mit Verknüpfungen oder starten Sie direkt über <strong>Portabel starten</strong>.',
        step2Title: 'Treiber erlauben & Controller verbinden',
        step2Desc: 'Beim ersten Start installiert DS Hub den integrierten <strong>ViGEmBus</strong>-Treiber offline (eine Windows-UAC-Abfrage). Danach den Controller per USB anschließen oder per Bluetooth koppeln. Für DualShock-4-Bluetooth-Audio (3,5 mm AUX) unter <strong>Audio &amp; Mikrofon</strong> auf <strong>VB-CABLE laden</strong> klicken; nach der Installation wird der Treiber automatisch erkannt.',
        cardEyebrow: 'Windows',
        shaTitle: 'SHA-256-Prüfsumme',
        copy: 'Kopieren',
        copied: 'Kopiert',
        copyFailed: 'Fehlgeschlagen',
        downloadExe: 'DSHub.exe herunterladen'
      },
      footer: {
        tagline: 'PlayStation Controller-Manager für Windows',
        download: 'Download'
      }
    },

    es: {
      meta: {
        title: 'DS Hub — Gestor de mandos PlayStation para Windows',
        description: 'Gestiona mandos DualShock 4 y DualSense (PS5 / Edge) en Windows: hasta 4 mandos, gatillos adaptativos, audio Bluetooth 3.5 mm AUX, perfiles y probador en vivo.'
      },
      a11y: {
        menu: 'Menú',
        slots: 'Ranuras de mando',
        sections: 'Secciones de DS Hub',
        colorPresets: 'Colores predefinidos',
        colors: { blue: 'Azul', red: 'Rojo', green: 'Verde', purple: 'Morado', orange: 'Naranja' },
        face: { cross: 'Equis', circle: 'Círculo', square: 'Cuadrado', triangle: 'Triángulo' },
        stickPad: 'Área de prueba del stick izquierdo. Usa las flechas para moverlo.',
        downloadCard: 'Descargar',
        copyFailedStatus: 'No se pudo copiar automáticamente. El resumen está seleccionado, pulsa Ctrl+C.',
        skip: 'Ir al contenido principal',
        home: 'Inicio de DS Hub',
        nav: 'Navegación principal',
        langLabel: 'Seleccionar idioma',
        toLight: 'Cambiar a tema claro',
        toDark: 'Cambiar a tema oscuro',
        themeLightOn: 'Tema claro activado.',
        themeDarkOn: 'Tema oscuro activado.',
        batteryAria: 'Nivel de batería {n} por ciento',
        copiedStatus: 'Resumen SHA-256 copiado al portapapeles.',
        driftStatus: 'Ligera deriva de stick simulada.',
        langChanged: 'Idioma cambiado a español.'
      },
      nav: {
        preview: 'Vista previa',
        features: 'Funciones',
        install: 'Instalación',
        download: 'Descargar'
      },
      hero: {
        eyebrow: 'Windows 10 / 11 · Gratis y de código abierto',
        titleLine1: 'Tu mando de PlayStation,',
        titleLine2: 'rediseñado para Windows.',
        desc: 'Gestiona DualShock 4 y DualSense por USB o Bluetooth desde una sola ventana limpia. Hasta 4 mandos, gatillos adaptativos del DualSense, audio inalámbrico 3.5\u00a0mm AUX para DualShock 4 y cero complicaciones.',
        downloadBtn: 'Descargar DS Hub',
        githubBtn: 'Ver en GitHub'
      },
      wb: {
        eyebrow: 'Vista previa interactiva',
        title: 'Prueba la interfaz antes de descargar',
        note: 'Cambia entre las ranuras de mando: las pestañas y opciones de audio se adaptan dinámicamente al modelo conectado (DualSense / DualShock 4).',
        stop: 'Detener',
        start: 'Iniciar',
        pausedSub: 'Servicio de mandos en pausa',
        outXboxSub: 'Salida virtual Xbox 360 (XInput) activa',
        outDs4Sub: 'Salida virtual DualShock 4 (DS4) activa',
        audioUsbSub: 'Audio USB nativo listo',
        audioBtSub: 'Audio Bluetooth SBC AUX listo',
        slotPrefix: 'Mando',
        tabs: {
          control: 'Control',
          audio: 'Audio y Mic',
          dualsense: 'DualSense (PS5)',
          test: 'Analógico y Test',
          settings: 'Ajustes'
        },
        modeTitle: 'Modo de mando virtual',
        xboxDesc: 'Compatibilidad total con todos los juegos de PC',
        ds4Desc: 'Iconos de PlayStation y soporte nativo',
        profilesTitle: 'Perfiles',
        profiles: {
          default: { name: 'Predeterminado', summary: 'Uso general equilibrado · Zona muerta 8 % · Vibración 100 %' },
          fps: { name: 'FPS', summary: 'Zona muerta baja, sin vibración · Zona muerta 3 % · Vibración 0 %' },
          racing: { name: 'Carreras', summary: 'Dirección precisa y resistencia de pedal · Zona muerta 4 % · Vibración 100 %' },
          story: { name: 'Historia (PS)', summary: 'Modo DS4, háptica y gatillos intensos · Zona muerta 8 % · Vibración 100 %' },
          eco: { name: 'Ahorro de batería', summary: 'LED tenue por batería, sin vibración · Zona muerta 8 % · Vibración 0 %' }
        },
        lightbarTitle: 'Barra de luz',
        ledOff: 'Apagar LED',
        ledOffLabel: 'Apagado',
        batteryTag: 'Batería',
        hue: 'Tono',
        brightness: 'Brillo',
        batteryAuto: 'Color automático según batería (tramos del 20 %)',
        touchpadTitle: 'Panel táctil',
        touchpadHint: 'Un toque: clic izq. · Doble: clic der.',
        tpMouse: 'Usar como ratón',
        tpTap: 'Tocar para hacer clic',
        sensitivity: 'Sensibilidad',
        audioBannerDs5Usb: 'DualSense USB — Audio USB nativo de Windows, micrófono integrado y DSP por hardware activos.',
        audioBannerEdgeUsb: 'DualSense Edge USB — Audio USB nativo de Windows, micrófono integrado y DSP por hardware activos.',
        audioBannerDs4Bt: 'DualShock 4 v2 Bluetooth — Flujo de audio inalámbrico SBC 3.5 mm AUX activo.',
        audioBannerDs4Usb: 'DualShock 4 v2 USB — Audio USB nativo de Windows 3.5 mm AUX y micrófono activos.',
        auxOutTitle: 'Salida de audio (AUX)',
        auxConnected: 'AUX conectado',
        auxVol: 'Auriculares AUX',
        spkVol: 'Altavoz interno',
        outPathLabel: 'Ruta de salida',
        outAuto: 'Automático',
        outAux: '3.5 mm AUX',
        outSpeaker: 'Altavoz',
        btAudioTitle: 'Audio inalámbrico Bluetooth',
        btAudioDesc: 'Envía el audio de Windows al puerto AUX de 3.5 mm del DS4',
        micTitle: 'Micrófono',
        micSubDs5: 'Micrófono integrado y 3.5 mm AUX Mic',
        micSubDs4Bt: 'Micrófono de auriculares 3.5 mm (Bluetooth)',
        micSubDs4Usb: 'Micrófono TRRS de 3.5 mm',
        pause: 'Pausar',
        resume: 'Reanudar',
        mute: 'Silenciar',
        unmute: 'Activar',
        micLevel: 'Nivel del micrófono',
        micGain: 'Ganancia del micrófono',
        micSrcLabel: 'Fuente de micrófono',
        micAuto: 'Automático',
        micBuiltIn: 'Integrado',
        micAux: 'AUX Mic',
        echoCancel: 'Cancelar eco',
        noiseCancel: 'Reducir ruido',
        btMicTitle: 'Micrófono Bluetooth',
        btMicBadge: 'No compatible',
        btMicDesc: 'Windows Bluetooth HID no transmite el micrófono del DS4. Conecta el mando por USB para usar el micrófono.',
        triggersTitle: 'Gatillos adaptativos (L2 / R2)',
        strengthBadge: 'Fuerza {n} %',
        triggerModes: {
          Off: 'Desactivado',
          Resistance: 'Resistencia',
          Weapon: 'Arma',
          Vibration: 'Vibración',
          Bow: 'Arco'
        },
        triggerDesc: {
          Off: 'Desactivado: recorrido libre sin resistencia adicional',
          Resistance: 'Resistencia: fuerza progresiva a lo largo del recorrido',
          Weapon: 'Arma: muro de disparo definido con liberación táctil',
          Vibration: 'Vibración: respuesta rítmica durante la pulsación',
          Bow: 'Arco: tensión elástica creciente al tensar'
        },
        resistanceReadout: 'Fuerza: {n} %',
        pullTrigger: 'Pulsar gatillo',
        triggerStrength: 'Fuerza del gatillo',
        pledTitle: 'LED de jugador y silencio',
        hapticTitle: 'Vibración háptica',
        hapticAccurate: 'Precisa (Recomendado)',
        hapticAccurateDesc: 'Respuesta háptica profunda y natural',
        hapticLegacy: 'Clásica (Firme)',
        hapticLegacyDesc: 'Vibración tradicional e intensa estilo DS4',
        stickTitle: 'Stick izquierdo y zona muerta',
        driftBtn: 'Simular deriva',
        centerBtn: 'Centrar',
        deadzone: 'Zona muerta',
        btnTestTitle: 'Prueba de gatillos y botones',
        btnTestHint: 'Cada botón pulsado se ilumina al instante. Haz clic para probar.',
        btShortcutLabel: 'Atajo Bluetooth',
        btShortcutDesc: 'Apaga el mando al instante',
        appBehaviorTitle: 'Comportamiento',
        minToTray: 'Minimizar a la bandeja al cerrar',
        minToTrayDesc: 'Sigue ejecutándose en segundo plano al cerrar la ventana',
        startMin: 'Iniciar minimizado en la bandeja',
        startMinDesc: 'Arranca en segundo plano sin mostrar ventana',
        runStartup: 'Iniciar con Windows',
        runStartupDesc: 'Abre DS Hub automáticamente al encender el equipo',
        audioAutoTitle: 'Cambio rápido y automatización de audio',
        autoUsb: 'Cambiar al audio del mando al conectar USB',
        autoUsbDesc: 'Actualiza el dispositivo de salida predeterminado',
        autoAux: 'Cambiar al conectar auriculares 3.5 mm AUX',
        autoAuxDesc: 'Redirige el audio automáticamente al enchufar auriculares',
        autoRestore: 'Volver al audio del PC al desconectar',
        autoRestoreDesc: 'Restaura los altavoces anteriores al apagar el mando'
      },
      features: {
        eyebrow: 'Funciones',
        title: 'Todo lo necesario, sin estorbos',
        lead: 'DS Hub lleva todo el potencial del hardware de PlayStation directamente a Windows sin servicios pesados en segundo plano.',
        cards: [
          {
            title: 'Hasta 4 mandos a la vez',
            desc: 'DualShock 4 (v1/v2), DualSense, DualSense Edge y adaptador inalámbrico Sony. Solo se muestran los mandos conectados, cada uno con sus ajustes.'
          },
          {
            title: 'Audio Bluetooth 3.5 mm AUX',
            desc: 'Codificador SBC integrado para enviar audio de Windows al puerto de auriculares del DS4 por Bluetooth. Audio USB nativo listo al instante; el audio Bluetooth usa el controlador gratuito VB-CABLE de su sitio oficial.'
          },
          {
            title: 'Gatillos adaptativos DualSense',
            desc: 'Modos Resistencia, Arma, Vibración y Arco para L2 y R2. LEDs de jugador, LED de silencio y háptica Precisa o Clásica en tiempo real.'
          },
          {
            title: 'Salida Xbox 360 y DS4 nativa',
            desc: 'Cambia con un clic entre XInput (Xbox 360) y DualShock 4 nativo para jugar sin problemas en títulos clásicos y modernos de PC.'
          },
          {
            title: 'Panel táctil como ratón y perfiles',
            desc: 'Convierte el panel táctil en ratón con toque simple/doble. Alterna al instante entre FPS, Carreras, Historia (PS) y Ahorro de batería.'
          },
          {
            title: 'Automatización de audio y bandeja',
            desc: 'Cambia el audio de Windows automáticamente al conectar USB o auriculares 3.5 mm y restaura los altavoces del PC al desconectar.'
          }
        ]
      },
      install: {
        eyebrow: 'Instalación',
        title: 'Listo para jugar en dos pasos',
        lead: 'Instala DS Hub o ejecútalo directamente sin instalar.',
        step1Title: 'Ejecuta DSHub.exe',
        step1Desc: 'En el primer inicio aparece el asistente. Puedes instalarlo con accesos directos o elegir <strong>Modo portátil</strong> para abrirlo al instante.',
        step2Title: 'Permite el controlador y conecta el mando',
        step2Desc: 'En el primer inicio DS Hub instala sin conexión el controlador <strong>ViGEmBus</strong> incluido (una solicitud UAC de Windows). Después conecta el mando por USB o empareja por Bluetooth. Para el audio Bluetooth 3.5\u00a0mm AUX del DualShock 4, pulsa <strong>Obtener VB-CABLE</strong> en <strong>Audio y Mic</strong>; se detecta automáticamente tras instalarlo.',
        cardEyebrow: 'Windows',
        shaTitle: 'Verificación SHA-256',
        copy: 'Copiar',
        copied: 'Copiado',
        copyFailed: 'Error al copiar',
        downloadExe: 'Descargar DSHub.exe'
      },
      footer: {
        tagline: 'Gestor de mandos PlayStation para Windows',
        download: 'Descargar'
      }
    },

    ja: {
      meta: {
        title: 'DS Hub — Windows向け PlayStation コントローラー管理アプリ',
        description: 'DualShock 4・DualSense (PS5 / Edge) を Windows で管理。最大4台同時接続、アダプティブトリガー、Bluetooth 3.5 mm AUX 音声、プロファイル、ライブテスト対応。'
      },
      a11y: {
        menu: 'メニュー',
        slots: 'コントローラースロット',
        sections: 'DS Hub セクション',
        colorPresets: 'カラープリセット',
        colors: { blue: '青', red: '赤', green: '緑', purple: '紫', orange: 'オレンジ' },
        face: { cross: 'バツ', circle: 'マル', square: 'シカク', triangle: 'サンカク' },
        stickPad: '左スティックのテストエリア。矢印キーで動かせます。',
        downloadCard: 'ダウンロード',
        copyFailedStatus: '自動コピーできませんでした。チェックサムを選択したので Ctrl+C でコピーしてください。',
        skip: 'メインコンテンツへ移動',
        home: 'DS Hub ホーム',
        nav: 'メインナビゲーション',
        langLabel: '言語を選択',
        toLight: 'ライトテーマに切り替え',
        toDark: 'ダークテーマに切り替え',
        themeLightOn: 'ライトテーマを有効にしました。',
        themeDarkOn: 'ダークテーマを有効にしました。',
        batteryAria: 'バッテリー残量 {n} パーセント',
        copiedStatus: 'SHA-256 ハッシュをクリップボードにコピーしました。',
        driftStatus: '軽微なスティックドリフトを再現しました。',
        langChanged: '表示言語を日本語に切り替えました。'
      },
      nav: {
        preview: 'プレビュー',
        features: '主な機能',
        install: '導入手順',
        download: 'ダウンロード'
      },
      hero: {
        eyebrow: 'Windows 10 / 11 · 無料・オープンソース',
        titleLine1: 'PlayStation コントローラーを、',
        titleLine2: 'Windows で自在に操作。',
        desc: 'DualShock 4 と DualSense を USB・Bluetooth でひとつの画面から管理。最大4台同時接続、DualSense アダプティブトリガー、DualShock 4 向け Bluetooth 3.5\u00a0mm AUX 音声出力まで、手間なくすぐに使えます。',
        downloadBtn: 'DS Hub をダウンロード',
        githubBtn: 'GitHub で見る'
      },
      wb: {
        eyebrow: 'インタラクティブ・プレビュー',
        title: 'ダウンロード前に操作感を試す',
        note: 'コントローラーのスロットを切り替えてみてください。接続モデル（DualSense / DualShock 4）に応じてタブや音声設定が自動で変化します。',
        stop: '停止',
        start: '開始',
        pausedSub: 'コントローラーサービス一時停止中',
        outXboxSub: '仮想 Xbox 360 (XInput) 出力が有効',
        outDs4Sub: '仮想 DualShock 4 (DS4) 出力が有効',
        audioUsbSub: 'ネイティブ USB 音声対応',
        audioBtSub: 'Bluetooth SBC AUX 対応',
        slotPrefix: 'コントローラー',
        tabs: {
          control: 'コントロール',
          audio: '音声 & マイク',
          dualsense: 'DualSense (PS5)',
          test: 'アナログ & テスト',
          settings: '設定'
        },
        modeTitle: '仮想コントローラーモード',
        xboxDesc: 'ほぼすべての PC ゲームに完全対応',
        ds4Desc: 'PlayStation ボタン表記とネイティブ対応',
        profilesTitle: 'プロファイル',
        profiles: {
          default: { name: 'デフォルト', summary: 'バランス重視の標準設定 · デッドゾーン 8% · 振動 100%' },
          fps: { name: 'FPS', summary: '低デッドゾーン・振動オフ · デッドゾーン 3% · 振動 0%' },
          racing: { name: 'レース', summary: '精密スティック・ペダル抵抗 · デッドゾーン 4% · 振動 100%' },
          story: { name: 'ストーリー (PS)', summary: 'DS4 出力・ハプティクス & トリガー強化 · デッドゾーン 8% · 振動 100%' },
          eco: { name: 'バッテリー節約', summary: '低輝度バッテリー LED・振動オフ · デッドゾーン 8% · 振動 0%' }
        },
        lightbarTitle: 'ライトバー',
        ledOff: 'LED オフ',
        ledOffLabel: 'オフ',
        batteryTag: 'バッテリー',
        hue: '色相',
        brightness: '明るさ',
        batteryAuto: 'バッテリー残量に応じた自動カラー（20%刻み）',
        touchpadTitle: 'タッチパッド',
        touchpadHint: 'シングル：左クリック · ダブル：右クリック',
        tpMouse: 'マウスとして使用',
        tpTap: 'タップでクリック',
        sensitivity: '感度',
        audioBannerDs5Usb: 'DualSense USB — Windows ネイティブ USB 音声・内蔵マイク・ハードウェア DSP が有効です。',
        audioBannerEdgeUsb: 'DualSense Edge USB — Windows ネイティブ USB 音声・内蔵マイク・ハードウェア DSP が有効です。',
        audioBannerDs4Bt: 'DualShock 4 v2 Bluetooth — ワイヤレス SBC 3.5 mm AUX 音声出力が有効です。',
        audioBannerDs4Usb: 'DualShock 4 v2 USB — Windows ネイティブ USB 3.5 mm AUX とマイクが有効です。',
        auxOutTitle: '音声出力 (AUX)',
        auxConnected: 'AUX 接続中',
        auxVol: 'AUX ヘッドホン音量',
        spkVol: '内蔵スピーカー',
        outPathLabel: '出力先ルーティング',
        outAuto: '自動',
        outAux: '3.5 mm AUX',
        outSpeaker: 'スピーカー',
        btAudioTitle: 'Bluetooth ワイヤレス音声',
        btAudioDesc: 'Windows の音声を Bluetooth 経由で DS4 の 3.5 mm 端子へ送信',
        micTitle: 'マイク',
        micSubDs5: '内蔵マイクアレイ & 3.5 mm AUX マイク',
        micSubDs4Bt: '3.5 mm ヘッドセットマイク (Bluetooth)',
        micSubDs4Usb: '3.5 mm TRRS ヘッドセットマイク',
        pause: '一時停止',
        resume: '再開',
        mute: 'ミュート',
        unmute: '解除',
        micLevel: 'マイク入力レベル',
        micGain: 'マイク音量',
        micSrcLabel: 'マイク入力元',
        micAuto: '自動',
        micBuiltIn: '内蔵',
        micAux: 'AUX マイク',
        echoCancel: 'エコー低減',
        noiseCancel: 'ノイズ低減',
        btMicTitle: 'Bluetooth マイク',
        btMicBadge: '非対応',
        btMicDesc: 'Windows の Bluetooth HID は DS4 のマイク音声を転送できません。マイクを使うには USB で接続してください。',
        triggersTitle: 'アダプティブトリガー (L2 / R2)',
        strengthBadge: '強度 {n}%',
        triggerModes: {
          Off: 'オフ',
          Resistance: '抵抗',
          Weapon: '武器',
          Vibration: '振動',
          Bow: '弓'
        },
        triggerDesc: {
          Off: 'オフ：追加抵抗なしでスムーズに動作',
          Resistance: '抵抗：押し込みに応じて段階的に重くなる反発',
          Weapon: '武器：明確な引き金クリック感と解放感',
          Vibration: '振動：押し込み中にリズミカルな振動フィードバック',
          Bow: '弓：引き絞るほど高まる弾力のある張力'
        },
        resistanceReadout: '抵抗値: {n}%',
        pullTrigger: 'トリガーを引く',
        triggerStrength: 'トリガー強度',
        pledTitle: 'プレイヤー & ミュート LED',
        hapticTitle: 'ハプティック振動',
        hapticAccurate: '精密（推奨）',
        hapticAccurateDesc: 'DualSense アクチュエーター向けの自然で深い振動',
        hapticLegacy: 'クラシック（強め）',
        hapticLegacyDesc: '従来の DS4 に近いシャープな振動表現',
        stickTitle: '左スティック & デッドゾーン',
        driftBtn: 'ドリフト再現',
        centerBtn: '中央に戻す',
        deadzone: 'デッドゾーン',
        btnTestTitle: 'トリガー & ボタンテスト',
        btnTestHint: '押したボタンがリアルタイムに点灯します。クリックして試せます。',
        btShortcutLabel: 'Bluetooth ショートカット',
        btShortcutDesc: 'コントローラーを即座に電源オフ',
        appBehaviorTitle: 'アプリ動作',
        minToTray: '閉じるボタンでタスクトレイに最小化',
        minToTrayDesc: 'ウィンドウを閉じてもバックグラウンドで動作を継続',
        startMin: 'タスクトレイに最小化して起動',
        startMinDesc: 'ウィンドウを表示せずバックグラウンドで静かに起動',
        runStartup: 'Windows 起動時に自動起動',
        runStartupDesc: 'PC の起動と同時に DS Hub を開始します',
        audioAutoTitle: '音声クイック切替 & 自動化',
        autoUsb: 'USB 接続時にコントローラー音声へ切替',
        autoUsbDesc: '接続時に Windows の既定出力を自動で切り替え',
        autoAux: '3.5 mm AUX 接続時に音声出力を切替',
        autoAuxDesc: 'ヘッドホンを挿した瞬間に自動で出力を切り替え',
        autoRestore: '切断時に PC の音声へ戻す',
        autoRestoreDesc: 'コントローラー切断時に元のスピーカーへ復帰'
      },
      features: {
        eyebrow: '主な機能',
        title: '必要な機能だけを、過不足なく',
        lead: '重たい常駐サービスなしで、PlayStation コントローラー本来の性能を Windows 上で引き出します。',
        cards: [
          {
            title: '最大4台同時接続',
            desc: 'DualShock 4 (v1/v2)、DualSense、DualSense Edge、Sony ワイヤレスアダプター対応。接続中の台数だけ動的に表示し、個別に設定できます。'
          },
          {
            title: 'Bluetooth 3.5 mm AUX 音声',
            desc: '内蔵 SBC エンコーダーで Windows 音声を Bluetooth 経由で DS4 のイヤホン端子へ送信。USB ではネイティブ音声がそのまま使えます。Bluetooth 音声には公式サイトの無料ドライバー VB-CABLE を使用します。'
          },
          {
            title: 'DualSense アダプティブトリガー',
            desc: 'L2・R2 に抵抗・武器・振動・弓の4効果を設定可能。5灯プレイヤー LED、ミュート LED、高精度・クラシック振動をリアルタイム反映。'
          },
          {
            title: 'Xbox 360 & ネイティブ DS4 出力',
            desc: 'XInput (Xbox 360) とネイティブ DualShock 4 モードをワンクリック切替。新旧あらゆる PC ゲームで快適に動作します。'
          },
          {
            title: 'タッチパッドマウス & プロファイル',
            desc: 'タッチパッドをシングル／ダブルタップ対応のマウスとして操作可能。FPS・レース・ストーリー・省電力プロファイルを瞬時に切替。'
          },
          {
            title: '音声自動化 & タスクトレイ',
            desc: 'USB や 3.5 mm イヤホンの接続に合わせて Windows 音声を自動切替し、切断時は元の PC スピーカーへ自動で戻します。'
          }
        ]
      },
      install: {
        eyebrow: '導入手順',
        title: '2ステップですぐにプレイ可能',
        lead: 'インストールしても、インストールせずそのまま実行しても使えます。',
        step1Title: 'DSHub.exe を実行',
        step1Desc: '初回起動時にセットアップ画面が表示されます。ショートカット付きでインストールするか、<strong>ポータブル起動</strong>ですぐに起動できます。',
        step2Title: 'ドライバーを許可してコントローラーを接続',
        step2Desc: '初回起動時に DS Hub が内蔵の <strong>ViGEmBus</strong> ドライバーをオフラインでインストールします（Windows の UAC 確認 1 回）。その後、USB で接続するか Bluetooth でペアリングします。DualShock 4 の Bluetooth 3.5\u00a0mm AUX 音声を使う場合は、<strong>音声 &amp; マイク</strong> タブの <strong>VB-CABLE を入手</strong> をクリックしてください。インストール後に自動検出されます。',
        cardEyebrow: 'Windows',
        shaTitle: 'SHA-256 チェックサム',
        copy: 'コピー',
        copied: 'コピー済み',
        copyFailed: 'コピー失敗',
        downloadExe: 'DSHub.exe をダウンロード'
      },
      footer: {
        tagline: 'Windows向け PlayStation コントローラー管理アプリ',
        download: 'ダウンロード'
      }
    }
  };

  function normalizeLang(raw) {
    if (!raw || typeof raw !== 'string') return null;
    const base = raw.toLowerCase().trim().split(/[-_]/)[0];
    return SUPPORTED.includes(base) ? base : null;
  }

  function detectInitialLang() {
    try {
      const urlParam = new URLSearchParams(window.location.search).get('lang');
      const fromUrl = normalizeLang(urlParam);
      if (fromUrl) return fromUrl;
    } catch (_) {}

    try {
      const fromStorage = normalizeLang(localStorage.getItem('dshub-lang'));
      if (fromStorage) return fromStorage;
    } catch (_) {}

    const navLangs = Array.isArray(navigator.languages) && navigator.languages.length
      ? navigator.languages
      : [navigator.language || navigator.userLanguage || 'en'];

    for (const candidate of navLangs) {
      const matched = normalizeLang(candidate);
      if (matched) return matched;
    }

    return 'en';
  }

  function getByPath(obj, path) {
    return path.split('.').reduce((acc, part) => (acc && acc[part] !== undefined ? acc[part] : null), obj);
  }

  let currentLang = detectInitialLang();

  function t(key, vars) {
    const val = getByPath(TRANSLATIONS[currentLang], key) ?? getByPath(TRANSLATIONS.en, key) ?? key;
    if (typeof val !== 'string' || !vars) return val;
    return val.replace(/\{(\w+)\}/g, (_, k) => (vars[k] !== undefined ? String(vars[k]) : `{${k}}`));
  }

  function applyDomTranslations(lang) {
    currentLang = normalizeLang(lang) || 'en';
    document.documentElement.setAttribute('lang', currentLang);

    const dict = TRANSLATIONS[currentLang];
    document.title = dict.meta.title;
    const setMeta = (selector, value) => {
      const el = document.querySelector(selector);
      if (el && value) el.setAttribute('content', value);
    };
    setMeta('meta[name="description"]', dict.meta.description);
    setMeta('meta[property="og:title"]', dict.meta.title);
    setMeta('meta[property="og:description"]', dict.meta.description);
    setMeta('meta[name="twitter:title"]', dict.meta.title);
    setMeta('meta[name="twitter:description"]', dict.meta.description);
    const OG_LOCALES = { en: 'en_US', tr: 'tr_TR', de: 'de_DE', es: 'es_ES', ja: 'ja_JP' };
    setMeta('meta[property="og:locale"]', OG_LOCALES[currentLang]);

    document.querySelectorAll('[data-i18n]').forEach((el) => {
      const key = el.getAttribute('data-i18n');
      const text = t(key);
      if (typeof text === 'string') el.textContent = text;
    });

    document.querySelectorAll('[data-i18n-html]').forEach((el) => {
      const key = el.getAttribute('data-i18n-html');
      const html = t(key);
      if (typeof html === 'string') el.innerHTML = html;
    });

    document.querySelectorAll('[data-i18n-aria]').forEach((el) => {
      const key = el.getAttribute('data-i18n-aria');
      const val = t(key);
      if (typeof val === 'string') el.setAttribute('aria-label', val);
    });

    const select = document.getElementById('lang-select');
    if (select && select.value !== currentLang) select.value = currentLang;

    document.querySelectorAll('[data-lang-btn]').forEach((btn) => {
      const active = btn.getAttribute('data-lang-btn') === currentLang;
      btn.setAttribute('aria-current', active ? 'true' : 'false');
      btn.classList.toggle('is-active', active);
    });

    window.dispatchEvent(new CustomEvent('dshub:langchange', { detail: { lang: currentLang } }));
  }

  window.DSHubI18n = {
    supported: SUPPORTED,
    getLang: () => currentLang,
    t,
    setLang(lang, persist = true) {
      const normalized = normalizeLang(lang);
      if (!normalized) return;
      if (persist) {
        try {
          localStorage.setItem('dshub-lang', normalized);
        } catch (_) {}
      }
      applyDomTranslations(normalized);
    },
    init() {
      applyDomTranslations(currentLang);
    }
  };
})();
