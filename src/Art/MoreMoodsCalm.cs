using System;
using static Boltagu.Art.Curve;

namespace Boltagu.Art
{
    /// 혼자 있을 때 하는 느긋한 짓.
    static partial class MoreMoods
    {
        static Pose Yawn(double t, double clock, double full)
        {
            var p = Sit(clock, 0.6);
            var sleepy = Keys(t, 0, 0, 0.35, 1, 1.45, 1, 1.75, 0);
            var wide = Keys(t, 0.28, 0, 0.5, 0.35, 0.62, 0.3, 0.95, 1.05, 1.1, 1, 1.32, 1, 1.55, 0);
            var quiver = Hill(t, 0.85, 1, 1.25, 1.4) * Wave(t, 9);
            var drop = Hill(t, 1.45, 1.58, 1.62, 1.85);

            p[J.Follow] = 1 - 0.8 * sleepy;
            p[J.Pitch] = -0.15 * wide + 0.05 * drop;
            p[J.Squash] = 1 - 0.03 * Hill(t, 0, 0.25, 0.3, 0.55) + 0.055 * wide - 0.035 * drop;
            p[J.Belly] += 0.045 * wide - 0.03 * drop;
            p[J.HeadPitch] = 0.09 * Hill(t, 0, 0.25, 0.3, 0.6) - 0.36 * wide + 0.12 * drop;
            p[J.HeadY] += 3 * wide - 2 * drop + 0.3 * quiver;
            p[J.HeadZ] -= 3 * wide;
            p[J.HeadRoll] = 0.10 * wide + 0.03 * quiver;
            p[J.HeadSquash] = 1 + 0.05 * wide;

            // 빈 볼 옆으로는 기지개처럼 뻗고, 볼이 가득하면 볼 앞에서 편다.
            PullHands(p, Mix(36, 27, full) + 0.5 * quiver, Mix(70, 45, full), Mix(24, 52, full), wide);
            p[J.FootLPitch] = -0.45 * wide + 0.06 * quiver;
            p[J.FootRPitch] = -0.45 * wide - 0.06 * quiver;

            p[J.Mouth] = wide;
            p[J.Tongue] = 0.75 * wide;
            p[J.Smile] = -0.1 * wide;
            Ears(p, 0.42 * wide + 0.05 * quiver, 0.42 * wide - 0.05 * quiver);
            p[J.CheekL] = -0.06 * wide;
            p[J.CheekR] = -0.06 * wide;

            // 눈물이 맺혀 두 번 깜빡이고 입맛을 다신다.
            p.Lids(1 - 0.45 * Hill(t, 0, 0.25, 0.4, 0.5));
            Squeeze(p, Rise(t, 0.4, 0.75) * (1 - Rise(t, 1.5, 1.68)));
            var blink = Math.Max(Hill(t, 1.74, 1.80, 1.83, 1.92), Hill(t, 1.98, 2.04, 2.07, 2.16));
            p[J.LidL] *= 1 - blink;
            p[J.LidR] *= 1 - blink;
            var smack = Hill(t, 1.62, 1.72, 2.05, 2.2);
            p[J.Mouth] += 0.16 * smack * (0.5 + 0.5 * Wave(t, 5));
            p[J.CheekDrop] = 1.2 * smack * Wave(t, 5, 0.2);
            p[J.Smile] += 0.35 * Hill(t, 1.7, 1.9, 2.15, 2.4);
            return p;
        }

        static Pose Stretch(double t, double clock, double full)
        {
            var down = Keys(t, 0, 0, 0.12, -0.08, 0.5, 1.06, 0.65, 1, 1.12, 1, 1.4, 0);
            var leg = Keys(t, 1.2, 0, 1.55, 1.08, 1.66, 1, 1.86, 1, 2.06, 0);
            var stand = Rise(t, 0.04, 0.34) * (1 - Rise(t, 2.28, 2.56));
            var strain = Hill(t, 0.6, 0.75, 1.0, 1.15) + Hill(t, 1.55, 1.66, 1.8, 1.95);
            var tremble = strain * Wave(t, 10);
            var shake = Hill(t, 1.98, 2.08, 2.24, 2.4);

            var sit = Sit(clock);
            var low = Pose.OnAllFours();
            Breathe(low, clock, 0.6);
            low[J.Turn] = Mix(1.22, 1.05, down);

            // 가슴은 바닥까지 낮추고 엉덩이는 하늘로.
            low[J.BodyPitch] += 0.52 * down - 0.10 * leg;
            low[J.BodyY] += 8 * down + 2 * leg;
            low[J.BodyZ] += -5 * down + 7 * leg;
            low[J.HeadY] += (-15 + 7 * full) * down + 5 * leg;
            low[J.HeadZ] += 9 * down + 9 * leg;
            low[J.HeadPitch] = -0.20 * down - 0.20 * leg + 0.02 * tremble;
            low[J.HeadRoll] = 0.05 * tremble + 0.05 * leg;
            low[J.HeadFront] = 0.18 + 0.12 * down;
            low[J.Follow] = 0.4;
            PullHands(low, 16 + 12 * full, 5.5, 58, down);
            PullFeet(low, 25, 5.5, -29, down);
            low[J.HandLZ] += 5 * leg;
            low[J.HandRZ] += 5 * leg;

            // 뒷다리 하나를 뒤로 쭉 뻗고 발끝을 떤다.
            Pull(low, J.FootLX, -25, 24 + 1.2 * tremble, -66, leg);
            low[J.FootLPitch] = 1.9 * leg + 0.12 * tremble;
            low[J.BodyRoll] = -0.05 * leg;

            low.Lids(Blink(clock));
            Beam(low, Math.Max(Unit(down), Unit(leg)));
            low[J.Mouth] = 0.42 * Hill(t, 0.45, 0.65, 1.0, 1.2);
            low[J.Tongue] = 0.4 * Hill(t, 0.45, 0.65, 1.0, 1.2);
            Ears(low, 0.40 * down + 0.25 * leg, 0.40 * down + 0.25 * leg);

            var p = Pose.Mix(sit, low, stand);
            Shake(p, t, shake);
            Squeeze(p, 0.9 * shake);
            p[J.Y] += 4 * Hill(t, 2.28, 2.38, 2.4, 2.5);
            p[J.Squash] -= 0.05 * Hill(t, 2.46, 2.51, 2.53, 2.6);
            p[J.Smile] = Mix(p[J.Smile], 0.5, Hill(t, 2.0, 2.2, 2.4, 2.6));
            p[J.Blush] += 0.2 * Hill(t, 0.5, 0.8, 2.3, 2.6);
            return p;
        }

        static Pose Scratch(double t, double clock, double full)
        {
            var p = Sit(clock, 0.5);
            var lean = Keys(t, 0, 0, 0.12, -0.12, 0.42, 1.05, 0.55, 1, 1.72, 1, 1.98, -0.06, 2.15, 0);
            var busy = Hill(t, 0.36, 0.48, 1.6, 1.74);
            // 한바탕 긁고 한 번 쉰 뒤 더 세게 긁는다.
            var drum = busy * (1 - 0.85 * Hill(t, 0.98, 1.05, 1.1, 1.18)) * Wave(t, 8.5);
            var bliss = Rise(t, 0.45, 0.7) * (1 - Rise(t, 1.7, 1.95));

            p[J.Follow] = 1 - 0.9 * Unit(lean);
            p[J.Turn] = 0.70 - 0.12 * lean;
            p[J.Roll] = -0.10 * lean;
            p[J.X] = 4 * lean;
            p[J.BodyRoll] = 0.10 * lean;
            p[J.HeadRoll] = 0.42 * lean + 0.035 * drum;
            p[J.HeadPitch] = 0.05 * lean + 0.02 * drum;
            p[J.HeadX] = -5 * lean + 0.7 * drum;
            p[J.HeadY] -= 3 * lean;
            p[J.HeadYaw] = 0.12 * lean;

            var itch = Mix(-37, -61, full);
            var spot = OnHead(p, itch, Mix(10, -30, full), Mix(-3, 4, full));
            Pull(p, J.FootLX, spot.X - 1.5 + 2.5 * drum, spot.Y - 4 + 6 * drum, spot.Z + 2 + 2 * drum, Unit(lean));
            p[J.FootLPitch] = -1.25 * lean + 0.45 * drum;
            p[J.FootRX] += 4 * lean;
            Pull(p, J.HandRX, 24, 14, 34, Unit(lean));
            Pull(p, J.HandLX, -11, 35 + 1.0 * drum, 36, Unit(lean));

            p[J.EarL] = 0.35 * lean + 0.35 * drum;
            p[J.EarR] = 0.12 * bliss;
            p[J.CheekDrop] = 1.8 * drum;
            p[J.CheekL] = 0.04 * drum;
            p[J.Tuft] = 0.25 * drum;

            // 긁는 쪽 눈은 거의 감기고 다른 쪽은 게슴츠레하다.
            p[J.LidL] *= 1 - 0.95 * bliss;
            p[J.LidR] *= 1 - 0.55 * bliss;
            p[J.LidBend] = Mix(0.25, 0.4, bliss);
            p[J.Smile] = 0.55 * bliss;
            p[J.Mouth] = 0.14 * bliss * (1 + 0.6 * drum);
            p[J.Tongue] = 0.5 * Hill(t, 1.1, 1.3, 1.55, 1.75);
            p[J.Blush] += 0.35 * bliss;

            var done = Hill(t, 1.82, 1.9, 1.98, 2.14);
            Shake(p, t, 0.6 * done);
            return p;
        }

        static Pose Sniff(double t, double clock, double full)
        {
            var p = Sit(clock, 0.6);
            var up = Keys(t, 0, 0, 0.14, -0.14, 0.5, 1.08, 0.64, 1, 2.52, 1, 2.8, -0.08, 2.95, 0);
            var left = Hill(t, 0.62, 0.8, 1.08, 1.28);
            var right = Hill(t, 1.12, 1.32, 1.6, 1.82);
            var high = Hill(t, 1.66, 1.9, 2.3, 2.52);
            var burst = Math.Max(Math.Max(Hill(t, 0.76, 0.82, 1.02, 1.1), Hill(t, 1.28, 1.34, 1.54, 1.62)), Hill(t, 1.86, 1.92, 2.26, 2.36));
            var sniff = burst * Wave(t, 7);

            p[J.Follow] = 1 - 0.75 * Unit(up);
            p[J.Turn] = 0.70 - 0.15 * up;
            p[J.Squash] = 1 + 0.07 * up;
            p[J.BodyY] += 8 * up;
            p[J.BodyZ] += 1 * up;
            p[J.BodyPitch] = -0.05 * up;
            p[J.Belly] -= 0.05 * up - 0.02 * sniff;
            p[J.HeadY] += 11 * up + 2 * high + 0.6 * sniff;
            p[J.HeadZ] += 2 * up;
            p[J.X] = 1.4 * up * Wave(t, 0.55);
            p[J.Roll] = 0.022 * up * Wave(t, 0.8);

            p[J.HeadYaw] = -0.50 * left + 0.42 * right;
            p[J.HeadRoll] = 0.12 * left - 0.13 * right;
            p[J.HeadPitch] = -0.08 * up - 0.34 * high + 0.05 * (left + right) - 0.045 * sniff;

            // 손목을 늘어뜨린 채 가슴 앞에 둔다.
            Pull(p, J.HandLX, -11 - 3 * full, 46 + 0.8 * sniff, 37 + 2 * full, Unit(up));
            Pull(p, J.HandRX, 9 + 3 * full, 44 - 0.8 * sniff, 37 + 2 * full, Unit(up));
            PullFeet(p, 16, 5.5, 19, Unit(up));

            p[J.Nose] = 1.1 * sniff;
            p[J.CheekL] = 0.035 * sniff;
            p[J.CheekR] = 0.035 * sniff;
            p[J.Wide] = 0.22 * up;
            p[J.Smile] = 0.25 * Hill(t, 2.2, 2.4, 2.7, 2.95);
            Ears(p, -0.26 * up + 0.10 * left, -0.26 * up + 0.10 * right);
            p[J.EarL] += 0.3 * Hill(t, 1.42, 1.47, 1.49, 1.6);
            p[J.Mouth] = 0.10 * high * (0.5 + 0.5 * Wave(t, 3.5));
            return p;
        }

        static Pose Sneeze(double t, double clock, double full)
        {
            var p = Sit(clock, 0.4);
            var tickle = Hill(t, 0.02, 0.12, 0.6, 0.78);
            var breath = Keys(t, 0.2, 0, 0.36, 0.45, 0.44, 0.38, 0.62, 0.8, 0.68, 0.75, 0.77, 1.08, 0.80, 1, 0.94, 0);
            var blow = Hill(t, 0.83, 0.96, 0.98, 1.16);
            var knock = Keys(t, 0.87, 0, 1.0, 1, 1.1, 0.9, 1.34, 0);
            var dazed = Hill(t, 0.98, 1.06, 1.2, 1.32);
            var rub = Hill(t, 1.18, 1.27, 1.42, 1.55);

            p[J.Follow] = 1 - 0.8 * Rise(t, 0, 0.2) * (1 - Rise(t, 1.35, 1.6));
            p[J.X] = -8 * knock;
            p[J.Y] = 7 * Hill(t, 0.87, 0.94, 0.95, 1.05);
            p[J.Pitch] = -0.11 * breath + 0.16 * blow;
            p[J.Squash] = 1 + 0.06 * breath - 0.12 * blow + 0.05 * Ring(t, 1.05, 4, 9);
            p[J.Belly] += 0.05 * breath - 0.04 * blow;
            p[J.HeadPitch] = 0.05 * tickle * Wave(t, 5) - 0.36 * breath + 0.42 * blow;
            p[J.HeadZ] += -4 * breath + 9 * blow;
            p[J.HeadY] += 3 * breath - 7 * blow;
            p[J.HeadRoll] = 0.05 * tickle + 0.10 * dazed * Wave(t, 3.2);

            p[J.Nose] = 1.2 * tickle * Wave(t, 8) + 1.2 * breath;
            p[J.CheekL] = 0.05 * breath - 0.08 * blow;
            p[J.CheekR] = 0.05 * breath - 0.08 * blow;
            p[J.CheekDrop] = 3.5 * blow + 2.5 * Ring(t, 1.0, 4.5, 7);
            p[J.Mouth] = 0.60 * breath + 0.42 * blow;
            p[J.Smile] = -0.25 * breath;

            PullHands(p, 16 + 6 * full, 44, 40 + 6 * full, Unit(breath));
            PullHands(p, 20 + 8 * full, 34, 40, blow);
            p[J.FootLPitch] = -0.9 * blow;
            p[J.FootRPitch] = -0.9 * blow;
            Ears(p, -0.25 * breath + 0.75 * blow + 0.3 * Ring(t, 1.0, 5, 8), -0.25 * breath + 0.75 * blow + 0.3 * Ring(t, 1.02, 5, 8));
            p[J.Tuft] = 0.5 * Ring(t, 0.9, 4, 5);

            p.Lids(1 - 0.35 * tickle);
            Squeeze(p, Math.Max(0.9 * Unit(breath) * Rise(t, 0.5, 0.75), Hill(t, 0.8, 0.86, 1.0, 1.06)));
            var blink = Hill(t, 1.13, 1.18, 1.2, 1.27);
            p[J.LidL] *= 1 - blink;
            p[J.LidR] *= 1 - blink;
            p[J.Wide] = 0.35 * dazed;

            var wipe = Wave(t, 6);
            Pull(p, J.HandLX, OnHead(p, -4 + 3.5 * wipe, -9, 43), rub);
            p[J.Nose] += 0.9 * rub * wipe;
            p[J.HeadRoll] += 0.05 * rub * wipe;
            p[J.LidL] *= 1 - 0.6 * rub;
            p[J.LidR] *= 1 - 0.6 * rub;
            p[J.Blush] += 0.35 * Rise(t, 0.9, 1.0) * (1 - Rise(t, 1.35, 1.6));
            return p;
        }

        /// 씨앗 더미가 놓이는 자리.
        const double PileX = 0, PileY = 6, PileZ = 46;
        /// 볼에서 꺼내는 씨앗의 수, 하나를 꺼내는 시간과 다시 넣는 시간.
        const int Counted = 3;
        const double TakeFrom = 0.2, Take = 0.56, PointFrom = 1.98, PointEach = 0.3, StuffFrom = 3.24, StuffEach = 0.25;

        static Pose Count(double t, double clock, double full)
        {
            var p = Sit(clock, 0.5);
            var bent = Rise(t, 0, 0.25) * (1 - Rise(t, 4.1, 4.4));
            p[J.Follow] = 1 - 0.85 * bent;
            p[J.Turn] = 0.70 - 0.25 * bent;
            p[J.HeadPitch] = 0.10 * bent;
            p[J.HeadY] -= 1.5 * bent;
            PullFeet(p, 25, 5.5, 24, bent);

            double pile = 0;
            double taken = 0;
            for (int i = 0; i < Counted; i++)
            {
                TakeOut(p, t - TakeFrom - i * Take, full);
                PointAt(p, t - PointFrom - i * PointEach, i);
                PutBack(p, t - StuffFrom - i * StuffEach, i, full);
                var back = StuffFrom + i * StuffEach;
                pile += Rise(t, TakeFrom + i * Take + 0.42, TakeFrom + i * Take + 0.47) - Rise(t, back, back + 0.05);
                taken += Rise(t, TakeFrom + i * Take + 0.08, TakeFrom + i * Take + 0.24) - Rise(t, back + 0.14, back + 0.22);
            }
            p[J.Pile] = pile;
            p[J.CheekL] -= Mix(0.04, 0.11, full) * taken;

            // 다 세고는 턱을 들고 뿌듯해한다.
            var proud = Hill(t, 2.86, 2.98, 3.14, 3.26);
            p[J.HeadPitch] += -0.24 * proud + 0.16 * proud * Wave(t - 2.9, 5);
            p[J.HeadY] += 3 * proud;
            p[J.Squash] += 0.03 * proud;
            p[J.Belly] += 0.03 * proud;
            PullHands(p, 27, 30, 26, proud);
            Beam(p, proud);

            var happy = Hill(t, 3.95, 4.08, 4.24, 4.42);
            PullHands(p, 20 + 8 * full, 50 + 1.5 * Wave(t, 6), 38 + 12 * full, happy);
            Beam(p, happy);
            p[J.Blush] += 0.35 * Math.Max(proud, happy);
            p[J.CheekDrop] += 1.8 * Ring(t, 4.0, 5, 6);
            return p;
        }

        /// 볼에서 씨앗 하나를 밀어 내어 앞에 놓는다.
        static void TakeOut(Pose p, double t, double full)
        {
            var reach = Hill(t, -0.12, 0.06, 0.16, 0.42);
            var push = Hill(t, 0.0, 0.1, 0.14, 0.24);
            p[J.HeadRoll] += 0.13 * reach;
            p[J.HeadPitch] += 0.16 * Hill(t, 0.18, 0.36, 0.42, 0.56);
            p[J.Mouth] += 0.45 * Hill(t, 0.04, 0.12, 0.18, 0.28);
            p[J.CheekL] -= 0.07 * push;
            p[J.CheekDrop] += 1.6 * push;
            p[J.LidL] *= 1 - 0.5 * push;

            // 가까운 손은 볼을 밀고, 먼 손은 입에서 받아 내려놓는다.
            Pull(p, J.HandLX, OnHead(p, -27 - 14 * full + 3 * push, -18, 28 + 6 * full), Hill(t, -0.12, 0.02, 0.18, 0.34));
            var carry = Rise(t, 0.16, 0.42);
            var mouth = OnHead(p, 4, -17, 42);
            var at = V3.Mix(mouth, new V3(PileX, PileY + 3, PileZ), carry);
            at = new V3(at.X, at.Y, at.Z + 5 * Math.Sin(Math.PI * carry));
            Pull(p, J.HandRX, at.X + 5.5, at.Y + 0.5, at.Z - 3, Hill(t, -0.04, 0.1, 0.44, 0.56));
            var shown = Rise(t, 0.08, 0.16) * (1 - Rise(t, 0.43, 0.48));
            if (shown <= 0) return;
            p[J.Seed] = 0.8 * shown;
            p.Point(J.SeedX, at.X, at.Y, at.Z);
            p[J.SeedPitch] = Mix(-0.6, -1.4, carry);
            p[J.SeedRoll] = 0.4 - 0.6 * carry;
        }

        /// 하나, 둘, 셋.
        static void PointAt(Pose p, double t, int i)
        {
            var on = Hill(t, -0.08, 0.06, 0.18, 0.32);
            var tap = Hill(t, 0.04, 0.12, 0.13, 0.22);
            var x = 9.0 * (i - 1);
            Pull(p, J.HandLX, x - 5, 25 - 7 * tap, PileZ - 4, on);
            p[J.HeadPitch] += 0.12 * tap + 0.05 * on;
            p[J.HeadYaw] += 0.12 * (i - 1) * on;
            p[J.HeadRoll] += 0.05 * (i - 1) * on;
            p[J.Mouth] += 0.30 * tap;
            p[J.EarL] += 0.15 * tap;
            p[J.EarR] += 0.15 * tap;
        }

        static void PutBack(Pose p, double t, int i, double full)
        {
            var on = Hill(t, -0.1, 0.02, 0.16, 0.3);
            var lift = Rise(t, 0.02, 0.15);
            var bite = Hill(t, 0.1, 0.15, 0.17, 0.27);
            p[J.HeadPitch] += 0.16 * Hill(t, -0.1, 0.0, 0.04, 0.14) - 0.06 * bite;
            p[J.Mouth] += 0.6 * Hill(t, 0.05, 0.13, 0.16, 0.24);
            p[J.CheekL] += 0.12 * bite;
            p[J.CheekDrop] += 1.5 * bite;
            p[J.HeadRoll] += 0.07 * (i % 2 == 0 ? 1 : -1) * bite;
            var at = V3.Mix(new V3(PileX, PileY + 3, PileZ), OnHead(p, -2, -16, 40), lift);
            Pull(p, J.HandLX, at.X - 6, at.Y - 1, at.Z - 2, on);
            Pull(p, J.HandRX, at.X + 6, at.Y - 1, at.Z - 2, on);
            var shown = Rise(t, -0.03, 0.03) * (1 - Rise(t, 0.14, 0.19));
            if (shown <= 0) return;
            p[J.Seed] = 0.8 * shown;
            p.Point(J.SeedX, at.X, at.Y, at.Z);
            p[J.SeedPitch] = Mix(-1.4, -0.7, lift);
            p[J.SeedRoll] = 0;
        }

        static Pose Flop(double t, double clock, double full)
        {
            var sit = Sit(clock);
            var flat = Sit(clock, 0);
            var sigh = Wave(clock, 0.21);
            // 아홉 초마다 발가락을 꼼지락거리고, 위를 한 번 보고, 볼을 고쳐 눕힌다.
            var again = t - 9 * Math.Floor(t / 9);
            var toes = Hill(again, 2.2, 2.4, 3.3, 3.6);
            var peek = Hill(again, 4.6, 5.0, 6.0, 6.5);
            var shift = Hill(again, 7.4, 7.7, 7.9, 8.3);

            flat[J.Turn] = 0.52;
            flat[J.HeadFront] = 0.35;
            flat[J.Follow] = 0.12 + 0.3 * peek;
            flat[J.Squash] = 0.60;
            flat[J.BodyY] = 36;
            flat[J.BodyZ] = -17;
            flat[J.BodyPitch] = 0.10;
            flat[J.Belly] = 0.96 + 0.022 * sigh;
            flat[J.HeadY] = 52 + 9 * full + 0.7 * sigh + 5 * peek + 2 * shift;
            flat[J.HeadZ] = 27;
            flat[J.HeadX] = 2 * shift;
            flat[J.HeadPitch] = 0.10 - 0.02 * sigh - 0.16 * peek;
            flat[J.HeadYaw] = 0.25 * peek;
            flat[J.HeadRoll] = 0.06 - 0.05 * peek - 0.10 * shift;
            flat[J.HeadSquash] = 0.93 + 0.03 * peek;
            flat[J.CheekL] = 0.10;
            flat[J.CheekR] = 0.10;
            flat[J.CheekDrop] = 3;

            flat.Point(J.HandLX, -36 - 9 * full, 8, 42);
            flat.Point(J.HandRX, 36 + 9 * full, 8, 42);
            flat.Point(J.FootLX, -47, 9, -24);
            flat.Point(J.FootRX, 47, 9, -24);
            flat[J.FootLPitch] = 0.5 + 0.35 * toes * Wave(t, 2.6);
            flat[J.FootRPitch] = 0.5 + 0.35 * toes * Wave(t, 2.6, 0.5);

            var drowsy = 0.42 + 0.10 * sigh;
            flat.Lids(Mix(drowsy, 1, peek) * Blink(clock * 0.7));
            flat[J.LidBend] = 0.4;
            flat[J.Smile] = 0.25;
            flat[J.Mouth] = 0.10 * Hill(sigh, 0.2, 0.8, 1.2, 1.4);
            flat[J.Wide] = -0.15 * (1 - peek);
            flat[J.EarL] = 0.40 - 0.3 * peek;
            flat[J.EarR] = 0.40 - 0.3 * peek + 0.3 * Hill(again, 1.0, 1.06, 1.08, 1.22);

            // 스르르 기울다가 철퍼덕.
            var drop = Rise(t, 0.16, 0.40);
            var p = Pose.Mix(sit, flat, drop);
            var wobble = Ring(t, 0.40, 3.2, 6);
            p[J.HeadY] += 5 * Hill(t, 0, 0.14, 0.16, 0.3) - 3 * wobble;
            p[J.Squash] += 0.06 * Hill(t, 0, 0.12, 0.16, 0.26) - 0.05 * wobble;
            p[J.CheekDrop] -= 3.5 * wobble;
            Ears(p, 0.3 * wobble, 0.3 * wobble);
            Squeeze(p, Hill(t, 0.26, 0.36, 0.7, 1.0));
            return p;
        }
    }
}
