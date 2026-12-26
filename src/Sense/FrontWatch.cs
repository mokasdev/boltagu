using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Collections.Generic;

namespace Boltagu.Sense
{
    /// 앞에 있는 창에 대해 알아낸 것.
    struct WindowFacts
    {
        public string ClassName;
        public Native.RECT Window;
        public Native.RECT Monitor;
        public bool Visible;
        public bool Minimized;
        public bool Maximized;
        /// 제목 줄이나 크기 조절 테두리가 있다.
        public bool Framed;
        /// 우리 앱의 창이다.
        public bool Own;
    }

    static class FullScreenRule
    {
        const int Direct3DFullScreen = 3;
        const int PresentationMode = 4;

        /// 화면을 다 덮지만 전체 화면 프로그램은 아닌 Windows 자신의 창.
        static readonly string[] shell =
        {
            "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow",
            "XamlExplorerHostIslandWindow", "MultitaskingViewFrame", "ForegroundStaging",
        };

        public static bool IsAway(WindowFacts facts, int userState)
        {
            if (facts.Own || !facts.Visible || facts.Minimized) return false;
            if (Array.IndexOf(shell, facts.ClassName) >= 0) return false;
            if (userState == Direct3DFullScreen || userState == PresentationMode) return true;
            // 작업표시줄이 없는 모니터에서는 최대화한 창도 화면을 다 덮는다.
            if (facts.Maximized && facts.Framed) return false;
            return facts.Window.Left <= facts.Monitor.Left
                && facts.Window.Top <= facts.Monitor.Top
                && facts.Window.Right >= facts.Monitor.Right
                && facts.Window.Bottom >= facts.Monitor.Bottom;
        }
    }

    /// 앞에 있는 창을 따로 살핀다. 멈춘 프로그램에 물어보느라 펫까지 멈추지 않게 UI 스레드 밖에서 한다.
    sealed class FrontWatch : IDisposable
    {
        public sealed class Snapshot
        {
            public IntPtr Window;
            /// 우리보다 높은 권한의 창이라 마우스 입력이 우리에게 오지 않는다.
            public bool Higher = true;
            public bool Away;
            public string? Program;
            public uint Process;
        }

        const int PollMs = 300;

        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly Thread thread;
        readonly int ownLevel;
        volatile bool stopped;
        volatile Snapshot latest = new Snapshot();

        public FrontWatch()
        {
            ownLevel = TokenLevel(Native.GetCurrentProcess());
            thread = new Thread(Run) { Name = "Boltagu front window", IsBackground = true };
            thread.Start();
        }

        public Snapshot Latest => latest;

        /// 앞 창이 바뀐 것을 알아챘으니 기다리지 말고 다시 보라는 뜻.
        public void Poke()
        {
            wake.Set();
        }

        void Run()
        {
            while (!stopped)
            {
                latest = Look(latest);
                wake.WaitOne(PollMs);
            }
        }

        Snapshot Look(Snapshot before)
        {
            var window = Native.GetForegroundWindow();
            if (window == IntPtr.Zero)
            {
                // 창을 바꾸는 사이에는 잠깐 앞 창이 없다. 그때마다 펫이 나왔다 숨지 않게 한다.
                return new Snapshot { Away = before.Away, Program = before.Program };
            }
            Native.GetWindowThreadProcessId(window, out var process);
            return new Snapshot
            {
                Window = window,
                Process = process,
                Program = process == before.Process || process == Native.GetCurrentProcessId() ? before.Program : Name(process),
                Higher = window == before.Window ? before.Higher : IsHigher(process),
                Away = IsAway(window, process),
            };
        }

        static readonly HashSet<string> Editing = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Photoshop", "Illustrator", "AfterFX", "Adobe Premiere Pro", "Lightroom", "InDesign", "Figma",
            "CLIPStudioPaint", "krita", "gimp-2.10", "gimp-3.0", "inkscape", "Photo", "Designer", "Affinity",
            "blender", "maya", "3dsmax", "ZBrush", "Cinema 4D", "Unity", "UnrealEditor", "Resolve",
            "CapCut", "obs64", "acad", "SketchUp", "Fusion360", "FL64", "mspaint", "PaintDotNet"
        };

        internal static bool Focus(string? program, string[] custom)
        {
            if (string.IsNullOrEmpty(program)) return false;
            return Editing.Contains(program!) || program!.StartsWith("Ableton Live ", StringComparison.OrdinalIgnoreCase)
                || program.StartsWith("vegas", StringComparison.OrdinalIgnoreCase)
                || Array.Exists(custom, name => string.Equals(program, name, StringComparison.OrdinalIgnoreCase));
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder name, ref int size);

        static string? Name(uint process)
        {
            var handle = Native.OpenProcess(0x1000, false, process);
            if (handle == IntPtr.Zero) return null;
            try
            {
                var size = 1024;
                var name = new StringBuilder(size);
                return QueryFullProcessImageName(handle, 0, name, ref size)
                    ? System.IO.Path.GetFileNameWithoutExtension(name.ToString()) : null;
            }
            finally { Native.CloseHandle(handle); }
        }

        static bool IsAway(IntPtr window, uint process)
        {
            var name = new StringBuilder(256);
            Native.GetClassNameW(window, name, name.Capacity);
            var monitor = new Native.MONITORINFO { Size = (uint)Marshal.SizeOf(typeof(Native.MONITORINFO)) };
            const uint nearest = 2;
            if (!Native.GetMonitorInfoW(Native.MonitorFromWindow(window, nearest), ref monitor)) return false;
            if (!Native.GetWindowRect(window, out var rect)) return false;
            var style = unchecked((uint)Native.GetWindowLongW(window, Native.GWL_STYLE));
            var facts = new WindowFacts
            {
                ClassName = name.ToString(),
                Window = rect,
                Monitor = monitor.Monitor,
                Visible = Native.IsWindowVisible(window),
                Minimized = Native.IsIconic(window),
                Maximized = Native.IsZoomed(window),
                Framed = (style & Native.WS_CAPTION) == Native.WS_CAPTION || (style & Native.WS_THICKFRAME) != 0,
                Own = process == Native.GetCurrentProcessId(),
            };
            if (Native.SHQueryUserNotificationState(out var state) != 0) state = 0;
            return FullScreenRule.IsAway(facts, state);
        }

        /// 알아낼 수 없으면 높다고 본다. 마우스를 타이핑으로 잘못 세는 것보다 안 세는 편이 낫다.
        bool IsHigher(uint process)
        {
            const uint queryLimited = 0x1000;
            var handle = Native.OpenProcess(queryLimited, false, process);
            if (handle == IntPtr.Zero) return true;
            try
            {
                var level = TokenLevel(handle);
                return level < 0 || level > ownLevel;
            }
            finally
            {
                Native.CloseHandle(handle);
            }
        }

        /// 프로세스의 무결성 수준. 모르면 -1.
        static int TokenLevel(IntPtr process)
        {
            const uint query = 0x0008;
            const int integrityLevel = 25;
            if (!Native.OpenProcessToken(process, query, out var token)) return -1;
            const int size = 256;
            var buffer = Marshal.AllocHGlobal(size);
            try
            {
                if (!Native.GetTokenInformation(token, integrityLevel, buffer, size, out _)) return -1;
                var sid = Marshal.ReadIntPtr(buffer);
                var count = Marshal.ReadByte(Native.GetSidSubAuthorityCount(sid));
                return Marshal.ReadInt32(Native.GetSidSubAuthority(sid, (uint)count - 1));
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
                Native.CloseHandle(token);
            }
        }

        public void Dispose()
        {
            stopped = true;
            wake.Set();
            thread.Join(300);
        }
    }
}
