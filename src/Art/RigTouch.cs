using System;

namespace Boltagu.Art
{
    /// 화면의 한 점이 몸의 어디인지와, 그곳이 눌리는 자리.
    sealed partial class Rig
    {
        /// 몸을 이루는 모양 하나. 앞에 있는 것이 이긴다.
        struct Nearest
        {
            public BodyPart Part;
            public double Z;

            public void Try(BodyPart part, double? z, double ahead = 0)
            {
                if (z == null || (Part != BodyPart.None && z.Value + ahead <= Z)) return;
                Part = part;
                Z = z.Value + ahead;
            }
        }

        /// 좌표는 바닥 한가운데가 원점이고 y가 위쪽이다.
        public BodyPart PartAt(double x, double y)
        {
            // 부드럽게 이은 자리가 조금 부풀어 있고, 잡기 쉬운 편이 낫다.
            const double Ease = 1.06;
            var found = new Nearest();

            var body = new Egg(bodyAt, belly, bodyAxes).Front(x, y, Ease);
            Torso(ref found, x, y, body);
            Torso(ref found, x, y, new Egg(bodyAt + bodyAxes * chest, chestSize, bodyAxes).Front(x, y, Ease));
            Face(ref found, x, y, new Egg(headAt, skull, headAxes).Front(x, y, Ease));
            found.Try(BodyPart.Tail, Round(tail, x, y, 2));

            for (int i = 0; i < 2; i++)
            {
                var side = i == 0 ? -1 : 1;
                Torso(ref found, x, y, Round(new Ball(bodyAt + bodyAxes * haunch.On(side), haunchSize), x, y, 0));
                found.Try(i == 0 ? BodyPart.CheekL : BodyPart.CheekR, new Egg(headAt + headAxes * cheek[i], cheekSize[i], headAxes).Front(x, y, Ease), Curve.Unit(view.Cheeks) * 2 - 1.5);
                if (pulled[i].Length > 2)
                {
                    var tip = headAt + headAxes * (cheek[i] + pulled[i]);
                    found.Try(i == 0 ? BodyPart.CheekL : BodyPart.CheekR, Round(new Ball(tip, 9 * size), x, y, 2));
                }
                found.Try(i == 0 ? BodyPart.EarL : BodyPart.EarR, new Egg(ear[i], EarSize * size, earAxes[i]).Front(x, y, 1.15), 1);
                // 손발은 작아서 닿기 쉽게 조금 키운다.
                found.Try(i == 0 ? BodyPart.HandL : BodyPart.HandR, Round(bare[i * 2 + 1], x, y, 2), 1);
                found.Try(i == 0 ? BodyPart.FootL : BodyPart.FootR, Round(bare[i * 2 + 5], x, y, 1.5), 1);
                found.Try(i == 0 ? BodyPart.FootL : BodyPart.FootR, Round(bare[i * 2 + 4], x, y, 1), 1);
            }
            found.Try(BodyPart.Nose, Round(new Ball(headAt + headAxes * nose, 5.6 * size), x, y, 1), 1);
            return found.Part;
        }

        static double? Round(Ball ball, double x, double y, double more)
        {
            double dx = x - ball.C.X, dy = y - ball.C.Y, r = ball.R + more;
            var left = r * r - dx * dx - dy * dy;
            return left < 0 ? (double?)null : ball.C.Z + Math.Sqrt(left);
        }

        void Torso(ref Nearest found, double x, double y, double? z)
        {
            if (z == null) return;
            var off = new V3(x, y, z.Value) - bodyAt;
            var front = V3.Dot(bodyAxes.Z, off) / (belly.Z + 1e-6);
            found.Try(front > 0.05 ? BodyPart.Belly : BodyPart.Back, z);
        }

        void Face(ref Nearest found, double x, double y, double? z)
        {
            if (z == null) return;
            var off = new V3(x, y, z.Value) - headAt;
            var q = new V3(V3.Dot(headAxes.X, off), V3.Dot(headAxes.Y, off), V3.Dot(headAxes.Z, off)) * (1 / size);
            var part = BodyPart.Head;
            if (q.Z > -4 && q.Y < -1)
            {
                if (q.Y < -15 && Math.Abs(q.X) < 13) part = BodyPart.Chin;
                else if (Math.Abs(q.X) > 11) part = q.X < 0 ? BodyPart.CheekL : BodyPart.CheekR;
            }
            found.Try(part, z);
        }

        /// 마우스가 누르는 자리와 바깥쪽 방향. 쓰다듬으면 손길을 따라 조금 옮겨 간다.
        V3 Pressed()
        {
            V3 at;
            switch (view.Touched)
            {
                case BodyPart.Head: at = headAt + headAxes * new V3(0, skull.Y * 0.80, skull.Z * 0.60); break;
                case BodyPart.CheekL: at = headAt + headAxes * (cheek[0] + pulled[0] + new V3(-cheekSize[0].X * 0.62, 0, cheekSize[0].Z * 0.78)); break;
                case BodyPart.CheekR: at = headAt + headAxes * (cheek[1] + pulled[1] + new V3(cheekSize[1].X * 0.62, 0, cheekSize[1].Z * 0.78)); break;
                case BodyPart.Chin: at = headAt + headAxes * new V3(0, -skull.Y * 0.72, skull.Z * 0.80); break;
                case BodyPart.Belly: at = bodyAt + bodyAxes * new V3(0, 2, belly.Z); break;
                case BodyPart.Back: at = bodyAt + new V3(0, belly.Y * 0.55, belly.Z * 0.7); break;
                default: return new V3(0, 0, -900);
            }
            return at + new V3(view.Stroke.X, -view.Stroke.Y, 0) * (7 * size);
        }
    }
}