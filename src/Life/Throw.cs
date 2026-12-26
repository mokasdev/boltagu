using System;
using System.Collections.Generic;
using System.Windows;

namespace Boltagu.Life
{
    /// 들고 움직이는 손짓에서 던지는 빠르기와 흔든 정도를 알아낸다.
    sealed class Throw
    {
        /// 던지기는 놓기 직전의 이만큼으로 정한다. 멈췄다 놓으면 떨어지고, 한 프레임에 휙 던져도 놓치지 않는다.
        const double Window = 0.06;
        /// 화면을 건너뛴 커서가 터무니없는 빠르기로 읽히지 않게 한다. 키의 배수.
        const double Fastest = 60;

        /// 이보다 빠르게(초당 키의 배수) 오가야 흔든 것이다.
        const double Hard = 7;
        const int Shakes = 5;
        const double ShakePause = 0.45;

        struct Sample
        {
            public double Time;
            public Vector Moved;
        }

        readonly Queue<Sample> recent = new Queue<Sample>();
        Point last;
        double span;
        Vector sum;
        int way;
        int shakes;
        double sinceShake;

        /// 마지막 프레임의 빠르기, 초당 물리 픽셀.
        public Vector Speed { get; private set; }

        /// 놓는 순간의 빠르기.
        public Vector Fling => span > 0 ? sum / span : new Vector();

        /// 들고 있는 동안 세게 흔들렸다.
        public bool Shaken { get; private set; }

        /// 아직 시간이 정해지지 않은 움직임이 남아 있다.
        public bool Pending { get; private set; }

        public void Begin(Point at)
        {
            recent.Clear();
            last = at;
            span = 0;
            sum = new Vector();
            Speed = new Vector();
            way = 0;
            shakes = 0;
            sinceShake = 0;
            Shaken = false;
            Pending = false;
        }

        public void Move(Point to, double size, double dt)
        {
            var moved = to - last;
            Pending = dt <= 0 && moved.LengthSquared > 0;
            if (dt <= 0) return;
            last = to;
            var most = Fastest * size * dt;
            moved.X = Ease.Clamp(moved.X, -most, most);
            moved.Y = Ease.Clamp(moved.Y, -most, most);
            Speed = moved / dt;

            recent.Enqueue(new Sample { Time = dt, Moved = moved });
            span += dt;
            sum += moved;
            while (span - recent.Peek().Time >= Window)
            {
                var old = recent.Dequeue();
                span -= old.Time;
                sum -= old.Moved;
            }
            CountShakes(size, dt);
        }

        void CountShakes(double size, double dt)
        {
            sinceShake += dt;
            if (sinceShake > ShakePause) shakes = 0;
            // 세로로 흔들어도 어지럽다.
            var fling = Fling / size;
            var main = Math.Abs(fling.X) > Math.Abs(fling.Y) ? fling.X : fling.Y;
            if (Math.Abs(main) < Hard) return;
            var now = Math.Sign(main);
            if (now == way) return;
            way = now;
            shakes++;
            sinceShake = 0;
            Shaken |= shakes >= Shakes;
        }
    }
}
