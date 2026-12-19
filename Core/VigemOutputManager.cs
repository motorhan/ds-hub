using DS4Hub.Models;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.DualShock4;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace DS4Hub.Core;

public sealed class VigemOutputManager : IDisposable
{
    private readonly object _lock = new();
    private ViGEmClient? _client;
    private bool _ownsClient;
    private IXbox360Controller? _xbox;
    private IDualShock4Controller? _ds4;
    private VirtualOutputMode _activeMode = VirtualOutputMode.Xbox360;

    public bool IsDriverAvailable { get; private set; }
    public string DriverStatusMessage { get; private set; } = AppLocalization.T("Vigem_Connecting");
    public event Action<byte, byte>? RumbleFeedbackReceived;

    public VigemOutputManager(ViGEmClient? sharedClient = null)
    {
        if (sharedClient != null)
        {
            _client = sharedClient;
            _ownsClient = false;
            IsDriverAvailable = true;
            DriverStatusMessage = AppLocalization.T("Vigem_Ready");
        }
        else
        {
            _ownsClient = true;
        }
    }

    public void AttachSharedClient(ViGEmClient sharedClient)
    {
        lock (_lock)
        {
            if (_client != null) return;
            _client = sharedClient;
            _ownsClient = false;
            IsDriverAvailable = true;
            DriverStatusMessage = AppLocalization.T("Vigem_Ready");
        }
    }

    public bool Initialize()
    {
        lock (_lock)
        {
            if (_client != null) return true;
            try
            {
                _client = new ViGEmClient();
                IsDriverAvailable = true;
                DriverStatusMessage = AppLocalization.T("Vigem_Ready");
                return true;
            }
            catch (Exception ex)
            {
                IsDriverAvailable = false;
                DriverStatusMessage = AppLocalization.F("Vigem_Error", ex.Message);
                return false;
            }
        }
    }

    public void PlugIn(VirtualOutputMode mode)
    {
        lock (_lock)
        {
            if (_client == null && !Initialize()) return;
            UnplugInternal();
            _activeMode = mode;

            if (mode == VirtualOutputMode.Xbox360)
            {
                _xbox = _client!.CreateXbox360Controller();
                _xbox.AutoSubmitReport = false;
                _xbox.FeedbackReceived += OnXboxFeedback;
                _xbox.Connect();
            }
            else
            {
                _ds4 = _client!.CreateDualShock4Controller();
                _ds4.AutoSubmitReport = false;
                _ds4.FeedbackReceived += OnDs4Feedback;
                _ds4.Connect();
            }
        }
    }

    public void Unplug()
    {
        lock (_lock)
        {
            UnplugInternal();
        }
    }

    private void UnplugInternal()
    {
        if (_xbox != null)
        {
            try { _xbox.FeedbackReceived -= OnXboxFeedback; } catch { }
            try { _xbox.Disconnect(); } catch { }
            _xbox = null;
        }
        if (_ds4 != null)
        {
            try { _ds4.FeedbackReceived -= OnDs4Feedback; } catch { }
            try { _ds4.Disconnect(); } catch { }
            _ds4 = null;
        }
    }

    public void SubmitState(in ControllerState s)
    {
        lock (_lock)
        {
            if (_activeMode == VirtualOutputMode.Xbox360 && _xbox != null)
            {
                _xbox.SetButtonState(Xbox360Button.A, s.Cross);
                _xbox.SetButtonState(Xbox360Button.B, s.Circle);
                _xbox.SetButtonState(Xbox360Button.X, s.Square);
                _xbox.SetButtonState(Xbox360Button.Y, s.Triangle);
                _xbox.SetButtonState(Xbox360Button.LeftShoulder, s.L1);
                _xbox.SetButtonState(Xbox360Button.RightShoulder, s.R1);
                _xbox.SetButtonState(Xbox360Button.Back, s.Share);
                _xbox.SetButtonState(Xbox360Button.Start, s.Options);
                _xbox.SetButtonState(Xbox360Button.LeftThumb, s.L3);
                _xbox.SetButtonState(Xbox360Button.RightThumb, s.R3);
                _xbox.SetButtonState(Xbox360Button.Guide, s.PS);

                bool up = s.DPad is 0 or 1 or 7;
                bool right = s.DPad is 1 or 2 or 3;
                bool down = s.DPad is 3 or 4 or 5;
                bool left = s.DPad is 5 or 6 or 7;
                _xbox.SetButtonState(Xbox360Button.Up, up);
                _xbox.SetButtonState(Xbox360Button.Right, right);
                _xbox.SetButtonState(Xbox360Button.Down, down);
                _xbox.SetButtonState(Xbox360Button.Left, left);

                _xbox.SetSliderValue(Xbox360Slider.LeftTrigger, s.L2);
                _xbox.SetSliderValue(Xbox360Slider.RightTrigger, s.R2);

                // Xbox360 Y axis is inverted relative to DS4 HID (up = +32767)
                _xbox.SetAxisValue(Xbox360Axis.LeftThumbX, ToInt16(s.NormLX));
                _xbox.SetAxisValue(Xbox360Axis.LeftThumbY, ToInt16(-s.NormLY));
                _xbox.SetAxisValue(Xbox360Axis.RightThumbX, ToInt16(s.NormRX));
                _xbox.SetAxisValue(Xbox360Axis.RightThumbY, ToInt16(-s.NormRY));

                _xbox.SubmitReport();
            }
            else if (_activeMode == VirtualOutputMode.DualShock4 && _ds4 != null)
            {
                _ds4.SetButtonState(DualShock4Button.Cross, s.Cross);
                _ds4.SetButtonState(DualShock4Button.Circle, s.Circle);
                _ds4.SetButtonState(DualShock4Button.Square, s.Square);
                _ds4.SetButtonState(DualShock4Button.Triangle, s.Triangle);
                _ds4.SetButtonState(DualShock4Button.ShoulderLeft, s.L1);
                _ds4.SetButtonState(DualShock4Button.ShoulderRight, s.R1);
                _ds4.SetButtonState(DualShock4Button.TriggerLeft, s.L2Btn);
                _ds4.SetButtonState(DualShock4Button.TriggerRight, s.R2Btn);
                _ds4.SetButtonState(DualShock4Button.Share, s.Share);
                _ds4.SetButtonState(DualShock4Button.Options, s.Options);
                _ds4.SetButtonState(DualShock4Button.ThumbLeft, s.L3);
                _ds4.SetButtonState(DualShock4Button.ThumbRight, s.R3);

                _ds4.SetButtonState(DualShock4SpecialButton.Ps, s.PS);
                _ds4.SetButtonState(DualShock4SpecialButton.Touchpad, s.TouchpadClick);

                _ds4.SetDPadDirection(s.DPad switch
                {
                    0 => DualShock4DPadDirection.North,
                    1 => DualShock4DPadDirection.Northeast,
                    2 => DualShock4DPadDirection.East,
                    3 => DualShock4DPadDirection.Southeast,
                    4 => DualShock4DPadDirection.South,
                    5 => DualShock4DPadDirection.Southwest,
                    6 => DualShock4DPadDirection.West,
                    7 => DualShock4DPadDirection.Northwest,
                    _ => DualShock4DPadDirection.None
                });

                _ds4.SetSliderValue(DualShock4Slider.LeftTrigger, s.L2);
                _ds4.SetSliderValue(DualShock4Slider.RightTrigger, s.R2);

                _ds4.SetAxisValue(DualShock4Axis.LeftThumbX, ToByte(s.NormLX));
                _ds4.SetAxisValue(DualShock4Axis.LeftThumbY, ToByte(s.NormLY));
                _ds4.SetAxisValue(DualShock4Axis.RightThumbX, ToByte(s.NormRX));
                _ds4.SetAxisValue(DualShock4Axis.RightThumbY, ToByte(s.NormRY));

                _ds4.SubmitReport();
            }
        }
    }

    private void OnXboxFeedback(object sender, Xbox360FeedbackReceivedEventArgs e)
        => RumbleFeedbackReceived?.Invoke(e.SmallMotor, e.LargeMotor);

    private void OnDs4Feedback(object sender, DualShock4FeedbackReceivedEventArgs e)
        => RumbleFeedbackReceived?.Invoke(e.SmallMotor, e.LargeMotor);

    private static short ToInt16(double norm)
        => (short)Math.Clamp(Math.Round(norm * 32767.0), -32768, 32767);

    private static byte ToByte(double norm)
        => (byte)Math.Clamp(Math.Round((norm + 1.0) * 127.5), 0, 255);

    public void Dispose()
    {
        lock (_lock)
        {
            UnplugInternal();
            if (_ownsClient)
            {
                try { _client?.Dispose(); } catch { }
                _client = null;
            }
        }
    }
}
