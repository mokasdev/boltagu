using System;
using static Boltagu.Art.Curve;

namespace Boltagu.Art
{
    /// 마우스로 만질 때의 자세. 좌우는 닿은 곳을 따르고, 정해지지 않으면 보는 사람 쪽을 쓴다.
    static partial class TouchMoods
    {
        public static Pose At(PetView v, Mood mood, double t, double clock)
        {
            switch (mood)
            {
                case Mood.Nuzzle: return Nuzzle(v, t, clock);
                case Mood.ChinUp: return ChinUp(v, t, clock);
                case Mood.Tickle: return Tickle(v, t, clock);
                case Mood.Pinch: return Pinch(v, t, clock);
                case Mood.Boop: return Boop(t, clock);
                case Mood.EarFlick: return EarFlick(v, t, clock);
                case Mood.HighFive: return HighFive(v, t, clock);
                case Mood.Startle: return Startle(t, clock);
                case Mood.Sulk: return Sulk(v, t, clock);
                case Mood.Beg: return Beg(v, t, clock);
                case Mood.Open: return Open(t, clock);
                case Mood.Full: return Full(v, t, clock);
                case Mood.SpitOut: return SpitOut(v, t, clock);
                case Mood.Hear: return Hear(t, clock);
                default: return Sit(clock);
            }
        }

        // ---- 함께 쓰는 것 ----

        static Pose Sit(double clock, double breath = 1)
        {
            var p = Pose.Sitting();
            var air = Wave(clock, 0.55) * breath;
            p[J.Belly] += 0.014 * air;
            p[J.HeadY] += 0.7 * air;
            p[J.HandLY] += 0.7 * air;
            p[J.HandRY] += 0.7 * air;
            return p;
        }

        /// 손길이 닿아 있는 정도. 닿은 곳이 바뀔 때는 0을 지나므로 부위마다 다른 자세가 튀지 않고 이어진다.
        static double Contact(PetView v) => Rise(v.Touch, 0, 0.4);

        /// 보는 사람 쪽에 있는 팔다리. 1이면 R이고, 도는 동안 사이 값을 지난다.
        static double Near(PetView v) => Clamp(-v.Facing * 4, -1, 1);

        /// 닿은 곳이 왼쪽이면 -1, 오른쪽이면 1.
        static double SideOf(BodyPart part, double other)
        {
            switch (part)
            {
                case BodyPart.EarL:
                case BodyPart.CheekL:
                case BodyPart.HandL:
                case BodyPart.FootL:
                    return -1;
                case BodyPart.EarR:
                case BodyPart.CheekR:
                case BodyPart.HandR:
                case BodyPart.FootR:
                    return 1;
                default:
                    return other;
            }
        }

        static double Left(double side) => Unit(0.5 - 0.5 * side);

        static double Right(double side) => Unit(0.5 + 0.5 * side);

        static void AddAt(Pose p, J left, J right, double side, double amount)
        {
            p[left] += Left(side) * amount;
            p[right] += Right(side) * amount;
        }

        static void AddBoth(Pose p, J left, J right, double amount)
        {
            p[left] += amount;
            p[right] += amount;
        }

        static void MoveTo(Pose p, J point, V3 to, double amount)
        {
            p[point] = Mix(p[point], to.X, amount);
            p[point + 1] = Mix(p[point + 1], to.Y, amount);
            p[point + 2] = Mix(p[point + 2], to.Z, amount);
        }

        /// 한쪽 팔이나 다리만 옮긴다. x는 몸 바깥쪽이 양수다.
        static void MoveAt(Pose p, J left, J right, double side, V3 to, double amount)
        {
            MoveTo(p, left, to.On(-1), amount * Left(side));
            MoveTo(p, right, to, amount * Right(side));
        }

        static void MoveHands(Pose p, V3 to, double amount)
        {
            MoveTo(p, J.HandLX, to.On(-1), amount);
            MoveTo(p, J.HandRX, to, amount);
        }

        static void MoveFeet(Pose p, V3 to, double amount)
        {
            MoveTo(p, J.FootLX, to.On(-1), amount);
            MoveTo(p, J.FootRX, to, amount);
        }

        /// 눈을 감긴다. bend는 다 감았을 때의 모양이다.
        static void Shut(Pose p, double amount, double bend)
        {
            p[J.LidL] *= 1 - amount;
            p[J.LidR] *= 1 - amount;
            p[J.LidBend] = Mix(p[J.LidBend], bend, amount);
        }

        /// 튕긴 뒤 잦아드는 떨림.
        static double Ring(double t, double from, double perSecond, double fade)
        {
            var since = Math.Max(t - from, 0);
            return Math.Sin(2 * Math.PI * perSecond * since) * Math.Exp(-fade * since);
        }

        /// 머리를 흔든다. 볼과 귀와 머리털이 조금씩 늦게 따라온다.
        static void Wag(Pose p, double t, double perSecond, double amount)
        {
            var late = Wave(t, perSecond, -0.22);
            p[J.HeadYaw] += 0.24 * amount * Wave(t, perSecond);
            p[J.HeadRoll] += 0.08 * amount * Wave(t, perSecond, -0.1);
            p[J.Yaw] += 0.06 * amount * Wave(t, perSecond, -0.15);
            p[J.CheekL] += 0.05 * amount * late;
            p[J.CheekR] -= 0.05 * amount * late;
            p[J.EarL] += 0.25 * amount * late;
            p[J.EarR] -= 0.25 * amount * late;
            p[J.Tuft] += 0.6 * amount * late;
        }

        /// 볼 위에 손을 얹을 자리. way는 볼 가운데서 본 방향이고 x는 바깥쪽이 양수다. 머리의 자세를 다 정한 뒤에 부른다.
        static V3 OnCheek(PetView v, Pose p, int side, V3 way)
        {
            const double Paw = 3;
            var puff = Rig.Fullness(v.Cheeks) + p[side < 0 ? J.CheekL : J.CheekR];
            var at = V3.Mix(new V3(15, -10.5, 13), new V3(42, -13, 9), puff);
            var r = V3.Mix(new V3(15.5, 13.5, 17), new V3(29, 26, 28), puff);
            var spot = new V3(at.X + (r.X + Paw) * way.X, at.Y + (r.Y + Paw) * way.Y, at.Z + (r.Z + Paw) * way.Z);

            var yaw = p[J.HeadYaw] - p[J.HeadFront] * p[J.Turn] * v.Facing + v.Look.X * 0.55 * p[J.Follow];
            var pitch = p[J.HeadPitch] + v.Look.Y * 0.28 * p[J.Follow];
            var seen = Axes.Turn(yaw, pitch, p[J.HeadRoll]) * spot.On(side);
            var tall = p[J.Squash];
            var wide = 1 / Math.Sqrt(tall);
            return new V3(p[J.HeadX] + seen.X / wide, p[J.HeadY] + seen.Y / tall, p[J.HeadZ] + seen.Z / wide);
        }
    }
}
