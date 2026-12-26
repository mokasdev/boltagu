using System;
using static Boltagu.Art.Curve;

namespace Boltagu.Art
{
    /// 쓰다듬고 긁고 간지럽힐 때.
    static partial class TouchMoods
    {
        /// 오래 쓰다듬을수록 깊이 빠져든다: 궁금해하다가, 좋아하다가, 녹는다.
        static Pose Nuzzle(PetView v, double t, double clock)
        {
            var melt = Rise(t, 3.6, 5.4);
            var onBack = v.Touched == BodyPart.Back ? Contact(v) : 0;
            var p = NuzzleHead(v, t, clock, melt);
            if (onBack > 0) p = Pose.Mix(p, NuzzleBack(v, t, clock, melt), onBack);

            var close = Rise(t, 0.7, 2.1);
            p.Lids(1 - close);
            p[J.LidBend] = Mix(0.35, -0.8, Rise(t, 1.5, 2.5));
            p[J.Wide] = 0.35 * Rise(t, 0, 0.2) * (1 - Rise(t, 0.6, 1.4));
            p[J.Blush] = Mix(0.45, 0.8, Rise(t, 0.4, 1.8)) + 0.3 * melt;
            p[J.Smile] = 0.55 * Rise(t, 0.6, 1.6);
            p[J.Mouth] = 0.10 * melt * (1 + Wave(t, 0.55));
            p[J.Nose] += 0.5 * Wave(t, 6.5) * Rise(t, 0.05, 0.2) * (1 - Rise(t, 0.8, 1.3));
            return p;
        }

        static Pose NuzzleHead(PetView v, double t, double clock, double melt)
        {
            var p = Sit(clock, 1 + melt);
            var hand = Contact(v);
            var wake = Rise(t, 0, 0.28);
            var happy = Rise(t, 0.7, 1.7);
            var side = v.Stroke.X;
            var press = Math.Min(1, v.Stroke.Length);
            var purr = Wave(t, 0.55);

            // 손을 따라 솟았다가 녹으면서 주저앉는다. 그래도 정수리는 손바닥에 붙어 있으려 한다.
            var seek = wake * (0.35 + 0.65 * hand);
            p[J.HeadY] += Mix(4.5, 5.5 + 1.3 * purr, happy) * seek * (1 - 1.9 * melt) - 1.6 * v.Stroke.Y;
            p[J.BodyY] += 1.6 * seek * (1 - 2 * melt);
            p[J.Squash] += 0.035 * seek - 0.10 * melt;
            p[J.Belly] += 0.03 * melt;
            p[J.HeadZ] += 1.5 * happy + 3 * melt;
            p[J.HeadFront] = Mix(0.30, 0.62, wake);
            p[J.Follow] = 1 - 0.75 * happy;

            p[J.HeadX] = (3 + 1.8 * happy) * side + 1.6 * happy * Wave(t, 0.42);
            p[J.HeadRoll] = -(0.09 + 0.09 * happy) * side - 0.05 * happy * Wave(t, 0.42) - 0.06 * melt * Near(v);
            p[J.HeadYaw] = 0.10 * side;
            p[J.HeadPitch] = -0.14 * wake - 0.05 * happy + 0.13 * melt + 0.07 * v.Stroke.Y;
            p[J.HeadSquash] = 1 - 0.045 * hand * wake - 0.035 * press - 0.02 * melt;
            p[J.X] = 1.6 * side * happy;
            p[J.Roll] = -0.045 * side * (0.5 + happy);
            p[J.BodyRoll] = -0.05 * side * happy;

            // 손이 쓸고 가는 쪽 귀가 더 눕는다.
            var flat = 0.28 * wake + 0.42 * happy;
            p[J.EarL] = flat - 0.20 * side;
            p[J.EarR] = flat + 0.20 * side;
            p[J.Tuft] = -0.5 * side;
            p[J.CheekDrop] = -1.2 * melt + 0.7 * happy * purr;

            MoveHands(p, new V3(11, 43 + 0.8 * purr, 34), wake * (1 - happy));
            MoveHands(p, new V3(13, 42 + 0.8 * purr, 34.5), happy);
            // 앞발은 하나씩 스르르 풀린다.
            MoveTo(p, J.HandLX, new V3(-17, 25.5, 37), Rise(t, 3.4, 5.0));
            MoveTo(p, J.HandRX, new V3(17, 25.5, 37), Rise(t, 3.9, 5.6));

            var toes = 0.5 + 0.5 * Wave(t, 0.8);
            p[J.Toes] = 0.7 * happy * toes;
            AddBoth(p, J.FootLPitch, J.FootRPitch, -0.16 * happy * toes - 0.22 * melt);
            p[J.FootLX] -= 3 * melt;
            p[J.FootRX] += 3 * melt;
            Kick(p, t, Near(v), melt, 0.40);
            return p;
        }

        /// 등을 쓸면 고양이처럼 허리를 밀어 올렸다가 바닥에 납작하게 퍼진다.
        static Pose NuzzleBack(PetView v, double t, double clock, double melt)
        {
            var p = Sit(clock, 1 + melt);
            var down = Rise(t, 0, 0.45);
            var happy = Rise(t, 0.7, 1.7);
            var side = v.Stroke.X;
            var purr = Wave(t, 0.55);

            // 손이 엉덩이 쪽으로 지나갈 때 따라 올라온다.
            var along = -side * Clamp(v.Facing * 3, -1, 1);
            var arch = down * (1 - melt) * (2.2 + 2.6 * happy * (0.5 + 0.5 * along));
            p[J.Turn] = Mix(0.70, 1.02, down);
            p[J.BodyY] = Mix(32, 34 + arch - 5.5 * melt, down);
            p[J.BodyZ] = Mix(-2, -15, down);
            p[J.BodyPitch] = down * (1.05 + 0.06 * happy * along + 0.12 * melt);
            p[J.BodyRoll] = -0.05 * side * happy;
            p[J.Belly] = Mix(1, 0.93 + 0.09 * melt, down);
            p[J.Squash] = 1 - 0.09 * melt;
            p[J.Roll] = -0.03 * side * happy;
            p[J.Z] = -3 * down;

            p[J.HeadY] = Mix(71, 52 - 1.5 * happy + purr * happy - 9 * melt, down);
            p[J.HeadZ] = Mix(5, 22 + 3 * melt, down);
            p[J.HeadX] = 2.5 * side * happy;
            p[J.HeadFront] = Mix(0.30, 0.45, down);
            p[J.HeadPitch] = -0.16 * down + 0.06 * happy + 0.10 * melt;
            p[J.HeadRoll] = -0.07 * side * happy + 0.05 * happy * Wave(t, 0.42) - 0.11 * melt * Near(v);
            p[J.HeadYaw] = -0.12 * down * (1 - happy) * Clamp(v.Facing * 3, -1, 1);
            p[J.Follow] = 1 - 0.75 * happy;

            var flat = 0.15 * down + 0.45 * happy;
            p[J.EarL] = flat + 0.06 * purr * happy;
            p[J.EarR] = flat - 0.06 * purr * happy;
            p[J.CheekDrop] = 1.5 * melt + 0.7 * happy * purr;

            // 좋으면 앞발로 바닥을 번갈아 꾹꾹 누른다.
            var knead = happy * (1 - melt);
            MoveTo(p, J.HandLX, new V3(-16, 5.5 + 3 * knead * Math.Max(0, Wave(t, 0.9)), 30 + 7 * melt), down);
            MoveTo(p, J.HandRX, new V3(16, 5.5 + 3 * knead * Math.Max(0, -Wave(t, 0.9)), 30 + 7 * melt), down);
            p[J.Toes] = 0.6 * happy;
            MoveFeet(p, new V3(25 + 3 * melt, 5.5, -10), down);
            Kick(p, t, Near(v), melt, 0.35);
            return p;
        }

        /// 기분이 좋아 한쪽 뒷발이 저절로 파르르 떨린다. 잠깐 떨고 한참 쉰다.
        static void Kick(Pose p, double t, double side, double amount, double reach)
        {
            var burst = amount * Rise(Wave(t, 0.38), 0.1, 0.5);
            var beat = 0.5 + 0.5 * Wave(t, 6.5);
            AddAt(p, J.FootLPitch, J.FootRPitch, side, -reach * burst * beat);
            AddAt(p, J.FootLY, J.FootRY, side, 2.2 * burst * beat);
        }

        static Pose ChinUp(PetView v, double t, double clock)
        {
            var p = Sit(clock, 1.3);
            var hand = Contact(v);
            var side = SideOf(v.Touched, 0) * hand;
            var up = Rise(t, 0.04, 0.45);
            var bliss = Rise(t, 0.7, 1.7);
            var gone = Rise(t, 2.2, 3.6);
            var reach = up * (0.55 + 0.45 * hand);

            // 턱을 앞으로 쭉 내밀기 전에 살짝 움츠린다.
            var dip = Hill(t, 0, 0.07, 0.08, 0.22);
            p[J.HeadY] += 6.5 * reach - 2 * dip + 0.8 * bliss * Wave(t, 0.7) - 1.2 * v.Stroke.Y;
            p[J.HeadZ] += 5.5 * reach;
            p[J.HeadPitch] = -0.36 * reach - 0.05 * bliss + 0.08 * dip + 0.05 * v.Stroke.Y;
            p[J.HeadRoll] = -0.24 * side * reach - 0.05 * v.Stroke.X + 0.03 * bliss * Wave(t, 0.7, 0.2);
            p[J.HeadX] = 4.5 * side * reach + 1.8 * v.Stroke.X;
            p[J.HeadYaw] = -0.10 * side * reach;
            p[J.HeadFront] = Mix(0.30, 0.60, up);
            p[J.HeadSquash] = 1 + 0.025 * reach;
            p[J.Follow] = 1 - 0.85 * up;
            p[J.Squash] += 0.045 * reach;
            p[J.BodyY] += 1.5 * reach;
            p[J.BodyPitch] = -0.05 * reach;
            p[J.BodyRoll] = -0.06 * side * reach;
            p[J.Roll] = -0.035 * side * reach;

            // 긁히는 박자에 볼이 출렁인다.
            var scratch = Unit(v.Stroke.Length);
            p[J.CheekDrop] = 1.2 * scratch * Wave(t, 3.2);
            AddAt(p, J.CheekL, J.CheekR, side, -0.03 * Math.Abs(side) * reach);

            p.Lids(1 - 0.45 * Rise(t, 0.2, 0.7) - 0.55 * Rise(t, 0.8, 1.6));
            p[J.LidBend] = Mix(0.35, -0.65, Rise(t, 1.2, 2.0));
            p[J.Smile] = 0.5 * up;
            p[J.Mouth] = 0.10 * up + 0.16 * bliss + 0.03 * bliss * Wave(t, 0.7);
            p[J.Tongue] = 0.55 * bliss + 0.25 * gone;
            p[J.Blush] = Mix(0.45, 1, bliss);

            // 긁어 주는 쪽 귀는 처지고 반대쪽은 박자에 맞춰 까딱인다.
            AddBoth(p, J.EarL, J.EarR, 0.22 * up + 0.18 * bliss);
            AddAt(p, J.EarL, J.EarR, side, 0.22 * Math.Abs(side) * reach);
            AddAt(p, J.EarL, J.EarR, -side, -0.12 * bliss * Math.Max(0, Wave(t, 1.4)));

            var limp = new V3(12 + 2 * gone, Mix(43, 38, gone) + 0.7 * Wave(t, 1.4), 35);
            MoveHands(p, limp, up);
            p[J.Toes] = 0.5 * bliss;
            AddBoth(p, J.FootLPitch, J.FootRPitch, -0.14 * bliss);
            // 가려운 곳을 스스로 긁는 줄 알고 같은 쪽 뒷발이 허공을 긁는다.
            var kicker = Mix(Near(v), SideOf(v.Touched, Near(v)), hand);
            Kick(p, t + 1.1, kicker, bliss, 0.45);
            return p;
        }

        static Pose Tickle(PetView v, double t, double clock)
        {
            var p = Sit(clock, 0.5);
            var hand = 0.45 + 0.55 * Contact(v);
            var gasp = Hill(t, 0, 0.10, 0.16, 0.36);
            var fall = Rise(t, 0.14, 0.46);
            var thump = Ring(t, 0.42, 2.6, 7);
            var giggle = fall * hand;
            var laugh = Wave(t, 5.2);
            var squirm = Wave(t, 0.95);
            var late = Wave(t, 0.95, -0.12);

            // 배를 움찔 넣었다가 엉덩방아를 찧고 뒤로 기댄 채 버둥거린다.
            p[J.Y] = 2.5 * gasp + 2.5 * fall + 0.8 * giggle * laugh + 3 * thump;
            p[J.Pitch] = -0.34 * fall - 0.05 * thump;
            p[J.Belly] += -0.05 * gasp + 0.016 * giggle * laugh;
            p[J.Squash] = 1 + 0.06 * gasp - 0.05 * fall + 0.018 * giggle * laugh - 0.12 * thump;
            p[J.Turn] = Mix(0.70, 0.50, fall);
            p[J.Roll] = 0.11 * giggle * squirm;
            p[J.X] = -5 * giggle * squirm;
            p[J.BodyRoll] = 0.10 * giggle * late;
            p[J.Yaw] = 0.12 * giggle * Wave(t, 0.95, 0.2);

            p[J.HeadY] += 2 * gasp - 2.5 * fall;
            p[J.HeadZ] += 5 * fall;
            p[J.HeadPitch] = 0.10 * gasp + fall * (0.05 + 0.07 * hand * laugh);
            p[J.HeadRoll] = -0.20 * giggle * late;
            p[J.HeadYaw] = 0.18 * giggle * Wave(t, 0.95, 0.3);
            p[J.HeadFront] = Mix(0.30, 0.55, fall);
            p[J.Follow] = 1 - 0.7 * fall;
            p[J.CheekDrop] = 1.5 * giggle * Wave(t, 5.2, -0.2);
            p[J.EarL] = -0.35 * gasp + fall * (0.25 + 0.16 * hand * Wave(t, 5.2, -0.15));
            p[J.EarR] = -0.35 * gasp + fall * (0.25 - 0.16 * hand * Wave(t, 5.2, -0.15));
            p[J.Tuft] = 0.5 * giggle * late;

            p.Lids(1);
            Shut(p, Rise(t, 0.24, 0.42), -0.75);
            // 웃다가 이따금 한쪽 눈을 뜨고 손이 아직 있는지 본다.
            var peek = Hill(Wave(t, 0.31, -0.25), 0.72, 0.9, 2, 3) * fall;
            AddAt(p, J.LidL, J.LidR, Near(v), 0.75 * peek);
            p[J.Wide] = 0.6 * gasp;
            p[J.Mouth] = 0.30 * gasp + giggle * (0.48 + 0.18 * laugh);
            p[J.Smile] = 0.6 * fall;
            p[J.Tongue] = 0.25 * giggle;
            p[J.Blush] = 0.45 + 0.5 * fall;

            // 두 앞발로 배를 번갈아 가리고 뒷발은 손을 밀어낸다.
            MoveHands(p, new V3(18, 48, 35), gasp);
            var guard = 6 * hand * Wave(t, 1.9);
            MoveTo(p, J.HandLX, new V3(-10 + 0.5 * guard, 28 + guard, 40), fall);
            MoveTo(p, J.HandRX, new V3(10 + 0.5 * guard, 28 - guard, 40), fall);
            var pedal = Wave(t, 2.6);
            MoveTo(p, J.FootLX, new V3(-21, 12 + 5 * hand * pedal, 33 - 2 * pedal), fall);
            MoveTo(p, J.FootRX, new V3(21, 12 - 5 * hand * pedal, 33 + 2 * pedal), fall);
            p[J.FootLPitch] = fall * (-0.72 - 0.28 * hand * pedal);
            p[J.FootRPitch] = fall * (-0.72 + 0.28 * hand * pedal);
            p[J.Toes] = 0.8 * giggle;
            return p;
        }
    }
}
