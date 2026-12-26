using System;
using static Boltagu.Art.Curve;

namespace Boltagu.Art
{
    /// 신나거나 넘어지거나 지쳤을 때.
    static partial class MoreMoods
    {
        const double RollHeart = 37;

        static Pose Roll(double t, double clock, double full)
        {
            var sit = Sit(clock);
            var ball = Sit(clock, 0);
            // 등으로 누웠을 때 잠깐 버둥거리며 느려졌다가 마저 넘어간다.
            var turned = Keys(t, 0.16, 0, 0.30, -0.035, 0.62, 0.47, 0.82, 0.55, 1.16, 1.03, 1.28, 1);
            var angle = -2 * Math.PI * turned;
            if (turned > 0.5) angle += 2 * Math.PI;
            var curled = Rise(t, 0.02, 0.26) * (1 - Rise(t, 1.18, 1.46));
            var onBack = Hill(t, 0.48, 0.62, 0.82, 0.98);
            var paddle = onBack * Wave(t, 4.2);
            var paddle2 = onBack * Wave(t, 4.2, 0.3);

            ball[J.Turn] = 0.26;
            ball[J.HeadFront] = 0.5;
            ball[J.Follow] = 0.1;
            ball[J.BodyY] = RollHeart;
            ball[J.BodyZ] = -14;
            ball[J.BodyPitch] = 0.55;
            ball[J.HeadY] = RollHeart + 3;
            ball[J.HeadZ] = 18;
            ball[J.HeadPitch] = -0.12 * onBack;
            ball[J.HeadRoll] = 0.10 * paddle2;
            ball[J.Pivot] = RollHeart;
            ball.Point(J.HandLX, -24 - 4 * onBack, 14 - 13 * onBack + 5 * paddle, 40 + 4 * paddle2);
            ball.Point(J.HandRX, 24 + 4 * onBack, 14 - 13 * onBack - 5 * paddle, 40 - 4 * paddle2);
            ball.Point(J.FootLX, -25, 8 - 9 * onBack - 5 * paddle2, 26 + 6 * onBack);
            ball.Point(J.FootRX, 25, 8 - 9 * onBack + 5 * paddle2, 26 + 6 * onBack);
            ball[J.FootLPitch] = 0.5 * onBack + 0.4 * paddle;
            ball[J.FootRPitch] = 0.5 * onBack - 0.4 * paddle;
            ball[J.CheekDrop] = 3.5 * onBack + 1.2 * paddle;
            Ears(ball, 0.35, 0.35);
            Beam(ball, 1);
            ball[J.Mouth] = 0.45 * onBack;
            ball[J.Blush] = 0.8;

            var p = Pose.Mix(sit, ball, curled);
            p[J.Pivot] = RollHeart;
            p[J.Roll] = angle;
            p[J.X] = Keys(t, 0, 0, 0.28, -16, 0.72, 4, 1.16, 24, 1.36, 20, 1.62, 0);
            p[J.Y] = (Under(angle, full) - Under(0, full)) * curled;

            // 일어나서 제자리로 폴짝 돌아온다.
            var hop = Hill(t, 1.36, 1.48, 1.49, 1.62);
            p[J.Y] += 11 * hop;
            p[J.Squash] = 1 - 0.07 * Hill(t, 0.08, 0.2, 0.24, 0.36) - 0.08 * Hill(t, 1.2, 1.3, 1.34, 1.42) + 0.06 * hop - 0.07 * Hill(t, 1.59, 1.65, 1.67, 1.8);
            var glad = Hill(t, 1.2, 1.34, 1.6, 1.78);
            Beam(p, glad);
            p[J.Mouth] += 0.35 * glad;
            PullHands(p, 25 + 8 * full, 46, 30 + 14 * full, 0.9 * hop);
            p[J.HeadRoll] += 0.10 * hop;
            Ears(p, -0.3 * hop, -0.3 * hop);
            p[J.Blush] += 0.3 * glad;
            return p;
        }

        /// 웅크린 몸이 angle만큼 굴렀을 때 가운데에서 바닥까지의 거리. 불룩한 볼을 깔고 지나갈 때 몸이 들린다.
        static double Under(double angle, double full)
        {
            double sum = 0;
            void Lump(double x, double y, double wide, double tall)
            {
                double c = Math.Cos(angle), s = Math.Sin(angle);
                var low = -(x * s + y * c) + Math.Sqrt(wide * s * wide * s + tall * c * tall * c);
                sum += Math.Exp(low / 3);
            }

            Lump(0, 3, 40.5, 32.5);
            Lump(0, -2, 38, 33);
            for (int side = -1; side <= 1; side += 2)
            {
                Lump(side * Mix(23, 42, full), Mix(-7, -10, full), Mix(19.5, 29, full), Mix(16.5, 26, full));
            }
            return 3 * Math.Log(sum);
        }

        static Pose Trip(double t, double clock, double full)
        {
            var sit = Sit(clock);
            var run = Pose.OnAllFours();
            var phase = 2 * Math.PI * 4.6 * t;
            var stride = Rise(t, 0.04, 0.14) * (1 - Rise(t, 0.34, 0.42));
            Scamper(run, phase, stride);
            run[J.HeadFront] = 0.3;
            run[J.Follow] = 0.2;
            run[J.Smile] = 0.4;
            run.Lids(1);
            Ears(run, 0.2, 0.2);

            // 앞발이 걸려 얼굴부터 미끄러지고 엉덩이가 따라 올라온다.
            var down = Pose.OnAllFours();
            var slide = Rise(t, 0.40, 0.60);
            var kick = Ring(t, 0.5, 4, 4);
            down[J.HeadFront] = 0.42;
            down[J.Follow] = 0;
            down[J.Pivot] = 24;
            down[J.Pitch] = 0.62 + 0.10 * kick;
            down[J.HeadY] = 58 + 7 * full;
            down[J.HeadZ] = 26;
            down[J.HeadPitch] = -0.42;
            down[J.HeadSquash] = 0.92 - 0.05 * kick;
            down[J.CheekL] = 0.10;
            down[J.CheekR] = 0.10;
            down[J.CheekDrop] = 3;
            down.Point(J.HandLX, -34 - 8 * full, 36, 34);
            down.Point(J.HandRX, 34 + 8 * full, 36, 34);
            down.Point(J.FootLX, -22, 26 + 5 * kick, -48);
            down.Point(J.FootRX, 22, 26 - 5 * kick, -48);
            down[J.FootLPitch] = 2.0;
            down[J.FootRPitch] = 2.0;
            Ears(down, -0.35, -0.35);
            Squeeze(down, 1);
            down[J.Mouth] = 0.3;
            down[J.Smile] = -0.3;

            var p = Pose.Mix(sit, run, Rise(t, 0, 0.15));
            p = Pose.Mix(p, down, Rise(t, 0.34, 0.50));
            var up = Rise(t, 0.80, 1.02);
            p = Pose.Mix(p, sit, up);
            p[J.X] = Keys(t, 0, 0, 0.12, -10, 0.40, 8, 0.62, 24, 0.82, 24, 1.10, 6, 1.24, 0) * (1 - 0.72 * full);
            p[J.Sweep] = slide * (1 - up) * 0.36 * full;
            p[J.Y] += 9 * Hill(t, 0.36, 0.43, 0.44, 0.53) + 5 * Hill(t, 0.82, 0.92, 0.93, 1.02);
            p[J.Squash] -= 0.09 * Hill(t, 0.98, 1.04, 1.06, 1.16);

            // 휘둥그레 굳었다가 딴청을 피우며 볼을 매만진다.
            var shy = Rise(t, 0.92, 1.06) * (1 - Rise(t, 1.36, 1.5));
            var whistle = Hill(t, 1.12, 1.2, 1.34, 1.46);
            p[J.Wide] += 0.35 * Hill(t, 0.90, 1.0, 1.06, 1.16);
            p[J.Blush] += 0.75 * shy;
            p[J.HeadYaw] += 0.34 * whistle - 0.12 * Hill(t, 0.92, 1.0, 1.06, 1.16);
            p[J.HeadPitch] -= 0.14 * whistle;
            p[J.HeadRoll] += 0.06 * whistle;
            p[J.Mouth] += 0.17 * whistle;
            p[J.Smile] -= 0.25 * whistle;
            p[J.Follow] = 1 - Unit(Rise(t, 0, 0.1) * (1 - Rise(t, 1.3, 1.5)));
            var pat = Wave(t, 5.5);
            Pull(p, J.HandLX, OnHead(p, Mix(-29, -40, full), -16 + 3 * pat, Mix(22, 34, full)), whistle);
            p[J.CheekL] -= 0.03 * whistle * pat;
            return p;
        }

        /// 짧은 다리로 다다다 달린다.
        static void Scamper(Pose p, double phase, double stride)
        {
            Paddle(p, J.HandLX, phase, 13 * stride, 8 * stride);
            Paddle(p, J.HandRX, phase + Math.PI, 13 * stride, 8 * stride);
            Paddle(p, J.FootLX, phase + 0.85 * Math.PI, 14 * stride, 7 * stride);
            Paddle(p, J.FootRX, phase + 1.85 * Math.PI, 14 * stride, 7 * stride);
            p[J.BodyY] += 2 * stride * Math.Sin(2 * phase);
            p[J.HeadY] += 2.4 * stride * Math.Sin(2 * phase - 0.7);
            p[J.CheekDrop] += 2.2 * stride * Math.Sin(2 * phase - 2);
            p[J.HeadRoll] += 0.05 * stride * Math.Sin(phase);
        }

        static void Paddle(Pose p, J limb, double phase, double reach, double lift)
        {
            p[limb + 2] += reach * Math.Sin(phase);
            p[limb + 1] += lift * Math.Max(0, Math.Cos(phase));
        }

        const double Beat = 0.5;

        static Pose Dance(double t, double clock, double full)
        {
            var p = Sit(clock, 0.3);
            var on = Rise(t, 0, 0.25) * (1 - Rise(t, 3.68, 3.95));
            // 1~4박 좌우 스텝, 5~6박 뒤돌아 엉덩이 흔들기, 7박에 마저 돌아 8박에 포즈.
            var sway = Keys(t, 0.05, 0, 0.32, 1, 0.52, 0.9, 0.82, -1, 1.02, -0.9, 1.32, 1, 1.52, 0.9, 1.80, -0.8, 1.95, -0.6, 2.15, 0);
            var late = Keys(t, 0.13, 0, 0.42, 1, 0.60, 0.9, 0.92, -1, 1.10, -0.9, 1.42, 1, 1.60, 0.9, 1.90, -0.8, 2.05, -0.5, 2.25, 0);
            var steps = Hill(t, 0.1, 0.25, 1.85, 2.05);
            var hop = steps * Math.Pow(Math.Abs(Math.Sin(Math.PI * (t - 0.05) / Beat)), 1.4);

            p[J.Turn] = Mix(0.70, 0.42, on);
            p[J.HeadFront] = Mix(0.30, 0.55, on);
            p[J.Follow] = 1 - 0.8 * on;
            p[J.X] = 11 * sway;
            p[J.Y] = 5.5 * hop;
            p[J.Roll] = -0.10 * sway;
            p[J.BodyRoll] = 0.10 * sway;
            p[J.HeadRoll] = 0.17 * late;
            p[J.HeadX] = -2.5 * late;
            p[J.HeadY] += 1.5 * hop;
            p[J.Squash] = 1 + 0.045 * hop - 0.025 * steps;

            // 몸이 간 쪽 발로 딛고 반대쪽 발과 손을 든다.
            var goR = Unit(sway);
            var goL = Unit(-sway);
            p[J.FootLY] += 8 * goR;
            p[J.FootLZ] += 5 * goR;
            p[J.FootLPitch] = -0.55 * goR;
            p[J.FootRY] += 8 * goL;
            p[J.FootRZ] += 5 * goL;
            p[J.FootRPitch] = -0.55 * goL;
            var up = steps * Unit(0.5 + 0.55 * late);
            var up2 = steps * Unit(0.5 - 0.55 * late);
            Raise(p, up2, up, full);

            // 뒤를 돌아 엉덩이를 씰룩인다. 고개는 어깨 너머를 본다.
            var turned = Keys(t, 1.88, 0, 2.0, -0.03, 2.34, 0.44, 2.86, 0.44, 2.94, 0.41, 3.26, 1.02, 3.36, 1);
            p[J.Yaw] = 2 * Math.PI * (turned > 0.7 ? turned - 1 : turned);
            var back = Hill(t, 2.16, 2.34, 2.86, 3.0);
            var wiggle = back * Wave(t - 2.3, 3.6);
            p[J.BodyRoll] += 0.17 * wiggle;
            p[J.X] += 4.5 * wiggle;
            p[J.HeadX] -= 5 * wiggle;
            p[J.HeadRoll] -= 0.09 * back * Wave(t - 2.3, 3.6, -0.12);
            p[J.HeadYaw] += 0.75 * back;
            p[J.BodyPitch] = 0.18 * back;
            p[J.Belly] += 0.03 * back;
            PullHands(p, 30, 40, 16, back);
            p[J.FootLY] += 4 * Unit(wiggle);
            p[J.FootRY] += 4 * Unit(-wiggle);

            // 짠!
            var leap = Hill(t, 3.12, 3.26, 3.28, 3.42);
            var pose = Hill(t, 3.24, 3.40, 3.62, 3.86);
            p[J.Y] += 13 * leap;
            p[J.Squash] += 0.08 * leap - 0.08 * Hill(t, 3.0, 3.08, 3.1, 3.2) - 0.10 * Hill(t, 3.40, 3.46, 3.48, 3.6);
            Raise(p, pose, 0.15 * pose, full);
            Pull(p, J.HandRX, 27, 33, 28, pose);
            p[J.HeadRoll] += 0.16 * pose;
            p[J.X] += 3 * pose;
            p[J.Roll] -= 0.05 * pose;
            Pull(p, J.FootRX, 27, 8, 30, pose);
            p[J.FootRPitch] -= 0.7 * pose;

            var beat = Hill(t - Beat * Math.Floor(t / Beat), 0, 0.12, 0.2, 0.45);
            p[J.Mouth] = on * (0.22 + 0.22 * beat) * (1 - pose) + 0.4 * pose;
            p[J.Smile] = 0.5 * on;
            Beam(p, 0.95 * Hill(t, 0.75, 0.9, 1.7, 1.85));
            p[J.LidR] *= 1 - pose;
            p[J.LidBend] = Mix(p[J.LidBend], -0.8, pose);
            p[J.Blush] += 0.35 * on;
            Ears(p, -0.12 * hop + 0.15 * late, -0.12 * hop - 0.15 * late);
            return p;
        }

        /// 손을 든다. 볼이 가득하면 볼 앞에서 들어야 팔이 볼을 뚫지 않는다.
        static void Raise(Pose p, double left, double right, double full)
        {
            Pull(p, J.HandLX, -Mix(37, 31, full), Mix(78, 47, full), Mix(24, 56, full), left);
            Pull(p, J.HandRX, Mix(37, 31, full), Mix(78, 47, full), Mix(24, 56, full), right);
        }

        static Pose Greet(double t, double clock, double full)
        {
            var p = Sit(clock, 0.5);
            var on = Keys(t, 0, 0, 0.12, -0.12, 0.38, 1.08, 0.5, 1, 1.38, 1, 1.68, -0.04, 1.8, 0);
            var held = Unit(on);
            var wag = Hill(t, 0.32, 0.46, 1.3, 1.46) * Wave(t - 0.36, 2.6);
            var lag = Hill(t, 0.36, 0.5, 1.3, 1.5) * Wave(t - 0.36, 2.6, -0.14);
            var bounce = Hill(t, 0.3, 0.45, 1.2, 1.4) * Math.Pow(Math.Abs(Math.Sin(Math.PI * 2.6 * (t - 0.36))), 1.5);

            p[J.Turn] = 0.70 - 0.42 * on;
            p[J.HeadFront] = Mix(0.30, 0.65, held);
            p[J.Follow] = 1 - 0.6 * held;
            p[J.Y] = 4 * bounce;
            p[J.Squash] = 1 + 0.035 * on + 0.03 * bounce - 0.02 * held;
            p[J.X] = 3 * on;
            p[J.Roll] = -0.05 * on - 0.018 * lag;
            p[J.BodyRoll] = 0.05 * on;
            p[J.HeadRoll] = -0.17 * on - 0.03 * lag;
            p[J.HeadY] += 2.5 * on;
            p[J.HeadPitch] = -0.05 * on;

            Pull(p, J.HandLX, -Mix(43, 33, full) - 7 * wag, Mix(80, 46, full) - 2 * Math.Abs(wag), Mix(24, 57, full), held);
            Pull(p, J.HandRX, 13, 41, 35, held);
            p[J.FootLPitch] = -0.25 * bounce;
            p[J.FootRPitch] = -0.25 * bounce;

            p[J.Mouth] = 0.42 * Hill(t, 0.3, 0.42, 1.0, 1.3);
            p[J.Smile] = 0.6 * held;
            Beam(p, Hill(t, 0.66, 0.78, 1.2, 1.36));
            p[J.Wide] = 0.12 * Hill(t, 0.2, 0.36, 0.6, 0.75);
            p[J.Blush] += 0.3 * held;
            Ears(p, -0.18 * on + 0.12 * lag, -0.18 * on - 0.12 * lag);
            p[J.Tuft] = 0.25 * lag;
            return p;
        }

        static Pose Cheer(double t, double clock, double full)
        {
            var p = Sit(clock, 0.4);
            var crouch = Hill(t, 0, 0.12, 0.15, 0.24);
            var hop = Leap(t, 0.17, 0.52);
            var hop2 = Leap(t, 0.62, 0.90);
            var land = Hill(t, 0.49, 0.55, 0.57, 0.66) + 0.7 * Hill(t, 0.87, 0.93, 0.95, 1.08);
            var up = Keys(t, 0.10, 0, 0.17, -0.15, 0.36, 1.08, 0.52, 0.92, 0.72, 1.05, 0.92, 0.95, 1.05, 0.95, 1.30, 0);
            var glad = Rise(t, 0.12, 0.3) * (1 - Rise(t, 1.12, 1.36));

            p[J.Turn] = 0.70 - 0.35 * glad;
            p[J.HeadFront] = Mix(0.30, 0.55, glad);
            p[J.Follow] = 1 - 0.7 * glad;
            p[J.Y] = 25 * hop + 13 * hop2;
            p[J.Squash] = 1 - 0.13 * crouch + 0.09 * hop + 0.06 * hop2 - 0.13 * land;
            p[J.HeadPitch] = 0.10 * crouch - 0.14 * hop - 0.12 * hop2 - 0.05 * glad;
            p[J.HeadRoll] = 0.08 * hop - 0.13 * hop2 + 0.04 * Ring(t, 0.95, 3, 5);
            p[J.Roll] = 0.04 * hop - 0.06 * hop2;

            var pump = 3 * Ring(t, 0.95, 5, 6);
            PullHands(p, Mix(34, 34, full), Mix(82, 52, full) + pump, Mix(20, 55, full), Unit(up));
            PullHands(p, 17, 30, 34, crouch);
            p[J.FootLY] += 2 * hop;
            p[J.FootRY] += 2 * hop;
            p[J.FootLPitch] = 0.55 * hop + 0.45 * hop2 - 0.2 * land;
            p[J.FootRPitch] = 0.45 * hop + 0.55 * hop2 - 0.2 * land;

            p[J.Mouth] = 0.75 * glad * (1 - 0.3 * land);
            p[J.Tongue] = 0.35 * glad;
            p[J.Smile] = 0.6 * glad;
            Beam(p, Hill(t, 0.2, 0.32, 1.02, 1.2));
            p[J.Blush] += 0.45 * glad;
            Ears(p, 0.2 * crouch - 0.35 * hop - 0.25 * hop2 + 0.3 * land, 0.2 * crouch - 0.35 * hop - 0.25 * hop2 + 0.3 * land);
            return p;
        }

        /// from에 뛰어올라 to에 떨어진다. 꼭대기가 1이다.
        static double Leap(double t, double from, double to)
        {
            var x = Unit((t - from) / (to - from));
            return 4 * x * (1 - x);
        }

        const double Around = 1.05;

        static Pose Dizzy(double t, double clock, double full)
        {
            var p = Sit(clock, 0.4);
            var on = Rise(t, 0, 0.25) * (1 - Rise(t, 1.62, 1.85));
            // 갈수록 느려지는 원을 그리며 휘청이고, 머리는 몸보다 늦게 돈다.
            var turn = 2 * Math.PI * (1.15 * t - 0.10 * t * t);
            var sway = on * Math.Sin(turn);
            var nod = on * Math.Cos(turn);
            var headSway = on * Math.Sin(turn - 0.9);
            var headNod = on * Math.Cos(turn - 0.9);

            p[J.Turn] = Mix(0.70, 0.45, on);
            p[J.HeadFront] = Mix(0.30, 0.55, on);
            p[J.Follow] = 1 - on;
            p[J.Roll] = -0.11 * sway;
            p[J.Pitch] = 0.08 * nod;
            p[J.X] = 4 * sway;
            p[J.HeadX] = 5 * headSway;
            p[J.HeadZ] += 3 * headNod;
            p[J.HeadRoll] = -0.20 * headSway;
            p[J.HeadPitch] = 0.06 * on + 0.10 * headNod;
            p[J.HeadY] -= 2.5 * on;
            p[J.Squash] = 1 - 0.03 * on;

            Pull(p, J.HandLX, -27 - 6 * full, 33 + 4 * sway, 30 + 4 * full, on);
            Pull(p, J.HandRX, 27 + 6 * full, 33 - 4 * sway, 30 + 4 * full, on);
            PullFeet(p, 27, 5.5, 25, on);
            p[J.FootLPitch] = -0.25 * Unit(sway) * on;
            p[J.FootRPitch] = -0.25 * Unit(-sway) * on;

            p[J.Dizzy] = Rise(t, 0, 0.15) * (1 - Rise(t, 1.66, 1.84));
            p[J.Mouth] = 0.26 * on + 0.08 * on * Math.Sin(turn * 2);
            p[J.Tongue] = 0.55 * on;
            p[J.Smile] = -0.25 * on;
            p[J.CheekDrop] = 1.5 * headNod;
            Ears(p, 0.30 * on - 0.12 * headSway, 0.30 * on + 0.12 * headSway);
            p[J.Tuft] = 0.3 * headSway;

            // 고개를 세차게 털고 눈을 끔뻑인다.
            var shake = Hill(t, 1.60, 1.74, 1.98, 2.18);
            Shake(p, t - 1.6, 1.25 * shake);
            Squeeze(p, Hill(t, 1.58, 1.68, 2.0, 2.12));
            p[J.HeadY] += 3 * Hill(t, 2.04, 2.14, 2.2, 2.38);
            p[J.Wide] = 0.3 * Hill(t, 2.05, 2.14, 2.24, 2.38);
            p[J.Smile] += 0.3 * Hill(t, 2.1, 2.2, 2.3, 2.4);
            return p;
        }

        static Pose Pant(double t, double clock, double full)
        {
            var p = Sit(clock, 0);
            var slump = Rise(t, 0, 0.24) * (1 - Rise(t, 2.3, 2.58));
            var tired = Rise(t, 0, 0.2) * (1 - Rise(t, 1.72, 1.95));
            // 들숨은 짧고 날숨은 길다.
            var cycle = t * 2.9 - Math.Floor(t * 2.9);
            var puff = (Hill(cycle, 0, 0.36, 0.4, 1) * 2 - 1) * tired;
            var wipe = Hill(t, 1.02, 1.18, 1.48, 1.66);
            var stroke = Rise(t, 1.18, 1.46);
            var inhale = Hill(t, 1.74, 2.0, 2.04, 2.24);
            var sigh = Hill(t, 2.06, 2.2, 2.3, 2.52);

            p[J.Turn] = Mix(0.70, 0.52, slump);
            p[J.HeadFront] = Mix(0.30, 0.45, slump);
            p[J.Follow] = 1 - 0.8 * slump;
            p[J.BodyPitch] = -0.10 * slump;
            p[J.Pitch] = 0.05 * slump - 0.05 * inhale + 0.03 * sigh;
            p[J.Squash] = 1 - 0.05 * slump + 0.018 * puff + 0.06 * inhale - 0.03 * sigh;
            p[J.Belly] += 0.03 * slump + 0.040 * puff + 0.055 * inhale - 0.03 * sigh;
            p[J.HeadY] += -4 * slump + 1.8 * puff + 4 * inhale - 1.5 * sigh;
            p[J.HeadPitch] = 0.10 * tired - 0.05 * puff - 0.20 * inhale + 0.13 * sigh;
            p[J.HeadRoll] = 0.07 * tired;
            p[J.CheekDrop] = -1.3 * puff;

            PullFeet(p, 29, 5.5, 27, slump);
            p[J.FootLPitch] = -0.35 * slump;
            p[J.FootRPitch] = -0.35 * slump;
            Pull(p, J.HandLX, -25 - 3 * full, 22 + 1.2 * puff, 32 + 4 * full, slump);
            Pull(p, J.HandRX, 25 + 3 * full, 22 + 1.2 * puff, 32 + 4 * full, slump);

            // 손등으로 이마를 가로질러 훔치고 털어 낸다.
            p[J.HeadPitch] += 0.10 * wipe;
            p[J.HeadRoll] += 0.12 * wipe - 0.14 * wipe * stroke;
            Pull(p, J.HandLX, OnHead(p, Mix(6, -27, stroke), Mix(17, 13, stroke), Mix(37, 31, stroke)), wipe);
            p[J.LidL] *= 1 - 0.9 * wipe;

            p[J.Mouth] = 0.52 * tired + 0.08 * puff + 0.34 * sigh;
            p[J.Tongue] = tired * (0.92 + 0.08 * puff) * (1 - 0.6 * wipe);
            p[J.Sweat] = Rise(t, 0.05, 0.3) * (1 - Rise(t, 1.22, 1.5));
            p[J.LidL] *= 1 - 0.40 * tired;
            p[J.LidR] *= 1 - 0.40 * tired;
            Squeeze(p, Hill(t, 1.8, 1.95, 2.0, 2.1));
            Beam(p, Hill(t, 2.02, 2.12, 2.34, 2.5));
            p[J.Blush] += 0.5 * slump;
            Ears(p, 0.38 * tired - 0.05 * puff - 0.1 * inhale, 0.38 * tired - 0.05 * puff - 0.1 * inhale);
            return p;
        }
    }
}
