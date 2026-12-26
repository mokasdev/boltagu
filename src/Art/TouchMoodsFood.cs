using System;
using static Boltagu.Art.Curve;

namespace Boltagu.Art
{
    /// 조르고 받아먹고 뱉을 때.
    static partial class TouchMoods
    {
        static Pose Beg(PetView v, double t, double clock)
        {
            const double Every = 1.9;
            var p = Sit(clock, 0.7);
            var up = Rise(t, 0.08, 0.42);
            var dip = Hill(t, 0, 0.09, 0.11, 0.26);
            var turn = (t - 0.7) / Every;
            var beat = (turn - Math.Floor(turn)) * Every;
            var on = turn >= 0 ? 1 : 0;
            // 웅크렸다가 두 번 콩콩 뛴다.
            var gather = on * (Hill(beat, 0, 0.12, 0.13, 0.22) + 0.6 * Hill(beat, 0.40, 0.47, 0.48, 0.56));
            var hop = on * (Hill(beat, 0.14, 0.28, 0.28, 0.42) + 0.7 * Hill(beat, 0.49, 0.61, 0.61, 0.74));
            var tiptoe = Wave(t, 1.05);

            p[J.Turn] = Mix(0.70, 0.42, up);
            p[J.Y] = 7 * hop;
            p[J.BodyY] += 5.5 * up - 2 * gather;
            p[J.BodyZ] += 1 * up;
            p[J.Squash] = 1 - 0.05 * dip + 0.085 * up - 0.07 * gather + 0.035 * hop;
            p[J.Belly] -= 0.05 * up;
            p[J.BodyPitch] = 0.05 * up;
            p[J.Roll] = -0.05 * up * v.Look.X + 0.018 * up * tiptoe;
            p[J.HeadY] += -2 * dip + 9 * up - 3 * gather;
            p[J.HeadZ] += 3 * up;
            p[J.HeadX] = 3 * up * v.Look.X;
            p[J.HeadPitch] = -0.10 * up + 0.05 * gather;
            p[J.HeadRoll] = up * (-0.07 * v.Look.X + 0.05 * Wave(t, 0.52));
            p[J.HeadFront] = Mix(0.30, 0.45, up);
            p[J.CheekDrop] = 2 * (gather - hop);
            AddBoth(p, J.EarL, J.EarR, -0.20 * up + 0.22 * gather);

            // 씨앗이 있는 쪽으로 두 발을 번갈아 뻗는다. 화면 방향을 몸이 돈 만큼 되돌린다.
            var angle = p[J.Turn] * v.Facing;
            var full = Unit(v.Cheeks);
            var towardX = 13 * v.Look.X * Math.Cos(angle);
            var towardZ = 5 * v.Look.X * Math.Sin(angle);
            var paw = Wave(t, 2.1);
            var reach = new V3(towardX, 56 - 9 * v.Look.Y, 43 + 5 * full + towardZ);
            MoveTo(p, J.HandLX, reach + new V3(-9.5, 5 * paw, 3 * paw), up);
            MoveTo(p, J.HandRX, reach + new V3(9.5, -5 * paw, -3 * paw), up);
            p[J.Toes] = up * (0.6 + 0.3 * paw);
            MoveFeet(p, new V3(16, 5.5, 17), up);
            AddBoth(p, J.FootLPitch, J.FootRPitch, 0.30 * hop);
            p[J.FootLPitch] += 0.10 * up * Math.Max(0, tiptoe);
            p[J.FootRPitch] += 0.10 * up * Math.Max(0, -tiptoe);

            var blink = Hill(beat, 1.2, 1.27, 1.29, 1.38) * on;
            p.Lids(1 - blink);
            p[J.Wide] = 0.70 * up + 0.10 * up * Wave(t, 1.05);
            p[J.Smile] = 0.35 * up;
            p[J.Mouth] = up * (0.20 + 0.08 * hop + 0.05 * paw);
            p[J.Tongue] = up * (0.45 + 0.25 * Rise(t, 1.2, 3));
            p[J.Blush] += 0.35 * up;
            p[J.Nose] = 0.6 * up * Wave(t, 7);
            return p;
        }

        static Pose Open(double t, double clock)
        {
            var p = Sit(clock, 0.6);
            var draw = Hill(t, 0, 0.12, 0.14, 0.32);
            var lean = Rise(t, 0.12, 0.42);
            var settle = Ring(t, 0.40, 2.4, 5);
            var want = Wave(t, 1.5);
            var wait = Rise(t, 1.0, 1.8);

            p[J.HeadY] += 1.5 * draw - 4 * lean;
            p[J.HeadZ] += -3 * draw + 12 * lean + 1.5 * settle + 1.0 * wait * want;
            p[J.HeadPitch] = -0.10 * draw - 0.20 * lean + 0.04 * settle;
            p[J.HeadFront] = Mix(0.30, 0.58, lean);
            p[J.HeadRoll] = 0.05 * lean * Wave(t, 0.5);
            p[J.HeadSquash] = 1 + 0.045 * lean;
            p[J.BodyPitch] = -0.08 * draw + 0.26 * lean;
            p[J.BodyY] += 1.5 * lean;
            p[J.BodyZ] -= 3 * lean;
            p[J.Squash] = 1 + 0.03 * draw - 0.02 * settle;
            // 기다리는 동안 엉덩이가 들썩인다.
            p[J.BodyRoll] = 0.08 * wait * want;
            p[J.Yaw] = 0.03 * wait * want;

            p[J.Mouth] = lean * (0.93 + 0.07 * Wave(t, 2.2));
            p[J.Smile] = 0.35 * lean;
            p[J.Tongue] = 0.20 * lean;
            p[J.Wide] = 0.45 * lean;
            p[J.Blush] += 0.30 * lean;
            var blink = t - 2.6 * Math.Floor(t / 2.6);
            p.Lids(1 - Hill(blink, 1.9, 1.97, 1.99, 2.08));
            AddBoth(p, J.EarL, J.EarR, 0.15 * draw - 0.18 * lean);
            p[J.EarL] += 0.06 * wait * want;
            p[J.EarR] -= 0.06 * wait * want;
            p[J.CheekDrop] = -1.5 * lean + 1.2 * settle;

            // 두 발을 앞으로 모아 받을 준비를 한다.
            MoveHands(p, new V3(13, 34 + 1.2 * want * wait, 44), lean);
            p[J.Toes] = 0.7 * lean;
            AddBoth(p, J.FootLPitch, J.FootRPitch, 0.12 * lean);
            return p;
        }

        static Pose Full(PetView v, double t, double clock)
        {
            var p = Sit(clock, 0.6);
            var on = Hill(t, 0, 0.18, 1.12, 1.46);
            var hold = Hill(t, 0.06, 0.28, 1.14, 1.46);
            var gulp = Hill(t, 0.02, 0.14, 0.16, 0.34);
            var shake = Hill(t, 0.30, 0.42, 0.82, 1.04);
            var sigh = Hill(t, 1.00, 1.14, 1.18, 1.46);

            p[J.HeadY] += 1.5 * gulp - 2 * sigh;
            p[J.HeadPitch] = -0.08 * gulp + 0.10 * sigh;
            p[J.HeadFront] = 0.30 + 0.45 * on;
            p[J.Follow] = 1 - 0.85 * on;
            p[J.Squash] = 1 + 0.03 * gulp - 0.035 * sigh;
            p[J.Belly] += 0.02 * on;
            // 터질 듯 부푼 볼이 바르르 떤다.
            var swell = 0.17 * on + 0.03 * on * Wave(t, 6.5);
            AddBoth(p, J.CheekL, J.CheekR, swell);
            p[J.CheekDrop] = 1.2 * on;
            Wag(p, t - 0.30, 3.6, 1.15 * shake);

            foreach (var hand in new[] { -1, 1 })
            {
                var pat = 0.06 * Wave(t, 6.5) * hand;
                var spot = OnCheek(v, p, hand, new V3(0.05, -0.42 + pat, 0.90));
                MoveTo(p, hand < 0 ? J.HandLX : J.HandRX, spot, hold);
            }
            p[J.Toes] = 0.8 * hold;

            p.Lids(1 - 0.35 * on);
            Shut(p, Hill(t, 0.28, 0.40, 0.84, 1.00), -0.3);
            p[J.Smile] = -0.55 * on;
            p[J.Mouth] = 0.10 * sigh;
            p[J.Sweat] = Hill(t, 0.24, 0.42, 1.08, 1.40);
            p[J.Blush] += 0.5 * on;
            AddBoth(p, J.EarL, J.EarR, 0.32 * on);
            AddBoth(p, J.FootLPitch, J.FootRPitch, -0.18 * shake);
            return p;
        }

        static Pose SpitOut(PetView v, double t, double clock)
        {
            var p = Sit(clock, 0.5);
            var near = Near(v);
            var fill = Hill(t, 0, 0.18, 0.20, 0.30);
            var bend = Hill(t, 0.18, 0.34, 0.88, 1.06);
            var wipe = Hill(t, 0.96, 1.08, 1.26, 1.46);
            var ease = Hill(t, 0.98, 1.12, 1.34, 1.60);

            // 숨을 들이켜고 세 번 나누어 뱉는다.
            var push = Hill(t, 0.26, 0.33, 0.35, 0.46) + Hill(t, 0.44, 0.51, 0.53, 0.64) + Hill(t, 0.62, 0.69, 0.71, 0.86);
            p[J.Pile] = 4 * (0.34 * Rise(t, 0.30, 0.42) + 0.33 * Rise(t, 0.48, 0.60) + 0.33 * Rise(t, 0.66, 0.78));

            p[J.HeadY] += 3 * fill - 19 * bend - 2 * push + 1.5 * ease;
            p[J.HeadZ] += -4 * fill + 14 * bend + 2.5 * push;
            p[J.HeadPitch] = -0.16 * fill + 0.24 * bend + 0.09 * push - 0.07 * ease;
            p[J.HeadFront] = 0.30 + 0.12 * bend;
            p[J.Follow] = 1 - 0.9 * Hill(t, 0, 0.15, 1.1, 1.55);
            p[J.BodyPitch] = -0.10 * fill + 0.55 * bend + 0.05 * push;
            p[J.BodyZ] -= 9 * bend;
            p[J.BodyY] += 1.5 * bend;
            p[J.Squash] = 1 + 0.04 * fill - 0.04 * push + 0.02 * ease;
            p[J.Belly] += 0.03 * fill - 0.05 * push - 0.03 * ease;
            AddBoth(p, J.CheekL, J.CheekR, 0.10 * fill - 0.09 * push);
            p[J.CheekDrop] = 2.5 * push - 1.5 * bend;
            AddBoth(p, J.EarL, J.EarR, 0.20 * bend + 0.22 * push);
            p[J.Tuft] = 0.5 * push * Wave(t, 4);

            p[J.Mouth] = Unit(0.12 * bend + 0.82 * push) + 0.16 * ease * (1 - wipe);
            p[J.Tongue] = 0.45 * push;
            p.Lids(1 - 0.25 * bend);
            Shut(p, Math.Min(1, push), -0.3);
            Shut(p, ease, -0.75);
            p[J.Smile] = -0.2 * bend + 0.6 * ease;
            p[J.Blush] += 0.35 * ease;

            MoveHands(p, new V3(23, 14, 36), bend);
            // 한 발로 입가를 두 번 훔친다.
            var rub = Wave(t - 1.04, 4.5);
            var lip = new V3(5 + 4 * rub, 55 + 1.5 * rub, 45);
            MoveAt(p, J.HandLX, J.HandRX, near, lip, wipe);
            p[J.HeadRoll] = 0.08 * near * wipe * rub;
            p[J.Toes] = 0.6 * bend;
            return p;
        }
    }
}
