using System;
using System.Threading;

namespace Boltagu.Sense
{
    /// 재생 장치 하나의 출력 크기.
    interface IPeakSource : IDisposable
    {
        /// 0~1. 장치가 사라졌으면 음수.
        float Peak();
        /// 아직 이것이 기본 재생 장치인가.
        bool IsDefault();
    }

    /// 튀는 크기를 부드럽게 잇는다. 커질 때는 빠르고 작아질 때는 느리다.
    sealed class LoudnessSmoother
    {
        const double RiseSeconds = 0.05;
        const double FallSeconds = 0.25;
        const double Silence = 0.001;

        public double Value { get; private set; }

        public double Next(double target, double seconds)
        {
            target = double.IsNaN(target) ? 0 : Math.Max(0, Math.Min(1, target));
            var pace = target > Value ? RiseSeconds : FallSeconds;
            Value += (target - Value) * (1 - Math.Exp(-Math.Max(0, seconds) / pace));
            if (target < Silence && Value < Silence) Value = 0;
            return Value;
        }

        public void Reset()
        {
            Value = 0;
        }
    }

    /// 기본 재생 장치의 출력 크기를 따로 도는 스레드에서 읽는다. 오디오 드라이버가 멈춰도 여기서만 멈춘다.
    sealed class LoudnessMeter : IDisposable
    {
        public const int StaleMs = 500;
        const int PollMs = 33;
        const int DeviceCheckMs = 1000;

        readonly Func<IPeakSource?> open;
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly object gate = new object();
        /// 많아야 하나. 멈춘 드라이버에 붙들려 있으면 새로 만들지 않고 풀려나기를 기다린다.
        Thread? thread;
        volatile bool wanted;
        volatile float peak;
        volatile int readAt = Environment.TickCount;

        public LoudnessMeter() : this(DefaultSpeaker.Open)
        {
        }

        internal LoudnessMeter(Func<IPeakSource?> open)
        {
            this.open = open;
        }

        public bool Listening => wanted;

        /// 마지막으로 읽은 크기. 꺼져 있거나, 드라이버가 멈춰 소식이 끊기면 0.
        public double Peak => !wanted || unchecked(Environment.TickCount - readAt) > StaleMs ? 0 : peak;

        /// 끄면 스레드도 끝난다.
        public void Listen(bool on)
        {
            lock (gate)
            {
                if (on == wanted) return;
                wanted = on;
                if (!on)
                {
                    wake.Set();
                    return;
                }
                if (thread != null) return;
                thread = new Thread(Run) { Name = "Boltagu loudness", IsBackground = true };
                thread.SetApartmentState(ApartmentState.MTA);
                thread.Start();
            }
        }

        void Run()
        {
            while (true)
            {
                while (wanted)
                {
                    using (var source = open())
                    {
                        if (source != null) Follow(source);
                    }
                    Publish(0);
                    // 장치가 없거나 막 사라졌다. 돌아올 때까지 드문드문 찾는다.
                    if (wanted) wake.WaitOne(DeviceCheckMs / 2);
                }
                lock (gate)
                {
                    // 끝내려는 사이에 다시 켰으면 이어서 한다.
                    if (wanted) continue;
                    thread = null;
                    return;
                }
            }
        }

        void Follow(IPeakSource source)
        {
            var checkedAt = Environment.TickCount;
            while (wanted)
            {
                var value = source.Peak();
                if (value < 0) return;
                Publish(value);
                if (unchecked(Environment.TickCount - checkedAt) >= DeviceCheckMs)
                {
                    if (!source.IsDefault()) return;
                    checkedAt = Environment.TickCount;
                }
                wake.WaitOne(PollMs);
            }
        }

        void Publish(float value)
        {
            peak = value;
            readAt = Environment.TickCount;
        }

        public void Dispose()
        {
            Thread? last;
            lock (gate)
            {
                last = thread;
            }
            Listen(false);
            // 드라이버가 멈춰 있으면 배경 스레드로 남겨 두고 나간다.
            last?.Join(300);
        }
    }
}
