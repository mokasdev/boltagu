using System;
using System.Collections.Generic;
using System.Windows;

namespace Boltagu.Art
{
    /// 자세를 3D 모양으로 바꾼 것. 셰이더에 넘길 상수와 마우스 판정이 모두 여기서 나온다.
    sealed partial class Rig
    {
        /// 카메라가 내려다보는 각도.
        const double CameraTilt = 0.12;
        public const double Outline = 1.5;
        public const double WheelRadius = 86, WheelHalf = 50;
        /// 달리는 발이 닿는 안쪽 면의 반지름과, 바닥에서 바퀴 축까지의 높이.
        public const double TrackRadius = WheelRadius - 2.2, AxleHeight = WheelRadius + 7;
        /// 바퀴 안에서는 가득 찬 볼까지 들어가도록 조금 작게 그린다.
        public const double InnerSize = 0.88;
        /// 바퀴 앞에 선 햄스터와 바퀴의 거리. 가득 찬 볼이 앞쪽 테에 닿지 않아야 한다.
        const double Apart = 110;
        /// 바퀴가 나올 때 햄스터가 앞으로 비켜서는 거리.
        const double StepAside = 32;

        static readonly Axes Camera = Axes.Turn(0, CameraTilt, 0);

        readonly struct Ball
        {
            public readonly V3 C;
            public readonly double R;

            public Ball(V3 c, double r)
            {
                C = c;
                R = r;
            }
        }

        /// 돌아간 타원체. 자리는 카메라 좌표다.
        readonly struct Egg
        {
            public readonly V3 C, R;
            public readonly Axes Axes;

            public Egg(V3 c, V3 r, Axes axes)
            {
                C = c;
                R = r;
                Axes = axes;
            }

            /// 화면의 한 점에서 들어간 직선이 처음 닿는 곳의 z. grow는 반지름에 곱한다.
            public double? Front(double x, double y, double grow)
            {
                var axes = Axes;
                var r = R * grow;
                V3 Flat(V3 p) => new V3(V3.Dot(axes.X, p) / r.X, V3.Dot(axes.Y, p) / r.Y, V3.Dot(axes.Z, p) / r.Z);
                var from = Flat(new V3(x - C.X, y - C.Y, 0));
                var way = Flat(new V3(0, 0, 1));
                double a = V3.Dot(way, way), b = V3.Dot(from, way), c = V3.Dot(from, from) - 1;
                var left = b * b - a * c;
                return left < 0 ? (double?)null : C.Z + (-b + Math.Sqrt(left)) / a;
            }
        }

        readonly Pose pose;
        readonly PetView view;

        Axes root, bodyAxes, headAxes;
        V3 origin, bodyAt, headAt;
        double tall, wide, size;

        V3 skull, belly, chest, chestSize, haunch;
        double haunchSize;
        readonly V3[] cheek = new V3[2], cheekSize = new V3[2], eye = new V3[2];
        readonly V3[] ear = new V3[2], tuft = new V3[9];
        readonly Axes[] earAxes = new Axes[2];
        readonly Ball[] limb = new Ball[8], bare = new Ball[8], pile = new Ball[4];
        readonly V3[] pulled = new V3[2], across = new V3[4], pileAlong = new V3[4];
        V3 muzzle, nose, eyeSize, tongue, tongueSize;
        Ball tail, headBall, bodyBall, limbBall, seedBall, wheelBall, heapBall, pileBall;
        V3 wheelCenter;
        double inside;
        Axes seedAxes, wheelAxes;
        V3 heapSize;

        /// 달릴 때 몸이 보는 쪽과 바퀴가 구르는 쪽을 맞춘다.
        const double WheelTurn = 0.35;
        const double HeapFront = 16;
        V3 heapAt;

        static readonly V3 SeedSize = new V3(5.6, 10.2, 3.8);
        static readonly V3 EarSize = new V3(8.7, 8.9, 3.8);

        readonly bool faceOnly;
        /// 작은 아이콘에서 눈을 키우고 잔손질을 빼는 정도, 0~1.
        readonly double plain;

        public Rig(PetView view) : this(view, Motion.At(view)) { }

        Rig(PetView view, Pose pose, bool faceOnly = false, double plain = 0)
        {
            this.view = view;
            this.pose = pose;
            this.faceOnly = faceOnly;
            this.plain = plain;
            Place();
            ShapeBody();
            ShapeHead();
            ShapeProps();
            ShapeLimbs();
            Surround();
        }

        /// 아이콘에 쓸 얼굴. 머리 한가운데가 원점이다.
        public static Rig Portrait(Coat coat, double plain)
        {
            var pose = Pose.Sitting();
            pose[J.HeadY] = 0;
            pose[J.HeadZ] = 0;
            pose[J.HeadYaw] = -0.12;
            pose[J.Blush] = 0.7;
            pose[J.Shadow] = 0;
            return new Rig(new PetView { Coat = coat, Facing = 0, Cheeks = 0.28 }, pose, true, plain);
        }

        double this[J j] => pose[j];

        public static Rig Peek(Coat coat, double tiny, Expression expression)
        {
            var p = Pose.Sitting();
            p[J.Roll] = 0.59;
            p[J.HeadRoll] = -0.19;
            p[J.HeadYaw] = -0.16;
            p[J.HeadPitch] = -0.16;
            p[J.Shadow] = 0;
            p[J.Blush] = 0.88;
            p[J.Smile] = 0.72;
            p[J.Mouth] = 0.19;
            p[J.Wide] = 0.35;
            p.Point(J.HandLX, -42, 65, 50);
            p.Point(J.HandRX, 15, 39, 41);
            p.Point(J.FootRX, 25, 5, 10);
            p[J.Toes] = 1;
            p.ApplyExpression(expression);
            var rig = new Rig(new PetView { Coat = coat, Facing = 0, Cheeks = 0.31 }, p, false, tiny);
            rig.bare[0] = new Ball(rig.bare[0].C, 7);
            rig.bare[1] = new Ball(rig.bare[1].C, 7.8);
            rig.Surround();
            return rig;
        }

        // ---- 모양 ----

        void Place()
        {
            inside = Curve.Unit(this[J.In]);
            size = this[J.Size] * Curve.Mix(1, InnerSize, inside);
            tall = this[J.Squash];
            wide = 1 / Math.Sqrt(tall);
            // 온몸을 기울이는 것은 어느 쪽을 보고 있든 화면에서 같은 쪽이어야 한다.
            root = Axes.Turn(0, 0, this[J.Roll]) * Axes.Turn(this[J.Turn] * view.Facing + this[J.Yaw], this[J.Pitch], 0);
            var pivot = new V3(0, this[J.Pivot], 0) * size;
            var shown = Curve.Unit(view.WheelShown);
            wheelCenter = new V3(0, AxleHeight - Sunk(shown), StepAside * Beside(shown) - Apart);
            origin = pose.Point(J.X) + pivot - root * pivot + Path(inside, shown);

            var loop = this[J.Loop];
            if (loop == 0) return;
            var carried = Axes.Around(WheelTurned.Z, loop);
            root = carried * root;
            origin = wheelCenter + carried * (origin - wheelCenter);
        }

        Axes WheelTurned => Axes.Turn(-WheelTurn * view.Facing + 0.010 * view.Speed * Math.Sin(view.WheelAngle), 0, 0);

        /// 쳇바퀴가 땅속에 잠긴 깊이. 온전한 크기로 솟아올라 살짝 튀었다가 앉는다.
        static double Sunk(double shown)
        {
            const double Spring = 0.45;
            var left = Curve.Unit(shown / InPlace) - 1;
            return -(AxleHeight + WheelRadius + 14) * ((Spring + 1) * left * left * left + Spring * left * left);
        }

        /// 이만큼 보이면 쳇바퀴는 제자리에 서 있다.
        const double InPlace = 0.55;

        static double Beside(double shown) => Curve.Rise(shown, 0, InPlace);

        /// 쳇바퀴가 이만큼 보일 때 안에 들어가 있을 수 있는 한도. 잠기기 시작하기 전에 나와야 한다.
        public static double Room(double shown) => Curve.Rise(shown, InPlace, 0.92);

        /// 바퀴 앞에서 테를 넘어 안쪽 바닥까지 뛰어드는 길.
        static V3 Path(double inside, double shown)
        {
            var middle = 2 * inside - 1;
            var hop = 30 * (1 - middle * middle * middle * middle);
            return new V3(0, hop + (AxleHeight - TrackRadius) * inside, StepAside * Beside(shown) - Apart * inside);
        }

        /// 온몸 좌표를 카메라 좌표로.
        V3 See(V3 p) => Camera * (origin + root * (new V3(p.X * wide, p.Y * tall, p.Z * wide) * size));

        void ShapeBody()
        {
            var plump = this[J.Belly];
            bodyAxes = Camera * root * Axes.Turn(0, this[J.BodyPitch], this[J.BodyRoll]);
            bodyAt = See(new V3(0, this[J.BodyY], this[J.BodyZ]));
            var k = size;
            belly = new V3(40 * plump * wide, 32.5 * tall, 36.5 * plump * wide) * k;
            chest = new V3(0, 20 * tall, 1) * k;
            chestSize = new V3(29 * wide, 25 * tall, 26 * wide) * k;
            haunch = new V3(23 * wide, -13 * tall, 12) * k;
            haunchSize = 19 * k;
            tail = new Ball(bodyAt + bodyAxes * (new V3(0, -20 * tall, -35 * plump) * k), 4.2 * k);
        }

        void ShapeHead()
        {
            var turn = this[J.Turn] * view.Facing;
            var yaw = this[J.HeadYaw] - this[J.HeadFront] * turn + view.Look.X * 0.55 * this[J.Follow];
            var pitch = this[J.HeadPitch] + view.Look.Y * 0.28 * this[J.Follow];
            // 옆을 보면서 더 옆을 보려 해도 얼굴은 보이는 데까지만 돌린다.
            var past = Math.Abs(turn + yaw) - 0.8;
            if (past > 0) yaw -= Math.Sign(turn + yaw) * (past - 0.27 * Math.Tanh(past / 0.27));
            headAxes = Camera * root * Axes.Turn(yaw, pitch, this[J.HeadRoll]);
            headAt = See(pose.Point(J.HeadX));

            var k = size;
            var h = this[J.HeadSquash];
            var w = 1 / Math.Sqrt(h);
            skull = new V3(38 * w, 32 * h, 34.5 * w) * k;

            var full = Fullness(view.Cheeks);
            for (int i = 0; i < 2; i++)
            {
                var side = i == 0 ? -1 : 1;
                var puff = full + this[i == 0 ? J.CheekL : J.CheekR];
                var sweep = Curve.Unit(this[J.Sweep]);
                var at = V3.Mix(V3.Mix(new V3(15, -10.5, 13), new V3(42, -13, 9), puff), V3.Mix(new V3(15, -10.5, 11), new V3(28.5, -8, -9), puff), sweep);
                at += new V3(0, this[J.CheekDrop] * (0.4 + full), 0);
                cheek[i] = new V3(at.X * w, at.Y * h, at.Z * w).On(side) * k;
                cheekSize[i] = V3.Mix(new V3(15.5, 13.5, 17), V3.Mix(new V3(29, 26, 28), new V3(19.5, 23, 32), sweep), puff) * k;

                eye[i] = new V3((17.6 + full * 1.4) * w, (-0.5 + full * 3.5) * h, 27.6 * w).On(side) * k;

                var way = new V3(this[i == 0 ? J.PullLX : J.PullRX], this[i == 0 ? J.PullLY : J.PullRY], 0);
                pulled[i] = new V3(V3.Dot(headAxes.X, way), V3.Dot(headAxes.Y, way), V3.Dot(headAxes.Z, way));

                var back = this[i == 0 ? J.EarL : J.EarR];
                var fold = Curve.Unit(this[i == 0 ? J.FoldL : J.FoldR]);
                var set = Axes.Turn(0.42 * side, -0.10 - back + 1.05 * fold, (-0.50 - 0.35 * back - 0.35 * fold) * side);
                earAxes[i] = headAxes * set;
                ear[i] = headAt + headAxes * (new V3(26 * side * w, 20.5 * h, -2 + 4 * fold) * k) + earAxes[i] * (new V3(0, 4.6, 0) * k);
            }

            eyeSize = new V3(8.5, 9.5, 6.5) * (k * (1 + 0.42 * plain) * (1 + 0.15 * Curve.Clamp(this[J.Wide], -0.4, 1.5)));
            muzzle = new V3(5.4, -11.5 * h, 28.5 * w) * k;
            nose = new V3(0, -6 * h + this[J.Nose], 37 * w) * k;
            var lick = Curve.Unit(this[J.Tongue]);
            tongue = new V3(0, -15.2 * h - 2.6 * lick, 35.2 * w) * k;
            tongueSize = new V3(3.3, 1 + 3.6 * lick, 1.9) * k;
            Strand(0, new V3(-0.5, 30, 11), new V3(5.5, 41.5, 13), new V3(-3.6, 1.4, 0), 1);
            Strand(1, new V3(2, 30, 10), new V3(11, 36.5, 12), new V3(-2, 2.6, 0), 0.8);
            Strand(2, new V3(-2.5, 30, 9.5), new V3(-8, 38.5, 10.5), new V3(1.6, 1.6, 0), 0.7);
        }

        /// 볼이 부푼 정도. 하나만 들어가도 티가 나고 끝까지 조금씩 커진다.
        internal static double Fullness(double cheeks)
        {
            const double Bend = 0.65, First = 0.01;
            return (Math.Pow(Curve.Unit(cheeks) + First, Bend) - Math.Pow(First, Bend)) / (Math.Pow(1 + First, Bend) - Math.Pow(First, Bend));
        }

        void Strand(int i, V3 root, V3 tip, V3 bow, double limp)
        {
            var sway = this[J.Tuft] * limp;
            var lift = this[J.HeadSquash];
            tuft[i * 3] = new V3(root.X, root.Y * lift, root.Z) * size;
            tuft[i * 3 + 1] = new V3(tip.X + sway * 11, tip.Y * lift - Math.Abs(sway) * 2, tip.Z) * size;
            tuft[i * 3 + 2] = bow * size;
        }

        void ShapeLimbs()
        {
            for (int i = 0; i < 2; i++)
            {
                var side = i == 0 ? -1 : 1;
                var shoulder = bodyAt + bodyAxes * (new V3(23 * side * wide, 21 * tall, 9) * size);
                var hand = OffCheeks(See(pose.Point(i == 0 ? J.HandLX : J.HandRX)));
                if (seedBall.R > 0 && this[J.Grip] > 0)
                {
                    var scale = Curve.Unit(this[J.Seed]);
                    var grip = new V3(side * (4.1 + (this[J.Parcel] > .5 ? 13 : 3.7) * scale), -2.2 * scale, 1.4);
                    hand = V3.Mix(hand, seedBall.C + Camera * root * grip * size, this[J.Grip] * Curve.Rise(scale, 0.03, 0.36));
                }
                var reach = hand - shoulder;
                var way = reach * (1 / Math.Max(reach.Length, 1e-3));
                limb[i * 2] = new Ball(shoulder, 9 * size);
                limb[i * 2 + 1] = new Ball(hand - way * (3 * size), 6 * size);
                bare[i * 2] = new Ball(hand, 5 * size);
                bare[i * 2 + 1] = new Ball(hand + way * (2.4 * size), 5 * size);

                var hip = bodyAt + bodyAxes * (new V3(20 * side * wide, -16 * tall, 8) * size);
                var heel = See(pose.Point(i == 0 ? J.FootLX : J.FootRX));
                var pitch = this[i == 0 ? J.FootLPitch : J.FootRPitch];
                var toe = Camera * root * Axes.Turn(0.30 * side, pitch, 0) * new V3(0, 0, 1);
                limb[i * 2 + 4] = new Ball(hip, 11 * size);
                limb[i * 2 + 5] = new Ball(heel - toe * (3 * size), 7 * size);
                bare[i * 2 + 4] = new Ball(heel - toe * (1 * size), 5.4 * size);
                bare[i * 2 + 5] = new Ball(heel + toe * (9 * size), 6.0 * size);
                across[i] = V3.Cross(way, new V3(0, 0.6, 0.8)).Unit;
                across[i + 2] = V3.Cross(toe, Camera * root * new V3(0, 1, 0)).Unit;
            }
        }

        /// 볼에 파묻힌 손을 살갗 위로 밀어 낸다.
        V3 OffCheeks(V3 hand)
        {
            for (int i = 0; i < 2; i++)
            {
                var off = hand - (headAt + headAxes * cheek[i]);
                var r = cheekSize[i];
                var paw = 2.5 * size;
                var x = V3.Dot(headAxes.X, off) / (r.X + paw);
                var y = V3.Dot(headAxes.Y, off) / (r.Y + paw);
                var z = V3.Dot(headAxes.Z, off) / (r.Z + paw);
                var depth = Math.Sqrt(x * x + y * y + z * z);
                if (depth >= 1 || depth < 0.05) continue;
                hand = headAt + headAxes * cheek[i] + off * (1 / depth);
            }
            return hand;
        }

        void ShapeProps()
        {
            var seed = Curve.Unit(this[J.Seed]);
            if (seed > 0.03)
            {
                seedBall = new Ball(See(pose.Point(J.SeedX)), (this[J.Parcel] > .5 ? 23 : SeedSize.Y) * seed * size + 1);
                seedAxes = Camera * root * Axes.Turn(0, this[J.SeedPitch], this[J.SeedRoll]);
            }

            if (Curve.Unit(view.WheelShown) > 0.005)
            {
                wheelBall = new Ball(Camera * wheelCenter, WheelRadius + WheelHalf);
                wheelAxes = Camera * WheelTurned;
            }

            ShapePile();

            var heap = Curve.Unit(this[J.Heap]);
            if (heap > 0.03)
            {
                heapSize = new V3(62 * Math.Sqrt(heap), 30 * heap, 36 * Math.Sqrt(heap)) * size;
                heapAt = new V3(0, 0, origin.Z + HeapFront);
                heapBall = new Ball(Camera * heapAt, Widest(heapSize) + 3);
            }
        }

        static readonly V3[] Spots = { new V3(-12, 3.3, 50), new V3(1, 3.3, 54), new V3(13, 3.3, 49), new V3(-2, 8.2, 51) };
        static readonly double[] SpotTurns = { 0.5, -0.35, 1.2, 0.1 };

        /// 앞에 늘어놓는 씨앗의 자리(햄스터 기준). 손이 여기에 닿으면 집거나 놓는 것처럼 보인다.
        public static V3 PileSpot(int i) => Spots[i];

        void ShapePile()
        {
            var middle = new V3(0, 0, 0);
            var shown = 0;
            for (int i = 0; i < Spots.Length; i++)
            {
                var grown = Curve.Unit(this[J.Pile] - i);
                pile[i] = new Ball(See(Spots[i]), 0.85 * size * grown);
                pileAlong[i] = Camera * root * new V3(Math.Sin(SpotTurns[i]), 0, Math.Cos(SpotTurns[i]));
                if (grown <= 0) continue;
                middle += pile[i].C;
                shown++;
            }
            if (shown == 0) return;
            middle *= 1.0 / shown;
            double r = 0;
            foreach (var seed in pile)
            {
                if (seed.R > 0) r = Math.Max(r, (seed.C - middle).Length + SeedSize.Y * seed.R);
            }
            pileBall = new Ball(middle, r + 1);
        }

        // ---- 감싸는 공 ----

        static double Widest(V3 r) => Math.Max(r.X, Math.Max(r.Y, r.Z));

        /// 부드럽게 이어 붙이면 조금 부풀므로 여유를 둔다.
        const double Swell = 5;

        void Surround()
        {
            var center = headAt + headAxes * new V3(0, 0, 4 * size);
            var r = Widest(skull);
            for (int i = 0; i < 2; i++)
            {
                r = Math.Max(r, (headAt + headAxes * cheek[i] - center).Length + Widest(cheekSize[i]));
                r = Math.Max(r, (headAt + headAxes * (cheek[i] + pulled[i]) - center).Length + 10 * size);
                r = Math.Max(r, (ear[i] - center).Length + EarSize.Y * size);
            }
            for (int i = 1; i < 9; i += 3) r = Math.Max(r, (headAt + headAxes * tuft[i] - center).Length + 2);
            if (view.Accessory != Accessory.None) r = Math.Max(r, 55 * size);
            headBall = new Ball(center, r + Swell);

            center = bodyAt + bodyAxes * (chest * 0.35);
            r = Math.Max((bodyAt - center).Length + Widest(belly), (bodyAt + bodyAxes * chest - center).Length + Widest(chestSize));
            for (int side = -1; side <= 1; side += 2) r = Math.Max(r, (bodyAt + bodyAxes * haunch.On(side) - center).Length + haunchSize);
            bodyBall = new Ball(center, r + Swell);

            limbBall = Wrap(limb, bare, tail);
            if (!faceOnly) return;
            bodyBall = new Ball(new V3(0, 0, 0), -1000);
            limbBall = bodyBall;
        }

        static Ball Wrap(Ball[] a, Ball[] b, Ball c)
        {
            var all = new List<Ball>(a);
            all.AddRange(b);
            all.Add(c);
            V3 low = all[0].C, high = all[0].C;
            foreach (var ball in all)
            {
                low = new V3(Math.Min(low.X, ball.C.X), Math.Min(low.Y, ball.C.Y), Math.Min(low.Z, ball.C.Z));
                high = new V3(Math.Max(high.X, ball.C.X), Math.Max(high.Y, ball.C.Y), Math.Max(high.Z, ball.C.Z));
            }
            var center = V3.Mix(low, high, 0.5);
            double r = 0;
            foreach (var ball in all) r = Math.Max(r, (ball.C - center).Length + ball.R);
            return new Ball(center, r + 2);
        }
    }
}
