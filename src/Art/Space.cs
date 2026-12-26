using System;

namespace Boltagu.Art
{
    /// 3D 좌표. x는 오른쪽, y는 위, z는 보는 사람 쪽이다.
    readonly struct V3
    {
        public readonly double X, Y, Z;

        public V3(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public double Length => Math.Sqrt(Dot(this, this));

        public static V3 operator +(V3 a, V3 b) => new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static V3 operator *(V3 a, double k) => new V3(a.X * k, a.Y * k, a.Z * k);

        public static double Dot(V3 a, V3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static V3 Cross(V3 a, V3 b) => new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        public V3 Unit => this * (1 / Math.Max(Length, 1e-6));

        public static V3 Mix(V3 a, V3 b, double t) => a + (b - a) * t;

        /// 양쪽에 하나씩 있는 부위의 자리. side는 -1이 왼쪽, 1이 오른쪽이다.
        public V3 On(int side) => new V3(X * side, Y, Z);
    }

    /// 회전. 세 축이 어디로 가는지를 담는다.
    readonly struct Axes
    {
        public readonly V3 X, Y, Z;

        public Axes(V3 x, V3 y, V3 z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        /// 앞을 보고 선 것을 기울이고(roll), 숙이고(pitch), 오른쪽으로 돌린다(yaw).
        public static Axes Turn(double yaw, double pitch, double roll)
        {
            double cy = Math.Cos(yaw), sy = Math.Sin(yaw);
            double cp = Math.Cos(pitch), sp = Math.Sin(pitch);
            double cr = Math.Cos(roll), sr = Math.Sin(roll);
            var around = new Axes(new V3(cy, 0, -sy), new V3(0, 1, 0), new V3(sy, 0, cy));
            var nod = new Axes(new V3(1, 0, 0), new V3(0, cp, sp), new V3(0, -sp, cp));
            var lean = new Axes(new V3(cr, sr, 0), new V3(-sr, cr, 0), new V3(0, 0, 1));
            return around * nod * lean;
        }

        /// axis를 축으로 angle만큼 돈다. axis의 길이는 1이다.
        public static Axes Around(V3 axis, double angle)
        {
            double c = Math.Cos(angle), s = Math.Sin(angle);
            V3 Spin(V3 p) => p * c + V3.Cross(axis, p) * s + axis * (V3.Dot(axis, p) * (1 - c));
            return new Axes(Spin(new V3(1, 0, 0)), Spin(new V3(0, 1, 0)), Spin(new V3(0, 0, 1)));
        }

        public static V3 operator *(Axes a, V3 p) => a.X * p.X + a.Y * p.Y + a.Z * p.Z;

        public static Axes operator *(Axes a, Axes b) => new Axes(a * b.X, a * b.Y, a * b.Z);
    }

    static class Curve
    {
        public static double Unit(double x) => x < 0 ? 0 : x > 1 ? 1 : x;

        public static double Clamp(double x, double low, double high) => x < low ? low : x > high ? high : x;

        public static double Mix(double a, double b, double t) => a + (b - a) * t;

        /// from에서 to까지 0에서 1로 부드럽게 오른다.
        public static double Rise(double x, double from, double to)
        {
            var t = Unit((x - from) / (to - from));
            return t * t * (3 - 2 * t);
        }

        /// rise 동안 올라 있다가 fall부터 내려오는 언덕.
        public static double Hill(double x, double from, double top, double leave, double to) => Rise(x, from, top) * (1 - Rise(x, leave, to));

        public static double Wave(double t, double perSecond, double shift = 0) => Math.Sin((t * perSecond + shift) * 2 * Math.PI);
    }
}
