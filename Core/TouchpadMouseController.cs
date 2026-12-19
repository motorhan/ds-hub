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
    private bool _pendingSingleTap;
    private long _pendingSingleTapUpTicks;
    private bool _isSecondTapCandidate;

    private const double DoubleTapWindowMs = 220.0;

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
        _pendingSingleTap = false;
        _isSecondTapCandidate = false;
    }

    public void Update(in ControllerState s, bool enabled, bool tapToClick, double sensitivity)
    {
        if (!enabled)
        {
            if (_leftClickHeld || _rightClickHeld || _prevTouchActive || _hasBaseline || _pendingSingleTap) Reset();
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
            _pendingSingleTap = false;
            _isSecondTapCandidate = false;
            _twoFingerDuringTouch = false;
            return;
        }

        // Flush pending single-tap as Left Click once the double-tap window expires
        if (_pendingSingleTap && !s.Touch1Active && !s.TouchpadClick)
        {
            double sinceUpMs = (now - _pendingSingleTapUpTicks) * 1000.0 / Stopwatch.Frequency;
            if (sinceUpMs >= DoubleTapWindowMs)
            {
                _pendingSingleTap = false;
                if (tapToClick)
                {
                    SendMouseButton(MOUSEEVENTF_LEFTDOWN);
                    SendMouseButton(MOUSEEVENTF_LEFTUP);
                }
            }
        }

        // Physical touchpad click -> left or right click (2-frame debounce prevents any single-packet phantom click)
        if (s.TouchpadClick)
        {
            _pendingSingleTap = false;
            _isSecondTapCandidate = false;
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

        // Touch movement + tap gestures (Single tap = Left Click, Double tap / 2-finger tap = Right Click)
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

                if (_pendingSingleTap)
                {
                    double gapMs = (now - _pendingSingleTapUpTicks) * 1000.0 / Stopwatch.Frequency;
                    _pendingSingleTap = false;
                    _isSecondTapCandidate = gapMs <= DoubleTapWindowMs + 40.0;
                }
                else
                {
                    _isSecondTapCandidate = false;
                }
            }
            else
            {
                if (s.Touch2Active)
                    _twoFingerDuringTouch = true;

                int dx = s.Touch1X - _prevX;
                int dy = s.Touch1Y - _prevY;
                _prevX = s.Touch1X;
                _prevY = s.Touch1Y;

                // Ignore huge jumps from sensor glitches
                if (Math.Abs(dx) < 350 && Math.Abs(dy) < 350)
                {
                    _touchTotalDist += Math.Sqrt(dx * dx + dy * dy);
                    if (_touchTotalDist >= 28)
                        _isSecondTapCandidate = false;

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
                if (tapToClick && !s.TouchpadClick)
                {
                    double elapsedMs = (now - _touchDownTicks) * 1000.0 / Stopwatch.Frequency;
                    bool isValidTap = elapsedMs is >= 25 and <= 220 && _touchTotalDist < 28;
                    if (isValidTap)
                    {
                        if (_twoFingerDuringTouch || _isSecondTapCandidate)
                        {
                            _pendingSingleTap = false;
                            _isSecondTapCandidate = false;
                            SendMouseButton(MOUSEEVENTF_RIGHTDOWN);
                            SendMouseButton(MOUSEEVENTF_RIGHTUP);
                        }
                        else
                        {
                            _pendingSingleTap = true;
                            _pendingSingleTapUpTicks = now;
                        }
                    }
                    else
                    {
                        _isSecondTapCandidate = false;
                    }
                }
                else
                {
                    _isSecondTapCandidate = false;
                }
                _twoFingerDuringTouch = false;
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

    private static void SendMouseMove(int dx, int dy)
    {
        var input = new INPUT[]
        {
            new() { type = INPUT_MOUSE, mi = new MOUSEINPUT { dx = dx, dy = dy, dwFlags = MOUSEEVENTF_MOVE } }
        };
        SendInput(1, input, Marshal.SizeOf<INPUT>());
    }

    private static void SendMouseButton(uint flag)
    {
        var input = new INPUT[]
        {
            new() { type = INPUT_MOUSE, mi = new MOUSEINPUT { dwFlags = flag } }
        };
        SendInput(1, input, Marshal.SizeOf<INPUT>());
    }
}
