namespace Boltagu.Art
{
    /// 자세를 이루는 값들. 길이는 그림 단위, 각도는 라디안이다. 앞을 볼 때 L은 화면 왼쪽, R은 오른쪽이다.
    enum J
    {
        // 온몸
        X, Y, Z,
        /// 옆을 볼 때 몸이 도는 각도. Facing을 곱한다.
        Turn,
        Yaw, Pitch, Roll,
        /// 온몸을 기울일 때의 중심 높이.
        Pivot,
        Squash,
        Size,

        BodyY, BodyZ, BodyPitch, BodyRoll,
        Belly,

        HeadX, HeadY, HeadZ, HeadYaw, HeadPitch, HeadRoll, HeadSquash,
        /// 1이면 몸이 옆을 봐도 얼굴은 보는 사람을 향한다.
        HeadFront,
        /// Look을 따라가는 정도.
        Follow,

        EarL, EarR, Tuft,
        CheekL, CheekR, CheekDrop,

        HandLX, HandLY, HandLZ,
        HandRX, HandRY, HandRZ,
        FootLX, FootLY, FootLZ, FootLPitch,
        FootRX, FootRY, FootRZ, FootRPitch,

        LidL, LidR,
        /// 감은 눈의 모양. 음수면 웃는 눈, 양수면 자는 눈이다.
        LidBend,
        Mouth, Smile, Teeth, Nose, Blush,
        /// 혀를 내민 정도, 0~1.
        Tongue,
        /// 땀방울, 0~1.
        Sweat,
        /// 눈이 뱅글뱅글 도는 정도, 0~1.
        Dizzy,
        /// 눈이 커진 정도. 0이 보통이고 음수면 게슴츠레하다.
        Wide,
        /// 앞에 놓인 씨앗 더미의 개수, 0~4.
        Pile,

        Seed, SeedX, SeedY, SeedZ, SeedPitch, SeedRoll, Parcel, Grip,
        Heap,
        Shadow,

        /// 쳇바퀴 앞에 있으면 0, 안에 있으면 1. 사이 값은 앞쪽 입구로 뛰어드는 길 위다.
        In,
        /// 쳇바퀴에 딸려 축을 중심으로 돈 각도. 보는 사람에게 시계 반대 방향이 양수다.
        Loop,
        /// 볼주머니를 뒤로 쓸어 넘긴 정도, 0~1.
        Sweep,
        /// 손가락과 발가락을 벌린 정도, 0~1.
        Toes,

        // 마우스로 만질 때. 만진 곳이 눌리고 따라 움직이는 기본 반응은 Touching이 모든 동작에 더하므로
        // 자세에는 그 위에 얹을 것만 적는다.
        /// 볼이 늘어난 끝의 자리. 화면에서 본 방향이고 y는 위가 양수다.
        PullLX, PullLY, PullRX, PullRY,
        /// 귀가 앞으로 접힌 정도, 0~1.
        FoldL, FoldR,
        /// 손길에 살이 눌린 깊이, 0~1. 눌리는 자리는 Touched가 정한다.
        Dent,

        Count
    }

    /// 한 순간의 자세. 모든 값이 이어져 있어서 두 자세를 섞기만 하면 동작이 부드럽게 넘어간다.
    sealed class Pose
    {
        readonly double[] values = new double[(int)J.Count];

        public double this[J j]
        {
            get => values[(int)j];
            set => values[(int)j] = value;
        }

        public static Pose Mix(Pose a, Pose b, double t)
        {
            var mixed = new Pose();
            for (int i = 0; i < mixed.values.Length; i++)
            {
                mixed.values[i] = Curve.Mix(a.values[i], b.values[i], t);
            }
            return mixed;
        }

        public V3 Point(J x) => new V3(this[x], this[x + 1], this[x + 2]);

        public void Point(J x, double px, double py, double pz)
        {
            this[x] = px;
            this[x + 1] = py;
            this[x + 2] = pz;
        }

        public void Hands(double x, double y, double z)
        {
            Point(J.HandLX, -x, y, z);
            Point(J.HandRX, x, y, z);
        }

        public void Lids(double open)
        {
            this[J.LidL] = open;
            this[J.LidR] = open;
        }

        public void ApplyExpression(Expression expression)
        {
            switch (expression)
            {
                case Expression.Smile:
                    this[J.Smile] = 1;
                    this[J.Mouth] = 0.68;
                    this[J.Blush] = 0.95;
                    this[J.LidBend] = -0.65;
                    Lids(0);
                    break;
                case Expression.Wink:
                    this[J.LidL] = 0;
                    this[J.LidBend] = -0.65;
                    this[J.Smile] = 0.9;
                    this[J.Mouth] = 0.32;
                    break;
                case Expression.Sleepy:
                    this[J.Wide] = -1;
                    this[J.Mouth] = 0;
                    this[J.HeadPitch] += 0.12;
                    this[J.LidBend] = 0.55;
                    break;
            }
        }

        /// 엉덩이를 붙이고 앉아 두 손을 가슴에 모은 자세.
        public static Pose Sitting()
        {
            var p = new Pose();
            p[J.Turn] = 0.70;
            p[J.Squash] = 1;
            p[J.Size] = 1;
            p[J.BodyY] = 32;
            p[J.BodyZ] = -2;
            p[J.Belly] = 1;
            p[J.HeadY] = 71;
            p[J.HeadZ] = 5;
            p[J.HeadSquash] = 1;
            p[J.HeadFront] = 0.30;
            p[J.Follow] = 1;
            p.Hands(10, 38, 33);
            p.Point(J.FootLX, -20, 5.5, 22);
            p.Point(J.FootRX, 20, 5.5, 22);
            p.Lids(1);
            p[J.LidBend] = 0.25;
            p[J.Blush] = 0.45;
            p[J.Shadow] = 1;
            return p;
        }

        /// 네 발로 선 자세.
        public static Pose OnAllFours()
        {
            var p = Sitting();
            p[J.Turn] = 1.22;
            p[J.BodyY] = 37;
            p[J.Belly] = 0.88;
            p[J.BodyZ] = -17;
            p[J.BodyPitch] = 1.25;
            p[J.HeadY] = 51;
            p[J.HeadZ] = 23;
            p[J.HeadFront] = 0.18;
            p.Hands(17, 5.5, 25);
            p.Point(J.FootLX, -26, 5.5, -24);
            p.Point(J.FootRX, 26, 5.5, -24);
            return p;
        }
    }
}
