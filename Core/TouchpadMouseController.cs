using System.Diagnostics;
using System.Runtime.InteropServices;
using DS4Hub.Models;

namespace DS4Hub.Core;

public sealed class TouchpadMouseController
{
    private bool _prevTouchActive;
    private byte _prevTouchId;
    private int _prevX;
    private int _prevY;
    private double _accumX;
    private double _accumY;

    private bool _prevClick;
    private bool _rightClickHeld;
    private bool _leftClickHeld;

    private long _touchDownTicks;
    private double _touchTotalDist;
    private bool _hasBaseline;
    private int _clickDebounceCount;
    private int _touchDebounceCount;
    private bool _twoFingerDuringTouch;
    private bool _clickedDuringTouch;
    private readonly INPUT[] _inputBuf = new INPUT[1];

    public void Reset()
    {
        if (_leftClickHeld) SendMouseButton(MOUSEEVENTF_LEFTUP);
        if (_rightClickHeld) SendMouseButton(MOUSEEVENTF_RIGHTUP);
        _leftClickHeld = false;
        _rightClickHeld = false;
        _prevTouchActive = false;
        _prevClick = false;
        _accumX = 0;
        _accumY = 0;
        _hasBaseline = false;
        _clickDebounceCount = 0;
        _touchDebounceCount = 0;
        _twoFingerDuringTouch = false;
        _clickedDuringTouch = false;
    }

    public void Update(in ControllerState s, bool enabled, bool tapToClick, double sensitivity)
    {
        if (!enabled)
        {
            if (_leftClickHeld || _rightClickHeld || _prevTouchActive || _hasBaseline) Reset();
            return;
        }

        long now = Stopwatch.GetTimestamp();

        // Establish initial baseline on connect without triggering phantom clicks/moves
        if (!_hasBaseline)
        {
            _hasBaseline = true;
            _prevClick = s.TouchpadClick;
            _prevTouchActive = s.Touch1Active;
            _prevTouchId = s.Touch1Id;
            _prevX = s.Touch1X;
            _prevY = s.Touch1Y;
            _accumX = 0;
            _accumY = 0;
            _touchDownTicks = now;
            _touchTotalDist = 0;
            _twoFingerDuringTouch = false;
            _clickedDuringTouch = s.TouchpadClick;
            return;
        }

        // Physical touchpad click -> left or right click (2-frame debounce prevents single-packet phantom clicks)
        if (s.TouchpadClick)
        {
            _clickedDuringTouch = true;
            _clickDebounceCount = Math.Min(_clickDebounceCount + 1, 10);
            if (_clickDebounceCount >= 2 && !_prevClick)
            {
                bool isRight = s.Touch2Active || (s.Touch1Active && s.Touch1X > 1280);
                if (isRight)
                {
                    SendMouseButton(MOUSEEVENTF_RIGHTDOWN);
                    _rightClickHeld = true;
                }
                else
                {
                    SendMouseButton(MOUSEEVENTF_LEFTDOWN);
                    _leftClickHeld = true;
                }
                _prevClick = true;
            }
        }
        else
        {
            _clickDebounceCount = 0;
            if (_prevClick)
            {
                if (_leftClickHeld) { SendMouseButton(MOUSEEVENTF_LEFTUP); _leftClickHeld = false; }
                if (_rightClickHeld) { SendMouseButton(MOUSEEVENTF_RIGHTUP); _rightClickHeld = false; }
                _prevClick = false;
            }
        }

        // Touch movement + tap gestures (1-finger tap = Left Click, 2-finger tap = Right Click;
        // immediate single-tap firing allows natural double-left-click without 220 ms delay)
        if (s.Touch1Active)
        {
            _touchDebounceCount = Math.Min(_touchDebounceCount + 1, 10);
            if (_touchDebounceCount < 2)
                return;

            if (!_prevTouchActive || s.Touch1Id != _prevTouchId)
            {
                _prevTouchActive = true;
                _prevTouchId = s.Touch1Id;
                _prevX = s.Touch1X;
                _prevY = s.Touch1Y;
                _accumX = 0;
                _accumY = 0;
                _touchDownTicks = now;
                _touchTotalDist = 0;
                _twoFingerDuringTouch = s.Touch2Active;
                _clickedDuringTouch = s.TouchpadClick;
            }
            else
            {
                if (s.Touch2Active)
                    _twoFingerDuringTouch = true;
                if (s.TouchpadClick)
                    _clickedDuringTouch = true;

                int dx = s.Touch1X - _prevX;
                int dy = s.Touch1Y - _prevY;
                _prevX = s.Touch1X;
                _prevY = s.Touch1Y;

                // Ignore huge jumps from sensor glitches
                if (Math.Abs(dx) < 350 && Math.Abs(dy) < 350)
                {
                    _touchTotalDist += Math.Sqrt(dx * dx + dy * dy);

                    double scale = sensitivity * 0.85;
                    _accumX += dx * scale;
                    _accumY += dy * scale;

                    int moveX = (int)Math.Truncate(_accumX);
                    int moveY = (int)Math.Truncate(_accumY);
                    if (moveX != 0 || moveY != 0)
                    {
                        _accumX -= moveX;
                        _accumY -= moveY;
                        SendMouseMove(moveX, moveY);
                    }
                }
            }
        }
        else
        {
            _touchDebounceCount = 0;
            if (_prevTouchActive)
            {
                _prevTouchActive = false;
                // Suppress tap-to-click if a physical touchpad click occurred during this touch
                if (tapToClick && !s.TouchpadClick && !_clickedDuringTouch)
                {
                    double elapsedMs = (now - _touchDownTicks) * 1000.0 / Stopwatch.Frequency;
                    bool isValidTap = elapsedMs is >= 25 and <= 220 && _touchTotalDist < 28;
                    if (isValidTap)
                    {
                        if (_twoFingerDuringTouch)
                        {
                            SendMouseButton(MOUSEEVENTF_RIGHTDOWN);
                            SendMouseButton(MOUSEEVENTF_RIGHTUP);
                        }
                        else
                        {
                            SendMouseButton(MOUSEEVENTF_LEFTDOWN);
                            SendMouseButton(MOUSEEVENTF_LEFTUP);
                        }
                    }
                }
                _twoFingerDuringTouch = false;
                _clickedDuringTouch = false;
            }
        }
    }

    private const uint INPUT_MOUSE = 0;
    private const uint MOUSEEVENTF_MOVE = 0x0001;
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;
    private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    private const uint MOUSEEVENTF_RIGHTUP = 0x0010;

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public MOUSEINPUT mi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    private void SendMouseMove(int dx, int dy)
    {
        _inputBuf[0] = new INPUT { type = INPUT_MOUSE, mi = new MOUSEINPUT { dx = dx, dy = dy, dwFlags = MOUSEEVENTF_MOVE } };
        SendInput(1, _inputBuf, Marshal.SizeOf<INPUT>());
    }

    private void SendMouseButton(uint flag)
    {
        _inputBuf[0] = new INPUT { type = INPUT_MOUSE, mi = new MOUSEINPUT { dwFlags = flag } };
        SendInput(1, _inputBuf, Marshal.SizeOf<INPUT>());
    }
}
