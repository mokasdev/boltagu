using System;
using System.Collections.Generic;

namespace Boltagu.Art
{
    /// 셰이더에 넘길 상수를 늘어놓는다.
    sealed partial class Rig
    {
        /// rig.hlsli의 차례 그대로 늘어놓는다.
        public float[] Pack(double left, double top, double pixel, bool simple, double outline = Outline)
        {
            var to = new List<float>(640);
            Add(to, pixel, left, top, simple ? 0 : 1);
            Add(to, Math.Cos(CameraTilt), Math.Sin(CameraTilt), outline, 0.96);

            var shadow = Curve.Unit(this[J.Shadow]) * (1 - Curve.Rise(inside, 0.1, 0.5));
            var ground = Camera * new V3(origin.X, 0, origin.Z + 3);
            Add(to, ground.X, ground.Y, 64 * size, 0.42 * shadow);
            var under = Camera * new V3(0, 0, wheelCenter.Z);
            Add(to, under.X, under.Y, 102, wheelBall.R > 0 ? 0.42 * Curve.Rise(view.WheelShown, 0.05, InPlace) : 0);
            double front = -1e3, back = 1e3;
            foreach (var ball in new[] { headBall, bodyBall, limbBall, seedBall, wheelBall, heapBall, pileBall })
            {
                if (ball.R <= 0) continue;
                front = Math.Max(front, ball.C.Z + ball.R);
                back = Math.Min(back, ball.C.Z - ball.R);
            }
            Add(to, front, back, (int)view.Accessory, size);

            AddRows(to, headAxes, headAt);
            Add(to, headBall.C, headBall.R);
            Add(to, skull, 0);
            var full = Fullness(view.Cheeks);
            Add(to, cheek[0], full);
            Add(to, cheekSize[0], 0);
            Add(to, cheek[1], full);
            Add(to, cheekSize[1], 0);
            foreach (var way in pulled) Add(to, way, 7.5 * size);
            Add(to, Pressed(), Curve.Unit(this[J.Dent]) * 3.6 * size);
            Add(to, view.Stroke.X, -view.Stroke.Y, 0, Curve.Unit(view.Touch));
            Add(to, muzzle, 8.4 * size);
            Add(to, nose, 0);
            Add(to, new V3(4.4, 3.2, 3.2) * size, 0);
            for (int i = 0; i < 9; i++) Add(to, tuft[i], (i % 3 == 0 ? 2.3 : 0.5) * size);
            // 게슴츠레하면 눈꺼풀이 반쯤 내려온다.
            var droop = 1 + 0.6 * Curve.Clamp(this[J.Wide], -1, 0);
            Add(to, eye[0], Curve.Unit(this[J.LidL]) * droop);
            Add(to, eye[1], Curve.Unit(this[J.LidR]) * droop);
            Add(to, eyeSize, this[J.LidBend]);
            Add(to, view.Look.X, -view.Look.Y, this[J.Blush], plain);
            Add(to, Curve.Unit(this[J.Mouth]), this[J.Smile], this[J.Teeth], muzzle.Y - 1.2 * size);
            Add(to, Curve.Unit(this[J.Dizzy]), Math.IEEERemainder(view.Clock * 7, 2 * Math.PI), Curve.Clamp(this[J.Wide], -1, 1.5), pileBall.R > 0 ? 1 : 0);
            Add(to, tongue, Curve.Unit(this[J.Tongue]));
            Add(to, tongueSize, 0);

            for (int i = 0; i < 2; i++) AddRows(to, earAxes[i], ear[i]);
            Add(to, EarSize * size, 0);

            AddRows(to, bodyAxes, bodyAt);
            Add(to, bodyBall.C, bodyBall.R);
            Add(to, belly, 0);
            Add(to, chest, 0);
            Add(to, chestSize, 0);
            Add(to, haunch, haunchSize);
            Add(to, tail.C, tail.R);

            Add(to, limbBall.C, limbBall.R);
            foreach (var ball in limb) Add(to, ball.C, ball.R);
            foreach (var ball in bare) Add(to, ball.C, ball.R);
            foreach (var way in across) Add(to, way, Curve.Unit(this[J.Toes]));

            AddRows(to, seedAxes, seedBall.C);
            Add(to, seedBall.C, seedBall.R);
            var box = this[J.Parcel] > .5;
            Add(to, (box ? new V3(16, 11, 10) : SeedSize) * (Math.Max(Curve.Unit(this[J.Seed]), 0.01) * size), box ? 1 : 0);

            AddRows(to, wheelAxes, wheelBall.C);
            Add(to, pileBall.C, pileBall.R);
            foreach (var seed in pile) Add(to, seed.C, seed.R);
            foreach (var way in pileAlong) Add(to, way, 0);

            var forward = view.Facing >= 0 ? -1 : 1;
            var spin = Math.IEEERemainder(view.WheelAngle, 2 * Math.PI) * forward;
            Add(to, WheelRadius, WheelHalf, spin, wheelBall.R > 0 ? 1 : 0);
            Add(to, 46, 3 - AxleHeight, 56, Sunk(Curve.Unit(view.WheelShown)));

            Add(to, heapAt, heapBall.R > 0 ? 1 : 0);
            Add(to, heapSize, 0);

            AddWhiskers(to);
            var floaters = Floaters.At(view);
            AddSweat(floaters);
            AddStars(floaters);
            AddDust(floaters);
            for (int i = 0; i < Stickers; i++)
            {
                var f = i < floaters.Count ? floaters[i] : default;
                Add(to, f.X, f.Y, Math.Max(f.Size, 0.1), f.Kind);
                Add(to, Math.Cos(f.Angle), Math.Sin(f.Angle), f.Size > 0.1 ? f.Alpha : 0, 0);
            }
            Coloring.Of(view.Coat).Pack(to);
            return to.ToArray();
        }

        /// rig.hlsli에 있는 Sticker 배열의 절반.
        const int Stickers = 14;

        void AddSweat(List<Floater> to)
        {
            var amount = Curve.Unit(this[J.Sweat]);
            if (amount < 0.05) return;
            // 잘 보이는 쪽 관자놀이에서 하나씩 튀어 나간다.
            var side = view.Facing >= 0 ? -1 : 1;
            for (int i = 0; i < 2; i++)
            {
                var at = view.Clock / 1.25 + i * 0.5;
                var life = at - Math.Floor(at);
                var from = headAt + headAxes * (new V3((30 + 3 * i) * side, 21 - 9 * i, 8) * size);
                var x = from.X + side * (5 + 17 * life);
                var y = from.Y + 13 * life - 34 * life * life;
                var angle = side * (0.9 - 0.7 * life);
                to.Add(new Floater(Drop, x, y, (4.6 + 0.8 * i) * Curve.Rise(life, 0, 0.18), angle, amount * (1 - Curve.Rise(life, 0.7, 1))));
            }
        }

        void AddStars(List<Floater> to)
        {
            var amount = Curve.Unit(this[J.Dizzy]);
            if (amount < 0.05) return;
            var top = headAt + headAxes * (new V3(0, 40, 0) * size);
            for (int i = 0; i < 3; i++)
            {
                var angle = view.Clock * 5 + i * 2 * Math.PI / 3;
                var near = 0.5 + 0.5 * Math.Sin(angle);
                to.Add(new Floater(Star, top.X + 27 * size * Math.Cos(angle), top.Y + 3 - 6 * Math.Sin(angle), 4.2 + 1.8 * near, view.Clock * 2 + i, amount * (0.55 + 0.45 * near)));
            }
        }

        /// 쳇바퀴가 땅에서 솟거나 가라앉을 때 받침대 양옆에서 이는 먼지.
        void AddDust(List<Floater> to)
        {
            var shown = Curve.Unit(view.WheelShown);
            var amount = Curve.Hill(shown, 0.02, 0.16, 0.6, 0.97);
            if (amount < 0.02) return;
            var ground = Camera * new V3(0, 0, wheelCenter.Z + WheelHalf);
            for (int i = 0; i < 6; i++)
            {
                var side = i % 2 == 0 ? -1 : 1;
                var far = 58 + 13 * (i / 2) + 14 * shown;
                var high = 3 + 5 * ((i * 2) % 3) * shown;
                to.Add(new Floater(Dust, side * far, ground.Y + high, (8.5 - 1.6 * (i / 2)) * (0.6 + 0.6 * shown), i, 0.75 * amount));
            }
        }

        /// sticker.hlsli가 그리는 모양의 번호. 1부터 4까지는 Floater에 있다.
        const double Dust = 5, Star = 6, Drop = 7;

        void AddWhiskers(List<float> to)
        {
            var full = Fullness(view.Cheeks);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    var from = new V3(12, -9.5 - i * 2.6, 32).On(side) * size;
                    var tip = new V3(39 + full * 14 - Math.Abs(i - 1) * 3, 0 - i * 8.5, 25 + full * 16).On(side) * size;
                    Add(to, headAt + headAxes * from, 0);
                    Add(to, headAt + headAxes * tip, 0);
                }
            }
            Add(to, 0.42, 0.27, 0.20, 0.62 * (1 - Curve.Rise(plain, 0, 0.5)));
        }

        static void Add(List<float> to, double x, double y, double z, double w)
        {
            to.Add((float)x);
            to.Add((float)y);
            to.Add((float)z);
            to.Add((float)w);
        }

        static void Add(List<float> to, V3 p, double w) => Add(to, p.X, p.Y, p.Z, w);

        static void AddRows(List<float> to, Axes axes, V3 center)
        {
            Add(to, axes.X, -V3.Dot(axes.X, center));
            Add(to, axes.Y, -V3.Dot(axes.Y, center));
            Add(to, axes.Z, -V3.Dot(axes.Z, center));
        }
    }
}
