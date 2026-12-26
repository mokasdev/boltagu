using System;
using static Boltagu.Art.Curve;

namespace Boltagu.Art
{
    /// 동작마다 시간에 따른 자세. t는 동작의 시간, clock은 계속 흐르는 시간이다.
    static class Moods
    {
        /// 옆모습일 때 보는 사람 쪽에 있는 볼. 1이면 R이고, 도는 동안 사이 값을 지난다.
        static double NearSide(PetView v) => Clamp(-v.Facing * 4, -1, 1);

        public static Pose At(PetView v, Mood mood, double t, double clock)
        {
            t = Math.Max(t, 0);
            var p = Act(v, mood, t, clock);
            var ready = Rise(t, 0.04, 0.44);
            var sway = Wave(clock, 0.83, 0.14 * Wave(clock, 0.22));
            var weight = Unit(v.Cheeks);
            p[J.Toes] += 0.22 * (1 + sway);
            switch (mood)
            {
                case Mood.Idle:
                    var fidget = Hill(t, 0.7, 1.1, 2.1, 2.65);
                    if (v.Variant == 1)
                    {
                        p[J.HeadPitch] += 0.26 * fidget;
                        p[J.HandLY] += fidget * (3 + 2.5 * sway);
                        p[J.HandRY] += fidget * (3 - 2.5 * sway);
                        p[J.HandLX] += 4 * fidget;
                        p[J.HandRX] -= 4 * fidget;
                    }
                    if (v.Variant == 2)
                    {
                        p[J.BodyRoll] -= 0.1 * fidget;
                        p[J.HandLY] -= fidget * (11 + 4 * Wave(t, 4));
                        p[J.HeadRoll] += 0.15 * fidget;
                    }
                    break;
                case Mood.LookAround:
                    p[J.Wide] = ready * 0.6;
                    p[J.HeadZ] += v.Variant == 1 ? 8 * ready : 0;
                    p[J.HeadPitch] -= v.Variant == 2 ? 0.37 * ready : 0;
                    break;
                case Mood.Groom:
                    var rub = Hill(t, 0.24, 0.65, 1.96, 2.45);
                    if (v.Variant == 1)
                    {
                        p[J.FoldL] = rub;
                        p[J.HeadRoll] += 0.36 * rub;
                        p[J.HandLX] -= 9 * rub;
                        p[J.HandRX] -= 26 * rub;
                        p[J.HandLY] += 11 * rub;
                    }
                    if (v.Variant == 2)
                    {
                        p[J.HeadPitch] += 0.23 * rub;
                        p[J.HandLY] -= 42 * rub;
                        p[J.HandRY] -= 42 * rub;
                        p[J.FootLY] += 15 * rub;
                        p[J.FootLPitch] -= rub;
                    }
                    break;
                case Mood.Walk:
                    p[J.BodyRoll] += 0.13 * weight * Wave(t, 3.1) * v.Speed;
                    p[J.HeadY] -= 3 * weight;
                    break;
                case Mood.Petted:
                    p[J.HeadRoll] += v.Variant == 1 ? 0.24 * ready : 0;
                    p[J.Squash] -= v.Variant == 2 ? 0.24 * ready : 0;
                    break;
                case Mood.Sleep:
                    var curl = Rise(t, 0, 1.2);
                    if (v.Variant == 1)
                    {
                        p[J.HeadPitch] -= 0.62 * curl;
                        p[J.BodyPitch] -= 0.82 * curl;
                        p[J.FootRY] += (27 + 5 * Hill(t % 5, 2, 2.12, 2.17, 2.43)) * curl;
                        p[J.FootLY] += 23 * curl;
                        p[J.FootLPitch] -= 1.3 * curl;
                        p[J.FootRPitch] -= 1.3 * curl;
                    }
                    if (v.Variant == 2)
                    {
                        p[J.HeadRoll] += 0.52 * curl;
                        p[J.HeadY] -= 10 * curl;
                        p[J.HeadYaw] -= 0.75 * curl;
                    }
                    break;
                case Mood.Land:
                    p[J.Squash] += 0.1 * (1 - v.Variant) * Hill(t, 0, 0.07, 0.1, 0.27);
                    break;
                case Mood.Stuff:
                    if (v.Before == Mood.Wheel || v.Before == Mood.HopOn || v.Before == Mood.Stuff)
                        p[J.In] = Rig.Room(v.WheelShown);
                    break;
            }
            p[J.Sweep] = Math.Max(p[J.Sweep], p[J.In]);
            if (mood == Mood.Idle || mood == Mood.LookAround) p.ApplyExpression(v.Expression);
            return p;
        }

        static Pose Act(PetView v, Mood mood, double t, double clock)
        {
            switch (mood)
            {
                case Mood.LookAround: return LookAround(t, clock);
                case Mood.Groom: return Groom(t, clock);
                case Mood.Walk: return Walk(v, t, clock);
                case Mood.Wheel: return Run(v, t, clock);
                case Mood.HopOn:
                case Mood.HopOff:
                case Mood.Tumble: return Ride(v, mood, t, clock);
                case Mood.Stuff: return Stuff(v, t, clock);
                case Mood.Sing: return Sing(v, t, clock);
                case Mood.Eat: return Eat(v, t, clock);
                case Mood.Delivery:
                    var gift = Pose.Sitting();
                    Breathe(gift, clock);
                    var lift = Hill(t, 0.05, 0.55, 2.4, 2.95);
                    var offer = Hill(t, 0.42, 0.9, 2.1, 2.55);
                    gift[J.Parcel] = 1;
                    gift[J.Seed] = lift;
                    gift[J.Smile] = lift;
                    gift[J.HeadY] += 3 * lift;
                    gift[J.SeedRoll] = .07 * Wave(t, 1.1) * offer;
                    HoldSeed(gift, 0, 21 + 9 * lift + 4 * offer, 43 + 6 * offer, 16);
                    return gift;
                case Mood.Petted: return Petted(t, clock);
                case Mood.Held: return Held(v, t, clock);
                case Mood.Fall: return Fall(v, t, clock);
                case Mood.Land: return Land(t, clock);
                case Mood.Burrow: return Burrow(t, clock);
                case Mood.Sleep: return Sleep(t, clock);
                case Mood.Wake: return Wake(t, clock);
                default: return mood >= Mood.Nuzzle ? TouchMoods.At(v, mood, t, clock) : mood >= Mood.Yawn ? MoreMoods.At(v, mood, t, clock) : Idle(t, clock);
            }
        }

        // ---- 늘 하는 것 ----

        static void Breathe(Pose p, double clock, double amount = 1)
        {
            var breath = Wave(clock, 0.55) * amount;
            p[J.Belly] += 0.014 * breath;
            p[J.HeadY] += 0.7 * breath;
            p[J.HandLY] += 0.7 * breath;
            p[J.HandRY] += 0.7 * breath;
        }

        /// 눈을 감았다 뜬다. 세 번에 한 번은 두 번 잇달아 깜빡인다.
        static double Blink(double clock)
        {
            const double Every = 3.3;
            var turn = Math.Floor(clock / Every);
            var t = clock - turn * Every;
            var shut = Hill(t, 0, 0.07, 0.09, 0.18);
            if (turn % 3 == 1) shut = Math.Max(shut, Hill(t, 0.28, 0.35, 0.37, 0.46));
            return 1 - shut;
        }

        static void Sniff(Pose p, double clock)
        {
            var eager = Rise(Wave(clock, 0.21), 0.1, 0.6);
            p[J.Nose] += 0.55 * eager * Wave(clock, 6.5);
            p[J.HeadPitch] -= 0.03 * eager;
        }

        static void Live(Pose p, double clock)
        {
            Breathe(p, clock);
            Sniff(p, clock);
            p.Lids(Blink(clock));
        }

        /// 활짝 웃으며 감은 눈.
        static void Grin(Pose p, double amount)
        {
            p[J.LidL] *= 1 - amount;
            p[J.LidR] *= 1 - amount;
            p[J.LidBend] = Mix(p[J.LidBend], -0.8, amount);
            p[J.Smile] = Mix(p[J.Smile], 0.6, amount);
        }

        // ---- 쉴 때 ----

        static Pose Idle(double t, double clock)
        {
            var p = Pose.Sitting();
            Live(p, clock);
            p[J.HeadRoll] = 0.035 * Wave(clock, 0.13);
            p[J.HeadYaw] = 0.05 * Wave(clock, 0.09, 0.3);
            // 가끔 한쪽 귀를 턴다.
            var flick = clock - 5.3 * Math.Floor(clock / 5.3);
            p[J.EarR] += 0.5 * Hill(flick, 2.0, 2.06, 2.08, 2.2) + 0.35 * Hill(flick, 2.2, 2.26, 2.28, 2.42);
            return p;
        }

        static Pose LookAround(double t, double clock)
        {
            var p = Pose.Sitting();
            Live(p, clock);
            var up = Rise(t, 0, 0.35);
            p[J.BodyY] += 2.5 * up;
            p[J.HeadY] += 5 * up;
            p[J.Squash] += 0.04 * up;
            p[J.Belly] -= 0.03 * up;
            p.Hands(9, 40 + 3 * up, 33);
            p[J.EarL] -= 0.22 * up;
            p[J.EarR] -= 0.22 * up;
            // 한쪽을 보고 잠깐 멈췄다가 다른 쪽을 본다.
            var sweep = Clamp(1.8 * Wave(t, 0.42), -1, 1);
            p[J.HeadYaw] = 0.32 * sweep * up;
            p[J.HeadRoll] = 0.12 * Wave(t, 0.42, -0.08) * up;
            return p;
        }

        static Pose Groom(double t, double clock)
        {
            var p = Pose.Sitting();
            Breathe(p, clock);
            var busy = Rise(t, 0.05, 0.3);
            var rub = Wave(t, 2.1);
            var around = Wave(t, 2.1, 0.25);
            // 두 번에 한 번은 귀 뒤까지 쓸어내린다.
            var high = 0.5 - 0.5 * Math.Cos(2 * Math.PI * t * 0.52);
            p.Hands(Mix(10, 17 + 3.5 * around + 4 * high, busy), Mix(38, 64 + 6 * rub + 9 * high, busy), Mix(33, 41 - 3 * high, busy));
            p[J.HeadPitch] = busy * (0.20 + 0.07 * rub);
            p[J.HeadRoll] = busy * 0.09 * Wave(t, 1.05);
            p[J.HeadY] -= busy * (2 + 1.2 * rub);
            p[J.HeadZ] += 1.5 * busy;
            p[J.Smile] = 0.3 * busy;
            p.Lids(1);
            Grin(p, busy);
            p[J.CheekDrop] = 1.6 * rub * busy;
            p[J.CheekL] = 0.05 * around * busy;
            p[J.CheekR] = 0.05 * around * busy;
            p[J.EarL] = 0.25 * high * busy;
            p[J.EarR] = 0.25 * high * busy;
            return p;
        }

        // ---- 달릴 때 ----

        /// 네 발의 움직임. phase는 라디안, stride는 0이면 선 자세다.
        static void Gait(Pose p, double phase, double stride)
        {
            for (int i = 0; i < 2; i++)
            {
                var step = phase + i * Math.PI;
                Step(p, i == 0 ? J.HandLX : J.HandRX, step, stride, 11, 6.5);
                Step(p, i == 0 ? J.FootLX : J.FootRX, step + Math.PI * 0.85, stride, 13, 6);
                p[i == 0 ? J.FootLPitch : J.FootRPitch] += 0.55 * stride * Math.Max(0, Math.Cos(step + Math.PI * 0.85));
            }

            var bounce = Math.Sin(phase * 2);
            p[J.BodyY] += 1.5 * stride * bounce;
            p[J.HeadY] += 1.9 * stride * Math.Sin(phase * 2 - 0.7);
            p[J.Yaw] += 0.05 * stride * Math.Sin(phase);
            p[J.HeadYaw] -= 0.05 * stride * Math.Sin(phase);
            p[J.HeadRoll] += 0.04 * stride * Math.Sin(phase);
            p[J.CheekDrop] += 2.4 * stride * Math.Sin(phase * 2 - 2.0);
            p[J.Belly] += 0.016 * stride * Math.Sin(phase * 2 + 2.4);
            p[J.EarL] += stride * (0.22 + 0.13 * Math.Sin(phase * 2 - 2.2));
            p[J.EarR] += stride * (0.22 + 0.13 * Math.Sin(phase * 2 - 2.5));
            p[J.Tuft] += stride * 0.25 * Math.Sin(phase * 2 - 1.5);
        }

        static void Step(Pose p, J limb, double phase, double stride, double reach, double lift)
        {
            p[limb + 2] += reach * stride * Math.Sin(phase);
            p[limb + 1] += lift * stride * Math.Max(0, Math.Cos(phase));
        }

        static Pose Walk(PetView v, double t, double clock)
        {
            var p = Pose.OnAllFours();
            Live(p, clock);
            Gait(p, t * 2 * Math.PI * 3.1, Rise(v.Speed, 0, 0.55));
            return p;
        }

        static Pose Ride(PetView v, Mood mood, double t, double clock)
        {
            var run = Run(v, t, clock);
            var u = Unit(t / MoodTimes.Of(mood)!.Value);
            if (mood == Mood.Tumble)
            {
                var stop = Rise(u, 0.58, 0.8);
                var spin = Pose.Mix(run, Pose.Sitting(), stop);
                spin[J.In] = run[J.In];
                spin[J.Loop] = run[J.In] * (v.Facing < 0 ? -1 : 1) * Math.PI * 2 * (Rise(u, 0.04, 0.64) - (u >= 0.64 ? 1 : 0));
                spin[J.Dizzy] = Hill(u, 0.38, 0.68, 0.88, 1);
                spin[J.Squash] -= 0.18 * Hill(u, 0.57, 0.66, 0.69, 0.82);
                return spin;
            }
            var jump = Rise(u, 0.16, 0.81);
            var k = mood == Mood.HopOn ? jump : 1 - jump;
            var p = Pose.Mix(Idle(t, clock), run, k);
            p[J.Squash] -= 0.13 * Hill(u, 0, 0.13, 0.17, 0.33) + 0.10 * Hill(u, 0.72, 0.82, 0.85, 1);
            p[J.EarL] += 0.4 * Math.Sin(Math.PI * jump);
            p[J.EarR] += 0.35 * Math.Sin(Math.PI * jump);
            return p;
        }

        static Pose Run(PetView v, double t, double clock)
        {
            var p = Pose.OnAllFours();
            Live(p, clock);
            var effort = Rise(v.Speed, 0, 0.3);
            p[J.In] = Rig.Room(v.WheelShown);
            p[J.Follow] = 0.16;
            var winded = Rise(v.Tired, 0.3, 0.91);
            p[J.Tongue] = winded;
            p[J.Sweat] = winded;
            p[J.EarL] += 0.5 * winded;
            p[J.EarR] += 0.5 * winded;
            Gait(p, v.WheelAngle * 3.1, effort);
            p[J.HeadPitch] -= 0.06 + 0.05 * v.Speed;
            p[J.HeadZ] += 3 * v.Speed;
            p[J.Smile] = 0.35 * effort;
            // 바닥이 둥글어서 앞뒤 발이 조금 높다.
            foreach (var limb in new[] { J.HandLX, J.HandRX, J.FootLX, J.FootRX })
            {
                var angle = (p[J.Turn] + 0.35) * v.Facing + p[J.Yaw];
                var x = (p[limb] * Math.Cos(angle) + p[limb + 2] * Math.Sin(angle)) * Rig.InnerSize;
                p[limb + 1] += (Rig.TrackRadius - Math.Sqrt(Rig.TrackRadius * Rig.TrackRadius - x * x)) / Rig.InnerSize * p[J.In];
            }
            return p;
        }

        // ---- 먹을 때 ----

        static void HoldSeed(Pose p, double x, double y, double z, double grip = 6.5)
        {
            p[J.Grip] = 1;
            p.Point(J.SeedX, x, y, z);
            p.Point(J.HandLX, x - grip, y - 3.5, z - 3.5);
            p.Point(J.HandRX, x + grip, y - 3.5, z - 3.5);
        }

        static Pose Stuff(PetView v, double t, double clock)
        {
            var p = Pose.Sitting();
            Breathe(p, clock);
            var side = NearSide(v);
            var raise = Rise(t, 0, 0.15);
            var push = Rise(t, 0.16, 0.38);
            var calm = Rise(t, 0.66, 0.9);
            var hug = Hill(t, 0.38, 0.5, 0.66, 0.9);

            p[J.Seed] = Rise(t, -0.02, 0.09) * (1 - Rise(t, 0.36, 0.42));
            HoldSeed(p, side * 9 * push, Mix(34, 53, raise) + 3 * push, Mix(46, 54, raise) - 24 * push);
            p[J.SeedPitch] = -0.8 - 0.6 * push;
            p[J.SeedRoll] = 0.5 * side * push;

            // 다 넣고 나면 뿌듯하게 볼을 감싼다.
            var pat = 1.4 * Wave(t, 5.5) * hug;
            p.Point(J.HandLX, Mix(p[J.HandLX], Mix(-19, -10, calm), Rise(t, 0.38, 0.5)), Mix(p[J.HandLY], Mix(52 + pat, 38, calm), Rise(t, 0.38, 0.5)), Mix(p[J.HandLZ], Mix(35, 33, calm), Rise(t, 0.38, 0.5)));
            p.Point(J.HandRX, Mix(p[J.HandRX], Mix(19, 10, calm), Rise(t, 0.38, 0.5)), Mix(p[J.HandRY], Mix(52 + pat, 38, calm), Rise(t, 0.38, 0.5)), Mix(p[J.HandRZ], Mix(35, 33, calm), Rise(t, 0.38, 0.5)));

            p[J.Mouth] = Hill(t, 0.04, 0.16, 0.34, 0.44);
            p[J.HeadPitch] = -0.16 * Hill(t, 0, 0.15, 0.2, 0.36) + 0.12 * Hill(t, 0.2, 0.38, 0.42, 0.6);
            p[J.HeadRoll] = -0.10 * side * Hill(t, 0.15, 0.36, 0.45, 0.75);
            p[J.HeadY] += 2 * Hill(t, 0, 0.14, 0.18, 0.34) - 2.5 * Hill(t, 0.2, 0.38, 0.4, 0.55);

            var gulp = Hill(t, 0.28, 0.4, 0.42, 0.8) + 0.25 * Hill(t, 0.36, 0.6, 0.6, 0.85) * Wave(t, 6);
            p[J.CheekL] = 0.20 * gulp * Unit(0.5 - 0.5 * side);
            p[J.CheekR] = 0.20 * gulp * Unit(0.5 + 0.5 * side);
            p[J.CheekDrop] = 2.5 * Hill(t, 0.36, 0.44, 0.44, 0.8) * Wave(t - 0.4, 5);
            p[J.Squash] = 1 - 0.05 * Hill(t, 0.3, 0.4, 0.42, 0.55);
            p.Lids(1);
            Grin(p, Hill(t, 0.26, 0.4, 0.68, 0.84));
            p[J.Blush] += 0.35 * hug;
            return p;
        }

        static Pose Eat(PetView v, double t, double clock)
        {
            var p = Pose.Sitting();
            Breathe(p, clock);
            var raise = Rise(t, 0, 0.22);
            var done = Rise(t, 2.45, 2.7);
            var rest = Rise(t, 2.75, 3);
            var nibble = Wave(t, 7.5) * raise * (1 - done);
            // 한 입에 몰아 갉고 잠깐 쉰다.
            var bite = raise * (1 - done) * Rise(Wave(t, 1.15, -0.1), -0.75, -0.45);

            HoldSeed(p, 0, Mix(36, 49.5, raise) + 0.7 * nibble * bite, Mix(42, 51.5, raise), 7.5);
            p[J.HandLY] -= 2.5 * raise;
            p[J.HandRY] -= 2.5 * raise;
            p[J.SeedPitch] = -0.75;
            p[J.Follow] = 0.1;
            p[J.HeadFront] = 0.06;
            p[J.SeedRoll] = (v.Variant == 1 ? 0.68 : 0.12) * Wave(t, 1.15);
            p[J.Seed] = Rise(t, -0.02, 0.1) * Mix(1, 0.55, Rise(t, 0.3, 2.4)) * (1 - done);
            p[J.HandLY] = Mix(p[J.HandLY], 38, rest);
            p[J.HandRY] = Mix(p[J.HandRY], 38, rest);
            p[J.HandLX] = Mix(p[J.HandLX], -10, rest);
            p[J.HandRX] = Mix(p[J.HandRX], 10, rest);
            p[J.HandLZ] = Mix(p[J.HandLZ], 33, rest);
            p[J.HandRZ] = Mix(p[J.HandRZ], 33, rest);

            p[J.Mouth] = bite * (0.22 + 0.16 * nibble) + 0.10 * done * (1 - rest) * (1 + Wave(t, 4));
            p[J.Teeth] = bite;
            p[J.HeadPitch] = 0.14 * raise * (1 - done) + 0.045 * nibble * bite + (v.Variant == 2 ? 0.1 * bite : 0);
            p[J.HeadY] += 0.8 * nibble * bite - 1.5 * raise * (1 - done);
            p[J.HeadRoll] = 0.05 * Wave(t, 0.6);
            p[J.CheekL] = 0.07 * bite * (1 + Wave(t, 7.5, 0.25));
            p[J.CheekR] = 0.07 * bite * (1 + Wave(t, 7.5, 0.75));
            p[J.CheekDrop] = 1.1 * bite * Wave(t, 7.5, 0.4);
            p[J.EarL] = 0.10 * nibble;
            p[J.EarR] = -0.10 * nibble;
            p.Lids(Blink(clock));
            Grin(p, done * (1 - rest));
            p[J.Blush] += 0.3 * done * (1 - rest);
            return p;
        }

        // ---- 놀 때 ----

        static Pose Sing(PetView v, double t, double clock)
        {
            var p = Pose.Sitting();
            Live(p, clock);
            var loud = Unit(v.Loudness);
            var ready = Rise(t, 0, 0.3);
            var side = NearSide(v);
            var sway = Wave(clock, 0.62);
            var beat = Math.Abs(Wave(clock, 0.62, 0.25));

            p[J.Turn] = Mix(0.70, 0.52, ready);
            p[J.Roll] = 0.10 * sway * ready;
            p[J.X] = 3.5 * sway * ready;
            p[J.Y] = 4.5 * loud * beat * ready;
            p[J.Squash] = 1 + (0.045 * beat - 0.02) * loud * ready;
            p[J.HeadRoll] = 0.10 * Wave(clock, 0.62, -0.08) * ready;
            p[J.HeadPitch] = -0.08 * ready - 0.07 * loud * beat;

            p[J.Follow] = 0.12;
            p[J.Seed] = 0.82 * Rise(t, 0.04, 0.24);
            p[J.SeedPitch] = 0.18;
            p[J.SeedRoll] = Math.PI + 0.26 * side;
            p[J.Toes] = 0.85;
            HoldSeed(p, side * 13 * ready, Mix(34, 41 + 1.8 * beat, ready), Mix(39, 47, ready));
            if (v.Variant == 2) p[J.Y] += 8 * loud * ready * Math.Pow(beat, 4);

            p[J.Mouth] = ready * loud * (0.62 + 0.28 * Wave(clock, 3.7) + 0.10 * Wave(clock, 6.1));
            p[J.Smile] = 0.4 * ready;
            p[J.Blush] += 0.25 * ready;
            p[J.CheekDrop] = 1.8 * loud * Wave(clock, 1.24, 0.1);
            Grin(p, ready * (v.Variant == 1 ? 1 : Rise(Wave(clock, 0.155), 0.15, 0.4)));
            p[J.FootLPitch] = -0.35 * loud * beat;
            p[J.FootRPitch] = -0.35 * loud * beat;
            return p;
        }

        static Pose Petted(double t, double clock)
        {
            var p = Pose.Sitting();
            Breathe(p, clock, 1.6);
            var bliss = Rise(t, 0, 0.2);
            var nuzzle = Wave(t, 0.9);
            p[J.HeadFront] = Mix(0.30, 0.62, bliss);
            p[J.HeadRoll] = bliss * (0.13 * nuzzle + 0.04);
            p[J.HeadPitch] = -0.10 * bliss;
            p[J.HeadX] = 2.2 * nuzzle * bliss;
            p[J.HeadY] += bliss * (1.5 + 1.2 * Wave(t, 1.8));
            p[J.HeadSquash] = 1 - 0.035 * bliss * (1 + Wave(t, 1.8, 0.4));
            p[J.Follow] = 1 - 0.8 * bliss;
            p.Hands(Mix(10, 15, bliss), Mix(38, 46, bliss) + 0.8 * Wave(t, 1.8), 34);
            p.Lids(1);
            Grin(p, bliss);
            p[J.Blush] = Mix(0.45, 1.0, bliss);
            p[J.EarL] = bliss * (0.30 + 0.12 * nuzzle);
            p[J.EarR] = bliss * (0.30 - 0.12 * nuzzle);
            p[J.FootLPitch] = bliss * -0.28 * (1 + Wave(t, 1.8));
            p[J.FootRPitch] = bliss * -0.28 * (1 + Wave(t, 1.8, 0.5));
            return p;
        }

        // ---- 들렸을 때 ----

        static Pose Held(PetView v, double t, double clock)
        {
            var p = Pose.Sitting();
            Breathe(p, clock, 1.4);
            var kick = Wave(clock, 1.9);
            var kick2 = Wave(clock, 1.9, 0.25);
            var drift = 0.05 * Wave(clock, 0.6);
            p[J.Turn] = 0.42;
            p[J.Shadow] = 0;
            p[J.Pivot] = 104;
            p[J.Roll] = 0.50 * v.Swing + drift;
            p[J.Squash] = 1.07;
            p[J.BodyY] = 33;
            p[J.BodyZ] = -3;
            p[J.BodyPitch] = -0.14;
            p[J.Belly] = 0.97;
            p[J.HeadY] = 74;
            p[J.HeadRoll] = -0.30 * v.Swing;
            p[J.HeadPitch] = 0.05;
            p.Point(J.HandLX, -21, 47 + 2.5 * kick2, 32);
            p.Point(J.HandRX, 21, 47 - 2.5 * kick2, 32);
            p.Point(J.FootLX, -14, 2 + 4 * Math.Max(0, kick), 17 + 9 * kick);
            p.Point(J.FootRX, 14, 2 + 4 * Math.Max(0, -kick), 17 - 9 * kick);
            p[J.FootLPitch] = 0.55 - 0.65 * kick;
            p[J.FootRPitch] = 0.55 + 0.65 * kick;
            p[J.EarL] = -0.15;
            p[J.EarR] = -0.15;
            p[J.Tuft] = -0.8 * v.Swing;
            p[J.Mouth] = 0.16 + 0.05 * kick2;
            p[J.Smile] = -0.2;
            p.Lids(Blink(clock));
            return p;
        }

        static Pose Fall(PetView v, double t, double clock)
        {
            var p = Pose.Sitting();
            var flap = Wave(t, 5.2);
            var open = Rise(t, 0, 0.18);
            p[J.Turn] = Mix(0.42, 0.24, open);
            p[J.Shadow] = 0;
            p[J.Pivot] = 60;
            p[J.Roll] = 0.30 * v.Swing + 0.05 * Wave(t, 2.1);
            p[J.Squash] = 1.05;
            p[J.HeadPitch] = 0.10;
            p.Point(J.HandLX, Mix(-20, -44, open), 60 + 4 * flap, 20);
            p.Point(J.HandRX, Mix(20, 44, open), 60 - 4 * flap, 20);
            p.Point(J.FootLX, Mix(-16, -33, open), 9 - 2.5 * flap, 22);
            p.Point(J.FootRX, Mix(16, 33, open), 9 + 2.5 * flap, 22);
            p[J.FootLPitch] = -0.75;
            p[J.FootRPitch] = -0.75;
            p[J.EarL] = -0.55 + 0.12 * flap;
            p[J.EarR] = -0.55 - 0.12 * flap;
            p[J.Tuft] = 0.3 * flap;
            p[J.CheekDrop] = 4 * open + 0.8 * flap;
            p[J.Mouth] = 0.45 * open;
            p[J.Follow] = 0.4;
            return p;
        }

        static Pose Land(double t, double clock)
        {
            var p = Pose.Sitting();
            var hit = Rise(t, 0, 0.07) * (1 - Rise(t, 0.10, 0.27));
            var hop = Hill(t, 0.2, 0.29, 0.29, 0.4);
            p[J.Turn] = Mix(0.35, 0.70, Rise(t, 0.05, 0.38));
            p[J.Squash] = 1 - 0.34 * hit + 0.06 * hop;
            p[J.HeadY] -= 5 * hit;
            p[J.HeadSquash] = 1 - 0.07 * hit;
            p[J.CheekDrop] = -5 * hit + 4 * hop;
            p[J.CheekL] = 0.10 * hit;
            p[J.CheekR] = 0.10 * hit;
            var out01 = 1 - Rise(t, 0.12, 0.36);
            p.Hands(Mix(10, 35, out01), Mix(38, 34, out01), Mix(33, 24, out01));
            p[J.FootLX] -= 7 * out01;
            p[J.FootRX] += 7 * out01;
            p[J.EarL] = 0.5 * hit - 0.3 * hop;
            p[J.EarR] = 0.5 * hit - 0.3 * hop;
            p.Lids(Rise(t, 0.20, 0.34));
            p[J.LidBend] = -0.3 * out01 + 0.25 * (1 - out01);
            p[J.Smile] = -0.2 * out01;
            return p;
        }

        // ---- 잘 때 ----

        static Pose Curled()
        {
            var p = Pose.Sitting();
            p[J.Turn] = 0.55;
            p[J.BodyY] = 30;
            p[J.BodyZ] = -8;
            p[J.Belly] = 1.04;
            p[J.HeadY] = 47;
            p[J.HeadZ] = 18;
            p[J.HeadPitch] = 0.16;
            p[J.HeadRoll] = 0.13;
            p[J.HeadFront] = 0.55;
            p[J.Follow] = 0;
            p.Hands(15, 20, 38);
            p.Lids(0);
            p[J.LidBend] = 0.55;
            p[J.EarL] = 0.28;
            p[J.EarR] = 0.28;
            p[J.Heap] = 1;
            return p;
        }

        static Pose Burrow(double t, double clock)
        {
            var dig = Hill(t, 0.12, 0.35, 0.95, 1.2);
            var settle = Rise(t, 1.02, 1.55);
            var down = Rise(t, 0, 0.3);

            var p = Pose.Sitting();
            Breathe(p, clock);
            p.Lids(1);
            p[J.Turn] = Mix(0.70, 0.95, down);
            p[J.BodyY] = Mix(32, 34, down);
            p[J.BodyZ] = Mix(-2, -16, down);
            p[J.BodyPitch] = 0.85 * down;
            p[J.HeadY] = Mix(71, 43, down);
            p[J.HeadZ] = Mix(5, 22, down);
            p[J.HeadPitch] = 0.38 * down;

            var scoop = 2 * Math.PI * 4.6 * t;
            p.Point(J.HandLX, -12, Mix(38, 18 + 8 * Math.Cos(scoop), down), Mix(33, 38 + 11 * Math.Sin(scoop), down));
            p.Point(J.HandRX, 12, Mix(38, 18 - 8 * Math.Cos(scoop), down), Mix(33, 38 - 11 * Math.Sin(scoop), down));
            p[J.Yaw] = 0.05 * dig * Math.Sin(scoop);
            p[J.BodyRoll] = 0.10 * dig * Math.Sin(scoop);
            p[J.HeadRoll] = 0.07 * dig * Math.Sin(scoop + 0.8);
            p[J.HeadY] += 1.6 * dig * Math.Sin(scoop * 2);
            p[J.CheekDrop] = 2 * dig * Math.Sin(scoop * 2 + 1);
            p[J.EarL] = 0.2 * dig;
            p[J.EarR] = 0.2 * dig;
            p[J.LidL] = p[J.LidR] = 1 - 0.35 * dig;
            p[J.Heap] = 0.62 * Rise(t, 0.05, 0.45) + 0.14 * Rise(t, 0.4, 1.1);

            return Pose.Mix(p, Curled(), settle);
        }

        static Pose Sleep(double t, double clock)
        {
            var p = Curled();
            var breath = Wave(clock, 0.24);
            p[J.Belly] += 0.028 * breath;
            p[J.BodyY] += 0.8 * breath;
            p[J.HeadY] += 1.5 * breath;
            p[J.HeadPitch] -= 0.025 * breath;
            p[J.CheekDrop] = -0.8 * breath;
            p[J.Mouth] = 0.06 + 0.05 * breath;
            var twitch = clock - 7.1 * Math.Floor(clock / 7.1);
            p[J.EarL] += 0.35 * Hill(twitch, 3, 3.06, 3.08, 3.22);
            p[J.Nose] += 0.4 * Hill(twitch, 5, 5.2, 5.6, 5.9) * Wave(clock, 5);
            return p;
        }

        static Pose Wake(double t, double clock)
        {
            var up = Rise(t, 0.05, 0.29);
            var shake = Hill(t, 0.24, 0.34, 0.64, 0.84);
            var hop = Hill(t, 0.06, 0.18, 0.18, 0.34);
            var awake = Pose.Sitting();
            awake[J.Heap] = 1 - Rise(t, 0.34, 0.92);
            var p = Pose.Mix(Curled(), awake, up);

            var wobble = Wave(t, 8.5);
            p[J.Y] += 11 * hop;
            p[J.Squash] = 1 + 0.09 * hop - 0.05 * Hill(t, 0.26, 0.34, 0.36, 0.48);
            p[J.Yaw] = 0.16 * shake * wobble;
            p[J.HeadYaw] += 0.26 * shake * Wave(t, 8.5, -0.1);
            p[J.HeadRoll] += 0.12 * shake * Wave(t, 8.5, -0.2);
            p[J.CheekDrop] = 2.6 * shake * Wave(t, 8.5, -0.3);
            p[J.CheekL] = 0.05 * shake * wobble;
            p[J.CheekR] = -0.05 * shake * wobble;
            p[J.EarL] += 0.35 * shake * Wave(t, 8.5, -0.3) - 0.25 * hop;
            p[J.EarR] -= 0.35 * shake * Wave(t, 8.5, -0.3) + 0.25 * hop;
            p[J.Tuft] = 0.7 * shake * Wave(t, 8.5, -0.25);
            p[J.HandLX] -= 7 * shake;
            p[J.HandRX] += 7 * shake;
            // 화들짝 떴다가 털 때는 꼭 감는다.
            p.Lids(Rise(t, 0.04, 0.16) * (1 - Hill(t, 0.25, 0.31, 0.62, 0.74)));
            p[J.LidBend] = Mix(p[J.LidBend], -0.4, shake);
            return p;
        }
    }
}
