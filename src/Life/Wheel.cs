using System;

namespace Boltagu.Life
{
    /// 타이핑 빠르기를 쳇바퀴의 회전으로 바꾼다.
    sealed class Wheel
    {
        /// 한 번 누르면 누름과 뗌이 따로 세어지므로 초당 8타가 16번이다.
        const double FullRate = 16;
        const double Memory = 0.8;
        const double CoastFrom = 0.3;
        const double CoastEnd = 1.5;
        const double TopSpin = 10;
        const double AppearTime = 0.28;
        const double VanishTime = 0.4;

        /// 복사 한 번이나 실수로 누른 한 키에는 반응하지 않는다.
        const double CallCount = 7;
        const double CallLeak = 1.5;

        const double Fast = 0.7;
        const double SuddenAfter = 0.4;

        double rate;
        double count;
        double sinceTyped = double.MaxValue;
        double shown;
        bool called;
        bool fast;

        public double Speed { get; private set; }
        public double Angle { get; private set; }
        public double Shown => Ease.Smooth(shown);

        /// 다 나타나서 올라탈 수 있다.
        public bool Stands => shown >= 1;

        /// 달리고 싶을 만큼 타이핑이 이어지고 있다.
        public bool Called => called;

        /// 아직 타이핑 중이거나 돌던 바퀴가 멈추지 않았다.
        public bool Active => sinceTyped < CoastEnd || Speed > 0.03;

        public void Reset()
        {
            rate = count = shown = Speed = 0;
            called = fast = false;
            sinceTyped = double.MaxValue;
        }

        public void Press(int events)
        {
            if (events <= 0) return;
            rate = Math.Min(rate + events / Memory, FullRate * 1.5);
            count = Math.Min(count + events, CallCount);
            called |= count >= CallCount;
            fast = Speed > Fast;
            sinceTyped = 0;
        }

        /// 빠르게 달리던 중에 입력이 뚝 끊겼다. 한 번 멈출 때마다 한 번만 true다.
        public bool TakeSuddenStop()
        {
            if (!fast || sinceTyped < SuddenAfter) return false;
            fast = false;
            return true;
        }

        /// effort는 달리는 데 쓰는 힘. 볼에 넣는 동안에는 천천히, 바퀴 밖에서는 0이다.
        public void Turn(bool show, double effort, double dt)
        {
            rate = Ease.Toward(rate, 0, 1 / Memory, dt);
            count = Math.Max(0, count - CallLeak * dt);
            sinceTyped += dt;

            var coast = 1 - Ease.Unit((sinceTyped - CoastFrom) / (CoastEnd - CoastFrom));
            var target = Ease.Unit(rate / FullRate) * coast * effort;
            Speed = Ease.Unit(Ease.Toward(Speed, target, 7, dt));
            Angle += Speed * TopSpin * dt;
            if (!Active) called = false;

            var pace = show ? dt / AppearTime : -dt / VanishTime;
            shown = Ease.Unit(shown + pace);
        }
    }
}
