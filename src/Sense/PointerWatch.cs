using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Text;
using System.Windows;

namespace Boltagu.Sense
{
    /// 마우스, 터치패드, 펜, 터치가 쓰인 시각만 받는다. 키보드는 등록하지 않으므로 어떤 키인지 이 앱에 오지 않는다.
    sealed class PointerWatch : IDisposable
    {
        const ushort Desktop = 0x01;
        const ushort Mouse = 0x02;
        const ushort Digitizer = 0x0D;
        const ushort Pen = 0x02;
        const ushort Touch = 0x04;
        const ushort Touchpad = 0x05;

        readonly Action<uint> used;
        readonly MessageThread thread;
        object? called;
        int penAt = unchecked(Environment.TickCount - 5000);
        IntPtr lastDevice;
        bool isPen;
        readonly byte[] raw = new byte[128];
        public bool PenActive => unchecked((uint)(Environment.TickCount - Volatile.Read(ref penAt))) < 4000;
        public Point? TakeCall() => (Point?)Interlocked.Exchange(ref called, null);

        [DllImport("user32.dll")]
        static extern uint GetRawInputData(IntPtr input, uint command, [Out] byte[] bytes, ref uint size, uint header);
        [DllImport("user32.dll")]
        static extern uint GetRawInputDeviceInfoW(IntPtr device, uint command, [In, Out] uint[] data, ref uint size);
        [DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(Native.POINT p);
        [DllImport("user32.dll")]
        static extern IntPtr GetAncestor(IntPtr window, uint kind);
        [DllImport("oleacc.dll")]
        static extern int AccessibleObjectFromPoint(Native.POINT point, out Accessibility.IAccessible obj,
            [MarshalAs(UnmanagedType.Struct)] out object child);

        static string ClassOf(IntPtr window)
        {
            var name = new StringBuilder(96);
            Native.GetClassNameW(window, name, name.Capacity);
            return name.ToString();
        }

        static bool EmptyDesktop(Native.POINT at)
        {
            var window = WindowFromPoint(at);
            var root = ClassOf(GetAncestor(window, 2));
            if (root != "WorkerW" && root != "Progman") return false;
            var name = ClassOf(window);
            if (name != "SysListView32") return name == "SHELLDLL_DefView" || name == root;
            try
            {
                if (AccessibleObjectFromPoint(at, out var obj, out var child) != 0 || obj == null) return false;
                try
                {
                    return child is int id && id == 0 && obj.get_accRole(0) is int role && role == 0x21;
                }
                finally { if (Marshal.IsComObject(obj)) Marshal.ReleaseComObject(obj); }
            }
            catch (COMException) { return false; }
        }

        /// 마우스 소식을 받을 수 있다. 아니면 타이핑을 짐작할 근거가 없다.
        public bool Working { get; private set; }

        public PointerWatch(Action<uint> used)
        {
            this.used = used;
            thread = new MessageThread("Boltagu pointer", Start, Received, Stop);
        }

        void Start(IntPtr window)
        {
            Working = Register(Desktop, Mouse, Native.RIDEV_INPUTSINK, window);
            Register(Digitizer, Pen, Native.RIDEV_INPUTSINK, window);
            Register(Digitizer, Touch, Native.RIDEV_INPUTSINK, window);
            Register(Digitizer, Touchpad, Native.RIDEV_INPUTSINK, window);
        }

        void Received(Native.MSG message)
        {
            if (message.Message != Native.WM_INPUT) return;
            used(message.Time);
            var header = 8 + 2 * IntPtr.Size;
            uint length = (uint)raw.Length;
            var read = GetRawInputData(message.LParam, 0x10000003, raw, ref length, (uint)header);
            if (read == uint.MaxValue || read < header + 8) return;
            var type = BitConverter.ToUInt32(raw, 0);
            if (type == 0 && (BitConverter.ToUInt16(raw, header + 4) & 4) != 0 && EmptyDesktop(message.Point))
                Interlocked.Exchange(ref called, new Point(message.Point.X, message.Point.Y));
            if (type != 2) return;
            var device = IntPtr.Size == 8 ? new IntPtr(BitConverter.ToInt64(raw, 8)) : new IntPtr(BitConverter.ToInt32(raw, 8));
            if (device != lastDevice)
            {
                lastDevice = device;
                uint size = 32;
                var info = new uint[8];
                info[0] = size;
                isPen = GetRawInputDeviceInfoW(device, 0x2000000b, info, ref size) != uint.MaxValue
                    && info[5] == ((uint)Pen << 16 | Digitizer);
            }
            if (isPen) Volatile.Write(ref penAt, Environment.TickCount);
        }

        static void Stop(IntPtr window)
        {
            Register(Desktop, Mouse, Native.RIDEV_REMOVE, IntPtr.Zero);
            Register(Digitizer, Pen, Native.RIDEV_REMOVE, IntPtr.Zero);
            Register(Digitizer, Touch, Native.RIDEV_REMOVE, IntPtr.Zero);
            Register(Digitizer, Touchpad, Native.RIDEV_REMOVE, IntPtr.Zero);
        }

        static bool Register(ushort page, ushort usage, uint flags, IntPtr window)
        {
            var device = new Native.RAWINPUTDEVICE { UsagePage = page, Usage = usage, Flags = flags, Target = window };
            return Native.RegisterRawInputDevices(new[] { device }, 1, (uint)Marshal.SizeOf(device));
        }

        public void Dispose()
        {
            thread.Dispose();
        }
    }
}
