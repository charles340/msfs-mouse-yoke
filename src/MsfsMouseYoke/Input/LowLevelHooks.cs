using System.ComponentModel;
using System.Runtime.InteropServices;
using MsfsMouseYoke.Core.Input;
using static MsfsMouseYoke.Native.User32;

namespace MsfsMouseYoke.Input;

/// <summary>
/// System-wide mouse and keyboard hooks. The X-Plane plugins could replace
/// the simulator's window procedure because they ran inside it; this app
/// runs on its own, so it watches input for the whole desktop instead.
/// Handlers return true to stop the event from reaching other programs.
/// The hooks are called on the thread that installed them, which must run
/// a message loop and answer quickly: Windows holds every mouse movement
/// on the desktop until the hook returns.
/// </summary>
internal sealed class LowLevelHooks : IDisposable
{
    // Field offsets in MSLLHOOKSTRUCT. Reading them one by one avoids
    // marshalling a struct for every mouse movement.
    private const int PointXOffset = 0;
    private const int PointYOffset = 4;
    private const int MouseDataOffset = 8;
    private const int FlagsOffset = 12;

    private readonly HookProc _mouseProc;
    private readonly HookProc _keyboardProc;
    private IntPtr _mouseHook;
    private IntPtr _keyboardHook;

    public LowLevelHooks()
    {
        // Keep the delegates in fields so the garbage collector does not free them.
        _mouseProc = MouseCallback;
        _keyboardProc = KeyboardCallback;
    }

    public Func<MouseButton, bool, KeyModifiers, bool>? MouseButtonHandler { get; set; }

    public Func<int, bool>? WheelHandler { get; set; }

    /// <summary>
    /// Called with the point the cursor is about to move to and whether the
    /// movement was injected by a program. Returning true keeps the cursor
    /// where it is and hides the movement from other programs.
    /// </summary>
    public Func<int, int, bool, bool>? MouseMoveHandler { get; set; }

    public Func<int, bool, KeyModifiers, bool>? KeyHandler { get; set; }

    /// <summary>Raised when a handler throws. The hook keeps running.</summary>
    public event EventHandler<Exception>? HandlerFailed;

    public void Install()
    {
        if (_mouseHook != IntPtr.Zero)
            return;

        IntPtr module = GetModuleHandleW(null);
        _mouseHook = SetWindowsHookExW(WH_MOUSE_LL, _mouseProc, module, 0);
        if (_mouseHook == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not install the mouse hook.");

        _keyboardHook = SetWindowsHookExW(WH_KEYBOARD_LL, _keyboardProc, module, 0);
        if (_keyboardHook == IntPtr.Zero)
        {
            int error = Marshal.GetLastWin32Error();
            Uninstall();
            throw new Win32Exception(error, "Could not install the keyboard hook.");
        }
    }

    public void Uninstall()
    {
        if (_mouseHook != IntPtr.Zero)
            UnhookWindowsHookEx(_mouseHook);
        if (_keyboardHook != IntPtr.Zero)
            UnhookWindowsHookEx(_keyboardHook);
        _mouseHook = IntPtr.Zero;
        _keyboardHook = IntPtr.Zero;
    }

    public void Dispose() => Uninstall();

    public static KeyModifiers CurrentModifiers()
    {
        var mods = KeyModifiers.None;
        if (IsDown(VK_CONTROL))
            mods |= KeyModifiers.Ctrl;
        if (IsDown(VK_SHIFT))
            mods |= KeyModifiers.Shift;
        if (IsDown(VK_MENU))
            mods |= KeyModifiers.Alt;
        return mods;
    }

    private static bool IsDown(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    private IntPtr MouseCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            try
            {
                if (HandleMouse((int)wParam, lParam))
                    return 1;
            }
            catch (Exception ex)
            {
                HandlerFailed?.Invoke(this, ex);
            }
        }
        return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    private bool HandleMouse(int message, IntPtr info)
    {
        switch (message)
        {
            case WM_MOUSEMOVE:
                if (MouseMoveHandler is not { } move)
                    return false;
                bool injected = ((uint)Marshal.ReadInt32(info, FlagsOffset) & LLMHF_INJECTED) != 0;
                return move(Marshal.ReadInt32(info, PointXOffset), Marshal.ReadInt32(info, PointYOffset), injected);
            case WM_LBUTTONDOWN: return Button(MouseButton.Left, true);
            case WM_LBUTTONUP: return Button(MouseButton.Left, false);
            case WM_RBUTTONDOWN: return Button(MouseButton.Right, true);
            case WM_RBUTTONUP: return Button(MouseButton.Right, false);
            case WM_MBUTTONDOWN: return Button(MouseButton.Middle, true);
            case WM_MBUTTONUP: return Button(MouseButton.Middle, false);
            case WM_XBUTTONDOWN: return Button(XButton(info), true);
            case WM_XBUTTONUP: return Button(XButton(info), false);
            case WM_MOUSEWHEEL:
                // The high word holds the signed wheel delta.
                short delta = unchecked((short)((uint)Marshal.ReadInt32(info, MouseDataOffset) >> 16));
                return WheelHandler?.Invoke(delta) ?? false;
            default:
                return false;
        }
    }

    private static MouseButton XButton(IntPtr info) =>
        ((uint)Marshal.ReadInt32(info, MouseDataOffset) >> 16) == XBUTTON1 ? MouseButton.Back : MouseButton.Forward;

    private bool Button(MouseButton button, bool down) =>
        MouseButtonHandler?.Invoke(button, down, CurrentModifiers()) ?? false;

    private IntPtr KeyboardCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && KeyHandler is { } handler)
        {
            try
            {
                int message = (int)wParam;
                bool down = message is WM_KEYDOWN or WM_SYSKEYDOWN;
                bool up = message is WM_KEYUP or WM_SYSKEYUP;
                if (down || up)
                {
                    var info = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                    if (handler((int)info.vkCode, down, CurrentModifiers()))
                        return 1;
                }
            }
            catch (Exception ex)
            {
                HandlerFailed?.Invoke(this, ex);
            }
        }
        return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
    }
}
