using System.Runtime.InteropServices;

namespace LightsOut.Host;

/// <summary>Black overlay windows on every monitor except the one holding the foreground window. UI thread only.</summary>
internal static unsafe partial class Overlay
{
    private const uint WM_SETCURSOR = 0x0020, WM_MOUSEACTIVATE = 0x0021,
        WM_DISPLAYCHANGE = 0x007E, WM_APP = 0x8000;
    private const uint WS_POPUP = 0x80000000;
    private const uint WS_EX_TOPMOST = 0x8, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
    private const int SW_HIDE = 0, SW_SHOWNOACTIVATE = 4, BLACK_BRUSH = 4;
    private const uint SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40;
    private const uint MONITOR_DEFAULTTOPRIMARY = 1;
    private const nint HWND_TOPMOST = -1, HWND_MESSAGE = -3;
    private const nint MA_NOACTIVATE = 3;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO { public uint cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }

    [StructLayout(LayoutKind.Sequential)]
    private struct WNDCLASSEXW
    {
        public uint cbSize, style;
        public nint lpfnWndProc;
        public int cbClsExtra, cbWndExtra;
        public nint hInstance, hIcon, hCursor, hbrBackground, lpszMenuName, lpszClassName, hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG { public nint hwnd; public uint message; public nuint wParam; public nint lParam; public uint time; public POINT pt; public uint lPrivate; }

    [LibraryImport("user32.dll", EntryPoint = "RegisterClassExW")] private static partial ushort RegisterClassEx(WNDCLASSEXW* wc);
    [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateWindowEx(uint exStyle, string cls, string? title, uint style, int x, int y, int w, int h, nint parent, nint menu, nint inst, nint param);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool DestroyWindow(nint h);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool ShowWindow(nint h, int cmd);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool SetWindowPos(nint h, nint after, int x, int y, int w, int hh, uint flags);
    [LibraryImport("user32.dll", EntryPoint = "DefWindowProcW")] private static partial nint DefWindowProc(nint h, uint m, nuint w, nint l);
    [LibraryImport("user32.dll")] private static partial nint GetForegroundWindow();
    [LibraryImport("user32.dll")] private static partial nint MonitorFromWindow(nint h, uint flags);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool EnumDisplayMonitors(nint hdc, nint clip, nint proc, nint data);
    [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetMonitorInfo(nint mon, MONITORINFO* mi);
    [LibraryImport("user32.dll")] private static partial nint SetCursor(nint c);
    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool PostMessage(nint h, uint m, nuint w, nint l);
    [LibraryImport("user32.dll", EntryPoint = "GetMessageW")] private static partial int GetMessage(MSG* msg, nint h, uint min, uint max);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool TranslateMessage(MSG* msg);
    [LibraryImport("user32.dll", EntryPoint = "DispatchMessageW")] private static partial nint DispatchMessage(MSG* msg);
    [LibraryImport("gdi32.dll")] private static partial nint GetStockObject(int i);
    [LibraryImport("kernel32.dll", EntryPoint = "GetModuleHandleW")] private static partial nint GetModuleHandle(nint name);

    private const string ClassName = "LightsOutOverlay";
    private static readonly List<nint> Windows = new();
    private static readonly List<RECT> Rects = new();
    private static nint _litMonitor;
    private static nint _ctl;
    private static Action? _onCommand;

    public static bool IsOn { get; private set; }
    public static int Covered { get; private set; }

    public static bool Post(nint ctl) => ctl != 0 && PostMessage(ctl, WM_APP, 0, 0);

    public static nint Init(Action onCommand)
    {
        _onCommand = onCommand;
        nint inst = GetModuleHandle(0);
        var wc = new WNDCLASSEXW
        {
            cbSize = (uint)sizeof(WNDCLASSEXW),
            lpfnWndProc = (nint)(delegate* unmanaged<nint, uint, nuint, nint, nint>)&WndProc,
            hInstance = inst,
            hbrBackground = GetStockObject(BLACK_BRUSH),
            lpszClassName = Marshal.StringToHGlobalUni(ClassName),
        };
        RegisterClassEx(&wc);
        _ctl = CreateWindowEx(0, ClassName, "LightsOutCtl", 0, 0, 0, 0, 0, HWND_MESSAGE, 0, inst, 0);
        return _ctl;
    }

    public static void Pump()
    {
        MSG msg;
        while (GetMessage(&msg, 0, 0, 0) > 0)
        {
            TranslateMessage(&msg);
            DispatchMessage(&msg);
        }
    }

    [UnmanagedCallersOnly]
    private static nint WndProc(nint h, uint m, nuint w, nint l)
    {
        try
        {
            if (h == _ctl)
            {
                if (m == WM_APP) { _onCommand?.Invoke(); return 0; }
            }
            else
            {
                switch (m)
                {
                    case WM_MOUSEACTIVATE: return MA_NOACTIVATE;
                    case WM_SETCURSOR: SetCursor(0); return 1;
                    case WM_DISPLAYCHANGE: if (IsOn) Apply(true); return 0;
                }
            }
        }
        catch { }
        return DefWindowProc(h, m, w, l);
    }

    [UnmanagedCallersOnly]
    private static int MonitorEnum(nint mon, nint hdc, nint rect, nint data)
    {
        if (mon != _litMonitor)
        {
            MONITORINFO mi = default;
            mi.cbSize = (uint)sizeof(MONITORINFO);
            if (GetMonitorInfo(mon, &mi)) Rects.Add(mi.rcMonitor);
        }
        return 1;
    }

    public static void Apply(bool on)
    {
        if (!on)
        {
            foreach (var w in Windows) { ShowWindow(w, SW_HIDE); DestroyWindow(w); }
            Windows.Clear();
            IsOn = false;
            Covered = 0;
            return;
        }

        _litMonitor = MonitorFromWindow(GetForegroundWindow(), MONITOR_DEFAULTTOPRIMARY);
        Rects.Clear();
        EnumDisplayMonitors(0, 0, (nint)(delegate* unmanaged<nint, nint, nint, nint, int>)&MonitorEnum, 0);

        while (Windows.Count > Rects.Count)
        {
            var last = Windows[^1];
            ShowWindow(last, SW_HIDE);
            DestroyWindow(last);
            Windows.RemoveAt(Windows.Count - 1);
        }
        nint inst = GetModuleHandle(0);
        for (int i = 0; i < Rects.Count; i++)
        {
            if (i >= Windows.Count)
            {
                nint hw = CreateWindowEx(WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE, ClassName, null,
                    WS_POPUP, 0, 0, 1, 1, 0, 0, inst, 0);
                if (hw == 0) continue;
                Windows.Add(hw);
            }
            var r = Rects[i];
            nint win = Windows[i];
            ShowWindow(win, SW_SHOWNOACTIVATE);
            SetWindowPos(win, HWND_TOPMOST, r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top, SWP_NOACTIVATE | SWP_SHOWWINDOW);
        }
        IsOn = true;
        Covered = Windows.Count;
    }
}
