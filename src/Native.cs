using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace ClaudeUsageBar
{
    public static class Native
    {
        public const int WM_ACTIVATE = 0x0006;
        public const int WM_WINDOWPOSCHANGED = 0x0047;
        public const int WM_SETTINGCHANGE = 0x001A;
        public const int WM_DPICHANGED = 0x02E0;

        const int WS_CAPTION = 0x00C00000;
        const int WS_THICKFRAME = 0x00040000;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_LAYERED = 0x00080000;
        const int GWL_STYLE = -16;
        const int GWL_EXSTYLE = -20;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_HIDEWINDOW = 0x0080;
        const uint SWP_ASYNCWINDOWPOS = 0x4000;

        public const uint ABM_NEW = 0, ABM_REMOVE = 1, ABM_QUERYPOS = 2, ABM_SETPOS = 3,
            ABM_ACTIVATE = 6, ABM_WINDOWPOSCHANGED = 9;
        public const int ABN_POSCHANGED = 1;
        public const uint ABE_BOTTOM = 3;

        public const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        public const uint EVENT_SYSTEM_MOVESIZESTART = 0x000A;
        public const uint EVENT_SYSTEM_MOVESIZEEND = 0x000B;
        public const uint EVENT_SYSTEM_MINIMIZEEND = 0x0017;
        public const uint WINEVENT_SKIPOWNPROCESS = 0x0002;

        const int WCA_ACCENT_POLICY = 19;
        const int ACCENT_DISABLED = 0;
        const int ACCENT_ENABLE_ACRYLICBLURBEHIND = 4;
        const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        const int DWMWCP_DONOTROUND = 1;

        public const int SPI_SETDESKWALLPAPER = 0x0014;
        const uint SPI_GETWORKAREA = 0x0030;
        const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        const int DWMWA_CLOAKED = 14;
        const uint MONITOR_DEFAULTTOPRIMARY = 1;
        const uint MONITOR_DEFAULTTONEAREST = 2;

        // System windows that place themselves or cover the screen on purpose.
        static readonly HashSet<string> ShellClasses = new HashSet<string>
        {
            "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow",
            "MultitaskingViewFrame", "XamlExplorerHostIslandWindow", "ForegroundStaging",
            "ControlCenterWindow", "TopLevelWindowForOverflowXamlIsland", "Shell_InputSwitchTopLevelWindow", "Xaml_WindowedPopupClass"
        };

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left, Top, Right, Bottom;

            public static RECT From(Rectangle r)
            {
                return new RECT { Left = r.Left, Top = r.Top, Right = r.Right, Bottom = r.Bottom };
            }

            public Rectangle ToRectangle()
            {
                return Rectangle.FromLTRB(Left, Top, Right, Bottom);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct POINT
        {
            public int X, Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct APPBARDATA
        {
            public int cbSize;
            public IntPtr hWnd;
            public uint uCallbackMessage;
            public uint uEdge;
            public RECT rc;
            public IntPtr lParam;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ACCENT_POLICY
        {
            public int State;
            public int Flags;
            public uint Color;
            public int Animation;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct COMPOSITION_DATA
        {
            public int Attribute;
            public IntPtr Data;
            public int Size;
        }

        public delegate void WinEventProc(IntPtr hook, uint type, IntPtr window, int objectId, int childId, uint thread, uint time);

        delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

        [DllImport("shell32.dll")]
        public static extern IntPtr SHAppBarMessage(uint message, ref APPBARDATA data);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int RegisterWindowMessage(string name);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr module, WinEventProc callback, uint process, uint thread, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWinEvent(IntPtr hook);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr hWnd, int index);

        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr hWnd, int index, int value);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr hWnd, StringBuilder name, int max);

        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint flags);

        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromPoint(POINT point, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool SystemParametersInfo(uint action, uint parameter, out RECT rect, uint flags);

        [DllImport("dwmapi.dll")]
        static extern int DwmGetWindowAttribute(IntPtr hWnd, int attribute, out RECT value, int size);

        [DllImport("dwmapi.dll")]
        static extern int DwmGetWindowAttribute(IntPtr hWnd, int attribute, out int value, int size);

        // Undocumented, but stable since Windows 10 1803: the material of the taskbar.
        [DllImport("user32.dll")]
        static extern int SetWindowCompositionAttribute(IntPtr hWnd, ref COMPOSITION_DATA data);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool UpdateLayeredWindow(IntPtr hWnd, IntPtr screen, ref POINT position, ref POINT size,
            IntPtr source, ref POINT sourcePosition, int key, ref BLENDFUNCTION blend, int flags);

        [DllImport("dwmapi.dll")]
        static extern int DwmFlush();

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hWnd, int attribute, ref int value, int size);

        public static bool IsWindows11
        {
            get { return Environment.OSVersion.Version.Build >= 22000; }
        }

        /// <summary>Acrylic backdrop in the given tint or, with transparency turned off in Windows, a solid one.</summary>
        public static void SetMaterial(IntPtr window, bool acrylic, Color tint)
        {
            var policy = new ACCENT_POLICY
            {
                State = acrylic ? ACCENT_ENABLE_ACRYLICBLURBEHIND : ACCENT_DISABLED,
                Color = (uint)(tint.A << 24 | tint.B << 16 | tint.G << 8 | tint.R)
            };
            int size = Marshal.SizeOf(typeof(ACCENT_POLICY));
            IntPtr memory = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(policy, memory, false);
                var data = new COMPOSITION_DATA { Attribute = WCA_ACCENT_POLICY, Data = memory, Size = size };
                SetWindowCompositionAttribute(window, ref data);
            }
            finally { Marshal.FreeHGlobal(memory); }

            int corners = DWMWCP_DONOTROUND; // it sits flush against the taskbar
            if (IsWindows11) DwmSetWindowAttribute(window, DWMWA_WINDOW_CORNER_PREFERENCE, ref corners, sizeof(int));
        }

        /// <summary>Lets a window switch between painting itself and PresentLayered.</summary>
        public static void SetLayered(IntPtr window, bool layered)
        {
            int style = GetWindowLong(window, GWL_EXSTYLE), wanted = layered ? style | WS_EX_LAYERED : style & ~WS_EX_LAYERED;
            if (wanted != style) SetWindowLong(window, GWL_EXSTYLE, wanted);
        }

        /// <summary>Shows an image with per-pixel transparency in place of the window content.</summary>
        public static void PresentLayered(IntPtr window, IntPtr image, Point position, Size size, byte opacity)
        {
            const int ULW_ALPHA = 2;
            const byte AC_SRC_ALPHA = 1;
            var at = new POINT { X = position.X, Y = position.Y };
            var extent = new POINT { X = size.Width, Y = size.Height };
            var from = new POINT();
            var blend = new BLENDFUNCTION { SourceConstantAlpha = opacity, AlphaFormat = AC_SRC_ALPHA };
            UpdateLayeredWindow(window, IntPtr.Zero, ref at, ref extent, image, ref from, 0, ref blend, ULW_ALPHA);
        }

        /// <summary>Waits until a window that was just hidden is gone from the screen too.</summary>
        public static void WaitForScreen()
        {
            DwmFlush();
            DwmFlush();
        }

        /// <summary>Work area of the primary screen, read directly (WinForms caches it).</summary>
        public static Rectangle WorkArea()
        {
            RECT rect;
            SystemParametersInfo(SPI_GETWORKAREA, 0, out rect, 0);
            return rect.ToRectangle();
        }

        /// <summary>Visible bounds of the window, without the invisible border of Windows 10 and 11.</summary>
        public static Rectangle FrameOf(IntPtr window)
        {
            RECT rect;
            if (DwmGetWindowAttribute(window, DWMWA_EXTENDED_FRAME_BOUNDS, out rect, Marshal.SizeOf(typeof(RECT))) != 0)
                GetWindowRect(window, out rect);
            return rect.ToRectangle();
        }

        public static void MoveFrame(IntPtr window, Rectangle from, Rectangle to)
        {
            RECT rect;
            if (!GetWindowRect(window, out rect)) return;
            Rectangle outer = rect.ToRectangle();
            // Asynchronous: a program that hangs must not hang the bar too.
            SetWindowPos(window, IntPtr.Zero, outer.X, outer.Y + to.Y - from.Y, outer.Width,
                outer.Height + to.Height - from.Height, SWP_NOZORDER | SWP_NOACTIVATE | SWP_ASYNCWINDOWPOS);
        }

        public static List<IntPtr> TopLevelWindows()
        {
            var windows = new List<IntPtr>();
            EnumWindows(delegate(IntPtr window, IntPtr parameter) { windows.Add(window); return true; }, IntPtr.Zero);
            return windows;
        }

        public static bool IsResizable(IntPtr window)
        {
            return (GetWindowLong(window, GWL_STYLE) & WS_THICKFRAME) != 0;
        }

        /// <summary>
        /// true for the regular window of a program on the primary screen. Excludes menus, system windows,
        /// full-screen apps and maximized windows, which Windows places by itself.
        /// </summary>
        public static bool IsProgramOnPrimaryScreen(IntPtr window)
        {
            if (!IsWindowVisible(window) || IsIconic(window) || IsZoomed(window)) return false;

            int style = GetWindowLong(window, GWL_STYLE);
            if ((style & WS_CAPTION) != WS_CAPTION && (style & WS_THICKFRAME) == 0) return false;
            if ((GetWindowLong(window, GWL_EXSTYLE) & (WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE)) != 0) return false;

            int cloaked;
            if (DwmGetWindowAttribute(window, DWMWA_CLOAKED, out cloaked, sizeof(int)) == 0 && cloaked != 0) return false;

            IntPtr primary = MonitorFromPoint(new POINT(), MONITOR_DEFAULTTOPRIMARY);
            if (MonitorFromWindow(window, MONITOR_DEFAULTTONEAREST) != primary) return false;

            return !ShellClasses.Contains(ClassOf(window))
                && !FrameOf(window).Contains(System.Windows.Forms.Screen.PrimaryScreen.Bounds);
        }

        /// <summary>true if a game, a movie or a presentation fills the given screen.</summary>
        public static bool IsFullscreenAppOn(Rectangle screen)
        {
            IntPtr window = GetForegroundWindow();
            RECT rect;
            if (window == IntPtr.Zero || !GetWindowRect(window, out rect)) return false;
            if (!rect.ToRectangle().Contains(screen)) return false;

            // A regular maximized window can cover the screen when the taskbar hides automatically.
            bool hasCaption = (GetWindowLong(window, GWL_STYLE) & WS_CAPTION) == WS_CAPTION;
            if (hasCaption && IsZoomed(window)) return false;

            return !ShellClasses.Contains(ClassOf(window));
        }

        static string ClassOf(IntPtr window)
        {
            var name = new StringBuilder(64);
            GetClassName(window, name, name.Capacity);
            return name.ToString();
        }
    }
}
