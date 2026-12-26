using System;
using System.Windows;

namespace Boltagu.Life
{
    static class Ease
    {
        public static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        public static bool Finite(Point p) => Finite(p.X) && Finite(p.Y);

        public static double Clamp(double v, double low, double high) => Math.Max(low, Math.Min(high, v));

        public static double Unit(double v) => double.IsNaN(v) ? 0 : Clamp(v, 0, 1);

        /// 남은 거리에 비례해 다가간다. 프레임 간격이 달라도 같은 시간에 같은 곳에 닿는다.
        public static double Toward(double v, double target, double rate, double dt) =>
            target + (v - target) * Math.Exp(-rate * dt);

        public static Vector Toward(Vector v, Vector target, double rate, double dt) =>
            new Vector(Toward(v.X, target.X, rate, dt), Toward(v.Y, target.Y, rate, dt));

        /// 한 번에 most보다 많이 움직이지 않는다.
        public static double Approach(double v, double target, double most) =>
            v + Clamp(target - v, -most, most);

        public static double Smooth(double t) => t * t * (3 - 2 * t);
    }

    /// 살짝 지나쳤다가 제자리를 찾는 값.
    sealed class Spring
    {
        readonly double low;
        readonly double high;

        public double Value;
        public double Velocity;

        public Spring(double low, double high)
        {
            this.low = low;
            this.high = high;
        }

        public bool Moving => Math.Abs(Velocity) > 0.01;

        public void Move(double target, double stiffness, double damping, double dt)
        {
            var pull = (target - Value) * stiffness * stiffness;
            var drag = Velocity * 2 * damping * stiffness;
            Velocity += (pull - drag) * dt;
            var next = Value + Velocity * dt;
            Value = Ease.Clamp(next, low, high);
            if (Value != next) Velocity = 0;
        }
    }
}
