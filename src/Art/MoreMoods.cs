using System;
using static Boltagu.Art.Curve;

namespace Boltagu.Art
{
    /// 잔재미와 반응 동작의 자세. 자주 하는 것은 Moods에 있다.
    static partial class MoreMoods
    {
        /// 모든 동작은 오른쪽을 볼 때를 기준으로 적는다. 그때 L이 보는 사람 쪽이고, 왼쪽을 보면 통째로 뒤집는다.
        public static Pose At(PetView v, Mood mood, double t, double clock)
        {
            var p = Act(mood, t, clock, Unit(v.Cheeks));
            var right = Unit(0.5 + 2 * v.Facing);
            if (right >= 1) return p;
            return Pose.Mix(Mirror(p), p, right);
        }

        static Pose Act(Mood mood, double t, double clock, double full)
        {
            switch (mood)
            {
                case Mood.Yawn: return Yawn(t, clock, full);
                case Mood.Stretch: return Stretch(t, clock, full);
                case Mood.Scratch: return Scratch(t, clock, full);
                case Mood.Sniff: return Sniff(t, clock, full);
                case Mood.Sneeze: return Sneeze(t, clock, full);
                case Mood.Count: return Count(t, clock, full);
                case Mood.Flop: return Flop(t, clock, full);
                case Mood.Roll: return Roll(t, clock, full);
                case Mood.Trip: return Trip(t, clock, full);
                case Mood.Dance: return Dance(t, clock, full);
                case Mood.Wave: return Greet(t, clock, full);
                case Mood.Cheer: return Cheer(t, clock, full);
                case Mood.Dizzy: return Dizzy(t, clock, full);
                case Mood.Pant: return Pant(t, clock, full);
                default: return Sit(clock);
            }
        }

        static Pose Mirror(Pose p)
        {
            var m = Pose.Mix(p, p, 0);
            foreach (var j in new[] { J.X, J.Yaw, J.Roll, J.BodyRoll, J.HeadX, J.HeadYaw, J.HeadRoll, J.Tuft, J.SeedX, J.SeedRoll })
            {
                m[j] = -p[j];
            }
            Swap(m, p, J.EarL, J.EarR);
            Swap(m, p, J.CheekL, J.CheekR);
            Swap(m, p, J.LidL, J.LidR);
            Swap(m, p, J.FootLPitch, J.FootRPitch);
            SwapPoint(m, p, J.HandLX, J.HandRX);
            SwapPoint(m, p, J.FootLX, J.FootRX);
            return m;
        }

        static void Swap(Pose to, Pose from, J a, J b)
        {
            to[a] = from[b];
            to[b] = from[a];
        }

        static void SwapPoint(Pose to, Pose from, J a, J b)
        {
            var left = from.Point(a);
            var right = from.Point(b);
            to.Point(a, -right.X, right.Y, right.Z);
            to.Point(b, -left.X, left.Y, left.Z);
        }

        // ---- 함께 쓰는 것 ----

        /// 숨 쉬고 깜빡이며 앉은 자세.
        static Pose Sit(double clock, double breath = 1)
        {
            var p = Pose.Sitting();
            Breathe(p, clock, breath);
            p.Lids(Blink(clock));
            return p;
        }

        static void Breathe(Pose p, double clock, double amount)
        {
            var breath = Wave(clock, 0.55) * amount;
            p[J.Belly] += 0.014 * breath;
            p[J.HeadY] += 0.7 * breath;
            p[J.HandLY] += 0.7 * breath;
            p[J.HandRY] += 0.7 * breath;
        }

        static double Blink(double clock)
        {
            const double Every = 3.3;
            var t = clock - Every * Math.Floor(clock / Every);
            return 1 - Hill(t, 0, 0.07, 0.09, 0.18);
        }

        /// 시각과 값을 번갈아 적은 것을 부드럽게 잇는다.
        static double Keys(double t, params double[] at)
        {
            var value = at[1];
            for (int i = 2; i < at.Length; i += 2)
            {
                if (t <= at[i - 2]) break;
                value = Mix(at[i - 1], at[i + 1], Rise(t, at[i - 2], at[i]));
            }
            return value;
        }

        /// from에서 튕긴 뒤 잦아드는 떨림.
        static double Ring(double t, double from, double perSecond, double fade)
        {
            if (t <= from) return 0;
            return Math.Sin(2 * Math.PI * perSecond * (t - from)) * Math.Exp(-fade * (t - from));
        }

        /// 웃으며 감은 눈.
        static void Beam(Pose p, double amount)
        {
            p[J.LidL] *= 1 - amount;
            p[J.LidR] *= 1 - amount;
            p[J.LidBend] = Mix(p[J.LidBend], -0.8, amount);
            p[J.Smile] = Mix(p[J.Smile], 0.6, amount);
        }

        /// 눈을 질끈 감는다.
        static void Squeeze(Pose p, double amount)
        {
            p[J.LidL] *= 1 - amount;
            p[J.LidR] *= 1 - amount;
            p[J.LidBend] = Mix(p[J.LidBend], -0.25, amount);
        }

        static void Pull(Pose p, J point, double x, double y, double z, double amount)
        {
            p[point] = Mix(p[point], x, amount);
            p[point + 1] = Mix(p[point + 1], y, amount);
            p[point + 2] = Mix(p[point + 2], z, amount);
        }

        static void Pull(Pose p, J point, V3 to, double amount) => Pull(p, point, to.X, to.Y, to.Z, amount);

        static void PullHands(Pose p, double x, double y, double z, double amount)
        {
            Pull(p, J.HandLX, -x, y, z, amount);
            Pull(p, J.HandRX, x, y, z, amount);
        }

        static void PullFeet(Pose p, double x, double y, double z, double amount)
        {
            Pull(p, J.FootLX, -x, y, z, amount);
            Pull(p, J.FootRX, x, y, z, amount);
        }

        static void Ears(Pose p, double left, double right)
        {
            p[J.EarL] += left;
            p[J.EarR] += right;
        }

        /// 머리에 붙은 자리를 손발이 쓰는 좌표로 옮긴다. 머리의 자세를 다 정한 뒤에 부른다.
        static V3 OnHead(Pose p, double x, double y, double z)
        {
            var turn = Axes.Turn(p[J.HeadYaw] - p[J.HeadFront] * p[J.Turn], p[J.HeadPitch], p[J.HeadRoll]);
            var at = turn * new V3(x, y, z);
            var tall = p[J.Squash];
            var wide = 1 / Math.Sqrt(tall);
            return new V3(p[J.HeadX] + at.X / wide, p[J.HeadY] + at.Y / tall, p[J.HeadZ] + at.Z / wide);
        }

        /// 온몸을 부르르 턴다. 머리가 먼저 가고 볼과 귀가 뒤따른다.
        static void Shake(Pose p, double t, double amount, double perSecond = 7.5)
        {
            p[J.HeadYaw] += 0.24 * amount * Wave(t, perSecond);
            p[J.HeadRoll] += 0.11 * amount * Wave(t, perSecond, -0.12);
            p[J.Yaw] += 0.10 * amount * Wave(t, perSecond, -0.16);
            p[J.CheekDrop] += 2.4 * amount * Wave(t, perSecond, -0.25);
            p[J.CheekL] += 0.05 * amount * Wave(t, perSecond, -0.2);
            p[J.CheekR] -= 0.05 * amount * Wave(t, perSecond, -0.2);
            p[J.Tuft] += 0.6 * amount * Wave(t, perSecond, -0.25);
            Ears(p, 0.32 * amount * Wave(t, perSecond, -0.25), -0.32 * amount * Wave(t, perSecond, -0.25));
        }
    }
}
