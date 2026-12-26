using System;
using System.Diagnostics;
using System.Windows.Threading;

namespace Boltagu.Life
{
    /// 프레임을 부르는 박자. 얼마나 움직이는지에 따라 간격을 바꾼다.
    sealed class Pulse : IDisposable
    {
        readonly Action<double> frame;
        // 그리기가 밀려도 마우스 입력이 굶지 않도록 입력과 같은 순위로 부른다.
        readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Input);
        readonly Stopwatch watch = new Stopwatch();
        bool stopped;

        /// frame은 지난 프레임 뒤로 흐른 시간(초)을 받는다.
        public Pulse(Action<double> frame)
        {
            this.frame = frame;
            timer.Tick += OnTick;
        }

        public void Pace(int milliseconds)
        {
            if (stopped) return;
            // 간격을 다시 넣으면 처음부터 세므로, 같은 값이면 건드리지 않는다.
            if (timer.Interval.TotalMilliseconds != milliseconds) timer.Interval = TimeSpan.FromMilliseconds(milliseconds);
            if (timer.IsEnabled) return;
            watch.Start();
            timer.Start();
        }

        public void Dispose()
        {
            stopped = true;
            timer.Stop();
            timer.Tick -= OnTick;
        }

        void OnTick(object sender, EventArgs e)
        {
            var passed = watch.Elapsed.TotalSeconds;
            watch.Restart();
            frame(passed);
        }
    }
}