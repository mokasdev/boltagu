using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

namespace Boltagu.Sense
{
    /// 타이핑, 소리, 전체 화면 여부를 Windows에 물어본다. UI 스레드에서 만들고 읽는다.
    /// 막힐 수 있는 질문은 모두 다른 스레드가 하고, 여기서는 마지막 답만 읽는다.
    public sealed class WindowsSenses : ISenses
    {
        readonly Settings settings;
        readonly Pouch pouch;
        readonly FrontWatch front = new FrontWatch();
        readonly LoudnessSmoother loudness = new LoudnessSmoother();
        readonly Stopwatch sinceRead = Stopwatch.StartNew();
        TypingGuess typing = new TypingGuess();
        PointerWatch? pointer;
        readonly LoudnessMeter meter = new LoudnessMeter();
        Point cursor;
        bool disposed;
        public string? LastProgram => front.Latest.Program;
        double quietLeft;

        public WindowsSenses(Settings settings, Pouch pouch)
        {
            this.settings = settings;
            this.pouch = pouch;
            settings.Changed += Adjust;
            Adjust();
        }

        /// 꺼 둔 감각은 듣는 척도 하지 않도록 스레드와 등록까지 없앤다.
        void Adjust()
        {
            var needPointer = settings.Typing || settings.ComeWhenCalled || settings.QuietWhenBusy;
            if (needPointer && pointer == null)
            {
                typing = new TypingGuess();
                pointer = new PointerWatch(typing.Pointer);
            }
            else if (!needPointer && pointer != null)
            {
                pointer.Dispose();
                pointer = null;
            }

            meter.Listen(settings.Music);
            if (!settings.Music) loudness.Reset();
        }

        public SenseFrame Read()
        {
            if (disposed) return new SenseFrame();
            var seconds = sinceRead.Elapsed.TotalSeconds;
            sinceRead.Restart();

            var input = new Native.LASTINPUTINFO { Size = (uint)Marshal.SizeOf(typeof(Native.LASTINPUTINFO)) };
            var known = Native.GetLastInputInfo(ref input);
            var now = unchecked((uint)Environment.TickCount);
            if (Native.GetCursorPos(out var point)) cursor = new Point(point.X, point.Y);

            var seen = front.Latest;
            var window = Native.GetForegroundWindow();
            if (seen.Window != window) front.Poke();
            var blind = seen.Window != window || seen.Higher;
            var focused = settings.QuietWhenBusy && (FrontWatch.Focus(seen.Program, settings.QuietApps) || pointer?.PenActive == true);
            quietLeft = focused ? 0.45 : quietLeft - seconds;
            var called = pointer?.TakeCall();

            return new SenseFrame
            {
                Typed = settings.Typing && known && pointer != null && pointer.Working ? typing.Observe(now, input.Time, blind) : 0,
                Copied = pouch.TakeNewCount(),
                Loudness = meter.Listening ? loudness.Next(meter.Peak, seconds) : 0,
                IdleSeconds = known ? Math.Max(0, unchecked((int)(now - input.Time))) / 1000.0 : 0,
                Cursor = cursor,
                Away = seen.Away,
                Scene = seen.Away ? Scene.FullScreen : quietLeft > 0 ? Scene.Focus : Scene.Normal,
                Called = settings.ComeWhenCalled ? called : null,
            };
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            settings.Changed -= Adjust;
            pointer?.Dispose();
            meter.Dispose();
            front.Dispose();
        }
    }
}
