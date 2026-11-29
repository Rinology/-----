using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace ChatHelper.Services;

public static class Win32Api
{
    public const int WH_KEYBOARD_LL = 13;
    public const int WH_MOUSE_LL = 14;
    public const int WM_KEYDOWN = 0x0100;
    public const int WM_KEYUP = 0x0101;
    public const int WM_SYSKEYDOWN = 0x0104;
    public const int WM_LBUTTONDOWN = 0x0201;
    public const int WM_RBUTTONDOWN = 0x0204;
    public const int WM_HOTKEY = 0x0312;

    public const uint MOD_ALT = 0x0001;
    public const uint MOD_CONTROL = 0x0002;
    public const uint MOD_SHIFT = 0x0004;
    public const uint MOD_WIN = 0x0008;
    public const uint MOD_NOREPEAT = 0x4000;

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public const int VK_BACK = 0x08;
    public const int VK_TAB = 0x09;
    public const int VK_RETURN = 0x0D;
    public const int VK_SHIFT = 0x10;
    public const int VK_CONTROL = 0x11;
    public const int VK_MENU = 0x12; // ALT
    public const int VK_HANGUL = 0x15;
    public const int VK_ESCAPE = 0x1B;
    public const int VK_SPACE = 0x20;
    public const int VK_PRIOR = 0x21; // PageUp
    public const int VK_NEXT = 0x22;  // PageDown
    public const int VK_END = 0x23;
    public const int VK_HOME = 0x24;
    public const int VK_LEFT = 0x25;
    public const int VK_UP = 0x26;
    public const int VK_RIGHT = 0x27;
    public const int VK_DOWN = 0x28;
    public const int VK_DELETE = 0x2E;
    public const int VK_0 = 0x30;
    public const int VK_1 = 0x31;
    public const int VK_8 = 0x38;
    public const int VK_9 = 0x39;
    public const int VK_A = 0x41;
    public const int VK_C = 0x43;
    public const int VK_E = 0x45;
    public const int VK_F = 0x46;
    public const int VK_M = 0x4D;
    public const int VK_N = 0x4E;
    public const int VK_Q = 0x51;
    public const int VK_R = 0x52;
    public const int VK_T = 0x54;
    public const int VK_V = 0x56;
    public const int VK_X = 0x58;
    public const int VK_Z = 0x5A;
    public const int VK_NUMPAD0 = 0x60;
    public const int VK_NUMPAD9 = 0x69;
    public const int VK_MULTIPLY = 0x6A;
    public const int VK_ADD = 0x6B;
    public const int VK_SUBTRACT = 0x6D;
    public const int VK_DECIMAL = 0x6E;
    public const int VK_DIVIDE = 0x6F;
    public const int VK_LWIN = 0x5B;
    public const int VK_RWIN = 0x5C;
    public const int VK_LMENU = 0xA4;
    public const int VK_RMENU = 0xA5;
    public const int VK_OEM_PLUS = 0xBB;   // '=' or '+'
    public const int VK_OEM_MINUS = 0xBD;  // '-'
    public const int VK_OEM_PERIOD = 0xBE; // '.'
    public const int VK_OEM_2 = 0xBF;      // '/'
    public const int VK_OEM_5 = 0xDC;      // '\'
    public const int VK_PROCESSKEY = 0xE5;
    public const int SCAN_Q = 0x10;
    public const int SCAN_M = 0x32;
    public const int SCAN_R = 0x13;
    public const int SCAN_T = 0x14;
    public const int SCAN_X = 0x2D;

    public const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    public const uint KEYEVENTF_KEYUP = 0x0002;
    public const uint MAPVK_VK_TO_VSC = 0x00;
    public const uint MAPVK_VSC_TO_VK = 0x01;
    public const uint MAPVK_VK_TO_CHAR = 0x02;
    public const uint MAPVK_VSC_TO_VK_EX = 0x03;

    [DllImport("user32.dll")]
    public static extern int MapVirtualKey(uint uCode, uint uMapType);

    public const int GWL_EXSTYLE = -20;
    public const int WS_EX_NOACTIVATE = 0x08000000;
    public const int WS_EX_TOOLWINDOW = 0x00000080;
    public const int WS_EX_TOPMOST = 0x00000008;

    public const uint MF_STRING = 0x00000000;
    public const uint MF_SEPARATOR = 0x00000800;
    public const uint TPM_RETURNCMD = 0x0100;
    public const uint TPM_NONOTIFY = 0x0080;
    public const uint TPM_RIGHTBUTTON = 0x0002;

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct GUITHREADINFO
    {
        public int cbSize;
        public int flags;
        public IntPtr hwndActive;
        public IntPtr hwndFocus;
        public IntPtr hwndCapture;
        public IntPtr hwndMenuOwner;
        public IntPtr hwndMoveSize;
        public IntPtr hwndCaret;
        public RECT rcCaret;
    }

    public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("kernel32.dll")]
    public static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    public static extern uint GetClipboardSequenceNumber();

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    public static readonly IntPtr HWND_TOPMOST = new(-1);
    public const uint SWP_NOSIZE = 0x0001;
    public const uint SWP_NOMOVE = 0x0002;
    public const uint SWP_NOACTIVATE = 0x0010;

    /// <summary>
    /// 멀티 윈도우/모니터 전환 시에도 창이 다른 프로그램 뒤로 밀리지 않도록 Topmost(WS_EX_TOPMOST)를 강제합니다.
    /// </summary>
    public static void EnforceTopmost(System.Windows.Window window, bool toolWindow = true, bool noActivate = false)
    {
        try
        {
            var helper = new System.Windows.Interop.WindowInteropHelper(window);
            if (helper.Handle == IntPtr.Zero) return;

            int exStyle = GetWindowLong(helper.Handle, GWL_EXSTYLE);
            int targetEx = exStyle | WS_EX_TOPMOST;
            if (toolWindow) targetEx |= WS_EX_TOOLWINDOW;
            if (noActivate) targetEx |= WS_EX_NOACTIVATE;
            if (targetEx != exStyle)
                SetWindowLong(helper.Handle, GWL_EXSTYLE, targetEx);

            SetWindowPos(helper.Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }
        catch { }
    }

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool BringWindowToTop(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll")]
    public static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool AppendMenu(IntPtr hMenu, uint uFlags, uint uIDNewItem, string lpNewItem);

    [DllImport("user32.dll")]
    public static extern int TrackPopupMenu(IntPtr hMenu, uint uFlags, int x, int y, int nReserved, IntPtr hWnd, IntPtr prcRect);

    [DllImport("user32.dll")]
    public static extern bool DestroyMenu(IntPtr hMenu);

    public static readonly uint CurrentProcessId = (uint)Process.GetCurrentProcess().Id;

    private const uint OBJID_CARET = 0xFFFFFFF8;

    [ComImport]
    [Guid("618736e0-3c3d-11cf-810c-00aa00389b71")]
    [InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
    private interface IAccessibleCaret
    {
        [DispId(-5015)]
        void accLocation(out int pxLeft, out int pyTop, out int pcxWidth, out int pcyHeight, [Optional] object varChild);
    }

    [DllImport("oleacc.dll")]
    private static extern int AccessibleObjectFromWindow(
        IntPtr hwnd,
        uint dwObjectID,
        ref Guid riid,
        [MarshalAs(UnmanagedType.Interface)] out IAccessibleCaret? ppvObject);

    [StructLayout(LayoutKind.Sequential)]
    private struct COMPOSITIONFORM
    {
        public uint dwStyle;
        public POINT ptCurrentPos;
        public RECT rcArea;
    }

    [DllImport("imm32.dll")]
    private static extern IntPtr ImmGetContext(IntPtr hWnd);

    [DllImport("imm32.dll")]
    private static extern bool ImmReleaseContext(IntPtr hWnd, IntPtr hIMC);

    [DllImport("imm32.dll")]
    private static extern bool ImmGetCompositionWindow(IntPtr hIMC, out COMPOSITIONFORM lpCompForm);

    private static IntPtr _lastCaretWindow = IntPtr.Zero;
    private static double _lastCaretX = 0;
    private static double _lastCaretY = 0;

    private static bool TryGetMsaaCaretPosition(IntPtr hwnd, out double cx, out double cy)
    {
        cx = 0;
        cy = 0;
        if (hwnd == IntPtr.Zero) return false;
        try
        {
            Guid iid = new("618736e0-3c3d-11cf-810c-00aa00389b71");
            if (AccessibleObjectFromWindow(hwnd, OBJID_CARET, ref iid, out var acc) == 0 && acc != null)
            {
                acc.accLocation(out int left, out int top, out int width, out int height, 0);
                if (left > 0 && top > 0)
                {
                    cx = left;
                    cy = top + Math.Max(height, 16);
                    return true;
                }
            }
        }
        catch { }
        return false;
    }

    private static bool TryGetImeCaretPosition(IntPtr hwnd, out double cx, out double cy)
    {
        cx = 0;
        cy = 0;
        if (hwnd == IntPtr.Zero) return false;
        try
        {
            IntPtr hImc = ImmGetContext(hwnd);
            if (hImc != IntPtr.Zero)
            {
                try
                {
                    if (ImmGetCompositionWindow(hImc, out var comp) &&
                        (comp.ptCurrentPos.X != 0 || comp.ptCurrentPos.Y != 0))
                    {
                        var pt = comp.ptCurrentPos;
                        if (ClientToScreen(hwnd, ref pt) && pt.X > 0 && pt.Y > 0)
                        {
                            cx = pt.X;
                            cy = pt.Y + 20;
                            return true;
                        }
                    }
                }
                finally
                {
                    ImmReleaseContext(hwnd, hImc);
                }
            }
        }
        catch { }
        return false;
    }

    /// <summary>
    /// 지정된 창 핸들이 ChatHelper 자신이나 바탕화면/작업표시줄이 아닌 유효한 외부 입력 대상 창인지 빠르게 확인합니다.
    /// </summary>
    public static bool IsValidTargetWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return false;

        uint tid = GetWindowThreadProcessId(hwnd, out uint pid);
        if (tid == 0 || pid == 0 || pid == CurrentProcessId)
            return false;

        var sbClass = new StringBuilder(128);
        GetClassName(hwnd, sbClass, sbClass.Capacity);
        string className = sbClass.ToString();
        if (className is "Progman" or "WorkerW" or "Shell_TrayWnd" or "NotifyIconOverflowWindow")
            return false;

        return true;
    }

    /// <summary>
    /// 현재 포커스된 창이 ChatHelper 자신이나 바탕화면/작업표시줄이 아닌 유효한 외부 입력 대상 창인지 빠르게 확인합니다.
    /// (크로스-프로세스 COM 호출 없이 즉시 반환되므로 백그라운드 키 채널에서도 지연이 없습니다.)
    /// </summary>
    public static bool IsValidTargetWindow(out IntPtr activeHwnd)
    {
        activeHwnd = GetForegroundWindow();
        return IsValidTargetWindow(activeHwnd);
    }

    /// <summary>
    /// 현재 포커스된 채팅/문서 입력 창(또는 fallbackTargetHwnd)의 텍스트 입력 커서(Caret) 또는 마우스 포인터(preferMousePointer=true) 위치를 구함.
    /// 기본값(preferMousePointer=false)은 채팅 텍스트 커서를 기준으로 동작합니다.
    /// </summary>
    public static bool TryGetValidInputPosition(
        out double x,
        out double y,
        out IntPtr activeHwnd,
        bool preferMousePointer = false,
        IntPtr fallbackTargetHwnd = default)
    {
        x = 0;
        y = 0;
        if (!IsValidTargetWindow(out activeHwnd))
        {
            if (IsValidTargetWindow(fallbackTargetHwnd))
            {
                activeHwnd = fallbackTargetHwnd;
            }
            else
            {
                return false;
            }
        }

        uint tid = GetWindowThreadProcessId(activeHwnd, out _);

        // 마우스 포인터 기준 모드를 사용자가 선택한 경우 (물리 마우스 커서 좌표를 그대로 반환하고 오프셋은 DIP 변환 후 적용)
        if (preferMousePointer)
        {
            GetCursorPos(out var mPt);
            x = mPt.X;
            y = mPt.Y;
            return true;
        }

        var gui = new GUITHREADINFO { cbSize = Marshal.SizeOf(typeof(GUITHREADINFO)) };
        bool hasGui = GetGUIThreadInfo(tid, ref gui);
        IntPtr focusHwnd = (hasGui && gui.hwndFocus != IntPtr.Zero) ? gui.hwndFocus : activeHwnd;

        // 3. 표준 Win32 캐럿(Caret) 위치 (메모장, 표준 에디트 컨트롤 등)
        if (hasGui && gui.hwndCaret != IntPtr.Zero &&
            (gui.rcCaret.Left != 0 || gui.rcCaret.Top != 0 || gui.rcCaret.Bottom != 0))
        {
            var pt = new POINT { X = gui.rcCaret.Left, Y = gui.rcCaret.Bottom };
            if (ClientToScreen(gui.hwndCaret, ref pt) && pt.X > 0 && pt.Y > 0)
            {
                x = pt.X;
                y = pt.Y;
                _lastCaretWindow = activeHwnd;
                _lastCaretX = x;
                _lastCaretY = y;
                return true;
            }
        }

        // 4. MSAA Caret (Chrome, Edge, Electron, Slack, 카카오톡 리치 에디터 등 실제 텍스트 커서 좌표)
        if (TryGetMsaaCaretPosition(focusHwnd, out x, out y) ||
            (focusHwnd != activeHwnd && TryGetMsaaCaretPosition(activeHwnd, out x, out y)))
        {
            _lastCaretWindow = activeHwnd;
            _lastCaretX = x;
            _lastCaretY = y;
            return true;
        }

        // 5. 한글 IME 조합 커서 좌표 (ImmGetCompositionWindow)
        if (TryGetImeCaretPosition(focusHwnd, out x, out y) ||
            (focusHwnd != activeHwnd && TryGetImeCaretPosition(activeHwnd, out x, out y)))
        {
            _lastCaretWindow = activeHwnd;
            _lastCaretX = x;
            _lastCaretY = y;
            return true;
        }

        // 6. 같은 창에서 직전에 확인된 유효 텍스트 커서가 있으면 그 위치 유지 (마우스 커서 이동에 영향받지 않음)
        if (_lastCaretWindow == activeHwnd && _lastCaretX > 0 && _lastCaretY > 0)
        {
            x = _lastCaretX;
            y = _lastCaretY;
            return true;
        }

        // 7. 포커스된 자식 입력 컨트롤 영역 또는 활성 채팅창 하단 입력 영역 고정 (마우스 커서 미사용)
        if (focusHwnd != activeHwnd && GetWindowRect(focusHwnd, out var rcFocus) &&
            rcFocus.Right > rcFocus.Left && rcFocus.Bottom > rcFocus.Top)
        {
            x = Math.Max(rcFocus.Left + 30, 50);
            y = Math.Max(rcFocus.Bottom - 20, rcFocus.Top + 20);
            return true;
        }

        if (GetWindowRect(activeHwnd, out var rcWin))
        {
            x = Math.Max(rcWin.Left + 80, 100);
            y = Math.Max(rcWin.Bottom - 95, rcWin.Top + 100);
            return true;
        }

        return false;
    }

    /// <summary>
    /// 백그라운드 앱에서도 대상 창으로 키보드 포커스를 100% 강제 전환합니다 (Chrome, 카톡, 메모장 등 공통).
    /// </summary>
    public static void ForceForegroundWindow(IntPtr targetHwnd)
    {
        if (targetHwnd == IntPtr.Zero) return;

        IntPtr fgHwnd = GetForegroundWindow();
        uint curTid = GetCurrentThreadId();
        uint fgTid = fgHwnd != IntPtr.Zero ? GetWindowThreadProcessId(fgHwnd, out _) : 0;
        uint targetTid = GetWindowThreadProcessId(targetHwnd, out _);

        bool attachedFg = false;
        bool attachedTarget = false;
        try
        {
            if (fgTid != 0 && fgTid != curTid)
                attachedFg = AttachThreadInput(curTid, fgTid, true);
            if (targetTid != 0 && targetTid != curTid && targetTid != fgTid)
                attachedTarget = AttachThreadInput(curTid, targetTid, true);

            SetForegroundWindow(targetHwnd);
            BringWindowToTop(targetHwnd);
        }
        finally
        {
            if (attachedTarget) AttachThreadInput(curTid, targetTid, false);
            if (attachedFg) AttachThreadInput(curTid, fgTid, false);
        }
    }

    [DllImport("user32.dll")]
    public static extern IntPtr WindowFromPoint(POINT Point);

    public const uint INPUT_KEYBOARD = 1;

    [StructLayout(LayoutKind.Sequential)]
    public struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    [StructLayout(LayoutKind.Explicit)]
    public struct INPUT_UNION
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct INPUT
    {
        public uint type;
        public INPUT_UNION u;
    }

    public const uint WINEVENT_OUTOFCONTEXT = 0x0000;
    public const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
    public const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
    public const uint EVENT_SYSTEM_CAPTURESTART = 0x0008;
    public const uint EVENT_OBJECT_FOCUS = 0x8005;

    public delegate void WinEventDelegate(
        IntPtr hWinEventHook,
        uint eventType,
        IntPtr hwnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime);

    [DllImport("user32.dll")]
    public static extern IntPtr SetWinEventHook(
        uint eventMin,
        uint eventMax,
        IntPtr hmodWinEventProc,
        WinEventDelegate lpfnWinEventProc,
        uint idProcess,
        uint idThread,
        uint dwFlags);

    [DllImport("user32.dll")]
    public static extern bool UnhookWinEvent(IntPtr hWinEventHook);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

    public const int WS_EX_LAYERED = 0x00080000;
    public const uint LWA_ALPHA = 0x00000002;
    public const int WM_STYLECHANGING = 0x007C;
    private static readonly HashSet<IntPtr> _layeredHookedHwnds = new();

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetLayeredWindowAttributes(IntPtr hwnd, out uint crKey, out byte bAlpha, out uint dwFlags);

    /// <summary>
    /// AllowsTransparency=False인 WPF Window는 내부 WmStyleChanging에서 WS_EX_LAYERED를 강제로 제거하므로,
    /// HwndSourceHook으로 WM_STYLECHANGING을 가로채 WS_EX_LAYERED 비트를 보존한 뒤 SetLayeredWindowAttributes(LWA_ALPHA)를 적용합니다.
    /// </summary>
    public static void SetWindowAlpha(System.Windows.Window win, double opacity)
    {
        if (win == null) return;
        try
        {
            var helper = new System.Windows.Interop.WindowInteropHelper(win);
            var hwnd = helper.Handle == IntPtr.Zero ? helper.EnsureHandle() : helper.Handle;
            if (hwnd == IntPtr.Zero) return;

            var src = System.Windows.Interop.HwndSource.FromHwnd(hwnd);
            if (src != null && _layeredHookedHwnds.Add(hwnd))
            {
                src.AddHook((IntPtr h, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) =>
                {
                    if (msg == WM_STYLECHANGING && (int)wParam == GWL_EXSTYLE && lParam != IntPtr.Zero)
                    {
                        // STYLESTRUCT: int styleOld (offset 0), int styleNew (offset 4)
                        int styleNew = Marshal.ReadInt32(lParam, 4);
                        Marshal.WriteInt32(lParam, 4, styleNew | WS_EX_LAYERED);
                        handled = true;
                    }
                    return IntPtr.Zero;
                });
                win.Closed += (_, _) => _layeredHookedHwnds.Remove(hwnd);
            }

            double clamped = Math.Clamp(opacity, 0.25, 1.0);
            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            if ((exStyle & WS_EX_LAYERED) == 0)
            {
                SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_LAYERED);
            }
            byte alpha = (byte)Math.Clamp((int)Math.Round(clamped * 255.0), 64, 255);
            SetLayeredWindowAttributes(hwnd, 0, alpha, LWA_ALPHA);
        }
        catch { }
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static void EnableNativeRoundedCorners(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;
        try
        {
            const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
            int preference = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
        }
        catch { }
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    public const uint MONITOR_DEFAULTTONEAREST = 0x00000002;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    public struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    public static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    /// <summary>
    /// 물리 픽셀 좌표(physicalX, physicalY)가 속한 모니터의 작업 영역(rcWork)을 WPF 논리 좌표(DIP)로 반환합니다.
    /// 다중 모니터 및 Windows 배율(125%, 150%, 175% 등) 환경에서 창이 화면 밖으로 벗어나는 현상을 방지합니다.
    /// </summary>
    public static (double DipX, double DipY, double WorkLeft, double WorkTop, double WorkRight, double WorkBottom)
        ConvertPhysicalPointAndGetWorkArea(System.Windows.Window window, double physicalX, double physicalY)
    {
        var helper = new System.Windows.Interop.WindowInteropHelper(window);
        helper.EnsureHandle();

        var source = System.Windows.PresentationSource.FromVisual(window);
        System.Windows.Media.Matrix transform = source?.CompositionTarget?.TransformFromDevice
            ?? System.Windows.Media.Matrix.Identity;

        if (transform.IsIdentity)
        {
            var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(window);
            if (dpi.DpiScaleX > 0 && dpi.DpiScaleY > 0)
            {
                transform = new System.Windows.Media.Matrix(1.0 / dpi.DpiScaleX, 0, 0, 1.0 / dpi.DpiScaleY, 0, 0);
            }
        }

        var dipPt = transform.Transform(new System.Windows.Point(physicalX, physicalY));

        var pt = new POINT { X = (int)Math.Round(physicalX), Y = (int)Math.Round(physicalY) };
        IntPtr hMon = MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
        var mi = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
        if (hMon != IntPtr.Zero && GetMonitorInfo(hMon, ref mi))
        {
            var topLeft = transform.Transform(new System.Windows.Point(mi.rcWork.Left, mi.rcWork.Top));
            var bottomRight = transform.Transform(new System.Windows.Point(mi.rcWork.Right, mi.rcWork.Bottom));
            return (dipPt.X, dipPt.Y, topLeft.X, topLeft.Y, bottomRight.X, bottomRight.Y);
        }

        return (dipPt.X, dipPt.Y, 0, 0, System.Windows.SystemParameters.PrimaryScreenWidth, System.Windows.SystemParameters.PrimaryScreenHeight);
    }
}
