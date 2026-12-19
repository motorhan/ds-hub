using DS4Hub.Core;
namespace DS4Hub.Models;

/// <summary>
/// Hardware and connection capability descriptor derived from the active controller's
/// model, USB/BT revision (PID), and transport type.
/// </summary>
public readonly struct ControllerCapabilities
{
    public bool IsConnected { get; init; }
    public ControllerModel Model { get; init; }
    public ushort ProductId { get; init; }
    public Ds4ConnectionType ConnectionType { get; init; }

    public bool IsDualShock4 => IsConnected && Model == ControllerModel.DualShock4;
    public bool IsDualShock4V1 => IsDualShock4 && ProductId == 0x05C4;
    public bool IsDualShock4V2 => IsDualShock4 && ProductId != 0x05C4; // 0x09CC or Sony Wireless Adaptor 0x0BA0
    public bool IsDualSense => IsConnected && Model is ControllerModel.DualSense or ControllerModel.DualSenseEdge;
    public bool IsDualSenseEdge => IsConnected && Model == ControllerModel.DualSenseEdge;

    public bool IsUsb => IsConnected && ConnectionType == Ds4ConnectionType.Usb;
    public bool IsBluetooth => IsConnected && ConnectionType == Ds4ConnectionType.Bluetooth;

    /// <summary>True for DualSense / DualSense Edge on both USB and Bluetooth.</summary>
    public bool SupportsDualSenseTab => IsDualSense;

    /// <summary>
    /// DS4 v2 (0x09CC), Sony Wireless Adaptor (0x0BA0), DualSense (0x0CE6), and DualSense Edge (0x0DF2)
    /// expose native Windows USB Audio Class endpoints over USB without needing VB-CABLE.
    /// DS4 v1 (0x05C4) does NOT support USB audio.
    /// </summary>
    public bool SupportsNativeUsbAudio => (IsDualShock4V2 || IsDualSense) && IsUsb;

    /// <summary>
    /// DS4 v1 and DS4 v2 support Bluetooth SBC audio output via VB-CABLE virtual output device.
    /// DualSense does not support Windows BT HID audio streaming.
    /// </summary>
    public bool SupportsBluetoothWirelessAudio => IsDualShock4 && IsBluetooth;

    /// <summary>True if the current controller + connection combination can carry audio at all.</summary>
    public bool SupportsAudioOnCurrentConnection => SupportsNativeUsbAudio || SupportsBluetoothWirelessAudio;

    /// <summary>True when VB-CABLE virtual audio driver is required for audio (DS4 BT or idle state).</summary>
    public bool RequiresVirtualAudioDriver => !IsConnected || SupportsBluetoothWirelessAudio;

    /// <summary>Only DualSense / DualSense Edge have a built-in microphone array (usable over USB).</summary>
    public bool SupportsBuiltInMic => IsDualSense && IsUsb;

    /// <summary>Only DualSense / DualSense Edge expose hardware echo/noise cancellation DSP flags (USB).</summary>
    public bool SupportsMicDspControls => IsDualSense && IsUsb;

    /// <summary>Hardware Mute button + LED exists only on DualSense / DualSense Edge.</summary>
    public bool SupportsHardwareMuteButton => IsDualSense;

    /// <summary>Active microphone input works natively over USB on DS4 v2 (3.5mm TRRS) and DualSense (built-in or 3.5mm).</summary>
    public bool SupportsNativeMicCapture => SupportsNativeUsbAudio;

    /// <summary>Options + PS instant controller power-off works over Bluetooth.</summary>
    public bool SupportsBluetoothPowerOff => IsBluetooth;

    public string DisplayModelName => Model switch
    {
        ControllerModel.DualSenseEdge => "DualSense Edge",
        ControllerModel.DualSense => "DualSense",
        ControllerModel.DualShock4 => ProductId switch
        {
            0x05C4 => "DualShock 4 v1",
            0x09CC => "DualShock 4 v2",
            0x0BA0 => AppLocalization.T("Model_Ds4Adapter"),
            _ => "DualShock 4"
        },
        _ => AppLocalization.T("Model_Generic")
    };

    public string ShortSlotModelName => Model switch
    {
        ControllerModel.DualSenseEdge => "Edge",
        ControllerModel.DualSense => "DS5",
        ControllerModel.DualShock4 => ProductId == 0x05C4 ? "DS4 v1" : (ProductId == 0x09CC ? "DS4 v2" : "DS4"),
        _ => AppLocalization.T("Model_SlotGeneric")
    };

    public static ControllerCapabilities FromState(in ControllerState s) => new()
    {
        IsConnected = s.IsConnected,
        Model = s.Model,
        ProductId = s.ProductId,
        ConnectionType = s.ConnectionType
    };
}
