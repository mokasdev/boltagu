using System;
using System.Windows;

namespace Boltagu.Life
{
    /// 무엇을 하고 어디에 있을지 정한다. 화면도 시계도 직접 보지 않아서 그대로 테스트할 수 있다.
    public sealed partial class Brain
    {
        const double LongestStep = 0.5;
        const double Slice = 1.0 / 60;

        /// 볼주머니에 담는 개수의 한도와 같다. 이보다 밀리면 어차피 앞의 것이 밀려난다.
        const int MostWaitingCopies = 30;
        const int MostMeals = 2;
        const double SeedsPerCheekful = 6;
        const double SwallowSeconds = 10;
        const double PettedTime = 1.6;

        const double SleepAfter = 60;
        /// 무슨 일이 있고 나서 이만큼은 다시 잠들지 않는다.
        const double SettleDown = 5;
        /// 부르면 이만큼은 산책을 나서지 않는다.
        const double LingerTime = 6;

        // 아래의 길이와 빠르기는 모두 키를 1로 본 값이다.
        const double PetEnough = 2.6;
        const double PetStill = 1.3;
        const double Gravity = 25;
        const double Terminal = 22;
        const double ThrowSide = 9;
        const double ThrowUp = 7;
        const double TopGait = 1.1;
        const double StepAccel = 2.5;
        const double SmallDrop = 1.5;
        const double HighDrop = 4.5;

        /// 달리고 나서 이보다 지쳤으면 숨을 고르고, 훨씬 지쳤으면 엎드리기도 한다.
        const double Winded = 0.35;
        const double Exhausted = 0.6;
        const double TireTime = 90;
        const double RestTime = 40;

        readonly Random random;
        readonly Ear ear = new Ear();
        readonly Wheel wheel = new Wheel();
        readonly Throw arm = new Throw();
        readonly Whims whims;
        internal StylePreset Style { get; set; } = new StylePreset();
        readonly Spring cheeks = new Spring(0, 1);
        readonly Spring swing = new Spring(-1, 1);
        readonly int[] lastVariant = new int[Enum.GetValues(typeof(Mood)).Length];

        bool placed;
        Floor floor;
        double size = 110;
        double fullness;
        double loudness;
        double idleSeconds;
        Point cursor;

        double heading;
        double turn;
        double calm = SettleDown;
        double patience;
        double linger;
        double destination;
        double gait;
        double pace;
        double tripAt;

        int copies;
        int meals;
        double eaten;
        double seeds;
        double Filled => fullness + (1 - fullness) * seeds / SeedsPerCheekful;
        double petting;
        double happy;
        double pettedFor;
        bool cheering;
        bool waving;
        bool touched;
        bool yawned;
        bool slept;
        double encore;
        double tired;
        /// 쳇바퀴 안에 있다. 넣거나 먹는 일로 잠깐 다른 동작을 해도 이어진다.
        bool aboard;

        Point hand;
        Vector grip;
        Vector velocity;
        bool justReleased;
        double highest;
        bool dizzy;

        public PetView View { get; } = new PetView();
        /// 발이 닿는 자리, 물리 픽셀.
        public Point Position;
        /// 켜 두면 산책하거나 잠들지 않고 그 자리에 머문다. 나머지 반응은 그대로다.
        public bool Stay { get; set; }
        /// 지금 몇 시인지, 0~24. 밤이 깊으면 하품이 잦다.
        public double Hour { get; set; } = 12;

        public Brain(int seed)
        {
            random = new Random(seed);
            whims = new Whims(random);
            heading = random.Next(2) == 0 ? 1 : -1;
            turn = heading;
            View.Facing = heading;
            patience = Between(1, 3);
        }

        /// 매끄럽게 그려야 할 만큼 움직이고 있다. 창이 프레임 속도를 정할 때 쓴다.
        public bool Lively
        {
            get
            {
                switch (View.Mood)
                {
                    case Mood.Idle:
                    case Mood.LookAround:
                    case Mood.Groom:
                    case Mood.Sleep:
                    case Mood.Yawn:
                    case Mood.Stretch:
                    case Mood.Sniff:
                    case Mood.Count:
                    case Mood.Flop:
                        return turn != heading || wheel.Shown > 0 || cheeks.Moving || swing.Moving;
                    default:
                        return true;
                }
            }
        }

        /// size는 물리 픽셀로 나타낸 키, fullness는 볼주머니가 찬 정도.
        public void Step(double dt, SenseFrame s, Floor floor, double size, double fullness)
        {
            dt = Ease.Finite(dt) ? Ease.Clamp(dt, 0, LongestStep) : 0;
            TakeSize(size);
            TakeFloor(floor);
            if (Ease.Finite(fullness)) this.fullness = Ease.Unit(fullness);
            seeds = Math.Max(0, seeds - dt / SwallowSeconds);
            var slices = Math.Max(1, (int)Math.Ceiling(dt / Slice));
            if (s.Scene == Scene.Focus)
            {
                for (var i = 0; i < slices; i++) Rest(dt / slices);
                return;
            }
            if (resting)
            {
                resting = false;
                Enter(Mood.Wake);
            }
            Notice(s);

            if (!placed)
            {
                placed = true;
                if (!Airborne) Position = new Point(Between(this.floor.Left, this.floor.Right), this.floor.Y);
            }
            if (View.Mood == Mood.Held) Carry(dt);
            if (justReleased) LetFly(dt);

            // 긴 프레임도 잘게 나누면 용수철과 낙하가 튀지 않는다.
            for (var i = 0; i < slices; i++) Live(dt / slices);
            Show();
        }

        public void Grab(Point cursor)
        {
            if (!Ease.Finite(cursor)) return;
            CancelPlay();
            Enter(Mood.Held);
            hand = cursor;
            grip = Position - cursor;
            velocity = new Vector();
            arm.Begin(Position);
            petting = 0;
            happy = 0;
            cheering = false;
        }

        public void Drag(Point cursor)
        {
            if (View.Mood != Mood.Held || !Ease.Finite(cursor)) return;
            hand = cursor;
            Position = hand + grip;
        }

        /// 던지는 빠르기는 다음 Step에서 정한다. 마지막 Step 뒤에 움직인 거리가 몇 초 동안의 일인지 그때 알 수 있다.
        public void Release()
        {
            if (View.Mood != Mood.Held) return;
            justReleased = true;
            Enter(Mood.Fall);
        }

        /// 누르지 않고 몸 위를 쓰다듬었다. 움직인 거리(물리 픽셀)를 넘긴다.
        public void Stroke(double distance)
        {
            if (!Ease.Finite(distance) || distance <= 0) return;
            if (Airborne) return;
            touched = true;
            petting = Math.Min(petting + distance / size, PetEnough * 1.5);
        }

        public void Feed()
        {
            meals = Math.Min(meals + 1, MostMeals);
        }

        /// 볼주머니에서 하나를 꺼냈다.
        public void Took()
        {
            // 꺼낸 것이 목록에 남아 fullness가 그대로여도 볼이 한 번 홀쭉해졌다 돌아온다.
            cheeks.Velocity -= 2.5;
            if (!Airborne) cheering = true;
        }

        /// 눌러서 불렀다. 잠을 깨고 잠시 그 자리에 머문다.
        public void Touch()
        {
            touched = true;
            calm = 0;
            linger = LingerTime;
        }

        /// 막 나타났다. 손을 흔들어 인사한다.
        public void Greet()
        {
            waving = true;
            linger = LingerTime;
        }

        bool Airborne => View.Mood == Mood.Held || View.Mood == Mood.Fall;

        bool Lingering => Stay || linger > 0;

        bool Asleep => View.Mood == Mood.Burrow || View.Mood == Mood.Sleep;

        /// 밤이 깊었다.
        bool Late => Hour >= 22.5 || Hour < 6;

        double Between(double low, double high) => low + random.NextDouble() * (high - low);

        bool Chance(double share) => random.NextDouble() < share;

        void TakeSize(double value)
        {
            if (!Ease.Finite(value) || value < 1) return;
            // 배율이 다른 모니터로 들고 가도 잡은 부위가 그대로이게 한다.
            grip *= value / size;
            size = value;
        }

        void TakeFloor(Floor next)
        {
            if (!Ease.Finite(next.Left) || !Ease.Finite(next.Right) || !Ease.Finite(next.Y)) return;
            if (next.Right < next.Left)
            {
                var middle = (next.Left + next.Right) / 2;
                next.Left = middle;
                next.Right = middle;
            }
            floor = next;
        }

        void Notice(SenseFrame s)
        {
            wheel.Press(s.Typed);
            copies = Math.Min(copies + Math.Max(0, Math.Min(s.Copied, MostWaitingCopies)), MostWaitingCopies);
            loudness = Ease.Unit(s.Loudness);
            idleSeconds = double.IsNaN(s.IdleSeconds) ? 0 : s.IdleSeconds;
            if (Ease.Finite(s.Cursor)) cursor = s.Cursor;
        }

        void Live(double dt)
        {
            View.Clock += dt;
            View.MoodTime += dt;
            calm += dt;
            encore -= dt;
            linger = Math.Max(0, linger - dt);
            petting = Ease.Toward(petting, 0, 1.25, dt);
            ear.Hear(loudness, dt);
            Relax(dt);

            if (!Visit(dt))
            {
                if (!Airborne) KeepOnFloor();
                React(dt);
            }
            touched = false;

            TurnWheel(dt);
            turn = Ease.Approach(turn, heading, 7 * dt);
            cheeks.Move(Filled, 9, 0.58, dt);
            MoveSwing(dt);
            MoveLook(dt);
        }

        void KeepOnFloor()
        {
            Position.X = Ease.Clamp(Position.X, floor.Left, floor.Right);
            if (floor.Y - Position.Y > 0.05 * size)
            {
                velocity = new Vector();
                Enter(Mood.Fall);
                return;
            }
            Position.Y = floor.Y;
        }

        void TurnWheel(double dt)
        {
            var running = View.Mood == Mood.Wheel;
            // 부르기만 하고 아직 오르지 않았으면, 햄스터가 가만히 기다릴 때만 나타난다.
            var awaited = View.Mood == Mood.Idle && Fitting() == Mood.HopOn;
            var effort = running ? 1 - 0.32 * tired : View.Mood == Mood.Stuff && aboard ? 0.4 : 0;
            wheel.Turn(aboard || awaited || View.Mood == Mood.HopOff, effort, dt);

            if (running) tired += wheel.Speed * dt / TireTime;
            else tired -= dt / (View.Mood == Mood.Sleep ? RestTime / 2 : RestTime);
            tired = Ease.Unit(tired);
        }

        // ---- 무엇을 할까 ----

        static int Rank(Mood mood)
        {
            if (mood >= Mood.Nuzzle) return 6;
            switch (mood)
            {
                case Mood.Held: return 9;
                case Mood.Fall:
                case Mood.Land: return 8;
                case Mood.Stuff: return 7;
                case Mood.Dizzy: return 6;
                case Mood.Eat:
                case Mood.Petted:
                case Mood.Cheer: return 5;
                case Mood.HopOn:
                case Mood.Wheel:
                case Mood.Tumble:
                case Mood.HopOff: return 4;
                case Mood.Wave:
                case Mood.Pant: return 3;
                case Mood.Sing:
                case Mood.Dance: return 2;
                case Mood.Burrow:
                case Mood.Sleep:
                case Mood.Wake: return 1;
                default: return 0;
            }
        }

        /// 지금 상황에 가장 어울리는 일.
        Mood Fitting()
        {
            if (copies > 0) return Mood.Stuff;
            if (meals > 0) return Mood.Eat;
            if (cheering) return Mood.Cheer;
            if (happy > 0) return Mood.Petted;
            if (wheel.Called) return Mood.HopOn;
            if (waving) return Mood.Wave;
            if (ear.Music) return Mood.Sing;
            var sleepy = idleSeconds >= SleepAfter && calm >= SettleDown;
            if (sleepy && !ear.Busy && !Stay) return Mood.Burrow;
            return Mood.Idle;
        }

        /// 하던 일을 마치고 다음 일로 넘어간다.
        void Settle()
        {
            var next = Fitting();
            if (aboard && wheel.Stands && Rank(next) <= Rank(Mood.Wheel))
            {
                Enter(wheel.Active ? Mood.Wheel : Mood.HopOff);
                return;
            }
            Begin(next);
        }

        void Begin(Mood next)
        {
            switch (next)
            {
                case Mood.HopOn:
                    if (wheel.Stands) Enter(Mood.HopOn);
                    else if (View.Mood != Mood.Idle) Enter(Mood.Idle);
                    return;
                case Mood.Burrow:
                    // 잠들기 전에는 하품부터 한 번 한다.
                    if (yawned) Enter(Mood.Burrow);
                    else Enter(Mood.Yawn);
                    return;
                default:
                    Enter(next);
                    return;
            }
        }

        void Enter(Mood mood)
        {
            View.Before = View.Mood;
            View.BeforeTime = View.MoodTime;
            View.BeforeVariant = View.Variant;
            View.Mood = mood;
            View.MoodTime = 0;
            View.Variant = PickVariant(mood);
            pace = 0;
            if (Rank(mood) > 1 || mood == Mood.Wake) calm = 0;
            if (Rank(mood) > 1) slept = false;
            aboard = mood == Mood.HopOn || mood == Mood.Wheel || mood == Mood.Tumble || (aboard && mood == Mood.Stuff);

            switch (mood)
            {
                case Mood.Stuff:
                    copies--;
                    break;
                case Mood.Eat:
                    // 먹다가 다른 일을 했으면 남은 만큼만 마저 먹는다.
                    View.MoodTime = eaten;
                    break;
                case Mood.Petted:
                    pettedFor = happy;
                    happy = 0;
                    break;
                case Mood.Cheer:
                    cheering = false;
                    break;
                case Mood.Wave:
                    waving = false;
                    break;
                case Mood.Dizzy:
                    dizzy = false;
                    break;
                case Mood.Yawn:
                    yawned = true;
                    break;
                case Mood.Sleep:
                    slept = true;
                    break;
                case Mood.Wake:
                    yawned = false;
                    break;
                case Mood.Sing:
                    encore = Between(12, 28);
                    break;
                case Mood.Idle:
                    patience = Between(4, 11) * (Late ? 1.4 : 1);
                    break;
                case Mood.LookAround:
                    patience = Between(2, 3.2);
                    break;
                case Mood.Groom:
                    patience = Between(2.5, 4);
                    break;
                case Mood.Flop:
                    patience = Between(6, 14);
                    break;
                case Mood.Fall:
                    highest = Position.Y;
                    break;
            }
        }

        /// 바로 앞에 한 모습은 피한다.
        int PickVariant(Mood mood)
        {
            if (mood == Mood.Land) return LandingSize();
            var pick = (lastVariant[(int)mood] + 1 + random.Next(2)) % 3;
            lastVariant[(int)mood] = pick;
            return pick;
        }

        /// 높이서 떨어질수록 크게 내려앉는다.
        int LandingSize()
        {
            var drop = (floor.Y - highest) / size;
            return drop < SmallDrop ? 0 : drop < HighDrop ? 1 : 2;
        }

        void React(double dt)
        {
            if (View.Mood == Mood.Held) return;
            if (View.Mood == Mood.Fall)
            {
                FallOn(dt);
                return;
            }
            if (View.Mood >= Mood.Nuzzle && MoodTimes.Of(View.Mood) == null)
            {
                if (contactLeft > 0) return;
                Settle();
                return;
            }
            if (petting >= PetEnough && View.Mood != Mood.Petted && View.Mood != Mood.Eat) happy = PettedTime;

            var fitting = Fitting();
            var urgent = Rank(fitting) > Rank(View.Mood) && !Drowsy(fitting) && !CanWait(fitting);
            // 쳇바퀴가 서기를 기다리는 동안에는 하던 대로 가만히 있는다.
            var awaiting = fitting == Mood.HopOn && View.Mood == Mood.Idle && !wheel.Stands;
            if (urgent && !awaiting)
            {
                Begin(fitting);
                return;
            }
            Continue(fitting, dt);
        }

        /// 잠결에는 바로 달리거나 노래하지 못하고 먼저 깨어난다.
        bool Drowsy(Mood next)
        {
            var sleepy = Asleep || View.Mood == Mood.Wake;
            return sleepy && (next == Mood.HopOn || next == Mood.Sing || next == Mood.Wave);
        }

        /// 급하지 않은 일이면 걸음을 멈추거나 하던 짓을 마친 다음에 한다.
        bool CanWait(Mood next)
        {
            if (View.Mood == Mood.Walk) return Rank(next) <= Rank(Mood.HopOn);
            var busy = View.Mood != Mood.Idle && View.Mood != Mood.Flop;
            return busy && Rank(View.Mood) == 0 && (next == Mood.Sing || next == Mood.Burrow);
        }

        void Continue(Mood fitting, double dt)
        {
            var time = View.MoodTime;
            var over = time >= (MoodTimes.Of(View.Mood) ?? patience);
            switch (View.Mood)
            {
                case Mood.Land:
                    if (!over) break;
                    if (dizzy) Enter(Mood.Dizzy);
                    else Settle();
                    break;
                case Mood.Stuff:
                    if (time >= StuffTime()) Settle();
                    break;
                case Mood.Eat:
                    if (eaten < 2.45 && time >= 2.45) seeds = Math.Min(SeedsPerCheekful, seeds + 1);
                    eaten = time;
                    if (!over) break;
                    eaten = 0;
                    meals--;
                    Settle();
                    break;
                case Mood.Petted:
                    var stillPetted = petting > PetStill && meals == 0;
                    if (time >= pettedFor && !stillPetted) Settle();
                    break;
                case Mood.HopOn:
                    if (over) Enter(Mood.Wheel);
                    break;
                case Mood.Wheel:
                    if (wheel.TakeSuddenStop() && Chance(0.3)) Enter(Mood.Tumble);
                    else if (!wheel.Active) Enter(Mood.HopOff);
                    break;
                case Mood.HopOff:
                    if (!over) break;
                    if (tired >= Winded && Rank(fitting) < Rank(Mood.Pant)) Enter(Mood.Pant);
                    else Settle();
                    break;
                case Mood.Pant:
                    if (!over) break;
                    if (tired >= Exhausted && fitting == Mood.Idle && Chance(0.6)) Enter(Mood.Flop);
                    else Settle();
                    break;
                case Mood.Sing:
                    if (!ear.Music) Settle();
                    else if (encore <= 0) Enter(Mood.Dance);
                    break;
                case Mood.Burrow:
                case Mood.Sleep:
                    var disturbed = touched || Stay || idleSeconds < SleepAfter || Drowsy(fitting);
                    if (disturbed) Enter(Mood.Wake);
                    else if (View.Mood == Mood.Burrow && over) Enter(Mood.Sleep);
                    break;
                case Mood.Wake:
                    if (!over) break;
                    if (slept && fitting == Mood.Idle) Enter(Mood.Stretch);
                    else Settle();
                    slept = false;
                    break;
                case Mood.Walk:
                    Stroll(Lingering || fitting != Mood.Idle, dt);
                    break;
                case Mood.Idle:
                    if (time * Style.Activity >= patience && fitting == Mood.Idle && wheel.Shown <= 0) Amuse();
                    break;
                default:
                    if (over) Settle();
                    break;
            }
        }

        /// 밀린 것이 많을수록 빨리 밀어 넣는다.
        double StuffTime()
        {
            if (copies == 0) return MoodTimes.Of(Mood.Stuff) ?? 0;
            return Math.Max(0.18, 0.45 - 0.05 * copies);
        }

        /// 할 일이 없을 때 혼자 노는 법.
        void Amuse()
        {
            var next = whims.Next(new Whims.Scene
            {
                Lingering = Lingering,
                Late = Late,
                Drowsy = idleSeconds > SleepAfter / 2,
                Cheeks = cheeks.Value,
                Tired = tired,
                Personality = Style.Personality,
                Favorite = Style.Favorite,
            });
            if (next == Mood.Walk) SetOff();
            else if (next == Mood.Idle)
            {
                heading = -heading;
                Enter(Mood.Idle);
            }
            else Enter(next);
        }

        // ---- 움직임 ----

        void SetOff()
        {
            var way = random.Next(2) == 0 ? 1 : -1;
            var distance = Between(1.2, 8) * size;
            var goal = Position.X + way * distance;
            if (goal < floor.Left || goal > floor.Right) goal = Position.X - way * distance;
            goal = Ease.Clamp(goal, floor.Left, floor.Right);
            if (Math.Abs(goal - Position.X) < 0.3 * size)
            {
                Enter(Mood.LookAround);
                return;
            }
            Enter(Mood.Walk);
            destination = goal;
            // 볼이 무거우면 느릿느릿 걷는다.
            gait = Between(0.6, 1) * TopGait * (1 - 0.45 * cheeks.Value);
            var hasty = gait > 0.85 * TopGait;
            tripAt = hasty && Chance(0.12) ? Between(1, 2.5) : double.MaxValue;
        }

        void Stroll(bool halting, double dt)
        {
            destination = Ease.Clamp(destination, floor.Left, floor.Right);
            var left = destination - Position.X;
            var distance = Math.Abs(left);
            var arrived = distance < 0.5;
            if (!arrived) heading = Math.Sign(left);
            // 몸을 돌리기 전에는 뒷걸음질 치지 않는다.
            if (turn * heading < 0.4)
            {
                pace = 0;
                if (halting || arrived) Settle();
                return;
            }
            if (halting || arrived)
            {
                pace -= StepAccel * size * dt;
                if (pace <= 0)
                {
                    Settle();
                    return;
                }
            }
            else
            {
                var braking = Math.Sqrt(2 * StepAccel * size * distance);
                var wanted = Math.Max(0.1 * size, Math.Min(gait * size, braking));
                pace = Math.Min(wanted, pace + StepAccel * size * dt);
                if (View.MoodTime >= tripAt && pace > 0.8 * TopGait * size)
                {
                    Enter(Mood.Trip);
                    return;
                }
            }
            Position.X += heading * Math.Min(distance, pace * dt);
        }

        void Carry(double dt)
        {
            Position = hand + grip;
            arm.Move(Position, size, dt);
            velocity = Ease.Toward(velocity, arm.Speed, 14, dt);
        }

        /// 막 놓였다. 마지막 순간의 손짓대로 날아간다.
        void LetFly(double dt)
        {
            arm.Move(Position, size, dt);
            // 다음 프레임이 오기 전에 놓으면 시간이 흐르지 않았을 수 있다.
            if (dt <= 0 && arm.Pending) return;
            justReleased = false;
            velocity = arm.Fling;
            velocity.X = Ease.Clamp(velocity.X, -ThrowSide * size, ThrowSide * size);
            velocity.Y = Ease.Clamp(velocity.Y, -ThrowUp * size, Terminal * size);
            dizzy |= arm.Shaken;
            HopFromBelow();
        }

        void FallOn(double dt)
        {
            if (justReleased) return;
            var before = Position.X;
            velocity.Y = Math.Min(velocity.Y + Gravity * size * dt, Terminal * size);
            velocity.X = Ease.Toward(velocity.X, 0, 0.8, dt);
            var next = before + velocity.X * dt;
            // 바닥 바깥에서 놓았으면 순간이동하지 않고 떨어지면서 안으로 들어온다.
            next = Ease.Clamp(next, Math.Min(floor.Left, before), Math.Max(floor.Right, before));
            var inside = Ease.Clamp(next, floor.Left, floor.Right);
            Position.X = next == inside ? inside : Ease.Toward(next, inside, 12, dt);
            Position.Y += velocity.Y * dt;
            highest = Math.Min(highest, Position.Y);

            if (velocity.Y < 0 || Position.Y < floor.Y) return;
            Position = new Point(inside, floor.Y);
            velocity = new Vector();
            dizzy |= LandingSize() == 2;
            Enter(Mood.Land);
        }

        /// 바닥보다 아래에서 놓으면 바닥 위로 폴짝 뛰어오른 다음 내려앉는다.
        void HopFromBelow()
        {
            var depth = Position.Y - floor.Y;
            if (depth <= 0) return;
            depth = Math.Min(depth, 0.6 * size);
            Position.Y = floor.Y + depth;
            velocity.Y = -Math.Sqrt(2 * Gravity * size * (depth + 0.15 * size));
            highest = Position.Y;
        }

        /// 양수면 발이 오른쪽으로 쏠린다. 목덜미를 잡혀 있으니 발은 움직이는 쪽의 반대로 처진다.
        void MoveSwing(double dt)
        {
            if (View.Mood == Mood.Held)
            {
                swing.Move(Ease.Clamp(-velocity.X / (7 * size), -1, 1), 9, 0.35, dt);
                return;
            }
            if (View.Mood == Mood.Fall)
            {
                swing.Move(Ease.Clamp(-velocity.X / (ThrowSide * size), -1, 1), 9, 0.5, dt);
                return;
            }
            swing.Move(0, 14, 0.8, dt);
        }

        void MoveLook(double dt)
        {
            var target = new Vector();
            if (View.Mood == Mood.LookAround)
            {
                var phase = Ease.Unit(View.MoodTime / patience) * 2 * Math.PI;
                target = new Vector(Math.Sin(phase) * 0.9 * heading, -0.15);
            }
            if (visit.HasValue && View.Mood == Mood.Hear)
            {
                var toward = visit.Value - Position;
                target = toward / Math.Max(size, toward.Length);
            }
            else if (!Asleep)
            {
                var toCursor = cursor - new Point(Position.X, Position.Y - 0.6 * size);
                var distance = toCursor.Length / size;
                var interest = Ease.Smooth(Ease.Unit((5 - distance) / 2));
                var gaze = toCursor / size / Math.Sqrt(1 + distance * distance);
                // 너무 멀면 길이 계산이 넘칠 수 있어서 관심이 있을 때만 섞는다.
                if (interest > 0) target += (gaze - target) * interest;
            }
            View.Look.X = Ease.Clamp(Ease.Toward(View.Look.X, target.X, 7, dt), -1, 1);
            View.Look.Y = Ease.Clamp(Ease.Toward(View.Look.Y, target.Y, 7, dt), -1, 1);
        }

        void Show()
        {
            View.Facing = Math.Sin(turn * Math.PI / 2);
            View.WheelAngle = wheel.Angle;
            View.WheelShown = wheel.Shown;
            View.Speed = View.Mood == Mood.Walk ? Ease.Unit(pace / (TopGait * size)) : wheel.Speed;
            View.Tired = tired;
            View.Cheeks = Ease.Unit(cheeks.Value * Style.CheekScale);
            View.Loudness = ear.Loudness;
            View.Swing = swing.Value;
        }
    }
}
