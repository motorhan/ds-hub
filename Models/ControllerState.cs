namespace DS4Hub.Models;

public enum Ds4ConnectionType
{
    None,
    Usb,
    Bluetooth
}

public enum ControllerModel
{
    None,
    DualShock4,
    DualSense,
    DualSenseEdge
}

public struct ControllerState
{
    public bool IsConnected;
    public ControllerModel Model;
    public ushort ProductId;
    public Ds4ConnectionType ConnectionType;
    public string Serial;
    public string ProductName;

    public int BatteryPercent;
    public bool IsCharging;
    public double LatencyMs;

    // Raw stick bytes 0..255 (128 = center)
    public byte RawLX, RawLY, RawRX, RawRY;

    // Deadzoned normalized values -1.0 .. +1.0
    public double NormLX, NormLY, NormRX, NormRY;

    // Triggers 0..255
    public byte L2, R2;

    // DPad: 0=N, 1=NE, 2=E, 3=SE, 4=S, 5=SW, 6=W, 7=NW, 8=None
    public byte DPad;

    public bool Cross, Circle, Square, Triangle;
    public bool L1, R1, L2Btn, R2Btn, L3, R3;
    public bool Share, Options, PS, TouchpadClick, Mute;

    // Touchpad finger 1 & 2
    public bool Touch1Active;
    public byte Touch1Id;
    public int Touch1X; // 0..1919
    public int Touch1Y; // 0..941 (DS4) or 0..1079 (DS5)
    public bool Touch2Active;

    // 3.5mm AUX jack & microphone hardware status (from HID input reports)
    public bool HeadphonesConnected;
    public bool MicConnected;
    public bool HardwareMicMuted;
}
