using System.Runtime.InteropServices;
using Avalonia.Threading;
using DashX360.Linux.Core;

namespace DashX360.Linux.Services;

/// <summary>SDL2 game controller input with hot-plug, standard mappings and generic joystick fallback.</summary>
public sealed class ControllerService : IDisposable
{
    private const uint SDL_INIT_JOYSTICK = 0x00000200;
    private const uint SDL_INIT_GAMECONTROLLER = 0x00002000;

    // GameControllerButton
    private const int BTN_A = 0, BTN_B = 1, BTN_X = 2, BTN_Y = 3, BTN_BACK = 4, BTN_GUIDE = 5, BTN_START = 6,
        BTN_LEFTSTICK = 7, BTN_RIGHTSTICK = 8, BTN_LEFTSHOULDER = 9, BTN_RIGHTSHOULDER = 10,
        BTN_DPAD_UP = 11, BTN_DPAD_DOWN = 12, BTN_DPAD_LEFT = 13, BTN_DPAD_RIGHT = 14;
    // GameControllerAxis
    private const int AXIS_LEFTX = 0, AXIS_LEFTY = 1, AXIS_RIGHTX = 2, AXIS_RIGHTY = 3, AXIS_TRIGGERLEFT = 4, AXIS_TRIGGERRIGHT = 5;

    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_InitSubSystem(uint flags);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_QuitSubSystem(uint flags);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr SDL_GetError();
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_NumJoysticks();
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_PumpEvents();
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_FlushEvents(uint minType, uint maxType);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_IsGameController(int joystick_index);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr SDL_GameControllerOpen(int joystick_index);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_GameControllerClose(IntPtr controller);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GameControllerGetAttached(IntPtr controller);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern byte SDL_GameControllerGetButton(IntPtr controller, int button);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern short SDL_GameControllerGetAxis(IntPtr controller, int axis);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr SDL_GameControllerGetJoystick(IntPtr controller);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr SDL_GameControllerName(IntPtr controller);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr SDL_JoystickOpen(int device_index);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_JoystickClose(IntPtr joystick);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_JoystickGetAttached(IntPtr joystick);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern byte SDL_JoystickGetButton(IntPtr joystick, int button);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern short SDL_JoystickGetAxis(IntPtr joystick, int axis);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern byte SDL_JoystickGetHat(IntPtr joystick, int hat);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr SDL_JoystickName(IntPtr joystick);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_JoystickInstanceID(IntPtr joystick);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_JoystickNumButtons(IntPtr joystick);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_JoystickNumAxes(IntPtr joystick);

    private readonly Action<DashboardAction> _onAction;
    private readonly Func<bool> _isEnabled;
    private readonly DispatcherTimer _timer;
    private readonly object _sync = new();
    private bool _initialized;
    private IntPtr _controller;
    private IntPtr _joystick;
    private bool _usingGameController;
    private int _deviceInstance = -1;
    private DateTimeOffset _nextOpenAttempt;
    private string _controllerName = string.Empty;
    private bool _prevA, _prevB, _prevX, _prevY, _prevLb, _prevRb, _prevGuide, _prevStart, _prevBack;
    private bool _backHeld, _comboFiredWhileBackHeld;
    private bool _ltDown, _rtDown;
    private DashboardAction? _heldStickDir;
    private DateTimeOffset _nextRepeat;

    public bool IsConnected { get; private set; }
    public string ControllerName => _controllerName;
    public bool SdlReady => _initialized;
    public event Action<string, bool>? ConnectionChanged;

    public ControllerService(Action<DashboardAction> onAction, Func<bool> isEnabled)
    {
        _onAction = onAction;
        _isEnabled = isEnabled;
        try
        {
            int r = SDL_InitSubSystem(SDL_INIT_JOYSTICK | SDL_INIT_GAMECONTROLLER);
            if (r == 0)
            {
                _initialized = true;
                AppLog.Info("SDL2 controller subsystem ready.");
            }
            else
            {
                AppLog.Write("WARN", "SDL2 controller init failed: " + Marshal.PtrToStringAnsi(SDL_GetError()));
            }
        }
        catch (Exception ex) { AppLog.Error("ControllerService init", ex); }
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
        _timer.Tick += (_, _) => Tick();
    }

    public void Start()
    {
        if (!_initialized) return;
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
    }

    internal void Tick()
    {
        if (!_initialized) return;
        try
        {
            SDL_PumpEvents();
            SDL_FlushEvents(0x600, 0x6FF);
            if (!IsConnected) TryOpen();
            if (!IsConnected) return;
            if (!_isEnabled())
            {
                if (IsDeviceDetached()) CloseDevice(true);
                else ResetStates();
                return;
            }
            PollInput();
        }
        catch (Exception ex)
        {
            AppLog.Error("Controller tick", ex);
            CloseDevice(false);
        }
    }

    private bool IsDeviceDetached() => _usingGameController
        ? SDL_GameControllerGetAttached(_controller) == 0
        : SDL_JoystickGetAttached(_joystick) == 0;

    private void TryOpen()
    {
        var now = DateTimeOffset.Now;
        if (now < _nextOpenAttempt) return;
        _nextOpenAttempt = now.AddMilliseconds(1200);
        if (!_initialized) return;
        int count = SDL_NumJoysticks();
        if (count <= 0) return;

        int gcIndex = -1, joyIndex = -1;
        for (int i = 0; i < count; i++)
        {
            if (SDL_IsGameController(i) != 0) { gcIndex = i; break; }
            if (joyIndex < 0) joyIndex = i;
        }
        IntPtr handle = IntPtr.Zero;
        bool gameController = false;
        string name = "";
        if (gcIndex >= 0)
        {
            handle = SDL_GameControllerOpen(gcIndex);
            gameController = handle != IntPtr.Zero;
            if (gameController)
            {
                var n = SDL_GameControllerName(handle);
                name = n != IntPtr.Zero ? Marshal.PtrToStringAnsi(n) ?? "Game Controller" : "Game Controller";
            }
        }
        if (handle == IntPtr.Zero && joyIndex >= 0)
        {
            handle = SDL_JoystickOpen(joyIndex);
            if (handle != IntPtr.Zero)
            {
                var n = SDL_JoystickName(handle);
                name = n != IntPtr.Zero ? Marshal.PtrToStringAnsi(n) ?? "Joystick" : "Joystick";
                // Filter out obvious non-controller devices.
                var lower = name.ToLowerInvariant();
                if (count == 1 || lower.Contains("pad") || lower.Contains("controller") || lower.Contains("joystick") || lower.Contains("xbox") || lower.Contains("dualsense") || lower.Contains("dualshock") || lower.Contains("nintendo") || lower.Contains("8bitdo") || lower.Contains("switch"))
                {
                    gameController = false;
                }
                else
                {
                    SDL_JoystickClose(handle);
                    handle = IntPtr.Zero;
                }
            }
        }
        if (handle == IntPtr.Zero) return;
        lock (_sync)
        {
            _controller = gameController ? handle : IntPtr.Zero;
            _joystick = gameController ? IntPtr.Zero : handle;
            _usingGameController = gameController;
            _deviceInstance = GetInstanceId(handle, gameController);
            _controllerName = name;
            IsConnected = true;
            ResetStates();
        }
        AppLog.Info($"Controller connected: {name} ({(gameController ? "SDL GameController" : "Joystick fallback")})");
        ConnectionChanged?.Invoke(name, true);
    }

    private static int GetInstanceId(IntPtr handle, bool gc)
    {
        try
        {
            var joy = gc ? SDL_GameControllerGetJoystick(handle) : handle;
            return joy != IntPtr.Zero ? SDL_JoystickInstanceID(joy) : -1;
        }
        catch { return -1; }
    }

    private void PollInput()
    {
        bool attached;
        bool gc;
        IntPtr handle;
        lock (_sync)
        {
            handle = _controller != IntPtr.Zero ? _controller : _joystick;
            gc = _usingGameController;
            if (handle == IntPtr.Zero) { CloseDevice(true); return; }
            attached = gc ? SDL_GameControllerGetAttached(_controller) != 0 : SDL_JoystickGetAttached(_joystick) != 0;
        }
        if (!attached) { CloseDevice(true); return; }
        if (!gc) CheckStillSameDevice();

        bool Btn(int button)
        {
            if (gc) return SDL_GameControllerGetButton(_controller, button) != 0;
            return button switch
            {
                // Generic joystick fallback button layout (Xbox-like / XInput style)
                BTN_A => SDL_JoystickGetButton(_joystick, 0) != 0,
                BTN_B => SDL_JoystickGetButton(_joystick, 1) != 0,
                BTN_X => SDL_JoystickGetButton(_joystick, 2) != 0,
                BTN_Y => SDL_JoystickGetButton(_joystick, 3) != 0,
                BTN_LEFTSHOULDER => SDL_JoystickGetButton(_joystick, 4) != 0,
                BTN_RIGHTSHOULDER => SDL_JoystickGetButton(_joystick, 5) != 0,
                BTN_BACK => SDL_JoystickGetButton(_joystick, 6) != 0,
                BTN_START => SDL_JoystickGetButton(_joystick, 7) != 0,
                BTN_GUIDE => SDL_JoystickGetButton(_joystick, 8) != 0,
                BTN_LEFTSTICK => SDL_JoystickGetButton(_joystick, 9) != 0,
                BTN_RIGHTSTICK => SDL_JoystickGetButton(_joystick, 10) != 0,
                _ => false
            };
        }
        int Axis(int axis)
        {
            if (gc) return SDL_GameControllerGetAxis(_controller, axis);
            return SDL_JoystickGetAxis(_joystick, axis);
        }
        byte Hat()
        {
            if (gc)
            {
                byte v = 0;
                if (SDL_GameControllerGetButton(_controller, BTN_DPAD_UP) != 0) v |= 1;
                if (SDL_GameControllerGetButton(_controller, BTN_DPAD_RIGHT) != 0) v |= 2;
                if (SDL_GameControllerGetButton(_controller, BTN_DPAD_DOWN) != 0) v |= 4;
                if (SDL_GameControllerGetButton(_controller, BTN_DPAD_LEFT) != 0) v |= 8;
                return v;
            }
            try { return SDL_JoystickGetHat(_joystick, 0); } catch { return 0; }
        }

        bool a = Btn(BTN_A), b = Btn(BTN_B), x = Btn(BTN_X), y = Btn(BTN_Y);
        bool lb = Btn(BTN_LEFTSHOULDER), rb = Btn(BTN_RIGHTSHOULDER);
        bool guide = Btn(BTN_GUIDE), start = Btn(BTN_START), back = Btn(BTN_BACK);

        // Back is emitted on release so holding Back then Start opens the Guide cleanly.
        if (back && !_prevBack)
        {
            _backHeld = true;
            _comboFiredWhileBackHeld = false;
        }
        if (back && start && _backHeld && !_comboFiredWhileBackHeld)
        {
            _comboFiredWhileBackHeld = true;
            _onAction(DashboardAction.Guide);
        }
        if (!back && _prevBack)
        {
            if (!_comboFiredWhileBackHeld) _onAction(DashboardAction.Back);
            _backHeld = false;
            _comboFiredWhileBackHeld = false;
        }

        if (a && !_prevA) _onAction(DashboardAction.Accept);
        if (b && !_prevB && !_backHeld) _onAction(DashboardAction.Back);
        if (x && !_prevX) _onAction(DashboardAction.Details);
        if (y && !_prevY) _onAction(DashboardAction.Search);
        if (lb && !_prevLb) _onAction(DashboardAction.PreviousTab);
        if (rb && !_prevRb) _onAction(DashboardAction.NextTab);
        if (guide && !_prevGuide) _onAction(DashboardAction.Guide);

        // Triggers (roadmap: bumpers already used for tabs, triggers unused for now).
        int ltRaw = Axis(AXIS_TRIGGERLEFT), rtRaw = Axis(AXIS_TRIGGERRIGHT);
        if (!gc)
        {
            // Some generic joysticks report triggers centered at 0 or resting at -32768.
            bool lt = ltRaw > 12000;
            bool rt = rtRaw > 12000;
            if (lt && !_ltDown) _onAction(DashboardAction.LeftTrigger);
            if (rt && !_rtDown) _onAction(DashboardAction.RightTrigger);
            _ltDown = lt; _rtDown = rt;
        }
        else
        {
            bool lt = ltRaw > 14000, rt = rtRaw > 14000;
            if (lt && !_ltDown) _onAction(DashboardAction.LeftTrigger);
            if (rt && !_rtDown) _onAction(DashboardAction.RightTrigger);
            _ltDown = lt; _rtDown = rt;
        }

        // Directions combine D-pad + left stick with repeat.
        var dir = DashboardAction.None;
        byte hat = Hat();
        bool up = (hat & 1) != 0, down = (hat & 4) != 0, left = (hat & 8) != 0, right = (hat & 2) != 0;
        if (!up && !down && !left && !right)
        {
            int ax = Axis(AXIS_LEFTX), ay = Axis(AXIS_LEFTY);
            const int dead = 15000;
            if (Math.Abs(ax) > dead || Math.Abs(ay) > dead)
            {
                if (Math.Abs(ax) > Math.Abs(ay))
                {
                    if (ax < 0) left = true; else right = true;
                }
                else
                {
                    // SDL Y axis is negative upward.
                    if (ay < 0) up = true; else down = true;
                }
            }
        }
        if (up) dir = DashboardAction.Up;
        else if (down) dir = DashboardAction.Down;
        else if (left) dir = DashboardAction.Left;
        else if (right) dir = DashboardAction.Right;

        var now = DateTimeOffset.Now;
        if (dir == DashboardAction.None)
        {
            _heldStickDir = null;
        }
        else if (_heldStickDir != dir)
        {
            _heldStickDir = dir;
            _nextRepeat = now.AddMilliseconds(380);
            _onAction(dir);
        }
        else if (now >= _nextRepeat)
        {
            _nextRepeat = now.AddMilliseconds(88);
            _onAction(dir);
        }

        _prevA = a; _prevB = b; _prevX = x; _prevY = y; _prevLb = lb; _prevRb = rb;
        _prevGuide = guide; _prevStart = start; _prevBack = back;
    }

    private void CheckStillSameDevice()
    {
        try
        {
            if (_joystick != IntPtr.Zero && _deviceInstance >= 0 && SDL_JoystickInstanceID(_joystick) != _deviceInstance)
                CloseDevice(true);
        }
        catch { }
    }

    private void ResetStates()
    {
        _prevA = _prevB = _prevX = _prevY = _prevLb = _prevRb = _prevGuide = _prevStart = _prevBack = false;
        _backHeld = _comboFiredWhileBackHeld = false;
        _ltDown = _rtDown = false;
        _heldStickDir = null;
    }

    private void CloseDevice(bool notify)
    {
        string oldName;
        lock (_sync)
        {
            if (!IsConnected && _controller == IntPtr.Zero && _joystick == IntPtr.Zero) return;
            try { if (_controller != IntPtr.Zero) SDL_GameControllerClose(_controller); } catch { }
            try { if (_joystick != IntPtr.Zero) SDL_JoystickClose(_joystick); } catch { }
            _controller = IntPtr.Zero; _joystick = IntPtr.Zero; _deviceInstance = -1;
            IsConnected = false;
            oldName = _controllerName;
            _controllerName = string.Empty;
            ResetStates();
        }
        _nextOpenAttempt = DateTimeOffset.Now.AddMilliseconds(1000);
        if (notify)
        {
            AppLog.Info($"Controller disconnected: {oldName}");
            ConnectionChanged?.Invoke(oldName, false);
        }
    }

    public void Dispose()
    {
        Stop();
        CloseDevice(false);
        if (_initialized)
        {
            try { SDL_QuitSubSystem(SDL_INIT_JOYSTICK | SDL_INIT_GAMECONTROLLER); } catch { }
            _initialized = false;
        }
    }
}
