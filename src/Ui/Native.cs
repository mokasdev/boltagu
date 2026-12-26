using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

namespace Boltagu.Ui
{
    /// 모니터 하나의 작업 영역(물리 픽셀)과 확대 비율.
    internal struct Screen
    {
        public Rect Work;
        public double Scale;

        public static Screen At(Point point)
        {
            var monitor = Native.MonitorFromPoint(new Native.POINT { X = (int)point.X, Y = (int)point.Y }, Native.Nearest);
            var info = new Native.MONITORINFO { Size = Marshal.SizeOf(typeof(Native.MONITORINFO)) };
            if (!Native.GetMonitorInfo(monitor, ref info)) throw new System.ComponentModel.Win32Exception();
            var known = Native.GetDpiForMonitor(monitor, 0, out var dpi, out _) == 0;
            return new Screen { Work = info.Work.ToRect(), Scale = known ? dpi / 96.0 : 1 };
        }

        public static Screen Primary => At(new Point(0, 0));

        public static Point Cursor
        {
            get
            {
                Native.GetCursorPos(out var p);
                return new Point(p.X, p.Y);
            }
        }
    }

    internal static class Native
    {
        public const uint Nearest = 2;
        public const int ToolWindow = 0x80, NoActivate = 0x08000000;
        const int ExStyle = -20;
        const uint NoSize = 1, NoZOrder = 4, NoActivation = 0x10;
        const uint Next = 2;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X, Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left, Top, Right, Bottom;
            public Rect ToRect() => new Rect(Left, Top, Math.Max(0, Right - Left), Math.Max(0, Bottom - Top));
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO
        {
            public int Size;
            public RECT Monitor;
            public RECT Work;
            public uint Flags;
        }

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromPoint(POINT point, uint flags);

        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

        [DllImport("shcore.dll")]
        public static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetCursorPos(out POINT point);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool GetWindowRect(IntPtr window, out RECT rect);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        static extern int SetWindowLong(IntPtr window, int index, int value);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool AllowSetForegroundWindow(int process);

        [DllImport("user32.dll")]
        static extern IntPtr GetTopWindow(IntPtr parent);

        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr window, uint relation);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsIconic(IntPtr window);

        [DllImport("user32.dll")]
        static extern int GetWindowTextLengthW(IntPtr window);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassNameW(IntPtr window, StringBuilder name, int size);

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

        [DllImport("dwmapi.dll")]
        static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        public static Rect Bounds(IntPtr window) => GetWindowRect(window, out var r) ? r.ToRect() : Rect.Empty;

        public static void AddStyle(IntPtr window, int style)
        {
            SetWindowLong(window, ExStyle, GetWindowLong(window, ExStyle) | style);
        }

        public static void Move(IntPtr window, Point to)
        {
            SetWindowPos(window, IntPtr.Zero, (int)to.X, (int)to.Y, 0, 0, NoSize | NoZOrder | NoActivation);
        }

        public static void Place(IntPtr window, Rect to)
        {
            SetWindowPos(window, IntPtr.Zero, (int)to.X, (int)to.Y, (int)to.Width, (int)to.Height, NoZOrder | NoActivation);
        }

        /// 제목 표시줄을 창 바탕과 같은 색으로 칠한다. Windows 10은 이 속성을 몰라 원래 색으로 남는다.
        public static void PaintCaption(IntPtr window, int back, int text)
        {
            const int caption = 35, captionText = 36;
            DwmSetWindowAttribute(window, caption, ref back, sizeof(int));
            DwmSetWindowAttribute(window, captionText, ref text, sizeof(int));
        }

        /// 사용자가 방금까지 쓰던 다른 프로그램의 창. 트레이를 눌렀다면 작업표시줄이 앞에 있으므로 그 뒤를 찾는다.
        public static IntPtr WindowInUse()
        {
            var front = GetForegroundWindow();
            if (IsUsersWindow(front)) return front;
            for (var w = GetTopWindow(IntPtr.Zero); w != IntPtr.Zero; w = GetWindow(w, Next))
            {
                if (IsUsersWindow(w)) return w;
            }
            return IntPtr.Zero;
        }

        static bool IsUsersWindow(IntPtr window)
        {
            const int cloakedAttribute = 14;
            if (window == IntPtr.Zero || !IsWindowVisible(window) || IsIconic(window)) return false;
            if (GetWindowTextLengthW(window) == 0) return false;
            if ((GetWindowLong(window, ExStyle) & (ToolWindow | NoActivate)) != 0) return false;
            GetWindowThreadProcessId(window, out var process);
            if (process == System.Diagnostics.Process.GetCurrentProcess().Id) return false;
            if (DwmGetWindowAttribute(window, cloakedAttribute, out var cloaked, sizeof(int)) == 0 && cloaked != 0) return false;
            var name = new StringBuilder(64);
            GetClassNameW(window, name, name.Capacity);
            return name.ToString() != "Shell_TrayWnd";
        }
    }
}
