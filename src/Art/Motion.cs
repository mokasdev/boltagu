using System;

namespace Boltagu.Art
{
    /// 동작을 잇고, 귀와 볼처럼 늦게 따라오는 것들을 더한다.
    static class Motion
    {
        const double Fade = 0.22;

        public static Pose At(PetView v)
        {
            var now = Blend(v, 0);
            // 조금 전의 자세와 견주면 따로 기억해 두지 않아도 얼마나 빨리 움직이는지 알 수 있다.
            var past = Blend(v, -0.05);
            var older = Blend(v, -0.12);
            var p = Copy(now);

            var rise = Lift(now) - Lift(past);
            var riseBefore = Lift(past) - Lift(older);
            var sag = Curve.Clamp(0.55 * rise - 0.22 * riseBefore, -6, 6);
            p[J.CheekDrop] = now[J.CheekDrop] - sag;
            p[J.EarL] += 0.045 * sag;
            p[J.EarR] += 0.045 * sag;
            p[J.Belly] -= 0.004 * sag;

            var turn = Swerve(now) - Swerve(past);
            var lag = Curve.Clamp(turn * 1.6, -0.8, 0.8);
            p[J.Tuft] += lag;
            p[J.EarL] -= 0.35 * lag;
            p[J.EarR] += 0.35 * lag;
            Touching.Apply(p, v);
            return p;
        }

        /// 지금 동작이 앞 동작을 덮은 정도, 0~1.
        public static double Weight(double moodTime) => Curve.Rise(moodTime, 0, Fade);

        static double Lift(Pose p) => p[J.Y] + p[J.HeadY] * p[J.Squash];

        static double Swerve(Pose p) => p[J.HeadRoll] + p[J.Roll] - 0.5 * (p[J.HeadYaw] + p[J.Yaw]);

        static Pose Blend(PetView v, double shift)
        {
            var t = v.MoodTime + shift;
            var clock = v.Clock + shift;
            var weight = Weight(t);
            if (weight >= 1) return Moods.At(v, v.Mood, t, clock);
            var before = Moods.At(Previous(v), v.Before, v.BeforeTime + t, clock);
            if (weight <= 0) return before;
            return Join(before, Moods.At(v, v.Mood, t, clock), weight);
        }

        /// 앞 동작의 자세를 구할 때 쓰는 상태. 앞 동작의 Variant가 Variant 자리에 온다.
        public static PetView Previous(PetView v) => new PetView
        {
            Mood = v.Before,
            MoodTime = v.BeforeTime + v.MoodTime,
            Before = v.Before,
            BeforeTime = v.BeforeTime,
            Variant = v.BeforeVariant,
            BeforeVariant = v.BeforeVariant,
            Tired = v.Tired,
            Clock = v.Clock,
            Facing = v.Facing,
            Speed = v.Speed,
            WheelAngle = v.WheelAngle,
            WheelShown = v.WheelShown,
            Cheeks = v.Cheeks,
            Loudness = v.Loudness,
            Look = v.Look,
            Swing = v.Swing,
            Touched = v.Touched,
            Touch = v.Touch,
            Stroke = v.Stroke,
            Pull = v.Pull,
            Coat = v.Coat,
            Expression = v.Expression,
            Accessory = v.Accessory,
        };

        static Pose Join(Pose a, Pose b, double weight)
        {
            // 한쪽에만 씨앗이 있으면 그 자리에서 나타나거나 사라지게 한다.
            if (a[J.Seed] <= 0) CopySeed(b, a);
            else if (b[J.Seed] <= 0) CopySeed(a, b);
            return Pose.Mix(a, b, weight);
        }

        static void CopySeed(Pose from, Pose to)
        {
            for (var j = J.SeedX; j <= J.Parcel; j++) to[j] = from[j];
        }

        static Pose Copy(Pose p) => Pose.Mix(p, p, 0);
    }
}
