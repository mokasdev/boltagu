using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

namespace Boltagu.Life
{
    /// 창을 물리 픽셀로 놓고 모니터를 알아보는 데 쓰는 Windows 함수들.
    static class Desktop
    {
        public const int MouseActivateMessage = 0x0021;
        public const int NoActivate = 3;

        const int ExStyle = -20;
        const int ExTopmost = 0x00000008;
        const int ExTransparent = 0x00000020;
        const int ExToolWindow = 0x00000080;
        const int ExNoActivate = 0x08000000;

        const uint NoSize = 0x0001;
        const uint NoMove = 0x0002;
        const uint NoZOrder = 0x0004;
        const uint NoActivation = 0x0010;
        const uint NoOwnerZOrder = 0x0200;

        const uint NearestMonitor = 2;
        const uint Above = 3;
        static readonly IntPtr Topmost = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        struct Spot
        {
            public int X, Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Box
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MonitorFacts
        {
            public int Length;
            public Box Whole;
            public Box Work;
            public uint Flags;
        }

        [DllImport("user32.dll")]
        static extern bool GetCursorPos(out Spot p);

        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromPoint(Spot p, uint fallback);

        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
        static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorFacts facts);

        [DllImport("shcore.dll")]
        static extern int GetDpiForMonitor(IntPtr monitor, int kind, out uint x, out uint y);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr window, out Box box);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        static extern int SetWindowLong(IntPtr window, int index, int value);

        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr window, uint relation);

        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int key);
        public static bool LeftDown => GetAsyncKeyState(1) < 0;
        public static bool OtherDown => GetAsyncKeyState(2) < 0 || GetAsyncKeyState(4) < 0;

        [DllImport("user32.dll")]
        static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")]
        static extern bool IsZoomed(IntPtr window);
        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(Spot point);
        [DllImport("user32.dll")]
        static extern IntPtr GetAncestor(IntPtr window, uint flags);
        [DllImport("dwmapi.dll")]
        static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out Box bounds, int length);

        static IntPtr Under(Point point) => GetAncestor(WindowFromPoint(new Spot { X = ToInt(point.X), Y = ToInt(point.Y) }), 2);

        public static IntPtr PerchAt(Point point, double size, IntPtr pet)
        {
            var window = Under(point + new Vector(0, 0.2 * size));
            if (window == pet || !Perch(window, out var bounds) || Math.Abs(bounds.Top - point.Y) > size * 0.18)
                return IntPtr.Zero;
            return window;
        }

        public static bool Perch(IntPtr window, out Rect bounds)
        {
            bounds = Rect.Empty;
            if (window == IntPtr.Zero || !IsWindowVisible(window) || IsIconic(window) || IsZoomed(window)
                || (GetWindowLong(window, -16) & 0x00C00000) == 0) return false;
            if (DwmGetWindowAttribute(window, 9, out var r, Marshal.SizeOf(typeof(Box))) != 0 &&
                !GetWindowRect(window, out r)) return false;
            if (r.Right <= r.Left || r.Bottom <= r.Top) return false;
            bounds = new Rect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
            return Under(new Point(r.Left + bounds.Width / 2, r.Top + 26)) == window;
        }

        [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr window, StringBuilder name, int capacity);

        public static Point Cursor()
        {
            return GetCursorPos(out var p) ? new Point(p.X, p.Y) : new Point(double.NaN, double.NaN);
        }

        /// 그 점이 있는 모니터의 작업 영역과 확대 비율. 어느 모니터도 아니면 가장 가까운 곳.
        public static bool WorkArea(Point at, out Rect area, out double scale)
        {
            area = Rect.Empty;
            scale = 1;
            var spot = new Spot { X = ToInt(at.X), Y = ToInt(at.Y) };
            var monitor = MonitorFromPoint(spot, NearestMonitor);
            var facts = new MonitorFacts { Length = Marshal.SizeOf(typeof(MonitorFacts)) };
            if (!GetMonitorInfo(monitor, ref facts)) return false;
            var work = facts.Work;
            if (work.Right <= work.Left || work.Bottom <= work.Top) return false;
            area = new Rect(work.Left, work.Top, work.Right - work.Left, work.Bottom - work.Top);
            if (GetDpiForMonitor(monitor, 0, out var dpi, out _) == 0) scale = dpi / 96.0;
            return true;
        }

        public static void StayInBackground(IntPtr window)
        {
            var style = GetWindowLong(window, ExStyle);
            SetWindowLong(window, ExStyle, style | ExToolWindow | ExNoActivate | ExTransparent);
        }

        /// 마우스를 뒤에 있는 창으로 흘려보낼지 정한다.
        public static void LetMouseThrough(IntPtr window, bool through)
        {
            var style = GetWindowLong(window, ExStyle);
            var wanted = through ? style | ExTransparent : style & ~ExTransparent;
            if (wanted != style) SetWindowLong(window, ExStyle, wanted);
        }

        public static void Place(IntPtr window, int x, int y, int width, int height)
        {
            // 배율이 다른 모니터로 넘어가면 WPF가 창 크기를 한 번 바꾸므로, 어긋났으면 다시 놓는다.
            for (var attempt = 0; attempt < 2; attempt++)
            {
                if (GetWindowRect(window, out var now)
                    && now.Left == x
                    && now.Top == y
                    && now.Right - now.Left == width
                    && now.Bottom - now.Top == height) return;
                SetWindowPos(window, IntPtr.Zero, x, y, width, height, NoZOrder | NoActivation | NoOwnerZOrder);
            }
        }

        /// 작업표시줄에 가려졌을 때만 그 바로 위로 올라간다. 메뉴처럼 더 위에 있는 창은 덮지 않는다.
        public static void RiseAboveTaskbar(IntPtr window)
        {
            const uint keep = NoSize | NoMove | NoActivation | NoOwnerZOrder;
            if ((GetWindowLong(window, ExStyle) & ExTopmost) == 0)
            {
                SetWindowPos(window, Topmost, 0, 0, 0, 0, keep);
                return;
            }

            var name = new StringBuilder(64);
            var above = GetWindow(window, Above);
            // 훑는 동안 순서가 바뀌면 같은 창을 맴돌 수 있어서 횟수를 정해 둔다.
            for (var i = 0; i < 500 && above != IntPtr.Zero; i++)
            {
                var next = GetWindow(above, Above);
                name.Clear();
                GetClassName(above, name, name.Capacity);
                var kind = name.ToString();
                if (kind == "Shell_TrayWnd" || kind == "Shell_SecondaryTrayWnd")
                {
                    SetWindowPos(window, next == IntPtr.Zero ? Topmost : next, 0, 0, 0, 0, keep);
                }
                above = next;
            }
        }

        static int ToInt(double v) => (int)Ease.Clamp(Math.Round(v), -1e9, 1e9);
    }
}
