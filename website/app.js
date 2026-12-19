(() => {
  'use strict';

  const root = document.documentElement;
  const liveStatus = document.getElementById('live-status');
  const reducedMotionQuery = window.matchMedia('(prefers-reduced-motion: reduce)');
  const i18n = window.DSHubI18n;
  const t = (key, vars) => (i18n ? i18n.t(key, vars) : key);

  function announce(message) {
    if (!liveStatus) return;
    liveStatus.textContent = '';
    requestAnimationFrame(() => {
      liveStatus.textContent = message;
    });
  }

  function formatPct(n) {
    const lang = i18n ? i18n.getLang() : 'en';
    if (lang === 'tr') return `%${n}`;
    if (lang === 'de' || lang === 'es') return `${n} %`;
    return `${n}%`;
  }

  /* ========================================================================
     1. Language Controls
     ======================================================================== */
  const langSelect = document.getElementById('lang-select');
  if (langSelect && i18n) {
    langSelect.addEventListener('change', () => {
      i18n.setLang(langSelect.value, true);
      announce(t('a11y.langChanged'));
    });
  }

  document.querySelectorAll('[data-lang-btn]').forEach((btn) => {
    btn.addEventListener('click', () => {
      if (!i18n) return;
      i18n.setLang(btn.getAttribute('data-lang-btn'), true);
      announce(t('a11y.langChanged'));
    });
  });

  /* ========================================================================
     2. Theme Switcher (Zero-Smear Transition Suppression)
     ======================================================================== */
  const themeBtn = document.getElementById('theme-toggle');
  const metaTheme = document.querySelector('meta[name="theme-color"]');

  function syncThemeMeta(theme) {
    if (themeBtn) {
      themeBtn.setAttribute(
        'aria-label',
        theme === 'dark' ? t('a11y.toLight') : t('a11y.toDark')
      );
    }
    if (metaTheme) {
      metaTheme.setAttribute('content', theme === 'dark' ? '#0d1017' : '#f8f9fc');
    }
  }

  if (themeBtn) {
    themeBtn.addEventListener('click', () => {
      const current = root.getAttribute('data-theme') || 'dark';
      const next = current === 'dark' ? 'light' : 'dark';

      root.setAttribute('data-theme-switching', '');
      void getComputedStyle(root).color;
      root.setAttribute('data-theme', next);
      syncThemeMeta(next);

      try {
        localStorage.setItem('dshub-theme', next);
      } catch (_) {}

      requestAnimationFrame(() => {
        requestAnimationFrame(() => {
          root.removeAttribute('data-theme-switching');
        });
      });

      announce(next === 'dark' ? t('a11y.themeDarkOn') : t('a11y.themeLightOn'));
    });
  }

  /* ------------------------------------------------------------------------
     2b. Mobile navigation (the inline nav is hidden below 760px)
     ------------------------------------------------------------------------ */
  const navToggle = document.getElementById('nav-toggle');
  const siteNav = document.getElementById('site-nav');
  if (navToggle && siteNav) {
    const setNavOpen = (open) => {
      navToggle.setAttribute('aria-expanded', String(open));
      siteNav.classList.toggle('is-open', open);
    };
    navToggle.addEventListener('click', () => {
      setNavOpen(navToggle.getAttribute('aria-expanded') !== 'true');
    });
    siteNav.addEventListener('click', (e) => {
      if (e.target.closest('a')) setNavOpen(false);
    });
    document.addEventListener('keydown', (e) => {
      if (e.key === 'Escape' && navToggle.getAttribute('aria-expanded') === 'true') {
        setNavOpen(false);
        navToggle.focus();
      }
    });
    document.addEventListener('click', (e) => {
      if (!siteNav.contains(e.target) && !navToggle.contains(e.target)) setNavOpen(false);
    });
  }

  /* ========================================================================
     3. Capability-Aware Controller Slots & Profiles
     ======================================================================== */
  const PROFILE_CFG = {
    default: { mode: 'Xbox360', hue: 219, brightness: 85, batteryAuto: false, deadzone: 8, trigger: 'Off', triggerStrength: 70 },
    fps:     { mode: 'Xbox360', hue: 0,   brightness: 70, batteryAuto: false, deadzone: 3, trigger: 'Off', triggerStrength: 50 },
    racing:  { mode: 'Xbox360', hue: 25,  brightness: 85, batteryAuto: false, deadzone: 4, trigger: 'Resistance', triggerStrength: 75 },
    story:   { mode: 'DualShock4', hue: 271, brightness: 90, batteryAuto: false, deadzone: 8, trigger: 'Weapon', triggerStrength: 75 },
    eco:     { mode: 'Xbox360', hue: 142, brightness: 25, batteryAuto: true,  deadzone: 8, trigger: 'Off', triggerStrength: 50 }
  };

  const SLOTS = [
    {
      label: 'DualSense · USB',
      shortMeta: 'DS5 · USB',
      charging: false,
      isDualSense: true,
      isUsb: true,
      battery: 86,
      mode: 'Xbox360',
      profile: 'default',
      hue: 219,
      brightness: 85,
      ledOff: false,
      batteryAuto: false,
      pled: 1,
      deadzone: 8,
      trigger: 'Off',
      triggerStrength: 70,
      audioBannerKey: 'wb.audioBannerDs5Usb',
      auxEndpoint: 'DualSense Wireless Controller (USB Audio)',
      micEndpointKey: 'wb.micSubDs5'
    },
    {
      label: 'DualShock 4 v2 · Bluetooth',
      shortMeta: 'DS4 v2 · BT',
      charging: false,
      isDualSense: false,
      isUsb: false,
      battery: 64,
      mode: 'Xbox360',
      profile: 'fps',
      hue: 0,
      brightness: 75,
      ledOff: false,
      batteryAuto: false,
      pled: 2,
      deadzone: 6,
      trigger: 'Off',
      triggerStrength: 50,
      audioBannerKey: 'wb.audioBannerDs4Bt',
      auxEndpoint: 'DS4 Bluetooth AUX',
      micEndpointKey: 'wb.micSubDs4Bt'
    },
    {
      label: 'DualShock 4 v2 · USB',
      shortMeta: 'DS4 v2 · USB',
      charging: true,
      isDualSense: false,
      isUsb: true,
      battery: 100,
      mode: 'DualShock4',
      profile: 'eco',
      hue: 142,
      brightness: 80,
      ledOff: false,
      batteryAuto: true,
      pled: 3,
      deadzone: 8,
      trigger: 'Off',
      triggerStrength: 50,
      audioBannerKey: 'wb.audioBannerDs4Usb',
      auxEndpoint: 'Wireless Controller (USB Audio)',
      micEndpointKey: 'wb.micSubDs4Usb'
    },
    {
      label: 'DualSense Edge · USB',
      shortMeta: 'Edge · USB',
      charging: false,
      isDualSense: true,
      isUsb: true,
      battery: 92,
      mode: 'DualShock4',
      profile: 'story',
      hue: 271,
      brightness: 90,
      ledOff: false,
      batteryAuto: false,
      pled: 4,
      deadzone: 8,
      trigger: 'Bow',
      triggerStrength: 75,
      audioBannerKey: 'wb.audioBannerEdgeUsb',
      auxEndpoint: 'DualSense Edge Controller (USB Audio)',
      micEndpointKey: 'wb.micSubDs5'
    }
  ];

  let activeSlotIdx = 0;

  function hslToHex(h, s, l) {
    s /= 100;
    l /= 100;
    const k = (n) => (n + h / 30) % 12;
    const a = s * Math.min(l, 1 - l);
    const f = (n) => l - a * Math.max(-1, Math.min(k(n) - 3, Math.min(9 - k(n), 1)));
    const toHex = (x) => Math.round(x * 255).toString(16).padStart(2, '0');
    return `#${toHex(f(0))}${toHex(f(8))}${toHex(f(4))}`.toUpperCase();
  }

  function getBatterySliceColor(pct, charging) {
    if (charging) return '#38BDF8';
    if (pct > 80) return '#22C55E';
    if (pct > 60) return '#84CC16';
    if (pct > 40) return '#EAB308';
    if (pct > 20) return '#F97316';
    return '#EF4444';
  }

  /* ========================================================================
     4. Dynamic Segmented Tabs with Sliding Indicator
     ======================================================================== */
  const tabs = Array.from(document.querySelectorAll('.tab-btn'));
  const panels = Array.from(document.querySelectorAll('.wb-panel'));
  const indicator = document.querySelector('.tab-indicator');
  const dualSenseTab = document.getElementById('tab-dualsense');

  function visibleTabs() {
    return tabs.filter((tab) => !tab.hidden);
  }

  function positionIndicator(activeTab) {
    if (!indicator || !activeTab || activeTab.hidden) return;
    const offsetX = activeTab.offsetLeft - 4;
    indicator.style.width = `${activeTab.offsetWidth}px`;
    indicator.style.transform = `translateX(${offsetX}px)`;
  }

  function repositionActiveIndicator() {
    const active = tabs.find((tab) => tab.getAttribute('aria-selected') === 'true');
    requestAnimationFrame(() => positionIndicator(active));
  }

  function selectTab(tab, focusTab = false) {
    if (!tab || tab.hidden) return;
    tabs.forEach((item) => {
      const isSelected = item === tab;
      item.setAttribute('aria-selected', String(isSelected));
      item.tabIndex = isSelected ? 0 : -1;
    });

    const targetId = tab.getAttribute('aria-controls');
    panels.forEach((panel) => {
      panel.hidden = panel.id !== targetId;
    });

    positionIndicator(tab);
    if (focusTab && tab.scrollIntoView) {
      tab.scrollIntoView({
        behavior: reducedMotionQuery.matches ? 'auto' : 'smooth',
        inline: 'nearest',
        block: 'nearest'
      });
    }
    if (focusTab) tab.focus();
    if (typeof syncVuTimer === 'function') syncVuTimer();
  }

  tabs.forEach((tab) => {
    tab.addEventListener('click', () => selectTab(tab));
    tab.addEventListener('keydown', (e) => {
      const vis = visibleTabs();
      const idx = vis.indexOf(tab);
      let nextIdx = null;
      if (e.key === 'ArrowRight') nextIdx = (idx + 1) % vis.length;
      else if (e.key === 'ArrowLeft') nextIdx = (idx - 1 + vis.length) % vis.length;
      else if (e.key === 'Home') nextIdx = 0;
      else if (e.key === 'End') nextIdx = vis.length - 1;

      if (nextIdx !== null) {
        e.preventDefault();
        selectTab(vis[nextIdx], true);
      }
    });
  });

  window.addEventListener('resize', repositionActiveIndicator);
  if (window.ResizeObserver) {
    const tabList = document.querySelector('.segmented-tabs');
    if (tabList) new ResizeObserver(repositionActiveIndicator).observe(tabList);
  }
  if (document.fonts && document.fonts.ready) {
    document.fonts.ready.then(repositionActiveIndicator);
  }

  /* ========================================================================
     5. Slots, Power Button, Lightbar, Modes, Profiles & Capabilities
     ======================================================================== */
  const connLabel = document.getElementById('wb-conn-label');
  const subtitleEl = document.getElementById('wb-subtitle');
  const batteryText = document.getElementById('wb-battery-text');
  const batteryPill = document.querySelector('.wb-battery-pill');
  const powerBtn = document.getElementById('wb-start-stop');
  const hexText = document.getElementById('wb-hex-text');
  const colorChip = document.getElementById('wb-color-chip');
  const auraEl = document.getElementById('controller-aura');
  const lightPaths = document.querySelectorAll('.ctrl-lightbar');
  const hueSlider = document.getElementById('wb-hue-slider');
  const hueVal = document.getElementById('wb-hue-val');
  const brightSlider = document.getElementById('wb-bright-slider');
  const brightVal = document.getElementById('wb-bright-val');
  const ledOffBtn = document.getElementById('wb-led-off');
  const batteryColorToggle = document.getElementById('wb-battery-color-toggle');
  const paletteControls = document.getElementById('wb-palette-controls');
  const swatchBtns = Array.from(document.querySelectorAll('.swatch-btn'));
  const slotBtns = Array.from(document.querySelectorAll('.slot-card'));
  const modeBtns = Array.from(document.querySelectorAll('.mode-card[data-mode]'));
  const profileBtns = Array.from(document.querySelectorAll('.pill-btn[data-profile]'));
  const activeProfileBadge = document.getElementById('wb-active-profile');
  const profileSummaryEl = document.getElementById('wb-profile-summary');

  const audioBannerText = document.getElementById('wb-audio-banner-text');
  const auxEndpointEl = document.getElementById('wb-aux-endpoint');
  const micEndpointEl = document.getElementById('wb-mic-endpoint');
  const btAudioRow = document.getElementById('wb-bt-audio-row');
  const micSrcSection = document.getElementById('wb-mic-src-section');
  const micDspRow = document.getElementById('wb-mic-dsp-row');
  const btMicNote = document.getElementById('wb-bt-mic-note');
  const chipMute = document.getElementById('wb-chip-mute');

  let serviceRunning = true;

  function updatePowerUI() {
    if (!powerBtn) return;
    powerBtn.setAttribute('aria-pressed', String(serviceRunning));
    powerBtn.textContent = serviceRunning ? t('wb.stop') : t('wb.start');
  }

  if (powerBtn) {
    powerBtn.addEventListener('click', () => {
      serviceRunning = !serviceRunning;
      updatePowerUI();
      updateModeUI();
    });
  }

  function updateSlotLabels() {
    const prefix = t('wb.slotPrefix');
    slotBtns.forEach((btn, i) => {
      const slot = SLOTS[i];
      const nameEl = btn.querySelector('.slot-name');
      const batEl = btn.querySelector('.slot-bat');
      const metaEl = btn.querySelector('.slot-meta');
      if (nameEl) nameEl.textContent = `${prefix} ${i + 1}`;
      if (batEl && slot) {
        const bolt = slot.charging ? '⚡' : '';
        batEl.textContent = `${bolt}${formatPct(slot.battery)}`;
      }
      if (metaEl && slot) {
        metaEl.textContent = slot.shortMeta;
      }
    });
  }

  function updateLightbarUI() {
    const slot = SLOTS[activeSlotIdx];
    const effectiveBright = slot.ledOff && !slot.batteryAuto ? 0 : slot.brightness;
    const hex = slot.batteryAuto
      ? getBatterySliceColor(slot.battery, slot.charging)
      : slot.ledOff
        ? '#000000'
        : hslToHex(slot.hue, 92, 62);

    if (hexText) {
      hexText.textContent = slot.batteryAuto
        ? `${hex} (${t('wb.batteryTag')})`
        : slot.ledOff
          ? t('wb.ledOffLabel')
          : hex;
    }
    if (colorChip) {
      colorChip.style.backgroundColor = slot.ledOff && !slot.batteryAuto ? 'transparent' : hex;
      colorChip.style.opacity =
        slot.ledOff && !slot.batteryAuto ? '0.35' : String(Math.max(0.25, effectiveBright / 100));
    }
    if (auraEl) {
      auraEl.style.backgroundColor = hex;
      auraEl.style.opacity =
        slot.ledOff && !slot.batteryAuto ? '0' : String((effectiveBright / 100) * 0.32);
    }
    lightPaths.forEach((p) => {
      p.style.stroke = hex;
      p.style.opacity =
        slot.ledOff && !slot.batteryAuto ? '0.12' : String(Math.max(0.2, effectiveBright / 100));
    });

    if (hueSlider) hueSlider.value = String(slot.hue);
    if (hueVal) hueVal.textContent = `${slot.hue}°`;
    if (brightSlider) brightSlider.value = String(slot.brightness);
    if (brightVal) brightVal.textContent = formatPct(slot.brightness);
    if (ledOffBtn) ledOffBtn.setAttribute('aria-pressed', String(slot.ledOff));
    if (batteryColorToggle) batteryColorToggle.setAttribute('aria-checked', String(slot.batteryAuto));
    if (paletteControls) {
      paletteControls.classList.toggle('is-auto', slot.batteryAuto);
      // pointer-events alone does not stop keyboard users: make the subtree inert
      paletteControls.inert = slot.batteryAuto;
      paletteControls.setAttribute('aria-disabled', String(slot.batteryAuto));
    }

    const activeSlotDot = slotBtns[activeSlotIdx]?.querySelector('.slot-dot');
    if (activeSlotDot) {
      // LED off: show a hollow dot instead of keeping the stale colour
      const off = slot.ledOff && !slot.batteryAuto;
      activeSlotDot.style.setProperty('--slot-color', off ? 'transparent' : hex);
      activeSlotDot.classList.toggle('is-off', off);
    }

    swatchBtns.forEach((btn) => {
      const h = Number(btn.dataset.hue);
      const selected = !slot.ledOff && !slot.batteryAuto && Math.abs(h - slot.hue) <= 4;
      btn.classList.toggle('is-selected', selected);
      btn.setAttribute('aria-pressed', String(selected));
    });
  }

  function updateModeUI() {
    const slot = SLOTS[activeSlotIdx];
    modeBtns.forEach((btn) => {
      btn.setAttribute('aria-checked', String(btn.dataset.mode === slot.mode));
    });
    if (subtitleEl) {
      if (!serviceRunning) {
        subtitleEl.textContent = t('wb.pausedSub');
      } else {
        const outText = slot.mode === 'Xbox360' ? t('wb.outXboxSub') : t('wb.outDs4Sub');
        const audioText = slot.isUsb ? t('wb.audioUsbSub') : t('wb.audioBtSub');
        subtitleEl.textContent = `${outText} · ${audioText}`;
      }
    }
  }

  function updateProfileUI() {
    const slot = SLOTS[activeSlotIdx];
    profileBtns.forEach((btn) => {
      const selected = btn.dataset.profile === slot.profile;
      btn.classList.toggle('is-selected', selected);
      btn.setAttribute('aria-pressed', String(selected));
    });
    if (activeProfileBadge) activeProfileBadge.textContent = t(`wb.profiles.${slot.profile}.name`);
    if (profileSummaryEl) profileSummaryEl.textContent = t(`wb.profiles.${slot.profile}.summary`);
  }

  function updateCapabilityUI() {
    const slot = SLOTS[activeSlotIdx];

    if (dualSenseTab) {
      const wasSelected = dualSenseTab.getAttribute('aria-selected') === 'true';
      dualSenseTab.hidden = !slot.isDualSense;
      if (!slot.isDualSense && wasSelected) {
        selectTab(tabs[0]);
      } else {
        repositionActiveIndicator();
      }
    }

    if (audioBannerText) audioBannerText.textContent = t(slot.audioBannerKey);
    if (auxEndpointEl) auxEndpointEl.textContent = slot.auxEndpoint;
    if (micEndpointEl) micEndpointEl.textContent = t(slot.micEndpointKey);

    const isDs4Bt = !slot.isDualSense && !slot.isUsb;
    const isDs5Usb = slot.isDualSense && slot.isUsb;

    if (btAudioRow) btAudioRow.hidden = !isDs4Bt;
    if (btMicNote) btMicNote.hidden = !isDs4Bt;
    if (micSrcSection) micSrcSection.hidden = !isDs5Usb;
    if (micDspRow) micDspRow.hidden = !isDs5Usb;
    if (chipMute) chipMute.hidden = !slot.isDualSense;
  }

  function renderSlot() {
    const slot = SLOTS[activeSlotIdx];
    slotBtns.forEach((btn, i) => {
      btn.setAttribute('aria-checked', String(i === activeSlotIdx));
    });
    if (connLabel) connLabel.textContent = slot.label;
    if (batteryText) batteryText.textContent = formatPct(slot.battery);
    if (batteryPill) batteryPill.setAttribute('aria-label', t('a11y.batteryAria', { n: slot.battery }));

    updateSlotLabels();
    updatePowerUI();
    updateCapabilityUI();
    updateModeUI();
    updateProfileUI();
    updateLightbarUI();
    renderPlayerLeds(slot.pled);
    setTriggerState(slot.trigger, slot.triggerStrength);
    setDeadzone(slot.deadzone);
  }

  slotBtns.forEach((btn, idx) => {
    btn.addEventListener('click', () => {
      activeSlotIdx = idx;
      renderSlot();
    });
  });

  modeBtns.forEach((btn) => {
    btn.addEventListener('click', () => {
      SLOTS[activeSlotIdx].mode = btn.dataset.mode;
      updateModeUI();
    });
  });

  profileBtns.forEach((btn) => {
    btn.addEventListener('click', () => {
      const key = btn.dataset.profile;
      const p = PROFILE_CFG[key];
      if (!p) return;
      const slot = SLOTS[activeSlotIdx];
      slot.profile = key;
      slot.mode = p.mode;
      slot.hue = p.hue;
      slot.brightness = p.brightness;
      slot.batteryAuto = p.batteryAuto;
      slot.ledOff = false;
      slot.deadzone = p.deadzone;
      slot.trigger = p.trigger;
      slot.triggerStrength = p.triggerStrength;
      renderSlot();
    });
  });

  swatchBtns.forEach((btn) => {
    btn.addEventListener('click', () => {
      const slot = SLOTS[activeSlotIdx];
      slot.hue = Number(btn.dataset.hue);
      slot.ledOff = false;
      slot.batteryAuto = false;
      if (slot.brightness === 0) slot.brightness = 85;
      updateLightbarUI();
    });
  });

  if (hueSlider) {
    hueSlider.addEventListener('input', () => {
      const slot = SLOTS[activeSlotIdx];
      slot.hue = Number(hueSlider.value);
      slot.ledOff = false;
      slot.batteryAuto = false;
      updateLightbarUI();
    });
  }

  if (brightSlider) {
    brightSlider.addEventListener('input', () => {
      const slot = SLOTS[activeSlotIdx];
      slot.brightness = Number(brightSlider.value);
      slot.ledOff = slot.brightness === 0;
      updateLightbarUI();
    });
  }

  if (ledOffBtn) {
    ledOffBtn.addEventListener('click', () => {
      const slot = SLOTS[activeSlotIdx];
      slot.batteryAuto = false;
      slot.ledOff = !slot.ledOff;
      updateLightbarUI();
    });
  }

  if (batteryColorToggle) {
    batteryColorToggle.addEventListener('click', () => {
      const slot = SLOTS[activeSlotIdx];
      slot.batteryAuto = !slot.batteryAuto;
      updateLightbarUI();
    });
  }

  const tpSens = document.getElementById('wb-tp-sens');
  const tpSensVal = document.getElementById('wb-tp-sens-val');
  if (tpSens && tpSensVal) {
    tpSens.addEventListener('input', () => {
      tpSensVal.textContent = `${Number(tpSens.value).toFixed(1)}×`;
    });
  }

  /* ========================================================================
     6. Audio & Microphone Controls + Pauseable Live VU Meter
     ======================================================================== */
  const pctSliders = [
    ['wb-aux-slider', 'wb-aux-val'],
    ['wb-spk-slider', 'wb-spk-val'],
    ['wb-mic-slider', 'wb-mic-val']
  ];

  function syncPercentSliders() {
    pctSliders.forEach(([sId, vId]) => {
      const s = document.getElementById(sId);
      const v = document.getElementById(vId);
      if (s && v) v.textContent = formatPct(s.value);
    });
  }

  pctSliders.forEach(([sId, vId]) => {
    const s = document.getElementById(sId);
    const v = document.getElementById(vId);
    if (!s || !v) return;
    s.addEventListener('input', () => {
      v.textContent = formatPct(s.value);
    });
  });

  function bindPillRadioGroup(selector) {
    const btns = Array.from(document.querySelectorAll(selector));
    btns.forEach((btn) => {
      btn.addEventListener('click', () => {
        btns.forEach((b) => {
          const active = b === btn;
          b.classList.toggle('is-selected', active);
          b.setAttribute('aria-checked', String(active));
        });
      });
    });
  }

  bindPillRadioGroup('[data-audio-path]');
  bindPillRadioGroup('[data-mic-src]');

  document.querySelectorAll('.switch').forEach((sw) => {
    if (sw.id === 'wb-battery-color-toggle') return;
    sw.addEventListener('click', () => {
      const checked = sw.getAttribute('aria-checked') === 'true';
      sw.setAttribute('aria-checked', String(!checked));
    });
  });

  const vuFill = document.getElementById('wb-vu-fill');
  const vuDb = document.getElementById('wb-vu-db');
  const vuMeter = document.getElementById('wb-vu-meter');
  const vuPauseBtn = document.getElementById('wb-vu-pause');
  const micMuteBtn = document.getElementById('wb-mic-mute');
  const micGainSlider = document.getElementById('wb-mic-slider');

  let vuPaused = reducedMotionQuery.matches;
  let micMuted = false;
  let vuPhase = 0;

  function syncVuButtons() {
    if (vuPauseBtn) {
      vuPauseBtn.setAttribute('aria-pressed', String(vuPaused));
      vuPauseBtn.textContent = vuPaused ? t('wb.resume') : t('wb.pause');
    }
    if (micMuteBtn) {
      micMuteBtn.setAttribute('aria-pressed', String(micMuted));
      micMuteBtn.textContent = micMuted ? t('wb.unmute') : t('wb.mute');
    }
  }

  if (vuPauseBtn) {
    vuPauseBtn.addEventListener('click', () => {
      vuPaused = !vuPaused;
      syncVuButtons();
      syncVuTimer();
    });
  }

  if (micMuteBtn) {
    micMuteBtn.addEventListener('click', () => {
      micMuted = !micMuted;
      syncVuButtons();
      if (micMuted && vuFill && vuDb && vuMeter) {
        vuFill.style.width = '0%';
        vuDb.textContent = '-∞ dB';
        vuMeter.setAttribute('aria-valuenow', '0');
      } else if (!micMuted) {
        vuTick(true); // paused + unmuted: show a level instead of staying at 0% / -∞ dB
      }
      syncVuTimer();
    });
  }

  let vuTimer = null;
  function vuTick(force) {
    if ((!force && vuPaused) || micMuted || !vuFill || !vuDb || !vuMeter) return;
    const panelAudio = document.getElementById('panel-audio');
    if (!force && panelAudio && panelAudio.hidden) return;

    vuPhase += 0.35;
    const gain = micGainSlider ? Number(micGainSlider.value) / 100 : 0.85;
    const wave =
      0.32 +
      0.26 * Math.sin(vuPhase) +
      0.16 * Math.sin(vuPhase * 2.7 + 1.1) +
      0.08 * Math.cos(vuPhase * 4.3);
    const pct = Math.max(4, Math.min(96, Math.round(wave * gain * 100)));
    const db = Math.round(-48 + (pct / 100) * 44);

    vuFill.style.width = `${pct}%`;
    vuDb.textContent = `${db} dB`;
    vuMeter.setAttribute('aria-valuenow', String(pct));
  }

  let vuInViewport = true;
  function syncVuTimer() {
    const panelAudio = document.getElementById('panel-audio');
    const audioVisible = !panelAudio || !panelAudio.hidden;
    const shouldRun = !document.hidden && vuInViewport && audioVisible && !vuPaused && !micMuted;
    if (shouldRun && !vuTimer) vuTimer = setInterval(vuTick, 110);
    else if (!shouldRun && vuTimer) {
      clearInterval(vuTimer);
      vuTimer = null;
    }
  }
  if (window.IntersectionObserver && vuMeter) {
    new IntersectionObserver((entries) => {
      vuInViewport = entries.some((entry) => entry.isIntersecting);
      syncVuTimer();
    }, { threshold: 0.05 }).observe(vuMeter);
  }
  document.addEventListener('visibilitychange', syncVuTimer);
  syncVuTimer();

  /* ========================================================================
     7. DualSense Adaptive Triggers Visualizer & Player LEDs
     ======================================================================== */
  const triggerBtns = Array.from(document.querySelectorAll('[data-trigger]'));
  const triggerStrSlider = document.getElementById('wb-trigger-str');
  const triggerStrVal = document.getElementById('wb-trigger-str-val');
  const triggerStrBadge = document.getElementById('wb-trigger-strength-badge');
  const triggerPullSlider = document.getElementById('wb-trigger-pull');
  const triggerPullVal = document.getElementById('wb-trigger-pull-val');
  const triggerDescEl = document.getElementById('wb-trigger-desc');
  const triggerForceEl = document.getElementById('wb-trigger-force');
  const curveLine = document.getElementById('trigger-curve-line');
  const curveArea = document.getElementById('trigger-curve-area');
  const pullLine = document.getElementById('trigger-pull-line');
  const pullDot = document.getElementById('trigger-pull-dot');

  let currentTriggerMode = 'Weapon';
  let currentTriggerStrength = 70;

  function evalTriggerForce(mode, strengthPct, pull) {
    const s = strengthPct / 100;
    if (mode === 'Off') return 0.03;
    if (mode === 'Resistance') {
      return Math.min(1, (0.12 + 0.88 * Math.pow(pull, 1.15)) * s);
    }
    if (mode === 'Weapon') {
      if (pull < 0.22) return 0.06;
      if (pull < 0.56) return Math.min(1, (0.28 + ((pull - 0.22) / 0.34) * 0.72) * s);
      if (pull < 0.64) return Math.max(0.12, (1 - (pull - 0.56) / 0.08) * 0.85 * s);
      return 0.14 * s;
    }
    if (mode === 'Vibration') {
      if (pull < 0.15) return 0.06;
      const pulse = 0.55 + 0.35 * Math.sin((pull - 0.15) * Math.PI * 10);
      return Math.min(1, pulse * s);
    }
    if (mode === 'Bow') {
      return Math.min(1, (0.1 + 0.9 * Math.pow(pull, 1.85)) * s);
    }
    return 0;
  }

  function renderTriggerGraph() {
    if (!curveLine || !curveArea) return;
    const W = 280;
    const yBottom = 78;
    const yTop = 12;
    const steps = 56;

    const pts = [];
    for (let i = 0; i <= steps; i++) {
      const pull = i / steps;
      const f = evalTriggerForce(currentTriggerMode, currentTriggerStrength, pull);
      const x = (pull * W).toFixed(1);
      const y = (yBottom - f * (yBottom - yTop)).toFixed(1);
      pts.push(`${x},${y}`);
    }

    const lineD = `M ${pts.join(' L ')}`;
    const areaD = `${lineD} L ${W},${yBottom} L 0,${yBottom} Z`;
    curveLine.setAttribute('d', lineD);
    curveArea.setAttribute('d', areaD);

    const pullPct = triggerPullSlider ? Number(triggerPullSlider.value) : 38;
    const pull = pullPct / 100;
    const f = evalTriggerForce(currentTriggerMode, currentTriggerStrength, pull);
    const px = (pull * W).toFixed(1);
    const py = (yBottom - f * (yBottom - yTop)).toFixed(1);

    if (pullLine) {
      pullLine.setAttribute('x1', px);
      pullLine.setAttribute('x2', px);
    }
    if (pullDot) {
      pullDot.setAttribute('cx', px);
      pullDot.setAttribute('cy', py);
    }
    if (triggerPullVal) triggerPullVal.textContent = formatPct(pullPct);
    if (triggerForceEl) triggerForceEl.textContent = t('wb.resistanceReadout', { n: Math.round(f * 100) });
    if (triggerDescEl) triggerDescEl.textContent = t(`wb.triggerDesc.${currentTriggerMode}`);
  }

  function setTriggerState(mode, strength) {
    currentTriggerMode = mode;
    currentTriggerStrength = strength;
    triggerBtns.forEach((b) => {
      const active = b.dataset.trigger === mode;
      b.classList.toggle('is-selected', active);
      b.setAttribute('aria-checked', String(active));
    });
    if (triggerStrSlider) triggerStrSlider.value = String(strength);
    if (triggerStrVal) triggerStrVal.textContent = formatPct(strength);
    if (triggerStrBadge) triggerStrBadge.textContent = t('wb.strengthBadge', { n: strength });
    renderTriggerGraph();
  }

  triggerBtns.forEach((btn) => {
    btn.addEventListener('click', () => {
      SLOTS[activeSlotIdx].trigger = btn.dataset.trigger;
      setTriggerState(btn.dataset.trigger, currentTriggerStrength);
    });
  });

  if (triggerStrSlider) {
    triggerStrSlider.addEventListener('input', () => {
      const v = Number(triggerStrSlider.value);
      SLOTS[activeSlotIdx].triggerStrength = v;
      setTriggerState(currentTriggerMode, v);
    });
  }

  if (triggerPullSlider) {
    triggerPullSlider.addEventListener('input', renderTriggerGraph);
  }

  const PLED_PATTERNS = {
    0: [false, false, false, false, false],
    1: [false, false, true, false, false],
    2: [false, true, false, true, false],
    3: [true, false, true, false, true],
    4: [true, true, false, true, true],
    5: [true, true, true, true, true]
  };

  const pledBtns = Array.from(document.querySelectorAll('[data-pled]'));
  const pledDots = Array.from(document.querySelectorAll('#wb-pled-preview .pled-dot'));
  const ctrlPleds = Array.from(document.querySelectorAll('#ctrl-player-leds .ctrl-pled'));

  function renderPlayerLeds(count) {
    const pattern = PLED_PATTERNS[count] || PLED_PATTERNS[1];
    pledBtns.forEach((b) => {
      const active = Number(b.dataset.pled) === count;
      b.classList.toggle('is-selected', active);
      b.setAttribute('aria-checked', String(active));
    });
    pledDots.forEach((dot, i) => dot.classList.toggle('is-on', pattern[i]));
    ctrlPleds.forEach((dot, i) => dot.classList.toggle('is-lit', pattern[i]));
  }

  pledBtns.forEach((btn) => {
    btn.addEventListener('click', () => {
      const count = Number(btn.dataset.pled);
      SLOTS[activeSlotIdx].pled = count;
      renderPlayerLeds(count);
    });
  });

  const hapticBtns = Array.from(document.querySelectorAll('[data-haptic]'));
  hapticBtns.forEach((btn) => {
    btn.addEventListener('click', () => {
      hapticBtns.forEach((b) => b.setAttribute('aria-checked', String(b === btn)));
    });
  });

  /* ========================================================================
     8. Analog Stick & Deadzone Interactive Simulator
     ======================================================================== */
  const stickPad = document.getElementById('stick-pad');
  const stickDzCircle = document.getElementById('stick-deadzone');
  const stickRawDot = document.getElementById('stick-raw-dot');
  const stickOutDot = document.getElementById('stick-out-dot');
  const stickCoords = document.getElementById('wb-stick-coords');
  const dzSlider = document.getElementById('wb-dz-slider');
  const dzVal = document.getElementById('wb-dz-val');
  const driftBtn = document.getElementById('stick-nudge-drift');
  const resetStickBtn = document.getElementById('stick-reset');

  let rawX = 0;
  let rawY = 0;
  let deadzonePct = 12;
  let isDraggingStick = false;

  function renderStick() {
    if (!stickDzCircle || !stickRawDot || !stickOutDot || !stickCoords) return;

    const dz = deadzonePct / 100;
    const dzDiam = `${Math.max(4, deadzonePct * 2)}%`;
    stickDzCircle.style.width = dzDiam;
    stickDzCircle.style.height = dzDiam;

    const mag = Math.hypot(rawX, rawY);
    let outX = 0;
    let outY = 0;
    if (mag > dz && dz < 1) {
      const scaled = (mag - dz) / (1 - dz);
      outX = (rawX / mag) * Math.min(1, scaled);
      outY = (rawY / mag) * Math.min(1, scaled);
    }

    const rPct = 44;
    stickRawDot.style.left = `${50 + rawX * rPct}%`;
    stickRawDot.style.top = `${50 + rawY * rPct}%`;
    stickOutDot.style.left = `${50 + outX * rPct}%`;
    stickOutDot.style.top = `${50 + outY * rPct}%`;

    const fmt = (n) => (n >= 0 ? `+${n.toFixed(2)}` : n.toFixed(2));
    stickCoords.textContent = `X: ${fmt(outX)}  Y: ${fmt(-outY)}`;
  }

  function setDeadzone(pct) {
    deadzonePct = pct;
    if (dzSlider) dzSlider.value = String(pct);
    if (dzVal) dzVal.textContent = formatPct(pct);
    renderStick();
  }

  function updateStickFromPointer(e) {
    if (!stickPad) return;
    const rect = stickPad.getBoundingClientRect();
    const cx = rect.left + rect.width / 2;
    const cy = rect.top + rect.height / 2;
    const radius = rect.width / 2 - 8;
    let nx = (e.clientX - cx) / radius;
    let ny = (e.clientY - cy) / radius;
    const len = Math.hypot(nx, ny);
    if (len > 1) {
      nx /= len;
      ny /= len;
    }
    rawX = nx;
    rawY = ny;
    renderStick();
  }

  if (stickPad) {
    stickPad.addEventListener('pointerdown', (e) => {
      isDraggingStick = true;
      stickPad.setPointerCapture(e.pointerId);
      updateStickFromPointer(e);
    });
    stickPad.addEventListener('pointermove', (e) => {
      if (isDraggingStick) updateStickFromPointer(e);
    });
    const endDrag = () => {
      isDraggingStick = false;
    };
    stickPad.addEventListener('pointerup', endDrag);
    stickPad.addEventListener('pointercancel', endDrag);

    stickPad.addEventListener('keydown', (e) => {
      const step = 0.1;
      if (e.key === 'ArrowLeft') rawX = Math.max(-1, rawX - step);
      else if (e.key === 'ArrowRight') rawX = Math.min(1, rawX + step);
      else if (e.key === 'ArrowUp') rawY = Math.max(-1, rawY - step);
      else if (e.key === 'ArrowDown') rawY = Math.min(1, rawY + step);
      else if (e.key === 'Escape' || e.key === '0') {
        rawX = 0;
        rawY = 0;
      } else {
        return;
      }
      e.preventDefault();
      const len = Math.hypot(rawX, rawY);
      if (len > 1) {
        rawX /= len;
        rawY /= len;
      }
      renderStick();
    });
  }

  if (dzSlider) {
    dzSlider.addEventListener('input', () => {
      const v = Number(dzSlider.value);
      SLOTS[activeSlotIdx].deadzone = v;
      setDeadzone(v);
    });
  }

  if (driftBtn) {
    driftBtn.addEventListener('click', () => {
      rawX = 0.085;
      rawY = -0.045;
      renderStick();
      announce(t('a11y.driftStatus'));
    });
  }

  if (resetStickBtn) {
    resetStickBtn.addEventListener('click', () => {
      rawX = 0;
      rawY = 0;
      renderStick();
    });
  }

  document.querySelectorAll('.test-chip').forEach((chip) => {
    chip.addEventListener('click', () => {
      const pressed = chip.getAttribute('aria-pressed') === 'true';
      chip.setAttribute('aria-pressed', String(!pressed));
    });
  });

  /* ========================================================================
     9. SHA-256 Copy Button
     ======================================================================== */
  const copyBtn = document.getElementById('copy-sha-btn');
  if (copyBtn) {
    let resetTimer = null;
    copyBtn.addEventListener('click', async () => {
      const text = copyBtn.dataset.copy || '';
      let ok = false;
      try {
        await navigator.clipboard.writeText(text);
        ok = true;
      } catch (_) {
        const ta = document.createElement('textarea');
        ta.value = text;
        ta.setAttribute('readonly', '');
        ta.style.position = 'fixed';
        ta.style.opacity = '0';
        document.body.appendChild(ta);
        ta.select();
        try {
          ok = document.execCommand('copy');
        } catch (_) {
          ok = false;
        }
        document.body.removeChild(ta);
      }

      const label = copyBtn.querySelector('.copy-label');
      if (!ok) {
        if (label) label.textContent = t('install.copyFailed');
        announce(t('a11y.copyFailedStatus'));
        const code = document.getElementById('sha-code');
        if (code && window.getSelection) {
          // Select the hash so the user can copy it manually
          const range = document.createRange();
          range.selectNodeContents(code);
          const sel = window.getSelection();
          sel.removeAllRanges();
          sel.addRange(range);
        }
        clearTimeout(resetTimer);
        resetTimer = setTimeout(() => {
          if (label) label.textContent = t('install.copy');
        }, 2500);
        return;
      }

      copyBtn.classList.add('is-copied');
      if (label) label.textContent = t('install.copied');
      announce(t('a11y.copiedStatus'));

      clearTimeout(resetTimer);
      resetTimer = setTimeout(() => {
        copyBtn.classList.remove('is-copied');
        if (label) label.textContent = t('install.copy');
      }, 2000);
    });
  }

  // ARIA APG radiogroups: one Tab stop per group (roving tabindex) + arrow/Home/End navigation
  document.querySelectorAll('[role="radiogroup"]').forEach((group) => {
    const radios = Array.from(group.querySelectorAll('[role="radio"]'));
    const visibleRadios = () => radios.filter((r) => !r.hidden);
    const syncRoving = () => {
      const vis = visibleRadios();
      const checked = vis.find((r) => r.getAttribute('aria-checked') === 'true') || vis[0];
      radios.forEach((r) => {
        r.tabIndex = r === checked ? 0 : -1;
      });
    };
    radios.forEach((radio) => {
      radio.addEventListener('keydown', (e) => {
        const vis = visibleRadios();
        const idx = vis.indexOf(radio);
        let next = null;
        if (e.key === 'ArrowRight' || e.key === 'ArrowDown') next = (idx + 1) % vis.length;
        else if (e.key === 'ArrowLeft' || e.key === 'ArrowUp') next = (idx - 1 + vis.length) % vis.length;
        else if (e.key === 'Home') next = 0;
        else if (e.key === 'End') next = vis.length - 1;
        if (next !== null) {
          e.preventDefault();
          vis[next].click();
          vis[next].focus();
        }
      });
    });
    // Any code path that changes aria-checked keeps the tab stop on the checked item
    new MutationObserver(syncRoving).observe(group, {
      subtree: true,
      attributes: true,
      attributeFilter: ['aria-checked', 'hidden']
    });
    syncRoving();
  });

  /* ========================================================================
     10. Live release info: version label + SHA-256 of the file actually served
     ======================================================================== */
  const shaCode = document.getElementById('sha-code');
  const releaseVersion = document.getElementById('release-version');

  function applySha(hash) {
    if (!/^[0-9a-f]{64}$/i.test(hash || '')) return false;
    const h = hash.toLowerCase();
    if (shaCode) shaCode.textContent = h;
    if (copyBtn) copyBtn.dataset.copy = h;
    return true;
  }

  async function loadReleaseInfo() {
    // 1) Checksum published next to the download (website/update-sha.ps1) — always matches /downloads/DSHub.exe
    let haveSha = false;
    try {
      const res = await fetch('/downloads/DSHub.exe.sha256', { cache: 'no-cache' });
      if (res.ok) {
        const text = await res.text();
        const m = text.match(/[0-9a-f]{64}/i);
        haveSha = !!m && applySha(m[0]);
      }
    } catch (_) {}

    // 2) GitHub Releases API: version tag (and digest as fallback when no checksum file is deployed)
    try {
      const res = await fetch('https://api.github.com/repos/motorhan/ds-hub/releases/latest', {
        headers: { Accept: 'application/vnd.github+json' }
      });
      if (!res.ok) return;
      const rel = await res.json();
      if (releaseVersion && typeof rel.tag_name === 'string' && /^v?\d+(\.\d+){1,3}$/.test(rel.tag_name)) {
        releaseVersion.textContent = rel.tag_name.startsWith('v') ? rel.tag_name : `v${rel.tag_name}`;
        releaseVersion.hidden = false;
      }
      if (!haveSha && Array.isArray(rel.assets)) {
        const asset = rel.assets.find((a) => a && a.name === 'DSHub.exe');
        if (asset && typeof asset.digest === 'string' && asset.digest.startsWith('sha256:')) {
          applySha(asset.digest.slice(7));
        }
      }
    } catch (_) {
      // Offline / rate-limited: keep the static fallback embedded in the page
    }
  }
  loadReleaseInfo();

  // Sync dynamic UI whenever language changes
  window.addEventListener('dshub:langchange', () => {
    syncThemeMeta(root.getAttribute('data-theme') || 'dark');
    syncPercentSliders();
    syncVuButtons();
    renderSlot();
    repositionActiveIndicator();
  });

  // Initialize i18n (auto-detects browser/system language!) then render Workbench
  if (i18n) {
    i18n.init();
  } else {
    syncThemeMeta(root.getAttribute('data-theme') || 'dark');
    syncPercentSliders();
    syncVuButtons();
    renderSlot();
    repositionActiveIndicator();
  }
})();
