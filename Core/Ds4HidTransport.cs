using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using DS4Hub.Models;
using Microsoft.Win32.SafeHandles;

namespace DS4Hub.Core;

public struct ControllerAudioOptions
{
    public int HeadphoneVolume; // 0..100
    public int SpeakerVolume;   // 0..100
    public int MicVolume;       // 0..100
    public bool MicMuted;
    public ControllerAudioOutputPath OutputPath;
    public ControllerMicSource MicSource;
    public bool EchoCancel;
    public bool NoiseCancel;
    public bool HeadphonesConnected;
    public bool BluetoothAudioActive;
    public bool BluetoothMicActive;
}

public struct DualSenseOutputOptions
{
    public AdaptiveTriggerMode LeftTriggerMode;
    public int LeftTriggerStrength;
    public AdaptiveTriggerMode RightTriggerMode;
    public int RightTriggerStrength;
    public int PlayerLedCount;
    public DualSenseLedBrightness PlayerLedBrightness;
    public DualSenseMuteLedMode MuteLedMode;
    public DualSenseRumbleMode RumbleMode;
    public bool SendLightbarInit;
}

public sealed class Ds4HidTransport : IDisposable
{
    private const ushort SonyVid = 0x054C;
    private static readonly ushort[] SupportedPids = { 0x05C4, 0x09CC, 0x0BA0, 0x0CE6, 0x0DF2 };

    private SafeFileHandle? _handle;
    private FileStream? _stream;
    private SafeFileHandle? _writeHandle;
    private ManualResetEvent? _writeEvent;
    private int _inputReportLen;
    private int _outputReportLen;
    private int _featureReportLen;
    private bool _ds5InitPending;
    private readonly object _writeLock = new();
    private byte[]? _btCtrlReportBuf;
    private byte[]? _btAudioReportBuf;
    private int _btAudioWriteLen14;
    private int _btAudioWriteLen17;
    private byte _ds5BtSeq;

    public bool IsConnected => _handle != null && !_handle.IsInvalid && !_handle.IsClosed;
    public ControllerModel Model { get; private set; } = ControllerModel.None;
    public ushort ProductId { get; private set; }
    public bool IsDualSense => Model is ControllerModel.DualSense or ControllerModel.DualSenseEdge;
    public Ds4ConnectionType ConnectionType { get; private set; } = Ds4ConnectionType.None;
    public string Serial { get; private set; } = string.Empty;
    public string ProductName { get; private set; } = string.Empty;
    public string DevicePath { get; private set; } = string.Empty;
    public int InputReportLength => _inputReportLen;

    public static List<string> EnumerateCandidatePaths(IReadOnlySet<string>? excludedPaths = null)
    {
        var results = new List<string>();
        HidD_GetHidGuid(out Guid hidGuid);
        IntPtr devInfo = SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, 0x02 | 0x10);
        if (devInfo == new IntPtr(-1)) return results;

        try
        {
            uint index = 0;
            while (true)
            {
                var did = new SP_DEVICE_INTERFACE_DATA { cbSize = (uint)Marshal.SizeOf<SP_DEVICE_INTERFACE_DATA>() };
                if (!SetupDiEnumDeviceInterfaces(devInfo, IntPtr.Zero, ref hidGuid, index++, ref did))
                    break;

                uint reqSize = 0;
                SetupDiGetDeviceInterfaceDetail(devInfo, ref did, IntPtr.Zero, 0, out reqSize, IntPtr.Zero);
                if (reqSize == 0) continue;

                IntPtr detailBuf = Marshal.AllocHGlobal((int)reqSize);
                try
                {
                    Marshal.WriteInt32(detailBuf, IntPtr.Size == 8 ? 8 : 6);
                    var devInfoData = new SP_DEVINFO_DATA { cbSize = (uint)Marshal.SizeOf<SP_DEVINFO_DATA>() };
                    if (!SetupDiGetDeviceInterfaceDetail(devInfo, ref did, detailBuf, reqSize, out _, ref devInfoData))
                        continue;

                    string? path = Marshal.PtrToStringAuto(IntPtr.Add(detailBuf, 4));
                    if (string.IsNullOrEmpty(path)) continue;

                    // Quick filter by Sony VID string before opening
                    if (!path.Contains("054c", StringComparison.OrdinalIgnoreCase)) continue;

                    // Skip paths already claimed by other connected controller slots
                    if (excludedPaths != null && excludedPaths.Contains(path)) continue;

                    // Skip virtual ViGEmBus DS4 (ROOT\SYSTEM\...) while allowing physical PCI & ROOT\USB (USBip)
                    if (IsVigemVirtualDevice(devInfoData.DevInst)) continue;

                    results.Add(path);
                }
                finally
                {
                    Marshal.FreeHGlobal(detailBuf);
                }
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(devInfo);
        }

        return results;
    }

    public bool TryConnect(IReadOnlySet<string>? excludedPaths = null)
    {
        Disconnect();
        foreach (string path in EnumerateCandidatePaths(excludedPaths))
        {
            if (TryConnectPath(path))
                return true;
        }
        return false;
    }

    public bool TryConnectPath(string path)
    {
        Disconnect();
        if (string.IsNullOrEmpty(path)) return false;

        var handle = CreateFile(
            path,
            0x80000000u | 0x40000000u,
            3, // FILE_SHARE_READ | FILE_SHARE_WRITE
            IntPtr.Zero,
            3, // OPEN_EXISTING
            0x40000000u, // FILE_FLAG_OVERLAPPED
            IntPtr.Zero);

        if (handle.IsInvalid) return false;

        var attrs = new HIDD_ATTRIBUTES { Size = (uint)Marshal.SizeOf<HIDD_ATTRIBUTES>() };
        if (!HidD_GetAttributes(handle, ref attrs) ||
            attrs.VendorID != SonyVid ||
            !SupportedPids.Contains(attrs.ProductID))
        {
            handle.Dispose();
            return false;
        }

        if (!HidD_GetPreparsedData(handle, out IntPtr pp))
        {
            handle.Dispose();
            return false;
        }

        HIDP_CAPS caps;
        try
        {
            HidP_GetCaps(pp, out caps);
        }
        finally
        {
            HidD_FreePreparsedData(pp);
        }

        // Must be a gamepad (UsagePage 0x01, Usage 0x05)
        if (caps.UsagePage != 0x01 || caps.Usage != 0x05)
        {
            handle.Dispose();
            return false;
        }

        _handle = handle;
        _inputReportLen = caps.InputReportByteLength;
        _outputReportLen = caps.OutputReportByteLength;
        _featureReportLen = caps.FeatureReportByteLength;
        DevicePath = path;
        ProductId = attrs.ProductID;
        Model = attrs.ProductID switch
        {
            0x0CE6 => ControllerModel.DualSense,
            0x0DF2 => ControllerModel.DualSenseEdge,
            _ => ControllerModel.DualShock4
        };
        ConnectionType = _inputReportLen > 64 ? Ds4ConnectionType.Bluetooth : Ds4ConnectionType.Usb;
        _ds5InitPending = IsDualSense;

        ProductName = Model switch
        {
            ControllerModel.DualSense => "DualSense (PS5)",
            ControllerModel.DualSenseEdge => "DualSense Edge (PS5)",
            _ => ReadHidString(handle, HidD_GetProductString)
                 ?? (attrs.ProductID == 0x09CC ? "DualShock 4 v2" : "DualShock 4")
        };

        Serial = ReadSerial(handle, ConnectionType, IsDualSense, _featureReportLen);

        // Reading feature report 0x02 (DS4) / 0x05 (DualSense) switches the controller
        // from basic BT mode into full extended Bluetooth report mode (0x11 / 0x31).
        if (ConnectionType == Ds4ConnectionType.Bluetooth)
        {
            byte[] feat = new byte[Math.Max(41, _featureReportLen)];
            feat[0] = IsDualSense ? (byte)0x05 : (byte)0x02;
            HidD_GetFeature(handle, feat, (uint)feat.Length);
        }

        try
        {
            _stream = new FileStream(handle, FileAccess.Read, _inputReportLen, isAsync: true);
        }
        catch
        {
            Disconnect();
            return false;
        }

        var writeHandle = CreateFile(
            path,
            0x40000000u, // GENERIC_WRITE
            3, // FILE_SHARE_READ | FILE_SHARE_WRITE
            IntPtr.Zero,
            3, // OPEN_EXISTING
            0x40000000u, // FILE_FLAG_OVERLAPPED
            IntPtr.Zero);
        if (!writeHandle.IsInvalid)
        {
            _writeHandle = writeHandle;
            _writeEvent = new ManualResetEvent(false);
        }
        else
        {
            writeHandle.Dispose();
        }
        return true;
    }

    public async Task<int> ReadReportAsync(byte[] buffer, CancellationToken ct)
    {
        if (_stream == null) return 0;
        try
        {
            return await _stream.ReadAsync(buffer, 0, Math.Min(buffer.Length, _inputReportLen), ct);
        }
        catch (OperationCanceledException)
        {
            return 0;
        }
        catch
        {
            return 0;
        }
    }

    public bool ParseInputReport(byte[] buf, int bytesRead, ref ControllerState state, int leftDeadzonePct, int rightDeadzonePct)
    {
        if (bytesRead < 10 || bytesRead > buf.Length) return false;

        state.IsConnected = true;
        state.Model = Model;
        state.ProductId = ProductId;
        state.ConnectionType = ConnectionType;
        state.Serial = Serial;
        state.ProductName = ProductName;

        return IsDualSense
            ? ParseDualSenseInput(buf, bytesRead, ref state, leftDeadzonePct, rightDeadzonePct)
            : ParseDualShock4Input(buf, bytesRead, ref state, leftDeadzonePct, rightDeadzonePct);
    }

    private static int GetDs4BtReportLogicalLength(byte reportId) => reportId switch
    {
        0x11 => 78,
        0x12 => 142,
        0x13 => 206,
        0x14 => 270,
        0x15 => 334,
        0x16 => 398,
        0x17 => 462,
        0x18 => 526,
        0x19 => 547,
        _ => 0
    };

    private bool ParseDualShock4Input(byte[] buf, int bytesRead, ref ControllerState state, int leftDeadzonePct, int rightDeadzonePct)
    {
        byte reportId = buf[0];
        int off;
        bool hasExtended;

        if (ConnectionType == Ds4ConnectionType.Bluetooth)
        {
            // Extended DS4 BT input reports (0x11..0x19):
            // Byte 1 bit 7 (0x80) = EnableHID (HID state present at offset +2).
            // Byte 1 bit 6 (0x40) = EnableCRC (trailing CRC-32 at logicalLen - 4).
            // Audio/mic-only packets have bit 7 == 0 and contain raw audio bytes, NOT HID state!
            if (reportId is >= 0x11 and <= 0x19)
            {
                int logicalLen = GetDs4BtReportLogicalLength(reportId);
                if (logicalLen == 0 || bytesRead < 78) return false;

                byte flags = buf[1];
                // Bit 7 (0x80) MUST be set for a valid extended HID state packet
                if ((flags & 0x80) == 0)
                    return false;

                // Bit 6 (0x40) = CRC-32 present; validate strictly (never skip zeroed/corrupt frames)
                if ((flags & 0x40) != 0)
                {
                    if (bytesRead < logicalLen) return false;
                    int crcOff = logicalLen - 4;
                    uint packetCrc = BitConverter.ToUInt32(buf, crcOff);
                    if (packetCrc == 0 || Crc32.Compute(0xA1, buf, 0, crcOff) != packetCrc)
                        return false;
                }

                off = 2;
                hasExtended = true;
            }
            else if (reportId == 0x01)
            {
                off = 0;
                hasExtended = false;
            }
            else
            {
                return false;
            }
        }
        else
        {
            if (reportId != 0x01 || bytesRead < 43) return false;
            off = 0;
            hasExtended = true;
        }

        // Structural validation BEFORE mutating state (rejects misaligned/corrupt packets)
        byte b5 = buf[5 + off];
        byte dpad = (byte)(b5 & 0x0F);
        if (dpad > 8) return false;

        byte numTouch = 0;
        if (hasExtended)
        {
            if (33 + off >= bytesRead) return false;
            numTouch = buf[33 + off];
            if (numTouch > 4) return false;
        }

        state.RawLX = buf[1 + off];
        state.RawLY = buf[2 + off];
        state.RawRX = buf[3 + off];
        state.RawRY = buf[4 + off];

        ApplyRadialDeadzone(state.RawLX, state.RawLY, leftDeadzonePct / 100.0, out state.NormLX, out state.NormLY);
        ApplyRadialDeadzone(state.RawRX, state.RawRY, rightDeadzonePct / 100.0, out state.NormRX, out state.NormRY);

        state.DPad = dpad;
        state.Square = (b5 & 0x10) != 0;
        state.Cross = (b5 & 0x20) != 0;
        state.Circle = (b5 & 0x40) != 0;
        state.Triangle = (b5 & 0x80) != 0;

        byte b6 = buf[6 + off];
        state.L1 = (b6 & 0x01) != 0;
        state.R1 = (b6 & 0x02) != 0;
        state.L2Btn = (b6 & 0x04) != 0;
        state.R2Btn = (b6 & 0x08) != 0;
        state.Share = (b6 & 0x10) != 0;
        state.Options = (b6 & 0x20) != 0;
        state.L3 = (b6 & 0x40) != 0;
        state.R3 = (b6 & 0x80) != 0;

        byte b7 = buf[7 + off];
        state.PS = (b7 & 0x01) != 0;
        state.TouchpadClick = (b7 & 0x02) != 0;
        state.Mute = false;

        state.L2 = buf[8 + off];
        state.R2 = buf[9 + off];

        if (hasExtended)
        {
            byte batt = buf[30 + off];
            bool cable = (batt & 0x10) != 0;
            int level = batt & 0x0F;
            state.IsCharging = cable;
            state.BatteryPercent = cable
                ? (level >= 10 ? 100 : level * 10)
                : (level >= 10 ? 100 : Math.Clamp(level * 10 + 5, 0, 100));
            state.HeadphonesConnected = (batt & 0x20) != 0;
            state.MicConnected = (batt & 0x40) != 0;
            state.HardwareMicMuted = false;

            int tpOff = 35 + off;
            if (numTouch >= 1 && tpOff + 7 < bytesRead)
            {
                byte t1 = buf[tpOff];
                bool t1Active = (t1 & 0x80) == 0;
                int t1X = buf[tpOff + 1] | ((buf[tpOff + 2] & 0x0F) << 8);
                int t1Y = ((buf[tpOff + 2] & 0xF0) >> 4) | (buf[tpOff + 3] << 4);
                if (t1Active && (t1X > 1919 || t1Y > 942))
                    t1Active = false;

                state.Touch1Active = t1Active;
                state.Touch1Id = (byte)(t1 & 0x7F);
                state.Touch1X = t1X;
                state.Touch1Y = t1Y;

                byte t2 = buf[tpOff + 4];
                state.Touch2Active = (t2 & 0x80) == 0;
            }
            else
            {
                state.Touch1Active = false;
                state.Touch2Active = false;
            }
        }
        else
        {
            state.Touch1Active = false;
            state.Touch2Active = false;
        }

        return true;
    }

    private bool ParseDualSenseInput(byte[] buf, int bytesRead, ref ControllerState state, int leftDeadzonePct, int rightDeadzonePct)
    {
        byte reportId = buf[0];

        // BT basic fallback report 0x01 (same compact button order as DS4)
        if (ConnectionType == Ds4ConnectionType.Bluetooth && reportId == 0x01)
        {
            if (bytesRead < 10) return false;
            byte b5 = buf[5];
            byte dpad = (byte)(b5 & 0x0F);
            if (dpad > 8) return false;

            state.RawLX = buf[1];
            state.RawLY = buf[2];
            state.RawRX = buf[3];
            state.RawRY = buf[4];
            ApplyRadialDeadzone(state.RawLX, state.RawLY, leftDeadzonePct / 100.0, out state.NormLX, out state.NormLY);
            ApplyRadialDeadzone(state.RawRX, state.RawRY, rightDeadzonePct / 100.0, out state.NormRX, out state.NormRY);

            state.DPad = dpad;
            state.Square = (b5 & 0x10) != 0;
            state.Cross = (b5 & 0x20) != 0;
            state.Circle = (b5 & 0x40) != 0;
            state.Triangle = (b5 & 0x80) != 0;

            byte b6 = buf[6];
            state.L1 = (b6 & 0x01) != 0;
            state.R1 = (b6 & 0x02) != 0;
            state.L2Btn = (b6 & 0x04) != 0;
            state.R2Btn = (b6 & 0x08) != 0;
            state.Share = (b6 & 0x10) != 0;
            state.Options = (b6 & 0x20) != 0;
            state.L3 = (b6 & 0x40) != 0;
            state.R3 = (b6 & 0x80) != 0;

            byte b7 = buf[7];
            state.PS = (b7 & 0x01) != 0;
            state.TouchpadClick = (b7 & 0x02) != 0;
            state.Mute = (b7 & 0x04) != 0;

            state.L2 = buf[8];
            state.R2 = buf[9];
            state.Touch1Active = false;
            state.Touch2Active = false;
            return true;
        }

        int off;
        if (ConnectionType == Ds4ConnectionType.Bluetooth)
        {
            if (reportId != 0x31 || bytesRead < 78) return false;
            uint packetCrc = BitConverter.ToUInt32(buf, 74);
            if (packetCrc == 0 || Crc32.Compute(0xA1, buf, 0, 74) != packetCrc)
                return false;
            off = 1; // BT extended 0x31 shifts USB 0x01 layout by +1
        }
        else
        {
            if (reportId != 0x01 || bytesRead < 64) return false;
            off = 0;
        }

        byte b8 = buf[8 + off];
        byte ds5Dpad = (byte)(b8 & 0x0F);
        if (ds5Dpad > 8) return false;

        state.RawLX = buf[1 + off];
        state.RawLY = buf[2 + off];
        state.RawRX = buf[3 + off];
        state.RawRY = buf[4 + off];

        ApplyRadialDeadzone(state.RawLX, state.RawLY, leftDeadzonePct / 100.0, out state.NormLX, out state.NormLY);
        ApplyRadialDeadzone(state.RawRX, state.RawRY, rightDeadzonePct / 100.0, out state.NormRX, out state.NormRY);

        // DualSense places analog L2/R2 at bytes 5 & 6 (+off)
        state.L2 = buf[5 + off];
        state.R2 = buf[6 + off];

        state.DPad = ds5Dpad;
        state.Square = (b8 & 0x10) != 0;
        state.Cross = (b8 & 0x20) != 0;
        state.Circle = (b8 & 0x40) != 0;
        state.Triangle = (b8 & 0x80) != 0;

        byte b9 = buf[9 + off];
        state.L1 = (b9 & 0x01) != 0;
        state.R1 = (b9 & 0x02) != 0;
        state.L2Btn = (b9 & 0x04) != 0;
        state.R2Btn = (b9 & 0x08) != 0;
        state.Share = (b9 & 0x10) != 0; // Create
        state.Options = (b9 & 0x20) != 0;
        state.L3 = (b9 & 0x40) != 0;
        state.R3 = (b9 & 0x80) != 0;

        byte b10 = buf[10 + off];
        state.PS = (b10 & 0x01) != 0;
        state.TouchpadClick = (b10 & 0x02) != 0;
        state.Mute = (b10 & 0x04) != 0;

        // Touchpad at 33 (+off)
        int tpOff = 33 + off;
        if (tpOff + 7 < bytesRead)
        {
            byte t1 = buf[tpOff];
            bool t1Active = (t1 & 0x80) == 0;
            int t1X = buf[tpOff + 1] | ((buf[tpOff + 2] & 0x0F) << 8);
            int t1Y = ((buf[tpOff + 2] & 0xF0) >> 4) | (buf[tpOff + 3] << 4);
            if (t1Active && (t1X > 1919 || t1Y > 1079))
                t1Active = false;

            state.Touch1Active = t1Active;
            state.Touch1Id = (byte)(t1 & 0x7F);
            state.Touch1X = t1X;
            state.Touch1Y = t1Y;

            byte t2 = buf[tpOff + 4];
            state.Touch2Active = (t2 & 0x80) == 0;
        }
        else
        {
            state.Touch1Active = false;
            state.Touch2Active = false;
        }

        // Battery at 53 (+off), Audio/Jack status at 54 (+off)
        int battIdx = 53 + off;
        if (battIdx < bytesRead)
        {
            byte batt = buf[battIdx];
            int level = batt & 0x0F;
            int status = (batt >> 4) & 0x0F;
            state.IsCharging = status is 0x1 or 0x2;
            state.BatteryPercent = status == 0x2
                ? 100
                : Math.Clamp(level * 10 + 5, 0, 100);
        }

        int audioStatusIdx = 54 + off;
        if (audioStatusIdx < bytesRead)
        {
            byte st1 = buf[audioStatusIdx];
            state.HeadphonesConnected = (st1 & 0x01) != 0; // DS_STATUS1_HP_DETECT
            state.MicConnected = (st1 & 0x02) != 0;        // DS_STATUS1_MIC_DETECT
            state.HardwareMicMuted = (st1 & 0x04) != 0;    // DS_STATUS1_MIC_MUTE
        }

        return true;
    }

    public bool SendOutputReport(byte r, byte g, byte b, byte smallRumble, byte largeRumble,
        in DualSenseOutputOptions ds5 = default, in ControllerAudioOptions audio = default)
    {
        if (!IsConnected || _writeHandle == null || _writeHandle.IsInvalid || _writeHandle.IsClosed) return false;

        lock (_writeLock)
        {
            try
            {
                return IsDualSense
                    ? SendDualSenseOutput(r, g, b, smallRumble, largeRumble, in ds5, in audio)
                    : SendDualShock4Output(r, g, b, smallRumble, largeRumble, in audio);
            }
            catch
            {
                return false;
            }
        }
    }

    private bool SendDualShock4Output(byte r, byte g, byte b, byte smallRumble, byte largeRumble, in ControllerAudioOptions audio)
    {
        if (ConnectionType == Ds4ConnectionType.Usb)
        {
            byte[] report = new byte[Math.Max(32, _outputReportLen)];
            report[0] = 0x05;
            // 0x01=rumble | 0x02=led | 0x04=blink | 0x10=volL | 0x20=volR | 0x40=volMic | 0x80=volSpk
            // (0x08 ExtWrite intentionally omitted; setting 0xFF with zeroed bytes 19..22 previously muted AUX & mic)
            report[1] = 0xF7;
            report[4] = smallRumble;
            report[5] = largeRumble;
            report[6] = r;
            report[7] = g;
            report[8] = b;

            bool routeToSpeaker = audio.OutputPath == ControllerAudioOutputPath.InternalSpeaker
                                  || (audio.OutputPath == ControllerAudioOutputPath.Auto && !audio.HeadphonesConnected);
            byte hpVol = (byte)Math.Clamp(Math.Round(audio.HeadphoneVolume / 100.0 * 0x4F), 0, 0x4F);
            byte micVol = (audio.MicMuted || audio.MicVolume <= 0)
                ? (byte)0x00
                : (byte)Math.Clamp(Math.Round(audio.MicVolume / 100.0 * 0x40), 1, 0x40);
            byte spkVol = (byte)Math.Clamp(Math.Round(audio.SpeakerVolume / 100.0 * 0x4F), 0, 0x4F);

            // Exclusive DSP routing on DS4 v2 USB: mute inactive output path so AUX and speaker don't bleed
            if (routeToSpeaker)
            {
                report[19] = 0x00;
                report[20] = 0x00;
                report[22] = spkVol;
            }
            else
            {
                report[19] = hpVol;  // Headphone Left (0x00..0x4F)
                report[20] = hpVol;  // Headphone Right (0x00..0x4F)
                report[22] = 0x00;
            }
            report[21] = micVol; // Headset Mic Gain (0x00=mute, 0x01..0x40)

            return WriteReportWithTimeout(report, report.Length);
        }
        else
        {
            const int logicalLen = 78;
            int bufLen = Math.Max(logicalLen, _outputReportLen);
            if (_btCtrlReportBuf == null || _btCtrlReportBuf.Length != bufLen)
                _btCtrlReportBuf = new byte[bufLen];
            else
                Array.Clear(_btCtrlReportBuf);

            byte[] report = _btCtrlReportBuf;
            report[0] = 0x11;
            // Bits 0..5 = BT input poll interval in ms (0x00 = 1ms/1000Hz; 0x08 = 8ms/125Hz during BT audio).
            report[1] = audio.BluetoothAudioActive ? (byte)0xC8 : (byte)0xC0;
            // STRICTLY 0xA0 for BT audio playback or 0x00 for HID-only.
            // NEVER send 0xA1/0xA2 on Windows BT HID — those corrupt DS4 inbound report framing and cause phantom clicks!
            report[2] = audio.BluetoothAudioActive ? (byte)0xA0 : (byte)0x00;
            report[3] = 0xF7; // rumble + lightbar + blink + volL/R/Mic/Speaker
            report[4] = 0x04;
            report[6] = smallRumble;
            report[7] = largeRumble;
            report[8] = r;
            report[9] = g;
            report[10] = b;

            bool routeToSpeaker = audio.OutputPath == ControllerAudioOutputPath.InternalSpeaker
                                  || (audio.OutputPath == ControllerAudioOutputPath.Auto && !audio.HeadphonesConnected);
            byte hpVol = (byte)Math.Clamp(Math.Round(audio.HeadphoneVolume / 100.0 * 0x4F), 0, 0x4F);
            byte spkVol = (byte)Math.Clamp(Math.Round(audio.SpeakerVolume / 100.0 * 0x4F), 0, 0x4F);
            byte micVol = (audio.MicMuted || audio.MicVolume <= 0)
                ? (byte)0x00
                : (byte)Math.Clamp(Math.Round(audio.MicVolume / 100.0 * 0x40), 1, 0x40);

            // Exclusive DSP routing on DS4 Bluetooth: zero out the inactive output path
            if (routeToSpeaker)
            {
                report[21] = 0x00;
                report[22] = 0x00;
                report[24] = spkVol;
            }
            else
            {
                report[21] = hpVol;
                report[22] = hpVol;
                report[24] = 0x00;
            }
            report[23] = micVol;
            if (audio.BluetoothAudioActive)
                report[25] = 0x85; // Latch DS4 Bluetooth audio DSP amplifier

            uint crc = Crc32.Compute(0xA2, report, 0, 74);
            report[74] = (byte)(crc & 0xFF);
            report[75] = (byte)((crc >> 8) & 0xFF);
            report[76] = (byte)((crc >> 16) & 0xFF);
            report[77] = (byte)((crc >> 24) & 0xFF);

            if (WriteReportWithTimeout(report, report.Length))
                return true;

            return report.Length > logicalLen && WriteReportWithTimeout(report, logicalLen);
        }
    }

    /// <summary>
    /// Sends a DualShock 4 Bluetooth HID Audio Output Report:
    /// - 0x14 (270 logical bytes = 2 SBC frames / 8 ms): compact single-slot BT packet, much more resilient on 2.4 GHz Wi-Fi combo cards
    /// - 0x17 (462 logical bytes = 4 SBC frames / 16 ms): larger 4-frame packet
    /// </summary>
    public bool SendDs4BluetoothAudioReport(ReadOnlySpan<byte> sbcPayload, ushort frameCounter, bool toInternalSpeaker, bool useCompactReport14 = true, bool micActive = false)
    {
        if (!IsConnected || IsDualSense || ConnectionType != Ds4ConnectionType.Bluetooth ||
            _writeHandle == null || _writeHandle.IsInvalid || _writeHandle.IsClosed)
            return false;

        byte reportId = useCompactReport14 ? (byte)0x14 : (byte)0x17;
        int logicalLen = useCompactReport14 ? 270 : 462;
        int crcOffset = logicalLen - 4;

        lock (_writeLock)
        {
            if (_writeHandle == null || _writeHandle.IsInvalid || _writeHandle.IsClosed) return false;
            try
            {
                int bufLen = Math.Max(logicalLen, _outputReportLen);
                if (_btAudioReportBuf == null || _btAudioReportBuf.Length != bufLen)
                    _btAudioReportBuf = new byte[bufLen];
                else
                    Array.Clear(_btAudioReportBuf);

                byte[] report = _btAudioReportBuf;
                report[0] = reportId;
                report[1] = 0x40;
                report[2] = 0xA0;
                report[3] = (byte)(frameCounter & 0xFF);
                report[4] = (byte)((frameCounter >> 8) & 0xFF);
                report[5] = toInternalSpeaker ? (byte)0x02 : (byte)0x24;

                int copyLen = Math.Min(sbcPayload.Length, crcOffset - 6);
                sbcPayload[..copyLen].CopyTo(report.AsSpan(6, copyLen));

                uint crc = Crc32.Compute(0xA2, report, 0, crcOffset);
                report[crcOffset + 0] = (byte)(crc & 0xFF);
                report[crcOffset + 1] = (byte)((crc >> 8) & 0xFF);
                report[crcOffset + 2] = (byte)((crc >> 16) & 0xFF);
                report[crcOffset + 3] = (byte)((crc >> 24) & 0xFF);

                ref int cachedLen = ref (useCompactReport14 ? ref _btAudioWriteLen14 : ref _btAudioWriteLen17);
                if (cachedLen > 0)
                {
                    return WriteReportWithTimeout(report, cachedLen, timeoutMs: 200);
                }

                if (WriteReportWithTimeout(report, report.Length, timeoutMs: 200))
                {
                    cachedLen = report.Length;
                    return true;
                }

                if (report.Length > logicalLen && WriteReportWithTimeout(report, logicalLen, timeoutMs: 200))
                {
                    cachedLen = logicalLen;
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }
    }

    private bool SendDualSenseOutput(byte r, byte g, byte b, byte smallRumble, byte largeRumble,
        in DualSenseOutputOptions ds5, in ControllerAudioOptions audio)
    {
        bool isBt = ConnectionType == Ds4ConnectionType.Bluetooth;
        int len = isBt ? Math.Max(78, _outputReportLen) : Math.Max(48, _outputReportLen);
        byte[] report = new byte[len];

        int c; // common payload start offset (1 for USB 0x02, 2 for BT 0x31)
        if (isBt)
        {
            report[0] = 0x31;
            // Upper nibble = advancing sequence tag, lower nibble 0x02 = BT HID common payload flag
            report[1] = (byte)(((_ds5BtSeq++ & 0x0F) << 4) | 0x02);
            c = 2;
        }
        else
        {
            report[0] = 0x02;
            c = 1;
        }

        // valid_flag0: 0x01 (compat vibration) | 0x02 (haptics) | 0x04 (R2) | 0x08 (L2)
        //              | 0x10 (HP vol) | 0x20 (speaker vol) | 0x40 (mic vol) | 0x80 (audio_control)
        byte rumbleFlags = ds5.RumbleMode == DualSenseRumbleMode.Legacy ? (byte)0x01 : (byte)0x03;
        report[c + 0] = (byte)(rumbleFlags | 0x04 | 0x08 | 0x10 | 0x20 | 0x40 | 0x80);

        // valid_flag1: 0x01 (mic mute LED) | 0x02 (power_save/mic mute) | 0x04 (lightbar RGB) | 0x10 (player LEDs)
        report[c + 1] = 0x01 | 0x02 | 0x04 | 0x10;

        report[c + 2] = smallRumble;
        report[c + 3] = largeRumble;

        bool routeToSpeaker = audio.OutputPath == ControllerAudioOutputPath.InternalSpeaker
                              || (audio.OutputPath == ControllerAudioOutputPath.Auto && !audio.HeadphonesConnected);

        // Hardware audio volumes & exclusive routing
        byte hpVol = (byte)Math.Clamp(Math.Round(audio.HeadphoneVolume / 100.0 * 0x7F), 0, 0x7F);
        byte spkVol = (byte)Math.Clamp(Math.Round(audio.SpeakerVolume / 100.0 * 0x64), 0, 0x64);
        report[c + 4] = routeToSpeaker ? (byte)0x00 : hpVol;
        report[c + 5] = routeToSpeaker ? spkVol : (byte)0x00;
        report[c + 6] = audio.MicMuted
            ? (byte)0x00
            : (byte)Math.Clamp(Math.Round(audio.MicVolume / 100.0 * 0x40), 0, 0x40);

        byte micSelect = audio.MicSource switch
        {
            ControllerMicSource.BuiltInMic => 0x01,
            ControllerMicSource.HeadsetMic => 0x02,
            _ => 0x00 // Auto (switches to 3.5mm TRRS mic if connected, else built-in mic)
        };
        byte outputPath = routeToSpeaker ? (byte)0x30 : (byte)0x00;
        byte audioCtrl = (byte)(micSelect | outputPath);
        if (audio.EchoCancel) audioCtrl |= 0x04;
        if (audio.NoiseCancel) audioCtrl |= 0x08;
        report[c + 7] = audioCtrl;
        // audio_control2 (c+37): gentle speaker pre-gain (0x20) when internal speaker is selected
        report[c + 37] = routeToSpeaker ? (byte)0x20 : (byte)0x00;

        report[c + 8] = ds5.MuteLedMode switch
        {
            DualSenseMuteLedMode.Auto => audio.MicMuted ? (byte)0x01 : (byte)0x00,
            DualSenseMuteLedMode.Solid => 0x01,
            DualSenseMuteLedMode.Pulse => 0x02,
            _ => 0x00
        };

        // power_save_control: bit 4 (0x10) mutes the hardware microphone
        report[c + 9] = audio.MicMuted ? (byte)0x10 : (byte)0x00;

        // Adaptive Triggers: Right (R2) at c+10..c+20, Left (L2) at c+21..c+31
        WriteAdaptiveTrigger(report, c + 10, ds5.RightTriggerMode, ds5.RightTriggerStrength);
        WriteAdaptiveTrigger(report, c + 21, ds5.LeftTriggerMode, ds5.LeftTriggerStrength);

        // valid_flag2: 0x01 (LED brightness) | optional 0x02 (lightbar setup fade-out on first init)
        byte flag2 = 0x01;
        if (_ds5InitPending || ds5.SendLightbarInit)
        {
            flag2 |= 0x02;
            report[c + 41] = 0x02; // fade out default blue LED
            _ds5InitPending = false;
        }
        report[c + 38] = flag2;

        report[c + 42] = (byte)Math.Clamp((int)ds5.PlayerLedBrightness, 0, 2);
        report[c + 43] = GetPlayerLedMask(ds5.PlayerLedCount);

        report[c + 44] = r;
        report[c + 45] = g;
        report[c + 46] = b;

        if (isBt)
        {
            uint crc = Crc32.Compute(0xA2, report, 0, 74);
            report[74] = (byte)(crc & 0xFF);
            report[75] = (byte)((crc >> 8) & 0xFF);
            report[76] = (byte)((crc >> 16) & 0xFF);
            report[77] = (byte)((crc >> 24) & 0xFF);
        }

        int logicalLen = isBt ? 78 : 48;
        return WriteReportWithTimeout(report, report.Length)
               || (report.Length > logicalLen && WriteReportWithTimeout(report, logicalLen));
    }

    private static void WriteAdaptiveTrigger(byte[] buf, int offset, AdaptiveTriggerMode mode, int strengthPct)
    {
        byte force = (byte)Math.Clamp(Math.Round(strengthPct * 2.55), 25, 255);
        switch (mode)
        {
            case AdaptiveTriggerMode.Resistance:
                // Continuous resistance from early travel
                buf[offset + 0] = 0x01;
                buf[offset + 1] = 0x18; // start position
                buf[offset + 2] = force;
                break;

            case AdaptiveTriggerMode.Weapon:
                // Crisp trigger break point (gun trigger)
                buf[offset + 0] = 0x02;
                buf[offset + 1] = 0x28; // start zone
                buf[offset + 2] = 0x70; // snap release zone
                buf[offset + 3] = force;
                break;

            case AdaptiveTriggerMode.Vibration:
                // Rapid vibrating trigger feedback
                buf[offset + 0] = 0x06;
                buf[offset + 1] = 0x20; // start position
                buf[offset + 2] = force; // amplitude
                buf[offset + 3] = 0x20; // ~32 Hz frequency
                break;

            case AdaptiveTriggerMode.Bow:
                // Heavy progressive tension from top
                buf[offset + 0] = 0x01;
                buf[offset + 1] = 0x00; // immediate start
                buf[offset + 2] = force;
                break;

            default:
                // Off — release motor cleanly
                buf[offset + 0] = 0x05;
                break;
        }
    }

    private static byte GetPlayerLedMask(int count) => count switch
    {
        1 => 0x04,       // center LED
        2 => 0x0A,       // two inner LEDs
        3 => 0x15,       // three LEDs
        4 => 0x1B,       // four LEDs
        >= 5 => 0x1F,    // all five LEDs
        _ => 0x00        // off
    };

    private unsafe bool WriteReportWithTimeout(byte[] data, int length, int timeoutMs = 250)
    {
        if (_writeHandle == null || _writeHandle.IsInvalid || _writeHandle.IsClosed || _writeEvent == null)
            return false;

        try
        {
            _writeEvent.Reset();
            var ov = new NativeOverlapped
            {
                EventHandle = _writeEvent.SafeWaitHandle.DangerousGetHandle()
            };

            fixed (byte* pData = data)
            {
                bool ok = WriteFile(_writeHandle, pData, (uint)length, out _, &ov);
                if (ok) return true;

                int err = Marshal.GetLastWin32Error();
                if (err != 997) // ERROR_IO_PENDING
                    return false;

                if (_writeEvent.WaitOne(timeoutMs))
                    return GetOverlappedResult(_writeHandle, &ov, out _, true);

                CancelIoEx(_writeHandle, &ov);
                GetOverlappedResult(_writeHandle, &ov, out _, true);
                return false;
            }
        }
        catch
        {
            return false;
        }
    }

    public bool DisconnectBluetoothRadio()
    {
        if (ConnectionType != Ds4ConnectionType.Bluetooth)
            return false;

        try
        {
            if (!TryResolveBluetoothAddress(out ulong btAddr))
                return false;

            var findParams = new BLUETOOTH_FIND_RADIO_PARAMS { dwSize = Marshal.SizeOf<BLUETOOTH_FIND_RADIO_PARAMS>() };
            IntPtr hFind = BluetoothFindFirstRadio(ref findParams, out IntPtr hRadio);
            if (hFind == IntPtr.Zero) return false;

            try
            {
                do
                {
                    if (hRadio != IntPtr.Zero)
                    {
                        byte[] addrBytes = BitConverter.GetBytes(btAddr);
                        bool ok = DeviceIoControl(hRadio, 0x0041000C, addrBytes, addrBytes.Length, IntPtr.Zero, 0, out _, IntPtr.Zero);
                        CloseHandle(hRadio);
                        if (ok) return true;
                    }
                }
                while (BluetoothFindNextRadio(hFind, out hRadio));
            }
            finally
            {
                BluetoothFindRadioClose(hFind);
            }
        }
        catch { }

        return false;
    }

    private bool TryResolveBluetoothAddress(out ulong btAddr)
    {
        btAddr = 0;

        // 1. Try Serial (expected format XX:XX:XX:XX:XX:XX or 12 hex chars)
        if (!string.IsNullOrWhiteSpace(Serial))
        {
            string cleanMac = Serial.Replace(":", "").Replace("-", "").Trim();
            if (cleanMac.Length == 12 &&
                ulong.TryParse(cleanMac, System.Globalization.NumberStyles.HexNumber, null, out btAddr) &&
                btAddr != 0)
            {
                return true;
            }
        }

        // 2. Fallback: extract 12-hex-digit BT MAC token from Windows HID DevicePath
        if (!string.IsNullOrWhiteSpace(DevicePath))
        {
            foreach (string part in DevicePath.Split('&', '#', '\\', '_'))
            {
                if (part.Length == 12 &&
                    ulong.TryParse(part, System.Globalization.NumberStyles.HexNumber, null, out btAddr) &&
                    btAddr != 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public void Disconnect()
    {
        // Take the write lock so no overlapped WriteFile is in flight (its OVERLAPPED lives on the writer's
        // stack and references _writeEvent) while the event and handle are being closed.
        lock (_writeLock)
        {
            try
            {
                if (_writeHandle != null && !_writeHandle.IsInvalid && !_writeHandle.IsClosed)
                    CancelAllIo(_writeHandle, IntPtr.Zero);
            }
            catch { }
            try { _writeEvent?.Dispose(); } catch { }
            _writeEvent = null;
            try { _writeHandle?.Dispose(); } catch { }
            _writeHandle = null;
        }
        try { _stream?.Dispose(); } catch { }
        _stream = null;
        try { _handle?.Dispose(); } catch { }
        _handle = null;
        _btAudioWriteLen14 = 0;
        _btAudioWriteLen17 = 0;
        _inputReportLen = 0;
        _outputReportLen = 0;
        _featureReportLen = 0;
        _ds5InitPending = false;
        _ds5BtSeq = 0;
        ConnectionType = Ds4ConnectionType.None;
        Model = ControllerModel.None;
        ProductId = 0;
        DevicePath = string.Empty;
        Serial = string.Empty;
        ProductName = string.Empty;
    }

    public void Dispose() => Disconnect();

    private static void ApplyRadialDeadzone(byte rawX, byte rawY, double dz, out double outX, out double outY)
    {
        if (rawX == 128 && rawY == 128)
        {
            outX = 0;
            outY = 0;
            return;
        }
        double nx = (rawX - 127.5) / 127.5;
        double ny = (rawY - 127.5) / 127.5;
        double mag = Math.Sqrt(nx * nx + ny * ny);
        if (mag <= dz || dz >= 0.99)
        {
            outX = 0;
            outY = 0;
            return;
        }
        double rescaled = Math.Min(1.0, (mag - dz) / (1.0 - dz));
        double scale = rescaled / mag;
        outX = Math.Clamp(nx * scale, -1.0, 1.0);
        outY = Math.Clamp(ny * scale, -1.0, 1.0);
    }

    private static bool IsVigemVirtualDevice(uint devInst)
    {
        uint current = devInst;
        for (int depth = 0; depth < 12; depth++)
        {
            var sb = new StringBuilder(512);
            if (CM_Get_Device_ID(current, sb, sb.Capacity, 0) == 0)
            {
                string id = sb.ToString();
                if (id.StartsWith(@"ROOT\SYSTEM", StringComparison.OrdinalIgnoreCase) ||
                    id.StartsWith(@"SWD\", StringComparison.OrdinalIgnoreCase) ||
                    id.Contains("VIGEM", StringComparison.OrdinalIgnoreCase) ||
                    id.Contains("NEFARIUS", StringComparison.OrdinalIgnoreCase))
                    return true;
                if (id.Equals(@"HTREE\ROOT\0", StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            if (CM_Get_Parent(out uint parent, current, 0) != 0)
                break;
            current = parent;
        }
        return false;
    }

    private static string ReadSerial(SafeFileHandle handle, Ds4ConnectionType type, bool isDualSense, int featureReportLen)
    {
        if (type == Ds4ConnectionType.Bluetooth)
        {
            string? s = ReadHidString(handle, HidD_GetSerialNumberString);
            if (!string.IsNullOrWhiteSpace(s) && s.Length == 12)
                return string.Join(":", Enumerable.Range(0, 6).Select(i => s.Substring(i * 2, 2).ToUpperInvariant()));
            if (!string.IsNullOrWhiteSpace(s))
                return s.ToUpperInvariant();
        }

        byte[] feat = new byte[Math.Max(64, featureReportLen)];
        feat[0] = isDualSense ? (byte)0x09 : (byte)0x12;
        if (HidD_GetFeature(handle, feat, (uint)feat.Length))
            return $"{feat[6]:X2}:{feat[5]:X2}:{feat[4]:X2}:{feat[3]:X2}:{feat[2]:X2}:{feat[1]:X2}";

        return isDualSense ? "DS5" : "DS4";
    }

    private delegate bool HidStringGetter(SafeFileHandle h, StringBuilder buf, uint len);

    private static string? ReadHidString(SafeFileHandle handle, HidStringGetter getter)
    {
        var sb = new StringBuilder(256);
        return getter(handle, sb, (uint)(sb.Capacity * 2)) ? sb.ToString().Trim() : null;
    }

    #region Native Interop

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVICE_INTERFACE_DATA
    {
        public uint cbSize;
        public Guid InterfaceClassGuid;
        public uint Flags;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVINFO_DATA
    {
        public uint cbSize;
        public Guid ClassGuid;
        public uint DevInst;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HIDD_ATTRIBUTES
    {
        public uint Size;
        public ushort VendorID;
        public ushort ProductID;
        public ushort VersionNumber;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HIDP_CAPS
    {
        public ushort Usage;
        public ushort UsagePage;
        public ushort InputReportByteLength;
        public ushort OutputReportByteLength;
        public ushort FeatureReportByteLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
        public ushort[] Reserved;
        public ushort NumberLinkCollectionNodes;
        public ushort NumberInputButtonCaps;
        public ushort NumberInputValueCaps;
        public ushort NumberInputDataIndices;
        public ushort NumberOutputButtonCaps;
        public ushort NumberOutputValueCaps;
        public ushort NumberOutputDataIndices;
        public ushort NumberFeatureButtonCaps;
        public ushort NumberFeatureValueCaps;
        public ushort NumberFeatureDataIndices;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BLUETOOTH_FIND_RADIO_PARAMS
    {
        public int dwSize;
    }

    [DllImport("hid.dll")]
    private static extern void HidD_GetHidGuid(out Guid hidGuid);

    [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator, IntPtr hwndParent, uint flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInterfaces(IntPtr devInfo, IntPtr devInfoData, ref Guid guid, uint index, ref SP_DEVICE_INTERFACE_DATA data);

    [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr devInfo, ref SP_DEVICE_INTERFACE_DATA did, IntPtr detail, uint size, out uint reqSize, IntPtr devInfoData);

    [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr devInfo, ref SP_DEVICE_INTERFACE_DATA did, IntPtr detail, uint size, out uint reqSize, ref SP_DEVINFO_DATA devInfoData);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr devInfo);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Auto)]
    private static extern int CM_Get_Parent(out uint pdnDevInst, uint dnDevInst, int ulFlags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Auto)]
    private static extern int CM_Get_Device_ID(uint dnDevInst, StringBuilder buffer, int bufferLen, int ulFlags);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string fileName, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static unsafe extern bool WriteFile(SafeFileHandle hFile, byte* lpBuffer, uint nNumberOfBytesToWrite, out uint lpNumberOfBytesWritten, NativeOverlapped* lpOverlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static unsafe extern bool GetOverlappedResult(SafeFileHandle hFile, NativeOverlapped* lpOverlapped, out uint lpNumberOfBytesTransferred, [MarshalAs(UnmanagedType.Bool)] bool bWait);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static unsafe extern bool CancelIoEx(SafeFileHandle hFile, NativeOverlapped* lpOverlapped);

    [DllImport("kernel32.dll", SetLastError = true, EntryPoint = "CancelIoEx")]
    private static extern bool CancelAllIo(SafeFileHandle hFile, IntPtr lpOverlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(IntPtr hDevice, uint ioControlCode, byte[] inBuf, int inSize, IntPtr outBuf, int outSize, out int bytesReturned, IntPtr overlapped);

    [DllImport("hid.dll", SetLastError = true)]
    private static extern bool HidD_GetAttributes(SafeFileHandle h, ref HIDD_ATTRIBUTES attrs);

    [DllImport("hid.dll", SetLastError = true)]
    private static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr pp);

    [DllImport("hid.dll", SetLastError = true)]
    private static extern bool HidD_FreePreparsedData(IntPtr pp);

    [DllImport("hid.dll", SetLastError = true)]
    private static extern int HidP_GetCaps(IntPtr pp, out HIDP_CAPS caps);

    [DllImport("hid.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool HidD_GetSerialNumberString(SafeFileHandle h, StringBuilder buf, uint len);

    [DllImport("hid.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool HidD_GetProductString(SafeFileHandle h, StringBuilder buf, uint len);

    [DllImport("hid.dll", SetLastError = true)]
    private static extern bool HidD_GetFeature(SafeFileHandle h, byte[] report, uint len);

    [DllImport("bthprops.cpl", SetLastError = true)]
    private static extern IntPtr BluetoothFindFirstRadio(ref BLUETOOTH_FIND_RADIO_PARAMS p, out IntPtr hRadio);

    [DllImport("bthprops.cpl", SetLastError = true)]
    private static extern bool BluetoothFindNextRadio(IntPtr hFind, out IntPtr hRadio);

    [DllImport("bthprops.cpl", SetLastError = true)]
    private static extern bool BluetoothFindRadioClose(IntPtr hFind);

    #endregion
}
