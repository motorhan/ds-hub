using DS4Hub.Core;
using System.IO;
using System.Text.Json;

namespace DS4Hub.Models;

public enum VirtualOutputMode
{
    Xbox360,
    DualShock4
}

public enum AdaptiveTriggerMode
{
    Off,
    Resistance,
    Weapon,
    Vibration,
    Bow
}

public enum DualSenseMuteLedMode
{
    Auto,
    Off,
    Solid,
    Pulse
}

public enum ControllerAudioOutputPath
{
    Auto,
    Headphones,
    InternalSpeaker
}

public enum ControllerMicSource
{
    Auto,
    BuiltInMic,
    HeadsetMic
}

public enum DualSenseLedBrightness
{
    High = 0,
    Medium = 1,
    Low = 2
}

public enum DualSenseRumbleMode
{
    Accurate,
    Legacy
}

public class ControllerProfile
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsBuiltIn { get; set; }

    public VirtualOutputMode OutputMode { get; set; } = VirtualOutputMode.Xbox360;
    public byte LightbarR { get; set; } = 79;
    public byte LightbarG { get; set; } = 140;
    public byte LightbarB { get; set; } = 255;
    public int LightbarBrightness { get; set; } = 85;
    public bool LightbarBatteryMode { get; set; } = false;

    public int RumbleStrength { get; set; } = 100;
    public int LeftDeadzone { get; set; } = 8;
    public int RightDeadzone { get; set; } = 8;

    public bool TouchpadMouseEnabled { get; set; } = true;
    public bool TouchpadTapToClick { get; set; } = true;
    public double TouchpadSensitivity { get; set; } = 1.5;

    public AdaptiveTriggerMode LeftTriggerMode { get; set; } = AdaptiveTriggerMode.Off;
    public int LeftTriggerStrength { get; set; } = 70;
    public AdaptiveTriggerMode RightTriggerMode { get; set; } = AdaptiveTriggerMode.Off;
    public int RightTriggerStrength { get; set; } = 70;
    public DualSenseRumbleMode DualSenseRumbleMode { get; set; } = DualSenseRumbleMode.Accurate;

    public static List<ControllerProfile> CreateBuiltInProfiles() => new()
    {
        new ControllerProfile
        {
            Id = "builtin_default",
            Name = AppLocalization.T("Prof_Default_Name"),
            Description = AppLocalization.T("Prof_Default_Desc"),
            IsBuiltIn = true,
            OutputMode = VirtualOutputMode.Xbox360,
            LightbarR = 79, LightbarG = 140, LightbarB = 255,
            LightbarBrightness = 85, LightbarBatteryMode = false,
            RumbleStrength = 100, LeftDeadzone = 8, RightDeadzone = 8,
            TouchpadMouseEnabled = true, TouchpadTapToClick = true, TouchpadSensitivity = 1.5,
            LeftTriggerMode = AdaptiveTriggerMode.Off, LeftTriggerStrength = 70,
            RightTriggerMode = AdaptiveTriggerMode.Off, RightTriggerStrength = 70,
            DualSenseRumbleMode = DualSenseRumbleMode.Accurate
        },
        new ControllerProfile
        {
            Id = "builtin_fps",
            Name = AppLocalization.T("Prof_Fps_Name"),
            Description = AppLocalization.T("Prof_Fps_Desc"),
            IsBuiltIn = true,
            OutputMode = VirtualOutputMode.Xbox360,
            LightbarR = 239, LightbarG = 68, LightbarB = 68,
            LightbarBrightness = 70, LightbarBatteryMode = false,
            RumbleStrength = 0, LeftDeadzone = 3, RightDeadzone = 3,
            TouchpadMouseEnabled = false, TouchpadTapToClick = false, TouchpadSensitivity = 1.5,
            LeftTriggerMode = AdaptiveTriggerMode.Off, LeftTriggerStrength = 50,
            RightTriggerMode = AdaptiveTriggerMode.Off, RightTriggerStrength = 50,
            DualSenseRumbleMode = DualSenseRumbleMode.Legacy
        },
        new ControllerProfile
        {
            Id = "builtin_racing",
            Name = AppLocalization.T("Prof_Racing_Name"),
            Description = AppLocalization.T("Prof_Racing_Desc"),
            IsBuiltIn = true,
            OutputMode = VirtualOutputMode.Xbox360,
            LightbarR = 249, LightbarG = 115, LightbarB = 22,
            LightbarBrightness = 85, LightbarBatteryMode = false,
            RumbleStrength = 100, LeftDeadzone = 4, RightDeadzone = 6,
            TouchpadMouseEnabled = false, TouchpadTapToClick = false, TouchpadSensitivity = 1.5,
            LeftTriggerMode = AdaptiveTriggerMode.Resistance, LeftTriggerStrength = 65,
            RightTriggerMode = AdaptiveTriggerMode.Resistance, RightTriggerStrength = 75,
            DualSenseRumbleMode = DualSenseRumbleMode.Accurate
        },
        new ControllerProfile
        {
            Id = "builtin_story",
            Name = AppLocalization.T("Prof_Story_Name"),
            Description = AppLocalization.T("Prof_Story_Desc"),
            IsBuiltIn = true,
            OutputMode = VirtualOutputMode.DualShock4,
            LightbarR = 168, LightbarG = 85, LightbarB = 247,
            LightbarBrightness = 90, LightbarBatteryMode = false,
            RumbleStrength = 100, LeftDeadzone = 8, RightDeadzone = 8,
            TouchpadMouseEnabled = true, TouchpadTapToClick = true, TouchpadSensitivity = 1.5,
            LeftTriggerMode = AdaptiveTriggerMode.Bow, LeftTriggerStrength = 60,
            RightTriggerMode = AdaptiveTriggerMode.Weapon, RightTriggerStrength = 75,
            DualSenseRumbleMode = DualSenseRumbleMode.Accurate
        },
        new ControllerProfile
        {
            Id = "builtin_eco",
            Name = AppLocalization.T("Prof_Eco_Name"),
            Description = AppLocalization.T("Prof_Eco_Desc"),
            IsBuiltIn = true,
            OutputMode = VirtualOutputMode.Xbox360,
            LightbarR = 34, LightbarG = 197, LightbarB = 94,
            LightbarBrightness = 25, LightbarBatteryMode = true,
            RumbleStrength = 0, LeftDeadzone = 8, RightDeadzone = 8,
            TouchpadMouseEnabled = true, TouchpadTapToClick = true, TouchpadSensitivity = 1.5,
            LeftTriggerMode = AdaptiveTriggerMode.Off, LeftTriggerStrength = 50,
            RightTriggerMode = AdaptiveTriggerMode.Off, RightTriggerStrength = 50,
            DualSenseRumbleMode = DualSenseRumbleMode.Accurate
        }
    };
}

public class ControllerSlotConfig
{
    public string ActiveProfileId { get; set; } = "builtin_default";
    public VirtualOutputMode OutputMode { get; set; } = VirtualOutputMode.Xbox360;

    public byte LightbarR { get; set; } = 79;
    public byte LightbarG { get; set; } = 140;
    public byte LightbarB { get; set; } = 255;
    public int LightbarBrightness { get; set; } = 85;
    public bool LightbarBatteryMode { get; set; } = false;

    public int RumbleStrength { get; set; } = 100;
    public int LeftDeadzone { get; set; } = 8;
    public int RightDeadzone { get; set; } = 8;

    public bool TouchpadMouseEnabled { get; set; } = true;
    public bool TouchpadTapToClick { get; set; } = true;
    public double TouchpadSensitivity { get; set; } = 1.5;

    // DualSense (PS5 / DS5)
    public AdaptiveTriggerMode LeftTriggerMode { get; set; } = AdaptiveTriggerMode.Off;
    public int LeftTriggerStrength { get; set; } = 70;
    public AdaptiveTriggerMode RightTriggerMode { get; set; } = AdaptiveTriggerMode.Off;
    public int RightTriggerStrength { get; set; } = 70;
    public int PlayerLedCount { get; set; } = 1;
    public DualSenseLedBrightness PlayerLedBrightness { get; set; } = DualSenseLedBrightness.High;
    public DualSenseMuteLedMode MuteLedMode { get; set; } = DualSenseMuteLedMode.Auto;
    public DualSenseRumbleMode DualSenseRumbleMode { get; set; } = DualSenseRumbleMode.Accurate;

    // Controller Audio
    public int HeadphoneVolume { get; set; } = 85;
    public int SpeakerVolume { get; set; } = 60;
    public int MicVolume { get; set; } = 85;
    public bool MicMuted { get; set; } = false;
    public ControllerAudioOutputPath AudioOutputPath { get; set; } = ControllerAudioOutputPath.Auto;
    public ControllerMicSource MicSource { get; set; } = ControllerMicSource.Auto;
    public bool MicEchoCancel { get; set; } = true;
    public bool MicNoiseCancel { get; set; } = true;
    public bool Ds4BluetoothAudioEnabled { get; set; } = true;
    public bool Ds4BluetoothMicEnabled { get; set; } = false;

    public static ControllerSlotConfig CreateDefaultForSlot(int slotIndex)
    {
        var cfg = new ControllerSlotConfig
        {
            PlayerLedCount = Math.Clamp(slotIndex + 1, 1, 5),
            // Only Player 1 enables touchpad mouse by default so multiple players don't fight over the cursor
            TouchpadMouseEnabled = slotIndex == 0,
            TouchpadTapToClick = slotIndex == 0,
            Ds4BluetoothAudioEnabled = slotIndex == 0
        };
        (cfg.LightbarR, cfg.LightbarG, cfg.LightbarB) = slotIndex switch
        {
            1 => ((byte)239, (byte)68, (byte)68),   // Kol 2: Red
            2 => ((byte)34, (byte)197, (byte)94),   // Kol 3: Green
            3 => ((byte)168, (byte)85, (byte)247),  // Kol 4: Purple
            _ => ((byte)79, (byte)140, (byte)255)   // Kol 1: Blue
        };
        return cfg;
    }

    public void ApplyProfile(ControllerProfile profile)
    {
        ActiveProfileId = profile.Id;
        OutputMode = profile.OutputMode;
        LightbarR = profile.LightbarR;
        LightbarG = profile.LightbarG;
        LightbarB = profile.LightbarB;
        LightbarBrightness = profile.LightbarBrightness;
        LightbarBatteryMode = profile.LightbarBatteryMode;
        RumbleStrength = profile.RumbleStrength;
        LeftDeadzone = profile.LeftDeadzone;
        RightDeadzone = profile.RightDeadzone;
        TouchpadMouseEnabled = profile.TouchpadMouseEnabled;
        TouchpadTapToClick = profile.TouchpadTapToClick;
        TouchpadSensitivity = profile.TouchpadSensitivity;
        LeftTriggerMode = profile.LeftTriggerMode;
        LeftTriggerStrength = profile.LeftTriggerStrength;
        RightTriggerMode = profile.RightTriggerMode;
        RightTriggerStrength = profile.RightTriggerStrength;
        DualSenseRumbleMode = profile.DualSenseRumbleMode;
    }

    public ControllerProfile CaptureAsProfile(string id, string name) => new()
    {
        Id = id,
        Name = name.Trim(),
        Description = AppLocalization.T("Prof_CustomDesc"),
        IsBuiltIn = false,
        OutputMode = OutputMode,
        LightbarR = LightbarR,
        LightbarG = LightbarG,
        LightbarB = LightbarB,
        LightbarBrightness = LightbarBrightness,
        LightbarBatteryMode = LightbarBatteryMode,
        RumbleStrength = RumbleStrength,
        LeftDeadzone = LeftDeadzone,
        RightDeadzone = RightDeadzone,
        TouchpadMouseEnabled = TouchpadMouseEnabled,
        TouchpadTapToClick = TouchpadTapToClick,
        TouchpadSensitivity = TouchpadSensitivity,
        LeftTriggerMode = LeftTriggerMode,
        LeftTriggerStrength = LeftTriggerStrength,
        RightTriggerMode = RightTriggerMode,
        RightTriggerStrength = RightTriggerStrength,
        DualSenseRumbleMode = DualSenseRumbleMode
    };
}

public class AppSettings
{
    public const int MaxControllerSlots = 4;

    public string ActiveProfileId { get; set; } = "builtin_default";
    public List<ControllerProfile> CustomProfiles { get; set; } = new();
    public List<ControllerSlotConfig> Slots { get; set; } = new();
    public VirtualOutputMode OutputMode { get; set; } = VirtualOutputMode.Xbox360;

    public byte LightbarR { get; set; } = 79;
    public byte LightbarG { get; set; } = 140;
    public byte LightbarB { get; set; } = 255;
    public int LightbarBrightness { get; set; } = 85;
    public bool LightbarBatteryMode { get; set; } = false;
    public List<string> RecentLightbarColors { get; set; } = new() { "#4F8CFF", "#A855F7", "#22C55E", "#F97316", "#EF4444" };

    public int RumbleStrength { get; set; } = 100;

    public int LeftDeadzone { get; set; } = 8;
    public int RightDeadzone { get; set; } = 8;

    public bool TouchpadMouseEnabled { get; set; } = true;
    public bool TouchpadTapToClick { get; set; } = true;
    public double TouchpadSensitivity { get; set; } = 1.5;

    // DualSense (PS5 / DS5) specific settings
    public AdaptiveTriggerMode LeftTriggerMode { get; set; } = AdaptiveTriggerMode.Off;
    public int LeftTriggerStrength { get; set; } = 70;
    public AdaptiveTriggerMode RightTriggerMode { get; set; } = AdaptiveTriggerMode.Off;
    public int RightTriggerStrength { get; set; } = 70;
    public int PlayerLedCount { get; set; } = 1; // 0..5
    public DualSenseLedBrightness PlayerLedBrightness { get; set; } = DualSenseLedBrightness.High;
    public DualSenseMuteLedMode MuteLedMode { get; set; } = DualSenseMuteLedMode.Auto;
    public DualSenseRumbleMode DualSenseRumbleMode { get; set; } = DualSenseRumbleMode.Accurate;

    // Controller Audio (3.5mm AUX & Microphone)
    public int HeadphoneVolume { get; set; } = 85; // 0..100
    public int SpeakerVolume { get; set; } = 60;   // 0..100
    public int MicVolume { get; set; } = 85;       // 0..100
    public bool MicMuted { get; set; } = false;
    public ControllerAudioOutputPath AudioOutputPath { get; set; } = ControllerAudioOutputPath.Auto;
    public ControllerMicSource MicSource { get; set; } = ControllerMicSource.Auto;
    public bool MicEchoCancel { get; set; } = true;
    public bool MicNoiseCancel { get; set; } = true;
    public bool AutoSwitchAudioOnConnect { get; set; } = false;
    public bool AutoSwitchAudioOnJackInsert { get; set; } = false;
    public bool AutoRestoreAudioOnDisconnect { get; set; } = true;
    public bool Ds4BluetoothAudioEnabled { get; set; } = true;
    public bool Ds4BluetoothMicEnabled { get; set; } = false;

    public bool MinimizeToTray { get; set; } = true;
    public bool StartMinimized { get; set; } = false;
    public bool RunAtStartup { get; set; } = false;
    public bool InitialDriverSetupCompleted { get; set; } = false;
    public string Language { get; set; } = "tr";

    private static string SettingsDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DS Hub");

    private static string SettingsPath =>
        Path.Combine(SettingsDir, "settings.json");

    private static string LegacySettingsPath =>
        Path.Combine(AppContext.BaseDirectory, "ds4hub_settings.json");

    public void AddRecentLightbarColor(byte r, byte g, byte b)
    {
        if (r == 0 && g == 0 && b == 0) return;
        string hex = $"#{r:X2}{g:X2}{b:X2}";
        RecentLightbarColors ??= new List<string>();
        RecentLightbarColors.RemoveAll(c => string.Equals(c, hex, StringComparison.OrdinalIgnoreCase));
        RecentLightbarColors.Insert(0, hex);
        if (RecentLightbarColors.Count > 5)
            RecentLightbarColors.RemoveRange(5, RecentLightbarColors.Count - 5);
    }

    public List<ControllerProfile> GetAllProfiles()
    {
        var all = ControllerProfile.CreateBuiltInProfiles();
        if (CustomProfiles != null)
        {
            foreach (var p in CustomProfiles)
            {
                if (!string.IsNullOrWhiteSpace(p.Id) && !string.IsNullOrWhiteSpace(p.Name))
                {
                    p.IsBuiltIn = false;
                    all.Add(p);
                }
            }
        }
        return all;
    }

    public void EnsureSlotsInitialized()
    {
        Slots ??= new List<ControllerSlotConfig>();
        if (Slots.Count == 0)
        {
            // Seed Slot 0 from legacy top-level properties for seamless settings upgrade
            Slots.Add(new ControllerSlotConfig
            {
                ActiveProfileId = ActiveProfileId,
                OutputMode = OutputMode,
                LightbarR = LightbarR,
                LightbarG = LightbarG,
                LightbarB = LightbarB,
                LightbarBrightness = LightbarBrightness,
                LightbarBatteryMode = LightbarBatteryMode,
                RumbleStrength = RumbleStrength,
                LeftDeadzone = LeftDeadzone,
                RightDeadzone = RightDeadzone,
                TouchpadMouseEnabled = TouchpadMouseEnabled,
                TouchpadTapToClick = TouchpadTapToClick,
                TouchpadSensitivity = TouchpadSensitivity,
                LeftTriggerMode = LeftTriggerMode,
                LeftTriggerStrength = LeftTriggerStrength,
                RightTriggerMode = RightTriggerMode,
                RightTriggerStrength = RightTriggerStrength,
                PlayerLedCount = PlayerLedCount,
                PlayerLedBrightness = PlayerLedBrightness,
                MuteLedMode = MuteLedMode,
                DualSenseRumbleMode = DualSenseRumbleMode,
                HeadphoneVolume = HeadphoneVolume,
                SpeakerVolume = SpeakerVolume,
                MicVolume = MicVolume,
                MicMuted = MicMuted,
                AudioOutputPath = AudioOutputPath,
                MicSource = MicSource,
                MicEchoCancel = MicEchoCancel,
                MicNoiseCancel = MicNoiseCancel,
                Ds4BluetoothAudioEnabled = Ds4BluetoothAudioEnabled,
                Ds4BluetoothMicEnabled = Ds4BluetoothMicEnabled
            });
        }
        while (Slots.Count < MaxControllerSlots)
            Slots.Add(ControllerSlotConfig.CreateDefaultForSlot(Slots.Count));
    }

    public ControllerSlotConfig GetSlot(int index)
    {
        EnsureSlotsInitialized();
        return Slots[Math.Clamp(index, 0, MaxControllerSlots - 1)];
    }

    public void ApplyProfile(ControllerProfile profile, int slotIndex = 0)
    {
        GetSlot(slotIndex).ApplyProfile(profile);
        if (slotIndex == 0)
            SyncLegacyFieldsFromSlot0();
    }

    public ControllerProfile CaptureCurrentAsProfile(string id, string name, int slotIndex = 0) =>
        GetSlot(slotIndex).CaptureAsProfile(id, name);

    private void SyncLegacyFieldsFromSlot0()
    {
        if (Slots == null || Slots.Count == 0) return;
        var s0 = Slots[0];
        ActiveProfileId = s0.ActiveProfileId;
        OutputMode = s0.OutputMode;
        LightbarR = s0.LightbarR;
        LightbarG = s0.LightbarG;
        LightbarB = s0.LightbarB;
        LightbarBrightness = s0.LightbarBrightness;
        LightbarBatteryMode = s0.LightbarBatteryMode;
        RumbleStrength = s0.RumbleStrength;
        LeftDeadzone = s0.LeftDeadzone;
        RightDeadzone = s0.RightDeadzone;
        TouchpadMouseEnabled = s0.TouchpadMouseEnabled;
        TouchpadTapToClick = s0.TouchpadTapToClick;
        TouchpadSensitivity = s0.TouchpadSensitivity;
        LeftTriggerMode = s0.LeftTriggerMode;
        LeftTriggerStrength = s0.LeftTriggerStrength;
        RightTriggerMode = s0.RightTriggerMode;
        RightTriggerStrength = s0.RightTriggerStrength;
        PlayerLedCount = s0.PlayerLedCount;
        PlayerLedBrightness = s0.PlayerLedBrightness;
        MuteLedMode = s0.MuteLedMode;
        DualSenseRumbleMode = s0.DualSenseRumbleMode;
        HeadphoneVolume = s0.HeadphoneVolume;
        SpeakerVolume = s0.SpeakerVolume;
        MicVolume = s0.MicVolume;
        MicMuted = s0.MicMuted;
        AudioOutputPath = s0.AudioOutputPath;
        MicSource = s0.MicSource;
        MicEchoCancel = s0.MicEchoCancel;
        MicNoiseCancel = s0.MicNoiseCancel;
        Ds4BluetoothAudioEnabled = s0.Ds4BluetoothAudioEnabled;
        Ds4BluetoothMicEnabled = s0.Ds4BluetoothMicEnabled;
    }

    private static readonly object SaveLock = new();
    private static string BackupSettingsPath => SettingsPath + ".bak";

    /// <summary>True when no settings file existed yet (first launch on this PC/user).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsFirstRun { get; private set; }

    private static AppSettings? TryRead(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path));
        }
        catch
        {
            return null;
        }
    }

    public static AppSettings Load()
    {
        try
        {
            // settings.json -> settings.json.bak (last good copy) -> legacy file next to the exe
            string? pathToRead = null;
            AppSettings? loaded = null;
            foreach (string candidate in new[] { SettingsPath, BackupSettingsPath, LegacySettingsPath })
            {
                loaded = TryRead(candidate);
                if (loaded != null) { pathToRead = candidate; break; }
            }

            if (pathToRead != null)
            {
                if (loaded != null)
                {
                    if (loaded.RecentLightbarColors == null || loaded.RecentLightbarColors.Count == 0)
                        loaded.RecentLightbarColors = new() { "#4F8CFF", "#A855F7", "#22C55E", "#F97316", "#EF4444" };
                    else if (loaded.RecentLightbarColors.Count > 5)
                        loaded.RecentLightbarColors = loaded.RecentLightbarColors.Take(5).ToList();

                    loaded.CustomProfiles ??= new List<ControllerProfile>();
                    loaded.CustomProfiles.RemoveAll(p => p == null || string.IsNullOrWhiteSpace(p.Id) || string.IsNullOrWhiteSpace(p.Name));
                    if (string.IsNullOrWhiteSpace(loaded.ActiveProfileId))
                        loaded.ActiveProfileId = "builtin_default";

                    // Hand-edited / partially written JSON may contain null slots or out-of-range values
                    loaded.Slots ??= new List<ControllerSlotConfig>();
                    for (int i = 0; i < loaded.Slots.Count; i++)
                        loaded.Slots[i] ??= ControllerSlotConfig.CreateDefaultForSlot(i);
                    if (loaded.Slots.Count > MaxControllerSlots)
                        loaded.Slots.RemoveRange(MaxControllerSlots, loaded.Slots.Count - MaxControllerSlots);
                    loaded.EnsureSlotsInitialized();
                    foreach (var slot in loaded.Slots)
                        SanitizeSlot(slot);

                    if (pathToRead != SettingsPath)
                        loaded.Save();

                    return loaded;
                }
            }
        }
        catch { }
        var fresh = new AppSettings { IsFirstRun = true };
        fresh.EnsureSlotsInitialized();
        return fresh;
    }

    private static void SanitizeSlot(ControllerSlotConfig c)
    {
        c.LightbarBrightness = Math.Clamp(c.LightbarBrightness, 0, 100);
        c.RumbleStrength = Math.Clamp(c.RumbleStrength, 0, 100);
        c.LeftDeadzone = Math.Clamp(c.LeftDeadzone, 0, 40);
        c.RightDeadzone = Math.Clamp(c.RightDeadzone, 0, 40);
        c.TouchpadSensitivity = double.IsFinite(c.TouchpadSensitivity) ? Math.Clamp(c.TouchpadSensitivity, 0.5, 3.0) : 1.5;
        c.LeftTriggerStrength = Math.Clamp(c.LeftTriggerStrength, 10, 100);
        c.RightTriggerStrength = Math.Clamp(c.RightTriggerStrength, 10, 100);
        c.PlayerLedCount = Math.Clamp(c.PlayerLedCount, 0, 5);
        c.HeadphoneVolume = Math.Clamp(c.HeadphoneVolume, 0, 100);
        c.SpeakerVolume = Math.Clamp(c.SpeakerVolume, 0, 100);
        c.MicVolume = Math.Clamp(c.MicVolume, 0, 100);
        if (string.IsNullOrWhiteSpace(c.ActiveProfileId)) c.ActiveProfileId = "builtin_default";
    }

    public void Save()
    {
        try
        {
            lock (SaveLock)
            {
                EnsureSlotsInitialized();
                SyncLegacyFieldsFromSlot0();
                Directory.CreateDirectory(SettingsDir);
                var opts = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(this, opts);

                // Atomic write: temp file + replace (previous file kept as .bak), so a crash or power loss
                // mid-write can never leave a truncated settings.json that would wipe all profiles.
                string tmp = SettingsPath + ".tmp";
                using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var sw = new StreamWriter(fs, new System.Text.UTF8Encoding(false)))
                {
                    sw.Write(json);
                    sw.Flush();
                    fs.Flush(flushToDisk: true);
                }

                if (File.Exists(SettingsPath))
                    File.Replace(tmp, SettingsPath, BackupSettingsPath, ignoreMetadataErrors: true);
                else
                    File.Move(tmp, SettingsPath);
            }
        }
        catch { }
    }
}
