using System;
using static Boltagu.Art.Curve;

namespace Boltagu.Art
{
    /// 잡아당기고 콕 찌르고 놀랬을 때.
    static partial class TouchMoods
    {
        static Pose Pinch(PetView v, double t, double clock)
        {
            // 멀리 당길수록 뻑뻑해진다.
            const double Soft = 30;
            var p = Sit(clock, 0.6);
            var length = v.Pull.Length;
            var stretch = Math.Tanh(length / Soft);
            var scale = stretch / Math.Max(length, 1e-6);
            var pullX = v.Pull.X * scale;
            var pullY = v.Pull.Y * scale;
            var side = SideOf(v.Touched, pullX);
            var held = Rise(t, 0, 0.16);
            var tug = stretch * held;
            var tremble = tug * tug * Wave(t, 8.5);
            var struggle = tug * Wave(t, 1.3);

            // 얼굴은 끌려가고 엉덩이는 버틴다.
            p[J.HeadX] = held * (11 * pullX + 1.5 * side) + 0.5 * tremble - 1.2 * struggle * side;
            p[J.HeadY] += held * (-8 * pullY + 1.5);
            p[J.HeadZ] += 2 * tug;
            p[J.HeadRoll] = held * (-0.26 * side * pullY + 0.13 * pullX + 0.04 * side) + 0.012 * tremble;
            p[J.HeadYaw] = held * 0.16 * pullX;
            p[J.HeadPitch] = held * 0.10 * pullY;
            p[J.HeadFront] = Mix(0.30, 0.72, held);
            p[J.HeadSquash] = 1 - 0.05 * tug;
            p[J.Follow] = 1 - 0.8 * held;
            p[J.X] = -2.5 * held * pullX;
            p[J.Roll] = 0.07 * held * pullX;
            p[J.BodyRoll] = -0.12 * held * pullX;
            p[J.BodyY] += -2.5 * held * pullY;
            p[J.Squash] += 0.045 * tug - 0.03 * held * Math.Max(0, pullY);
            AddAt(p, J.CheekL, J.CheekR, side, 0.05 * held + 0.10 * tug);
            AddAt(p, J.CheekL, J.CheekR, -side, -0.05 * tug);

            p.Lids(1);
            AddAt(p, J.LidL, J.LidR, side, -held * (0.45 + 0.55 * Rise(stretch, 0, 0.45)));
            AddAt(p, J.LidL, J.LidR, -side, -0.30 * Rise(tug, 0.35, 0.9));
            p[J.LidBend] = Mix(0.25, -0.22, held);
            p[J.Smile] = -0.45 * held;
            p[J.Mouth] = 0.07 * held + 0.20 * tug + 0.03 * tremble;
            p[J.Teeth] = 0.7 * Rise(tug, 0.2, 0.7);
            p[J.Blush] = 0.45 + 0.35 * held;
            p[J.Sweat] = Rise(tug, 0.45, 0.85);
            AddAt(p, J.EarL, J.EarR, side, 0.30 * held + 0.35 * tug);
            AddAt(p, J.EarL, J.EarR, -side, -0.15 * held + 0.10 * struggle);
            p[J.Tuft] = -0.4 * held * pullX;

            // 잡힌 쪽 발로 볼을 붙들고 다른 발은 떼어 내려고 허우적댄다.
            foreach (var hand in new[] { -1, 1 })
            {
                var own = hand < 0 ? Left(side) : Right(side);
                var hold = OnCheek(v, p, hand, new V3(-0.30, -0.55, 0.78));
                var paddle = OnCheek(v, p, hand, new V3(-0.62, -0.62, 0.48));
                paddle += new V3(4 * hand * struggle, 5 * tug * Wave(t, 2.6), 2 + 3 * tug);
                MoveTo(p, hand < 0 ? J.HandLX : J.HandRX, V3.Mix(paddle, hold, own), held * (0.55 + 0.45 * Rise(stretch, 0, 0.3)));
            }

            AddAt(p, J.FootLY, J.FootRY, -side, tug * (2.5 + 2.5 * Wave(t, 2.6)));
            AddAt(p, J.FootLPitch, J.FootRPitch, -side, -0.45 * tug);
            AddAt(p, J.FootLPitch, J.FootRPitch, side, 0.12 * tug);
            p[J.Toes] = 0.9 * tug;
            return p;
        }

        static Pose Boop(double t, double clock)
        {
            var p = Sit(clock);
            var hit = Hill(t, 0, 0.07, 0.15, 0.32);
            var stare = Hill(t, 0.03, 0.12, 0.26, 0.36);
            var blink = Hill(t, 0.27, 0.33, 0.36, 0.44);
            var wiggle = Hill(t, 0.34, 0.42, 0.52, 0.62);
            var gather = Hill(t, 0.48, 0.57, 0.58, 0.65);
            var shake = Hill(t, 0.58, 0.64, 0.70, 0.86);

            // 코를 따라 얼굴이 뒤로 밀렸다가 돌아온다.
            p[J.HeadZ] += -6 * hit + 2 * wiggle;
            p[J.HeadY] += 1.5 * hit + 1.5 * gather - 2.5 * shake;
            p[J.HeadPitch] = -0.07 * hit + 0.13 * stare + 0.05 * wiggle - 0.12 * gather + 0.16 * shake;
            p[J.HeadSquash] = 1 - 0.06 * hit + 0.02 * gather - 0.03 * shake;
            p[J.HeadFront] = 0.30 + 0.40 * Hill(t, 0, 0.12, 0.6, 0.88);
            p[J.Follow] = 1 - 0.8 * Hill(t, 0, 0.1, 0.6, 0.88);
            p[J.BodyPitch] = -0.05 * hit;
            p[J.Squash] = 1 - 0.03 * hit + 0.02 * gather - 0.03 * shake;
            p[J.Nose] = 2.0 * hit + 1.1 * wiggle * Wave(t, 9) + 0.8 * gather;
            Wag(p, t, 9, 0.55 * shake);

            p.Lids(1);
            Shut(p, Math.Max(blink, Hill(t, 0.55, 0.61, 0.70, 0.80)), -0.25);
            p[J.Wide] = 0.55 * stare;
            p[J.Mouth] = 0.10 * stare + 0.10 * gather + 0.14 * shake;
            p[J.Smile] = -0.25 * stare + 0.3 * Hill(t, 0.7, 0.78, 0.8, 0.9);
            p[J.Blush] += 0.3 * Hill(t, 0.05, 0.2, 0.6, 0.9);
            AddBoth(p, J.EarL, J.EarR, 0.35 * hit - 0.18 * stare + 0.25 * shake);
            AddBoth(p, J.CheekL, J.CheekR, 0.05 * hit + 0.05 * gather);

            MoveHands(p, new V3(17, 42, 34), Hill(t, 0.01, 0.09, 0.22, 0.42));
            // 재채기처럼 터질 때 두 발을 입가로 모은다.
            MoveHands(p, new V3(9, 46, 41), Hill(t, 0.44, 0.58, 0.68, 0.88));
            p[J.Toes] = 0.8 * hit;
            AddBoth(p, J.FootLPitch, J.FootRPitch, -0.25 * hit - 0.15 * shake);
            return p;
        }

        static Pose EarFlick(PetView v, double t, double clock)
        {
            var p = Sit(clock);
            var side = SideOf(v.Touched, Near(v));
            var on = Hill(t, 0, 0.05, 0.36, 0.6);
            // 손가락을 털어 내듯 세 번, 갈수록 작게 턴다.
            var flick = Math.Max(0, Wave(t - 0.03, 7.5)) * Hill(t, 0.03, 0.06, 0.30, 0.46);
            var duck = Hill(t, 0.02, 0.12, 0.22, 0.45);
            var shake = Hill(t, 0.26, 0.34, 0.42, 0.62);

            AddAt(p, J.EarL, J.EarR, side, 0.18 * on + 0.95 * flick);
            AddAt(p, J.EarL, J.EarR, -side, -0.22 * on);
            p[J.HeadRoll] = 0.17 * side * duck;
            p[J.HeadX] = -2.5 * side * duck;
            p[J.HeadY] -= 2.2 * duck;
            p[J.HeadPitch] = 0.05 * duck;
            p[J.BodyRoll] = 0.04 * side * duck;
            p[J.Tuft] = -0.5 * side * flick;
            Wag(p, t, 7.5, 0.42 * shake);

            p.Lids(1);
            AddAt(p, J.LidL, J.LidR, side, -Hill(t, 0.02, 0.08, 0.34, 0.48));
            p[J.LidBend] = Mix(0.25, -0.3, on);
            p[J.Smile] = -0.2 * Hill(t, 0.02, 0.1, 0.3, 0.45) + 0.25 * Hill(t, 0.4, 0.5, 0.56, 0.7);
            p[J.Nose] = 0.5 * on * Wave(t, 7);
            MoveAt(p, J.HandLX, J.HandRX, side, new V3(14, 43, 35), Hill(t, 0.05, 0.18, 0.3, 0.58));
            return p;
        }

        static Pose HighFive(PetView v, double t, double clock)
        {
            const double Clap = 0.46;
            var p = Sit(clock);
            var side = SideOf(v.Touched, Near(v));
            var full = Unit(v.Cheeks);
            var crouch = Hill(t, 0, 0.12, 0.14, 0.30);
            var raise = Hill(t, 0.12, 0.34, 0.66, 0.98);
            var swing = Hill(t, 0.36, Clap, Clap + 0.02, 0.62);
            var bounce = Ring(t, Clap, 3.2, 6);
            var proud = Hill(t, 0.62, 0.82, 1.10, 1.38);

            p[J.Squash] = 1 - 0.06 * crouch + 0.05 * raise - 0.07 * bounce + 0.03 * proud;
            p[J.Y] = 5 * Hill(t, 0.40, 0.50, 0.50, 0.62);
            p[J.BodyY] += 1.5 * raise + proud;
            p[J.BodyPitch] = -0.07 * proud;
            p[J.BodyRoll] = 0.10 * side * raise;
            p[J.Belly] += 0.03 * proud;
            p[J.HeadY] += -3 * crouch + 2.5 * raise + 2.5 * proud;
            p[J.HeadPitch] = 0.05 * crouch - 0.06 * raise - 0.15 * proud;
            p[J.HeadRoll] = 0.10 * side * raise - 0.05 * side * swing + 0.05 * Wave(t, 2.4) * proud;
            p[J.HeadX] = -2.5 * side * raise;
            p[J.HeadFront] = 0.30 + 0.35 * Hill(t, 0.05, 0.3, 1.0, 1.36);
            p[J.Follow] = 1 - 0.6 * Hill(t, 0.05, 0.3, 1.0, 1.36);

            // 볼 바깥으로 돌려 올려야 가득 찬 볼을 뚫지 않는다.
            var high = new V3(33 + 10 * full, 70 - 9 * full + 5 * swing, 38 + 11 * full + 7 * swing + 3 * bounce);
            MoveAt(p, J.HandLX, J.HandRX, side, high, raise);
            MoveAt(p, J.HandLX, J.HandRX, -side, new V3(13, 41, 34), raise);
            MoveHands(p, new V3(17, 34, 35), proud * (1 - raise));
            p[J.Toes] = raise;

            p.Lids(1);
            Shut(p, Hill(t, 0.40, 0.50, 1.02, 1.22), -0.8);
            p[J.Wide] = 0.30 * Hill(t, 0.04, 0.2, 0.36, 0.46);
            p[J.Smile] = 0.6 * Hill(t, 0.10, 0.34, 1.10, 1.38);
            p[J.Mouth] = 0.40 * Hill(t, 0.36, 0.48, 0.66, 0.86);
            p[J.Blush] += 0.4 * Hill(t, 0.4, 0.6, 1.0, 1.38);
            AddBoth(p, J.EarL, J.EarR, 0.15 * crouch - 0.22 * raise + 0.25 * bounce);
            p[J.CheekDrop] = -2.5 * bounce;
            p[J.Tuft] = 0.6 * bounce * side;
            AddAt(p, J.FootLPitch, J.FootRPitch, -side, -0.35 * swing);
            return p;
        }

        static Pose Startle(double t, double clock)
        {
            var p = Sit(clock, 0.4);
            var crouch = Hill(t, 0, 0.04, 0.05, 0.10);
            var jump = Hill(t, 0.04, 0.17, 0.18, 0.34);
            var fluff = Hill(t, 0.03, 0.14, 0.40, 0.66);
            var land = Hill(t, 0.30, 0.37, 0.38, 0.52);
            var relief = Hill(t, 0.46, 0.58, 0.64, 0.80);

            p[J.Y] = 15 * jump;
            p[J.Size] = 1 + 0.035 * fluff;
            p[J.Belly] = 1 + 0.05 * fluff - 0.02 * relief;
            p[J.Squash] = 1 - 0.07 * crouch + 0.09 * jump - 0.13 * land - 0.04 * relief;
            p[J.HeadY] += 3 * jump - 2 * land - 3 * relief;
            p[J.HeadPitch] = -0.08 * jump + 0.09 * relief;
            p[J.HeadSquash] = 1 + 0.04 * jump;
            p[J.HeadFront] = 0.30 + 0.3 * fluff;
            AddBoth(p, J.CheekL, J.CheekR, 0.07 * fluff);
            // 털이 곤두선 채 바들바들 떤다.
            p[J.HeadX] = 0.6 * fluff * (1 - jump) * Wave(t, 13);
            p[J.Tuft] = 0.55 * fluff * Wave(t, 9);
            AddBoth(p, J.EarL, J.EarR, -0.45 * fluff + 0.3 * relief);

            MoveHands(p, new V3(26, 50, 34), jump);
            MoveHands(p, new V3(12, 45, 37), land);
            MoveHands(p, new V3(6.5, 38 - relief, 36), relief);
            MoveFeet(p, new V3(25, 5, 24), jump);
            AddBoth(p, J.FootLPitch, J.FootRPitch, 0.45 * jump);
            p[J.Toes] = fluff;

            p[J.Wide] = 0.95 * fluff;
            p.Lids(1 - 0.75 * relief);
            p[J.LidBend] = 0.25 + 0.15 * relief;
            p[J.Mouth] = 0.34 * Hill(t, 0.04, 0.12, 0.30, 0.46) + 0.12 * relief;
            p[J.Smile] = -0.4 * fluff + 0.2 * relief;
            p[J.Sweat] = Hill(t, 0.34, 0.46, 0.60, 0.78);
            return p;
        }

        static Pose Sulk(PetView v, double t, double clock)
        {
            var p = Sit(clock, 1.5);
            var hurt = Rise(t, 0, 0.18);
            var away = Hill(t, 0.22, 0.68, 2.92, 3.42);
            var peek = Hill(t, 1.38, 1.72, 2.12, 2.34);
            var huff = Hill(t, 2.16, 2.32, 2.36, 2.72);
            var firstHuff = Hill(t, 0.72, 0.86, 0.90, 1.20);
            var over = Hill(t, 0, 0.18, 2.95, 3.45);

            // 엉덩이를 들썩이며 돌아앉는다.
            p[J.Yaw] = v.Facing * (1.75 * away - 0.34 * peek + 0.14 * huff - 0.08 * Hill(t, 0.10, 0.2, 0.2, 0.32));
            p[J.Y] = 3 * Hill(t, 0.24, 0.36, 0.36, 0.48) + 3 * Hill(t, 0.48, 0.58, 0.58, 0.70) + 2.5 * Hill(t, 3.0, 3.14, 3.14, 3.28);
            p[J.Squash] = 1 - 0.035 * over - 0.06 * firstHuff - 0.07 * huff;
            p[J.Belly] += 0.05 * over + 0.04 * (firstHuff + huff);
            p[J.BodyY] += 1.5 * (firstHuff + huff);
            p[J.HeadY] += -3 * over + 3 * (firstHuff + huff);
            p[J.HeadPitch] = 0.07 * over - 0.22 * (firstHuff + huff);
            p[J.HeadFront] = Mix(0.30, 0, away);
            p[J.HeadYaw] = -v.Facing * (1.75 * peek - 0.12 * huff);
            p[J.HeadRoll] = 0.13 * v.Facing * peek;
            p[J.HeadZ] -= 2 * peek;
            p[J.Follow] = Mix(1, 0.15, over);
            AddBoth(p, J.CheekL, J.CheekR, 0.16 * over + 0.05 * (firstHuff + huff));
            p[J.CheekDrop] = 2.5 * (firstHuff + huff);

            AddBoth(p, J.EarL, J.EarR, 0.42 * over - 0.45 * peek + 0.15 * huff);
            p[J.Tuft] = 0.5 * v.Facing * (Ring(t, 0.66, 2.8, 5) - Ring(t, 2.3, 2.8, 5));

            p.Lids(1 - 0.38 * hurt * (1 - Rise(t, 3.0, 3.4)));
            p[J.LidBend] = 0.25;
            Shut(p, Math.Max(Hill(t, 0.66, 0.8, 1.2, 1.4), Hill(t, 2.12, 2.24, 2.7, 3.0)), 0.3);
            p[J.Smile] = -0.55 * over;
            p[J.Mouth] = 0.08 * (firstHuff + huff);
            p[J.Blush] += 0.35 * over;
            // 팔짱을 끼듯 앞발을 가슴에 포갠다.
            MoveTo(p, J.HandLX, new V3(-4, 38, 36), over);
            MoveTo(p, J.HandRX, new V3(5, 36, 38), over);
            var tap = Hill(t, 1.45, 1.6, 2.0, 2.15) * Math.Max(0, Wave(t, 5));
            AddAt(p, J.FootLPitch, J.FootRPitch, Near(v), -0.4 * tap);
            return p;
        }

        static Pose Hear(double t, double clock)
        {
            var p = Sit(clock, 0.4);
            var dip = Hill(t, 0, 0.05, 0.06, 0.14);
            var alert = Rise(t, 0.05, 0.17) * (1 - 0.8 * Rise(t, 0.50, 0.70));
            var ready = Hill(t, 0.30, 0.46, 0.56, 0.70);
            var spring = Ring(t, 0.15, 4.5, 9) * (1 - Rise(t, 0.5, 0.7));

            p[J.HeadY] += -2.5 * dip + 7 * alert + 2 * spring - 2.5 * ready;
            p[J.BodyY] += 3.5 * alert - 1.5 * ready;
            p[J.Squash] = 1 - 0.03 * dip + 0.055 * alert + 0.03 * spring - 0.03 * ready;
            p[J.Belly] -= 0.03 * alert;
            p[J.HeadPitch] = 0.07 * dip - 0.05 * alert;
            p[J.HeadRoll] = 0.07 * spring;
            p[J.HeadFront] = 0.30 + 0.15 * alert;
            // 귀가 고개보다 먼저 선다.
            AddBoth(p, J.EarL, J.EarR, 0.12 * dip - 0.48 * Rise(t, 0.02, 0.10) * (1 - Rise(t, 0.54, 0.70)) - 0.2 * spring);
            p[J.Tuft] = 0.5 * spring;
            p[J.BodyPitch] = 0.14 * ready;
            p[J.HeadZ] += 5 * ready;

            MoveHands(p, new V3(9, 42, 34), alert);
            MoveHands(p, new V3(13, 34, 38), ready);
            p[J.FootLZ] -= 5 * ready;
            AddAt(p, J.FootLPitch, J.FootRPitch, -1, 0.25 * ready);

            p.Lids(1 - Hill(t, 0, 0.04, 0.05, 0.10));
            p[J.Wide] = 0.55 * alert;
            p[J.Mouth] = 0.12 * Hill(t, 0.08, 0.16, 0.34, 0.5);
            p[J.Smile] = 0.35 * Hill(t, 0.2, 0.34, 0.54, 0.7);
            p[J.Nose] = 0.5 * alert * Wave(t, 8);
            return p;
        }
    }
}
