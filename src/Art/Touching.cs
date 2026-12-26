using System;

namespace Boltagu.Art
{
    /// 어떤 동작을 하고 있든 마우스가 닿은 곳이 눌리고 손길을 따라 움직이게 한다.
    static class Touching
    {
        /// 이보다 멀리 당기면 그림 밖으로 나간다.
        const double LongestPull = 42;

        public static void Apply(Pose p, PetView v)
        {
            Settle(p, v);
            var pull = Reach(v);
            var k = Math.Max(Curve.Unit(v.Touch), Curve.Unit(pull.Length / 12));
            if (v.Touched == BodyPart.None || k <= 0) return;

            double x = Curve.Clamp(v.Stroke.X, -1, 1) * k, y = -Curve.Clamp(v.Stroke.Y, -1, 1) * k;
            var side = v.Touched == BodyPart.EarL || v.Touched == BodyPart.CheekL || v.Touched == BodyPart.HandL || v.Touched == BodyPart.FootL ? -1 : 1;
            p[J.Dent] = Math.Max(p[J.Dent], k);

            switch (v.Touched)
            {
                case BodyPart.Head:
                    // 손을 머리로 밀어 올리듯 기대고 쓰다듬는 쪽으로 따라 기운다.
                    p[J.HeadSquash] -= 0.055 * k;
                    p[J.HeadY] += -1.5 * k + 1.8 * y;
                    p[J.HeadX] += 3.2 * x;
                    p[J.HeadRoll] -= 0.13 * x;
                    p[J.HeadPitch] += 0.05 * k - 0.09 * y;
                    p[J.EarL] += 0.35 * k + 0.2 * x;
                    p[J.EarR] += 0.35 * k - 0.2 * x;
                    p[J.Tuft] += 0.9 * x;
                    break;

                case BodyPart.EarL:
                case BodyPart.EarR:
                    p[side < 0 ? J.FoldL : J.FoldR] += 0.85 * k;
                    p[J.HeadRoll] += (0.07 * k + 0.05 * y) * side;
                    p[J.HeadX] -= 1.5 * side * k;
                    break;

                case BodyPart.Nose:
                    p[J.HeadPitch] -= 0.10 * k;
                    p[J.HeadZ] -= 2.5 * k;
                    p[J.Nose] += 0.8 * y;
                    break;

                case BodyPart.CheekL:
                case BodyPart.CheekR:
                    p[J.HeadRoll] -= side * 0.08 * k + 0.05 * x;
                    p[J.HeadYaw] += side * 0.06 * k;
                    p[J.HeadX] += side * 1.5 * k + 1.5 * x;
                    p[J.CheekDrop] += 2.5 * y;
                    p[side < 0 ? J.PullLX : J.PullRX] += pull.X;
                    p[side < 0 ? J.PullLY : J.PullRY] += pull.Y;
                    p[J.HeadX] += 0.14 * pull.X;
                    p[J.HeadY] += 0.08 * pull.Y;
                    p[J.HeadRoll] -= 0.004 * pull.X;
                    break;

                case BodyPart.Chin:
                    p[J.HeadPitch] -= 0.17 * k + 0.05 * y;
                    p[J.HeadY] += 1.8 * k;
                    p[J.HeadRoll] -= 0.08 * x;
                    break;

                case BodyPart.Belly:
                    p[J.Belly] += 0.02 * k * Math.Sin(v.Clock * 17) * v.Stroke.Length;
                    p[J.BodyRoll] -= 0.05 * x;
                    p[J.HeadPitch] += 0.08 * k;
                    p[J.HeadRoll] -= 0.03 * x;
                    break;

                case BodyPart.HandL:
                case BodyPart.HandR:
                    p[side < 0 ? J.HandLX : J.HandRX] += 4 * x;
                    p[side < 0 ? J.HandLY : J.HandRY] += 2.5 * k + 4 * y;
                    p[J.Toes] = Math.Max(p[J.Toes], 0.8 * k);
                    break;

                case BodyPart.FootL:
                case BodyPart.FootR:
                    p[side < 0 ? J.FootLPitch : J.FootRPitch] -= 0.4 * k;
                    p[J.Toes] = Math.Max(p[J.Toes], k);
                    break;

                case BodyPart.Back:
                    p[J.BodyRoll] -= 0.06 * x;
                    p[J.BodyY] -= 1.3 * k;
                    p[J.HeadPitch] -= 0.06 * k;
                    p[J.HeadY] += 1.2 * k;
                    break;

                case BodyPart.Tail:
                    p[J.BodyRoll] += 0.05 * k * Math.Sin(v.Clock * 14);
                    break;
            }
        }

        static V3 Reach(PetView v)
        {
            if (v.Touched != BodyPart.CheekL && v.Touched != BodyPart.CheekR) return default;
            var pull = new V3(v.Pull.X, -v.Pull.Y, 0);
            var far = pull.Length;
            // 멀리 당길수록 뻑뻑해진다.
            return far < 1e-3 ? default : pull * (LongestPull * (1 - Math.Exp(-far / LongestPull)) / far);
        }

        /// 놓아준 볼이 출렁이다 멎는다.
        static void Settle(Pose p, PetView v)
        {
            if (v.Before != Mood.Pinch || v.Mood == Mood.Pinch || v.MoodTime > 1.2) return;
            var wobble = Math.Exp(-4.5 * v.MoodTime) * Math.Sin(v.MoodTime * 30) * Curve.Rise(v.MoodTime, 0, 0.05);
            p[J.CheekDrop] += 6 * wobble;
            p[J.CheekL] += 0.12 * wobble;
            p[J.CheekR] += 0.12 * wobble;
            p[J.HeadRoll] += 0.04 * wobble;
        }
    }
}