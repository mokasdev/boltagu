using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Boltagu.Life;
using Xunit;

namespace Boltagu.Tests
{
    public class LifeBrainTests
    {
        const double Frame = 1.0 / 60;
        const double Size = 100;

        /// 햄스터 하나와 그 주변. 시간을 흘려보내며 결과를 본다.
        sealed class World
        {
            public readonly Brain Brain;
            public Floor Floor = new Floor { Left = 100, Right = 1800, Y = 1000, Scale = 1 };
            public double Fullness;
            public double Loudness;
            public double Idle;
            public double PixelSize = Size;
            public Point Cursor = new Point(-9000, -9000);

            public World(int seed = 7)
            {
                Brain = new Brain(seed);
                Tick();
            }

            public PetView View => Brain.View;
            public Mood Mood => Brain.View.Mood;

            public void Tick(double dt = Frame, int typed = 0, int copied = 0)
            {
                var s = new SenseFrame
                {
                    Typed = typed,
                    Copied = copied,
                    Loudness = Loudness,
                    IdleSeconds = Idle,
                    Cursor = Cursor,
                };
                Brain.Step(dt, s, Floor, PixelSize, Fullness);
            }

            public void Run(double seconds, Action? each = null, double dt = Frame)
            {
                for (var t = 0.0; t < seconds; t += dt)
                {
                    Tick(dt);
                    each?.Invoke();
                }
            }

            /// 한 타를 누름과 뗌 두 번으로 센다.
            public void Type(double seconds, double keysPerSecond, Action? each = null)
            {
                var due = 1.0;
                for (var t = 0.0; t < seconds; t += Frame)
                {
                    var events = (int)due;
                    due += keysPerSecond * 2 * Frame - events;
                    Tick(typed: events);
                    each?.Invoke();
                }
            }

            public bool RunUntil(Func<bool> done, double most, double dt = Frame)
            {
                for (var t = 0.0; t < most; t += dt)
                {
                    if (done()) return true;
                    Tick(dt);
                }
                return done();
            }

            public void Doze()
            {
                Idle = 100;
                Assert.True(RunUntil(() => Mood == Mood.Sleep, 20));
            }

            public void LiftTo(double x, double y)
            {
                Brain.Grab(Brain.Position);
                Brain.Drag(new Point(x, y));
                Run(0.6);
            }
        }

        // ---- 바닥 ----

        [Fact]
        public void 바닥_위_아무_데서나_시작한다()
        {
            var spots = Enumerable.Range(0, 40).Select(seed => new World(seed).Brain.Position).ToList();
            Assert.All(spots, p => Assert.InRange(p.X, 100, 1800));
            Assert.All(spots, p => Assert.Equal(1000, p.Y));
            Assert.True(spots.Max(p => p.X) - spots.Min(p => p.X) > 800);
        }

        [Fact]
        public void 같은_씨앗이면_똑같이_움직인다()
        {
            var a = new World(3);
            var b = new World(3);
            a.Run(60);
            b.Run(60);
            Assert.Equal(a.Brain.Position, b.Brain.Position);
            Assert.Equal(a.Mood, b.Mood);
        }

        [Fact]
        public void 혼자_두면_걷고_둘러보고_몸단장하며_바닥을_벗어나지_않는다()
        {
            var w = new World();
            var seen = new HashSet<Mood>();
            w.Run(300, () =>
            {
                seen.Add(w.Mood);
                Assert.InRange(w.Brain.Position.X, w.Floor.Left, w.Floor.Right);
                Assert.Equal(w.Floor.Y, w.Brain.Position.Y);
            });
            foreach (var activity in new[] { Mood.Idle, Mood.LookAround, Mood.Groom, Mood.Walk })
                Assert.Contains(activity, seen);
            Assert.DoesNotContain(Mood.Count, seen);
        }

        [Fact]
        public void 방향은_사이_값을_거쳐_부드럽게_바뀐다()
        {
            var w = new World();
            var before = w.View.Facing;
            var middle = 0;
            var right = false;
            var left = false;
            w.Run(300, () =>
            {
                Assert.True(Math.Abs(w.View.Facing - before) < 0.3);
                before = w.View.Facing;
                if (Math.Abs(before) < 0.9) middle++;
                right |= before > 0.999;
                left |= before < -0.999;
            });
            Assert.True(middle > 10);
            Assert.True(right && left);
        }

        [Fact]
        public void 걸을_때는_바라보는_쪽으로_나아간다()
        {
            var w = new World();
            var x = w.Brain.Position.X;
            var fastest = 0.0;
            w.Run(200, () =>
            {
                var moved = w.Brain.Position.X - x;
                x = w.Brain.Position.X;
                if (w.Mood != Mood.Walk) return;
                fastest = Math.Max(fastest, w.View.Speed);
                Assert.True(moved * w.View.Facing >= 0);
            });
            Assert.True(fastest > 0.5);
        }

        [Fact]
        public void 좁은_바닥에서도_멈추지_않고_지낸다()
        {
            var w = new World();
            w.Floor = new Floor { Left = 500, Right = 500, Y = 800, Scale = 1 };
            w.Run(1);
            w.Run(60, () => Assert.Equal(new Point(500, 800), w.Brain.Position));
        }

        [Fact]
        public void 바닥이_내려가면_떨어지고_올라오면_따라_올라선다()
        {
            var w = new World();
            w.Floor.Y = 1300;
            w.Tick();
            Assert.Equal(Mood.Fall, w.Mood);
            Assert.True(w.RunUntil(() => w.Mood == Mood.Land, 3));
            Assert.Equal(1300, w.Brain.Position.Y);

            w.Floor.Y = 900;
            w.Tick();
            Assert.Equal(900, w.Brain.Position.Y);
        }

        [Fact]
        public void 해상도나_모니터가_바뀌면_새_바닥_안으로_들어온다()
        {
            var w = new World();
            w.Floor = new Floor { Left = -2500, Right = -200, Y = 700, Scale = 1.5 };
            w.PixelSize = Size * 1.5;
            w.Tick();
            Assert.InRange(w.Brain.Position.X, -2500, -200);
            Assert.Equal(700, w.Brain.Position.Y);
        }

        [Fact]
        public void 뒤집히거나_잘못된_바닥도_견딘다()
        {
            var w = new World();
            w.Floor = new Floor { Left = 900, Right = 700, Y = 1000, Scale = 1 };
            w.Tick();
            Assert.Equal(800, w.Brain.Position.X);
            w.Floor = new Floor { Left = double.NaN, Right = 0, Y = double.PositiveInfinity, Scale = 0 };
            w.Tick();
            Assert.Equal(new Point(800, 1000), w.Brain.Position);
        }

        // ---- 타이핑 ----

        [Fact]
        public void 타이핑하면_제자리에서_쳇바퀴를_돌린다()
        {
            var w = new World();
            w.RunUntil(() => w.Mood == Mood.Walk, 100);
            w.Tick(typed: 1);
            Assert.Equal(0, w.View.WheelShown);
            var boarded = false;
            w.Type(3, 5, () =>
            {
                if (w.Mood != Mood.HopOn) return;
                boarded = true;
                Assert.Equal(1, w.View.WheelShown);
            });
            Assert.True(boarded);
            Assert.Equal(Mood.Wheel, w.Mood);
            var x = w.Brain.Position.X;
            var angle = w.View.WheelAngle;
            w.Type(3, 5, () =>
            {
                Assert.Equal(Mood.Wheel, w.Mood);
                Assert.Equal(x, w.Brain.Position.X);
                Assert.True(w.View.WheelAngle >= angle);
                angle = w.View.WheelAngle;
            });
            Assert.True(angle > 3);
            Assert.Equal(1, w.View.WheelShown);
        }

        [Fact]
        public void 빨리_칠수록_빨리_달리고_초당_여덟_타면_전속력이다()
        {
            double SpeedAt(double keys)
            {
                var w = new World();
                w.Type(4, keys);
                return w.View.Speed;
            }

            Assert.InRange(SpeedAt(2), 0.1, 0.4);
            Assert.InRange(SpeedAt(4), 0.35, 0.65);
            Assert.InRange(SpeedAt(8), 0.88, 1);
            Assert.InRange(SpeedAt(30), 0.95, 1);
        }

        [Fact]
        public void 빠르기와_쳇바퀴는_갑자기_변하지_않는다()
        {
            var w = new World();
            var speed = 0.0;
            var shown = 0.0;
            void Check()
            {
                Assert.True(Math.Abs(w.View.Speed - speed) < 0.15);
                Assert.True(Math.Abs(w.View.WheelShown - shown) < 0.15);
                speed = w.View.Speed;
                shown = w.View.WheelShown;
            }

            w.Tick();
            speed = w.View.Speed;
            w.Brain.Touch();
            w.Tick();
            speed = w.View.Speed;
            w.Type(3, 10, Check);
            w.Run(2, Check);
        }

        [Fact]
        public void 마지막_입력_뒤_일초_반쯤에_멈춘다()
        {
            var w = new World();
            w.Type(3, 8);
            w.Run(1.2);
            Assert.True(w.Mood == Mood.Wheel || w.Mood == Mood.Tumble);
            w.Run(0.7);
            Assert.NotEqual(Mood.Wheel, w.Mood);
            Assert.InRange(w.View.Speed, 0, 0.05);
            Assert.True(w.RunUntil(() => w.Mood == Mood.HopOff || w.View.WheelShown < 1, 1.5));
            w.Run(1.1);
            Assert.Equal(0, w.View.WheelShown);
        }

        [Fact]
        public void 쳇바퀴가_사라지기_전에는_걷지_않는다()
        {
            for (var seed = 0; seed < 20; seed++)
            {
                var w = new World(seed);
                w.Type(1, 6);
                var x = w.Brain.Position.X;
                w.Run(20, () =>
                {
                    if (w.View.WheelShown > 0) Assert.Equal(x, w.Brain.Position.X);
                });
            }
        }

        // ---- 복사 ----

        [Fact]
        public void 복사하면_볼에_넣고_제자리로_돌아온다()
        {
            var w = new World();
            w.Tick(copied: 1);
            Assert.Equal(Mood.Stuff, w.Mood);
            w.Run(0.8);
            Assert.Equal(Mood.Stuff, w.Mood);
            w.Run(0.2);
            Assert.Equal(Mood.Idle, w.Mood);
        }

        [Fact]
        public void 달리던_중에_복사하면_넣고_나서_다시_달린다()
        {
            var w = new World();
            w.Type(2, 6);
            w.Tick(typed: 1, copied: 1);
            Assert.Equal(Mood.Stuff, w.Mood);
            w.Type(0.7, 6, () => Assert.Equal(1, w.View.WheelShown));
            Assert.Equal(Mood.Stuff, w.Mood);
            w.Type(0.4, 6);
            Assert.Equal(Mood.Wheel, w.Mood);
        }

        [Fact]
        public void 여러_번_복사하면_빠르게_이어서_넣는다()
        {
            var w = new World();
            var starts = 0;
            var last = double.MaxValue;
            w.Tick(copied: 3);
            var time = 0.0;
            while (w.Mood == Mood.Stuff)
            {
                if (w.View.MoodTime < last) starts++;
                last = w.View.MoodTime;
                w.Tick();
                time += Frame;
            }
            Assert.Equal(3, starts);
            Assert.InRange(time, 1.5, 2);
        }

        [Fact]
        public void 터무니없이_많이_복사해도_곧_끝난다()
        {
            var w = new World();
            w.Tick(typed: int.MaxValue, copied: int.MaxValue);
            w.Tick(typed: int.MinValue, copied: int.MinValue);
            w.Run(8);
            Assert.True(w.Mood < Mood.Wheel);
        }

        [Fact]
        public void 볼은_살짝_넘쳤다가_찬_만큼_부푼다()
        {
            var w = new World();
            w.Fullness = 0.5;
            var most = 0.0;
            w.Run(2, () => most = Math.Max(most, w.View.Cheeks));
            Assert.InRange(most, 0.51, 0.6);
            Assert.Equal(0.5, w.View.Cheeks, 2);
        }

        // ---- 소리 ----

        [Theory]
        [InlineData(0.3)]
        [InlineData(1)]
        [InlineData(2)]
        public void 짧은_알림음에는_노래하지_않는다(double length)
        {
            var w = new World();
            for (var i = 0; i < 6; i++)
            {
                w.Loudness = 0.8;
                w.Run(length, () => Assert.NotEqual(Mood.Sing, w.Mood));
                w.Loudness = 0;
                w.Run(6, () => Assert.NotEqual(Mood.Sing, w.Mood));
            }
        }

        [Fact]
        public void 소리가_몇_초_이어지면_노래하고_조용한_대목은_참는다()
        {
            var w = new World();
            w.Loudness = 0.5;
            w.Run(4);
            Assert.Equal(Mood.Sing, w.Mood);
            Assert.Equal(0.5, w.View.Loudness, 1);

            w.Loudness = 0;
            w.Run(2.5, () => Assert.Equal(Mood.Sing, w.Mood));
            w.Loudness = 0.5;
            w.Run(3, () => Assert.Equal(Mood.Sing, w.Mood));
            w.Loudness = 0;
            w.Run(5);
            Assert.NotEqual(Mood.Sing, w.Mood);
        }

        [Fact]
        public void 박자_사이가_비어도_음악으로_듣는다()
        {
            var w = new World();
            for (var beat = 0; beat < 10; beat++)
            {
                w.Loudness = 0.6;
                w.Run(0.15);
                w.Loudness = 0;
                w.Run(0.35);
            }
            Assert.Equal(Mood.Sing, w.Mood);
        }

        [Fact]
        public void 음악을_들으며_타이핑하면_달리고_그치면_다시_노래한다()
        {
            var w = new World();
            w.Loudness = 0.5;
            w.Run(4);
            w.Type(2, 6);
            Assert.Equal(Mood.Wheel, w.Mood);
            w.Run(3.1);
            Assert.Equal(Mood.Sing, w.Mood);
        }

        // ---- 잠 ----

        [Fact]
        public void 일_분쯤_입력이_없으면_파고들어_잔다()
        {
            var w = new World();
            w.Idle = 55;
            w.Run(20, () => Assert.False(w.Mood == Mood.Burrow || w.Mood == Mood.Sleep));
            w.Idle = 65;
            Assert.True(w.RunUntil(() => w.Mood == Mood.Burrow, 8));
            Assert.True(w.RunUntil(() => w.Mood == Mood.Sleep, 2));
            w.Run(600, () => Assert.Equal(Mood.Sleep, w.Mood));
        }

        [Fact]
        public void 음악이_나오면_자지_않고_자다가도_깨어_노래한다()
        {
            var w = new World();
            w.Loudness = 0.4;
            w.Idle = 10;
            w.Run(5);
            w.Idle = 500;
            w.Run(60, () => Assert.True(w.Mood == Mood.Sing || w.Mood == Mood.Dance));
            w.Loudness = 0;
            Assert.True(w.RunUntil(() => w.Mood == Mood.Sleep, 20));
            w.Loudness = 0.4;
            Assert.True(w.RunUntil(() => w.Mood == Mood.Wake, 5));
            Assert.True(w.RunUntil(() => w.Mood == Mood.Sing, 2));
        }

        [Fact]
        public void 입력이_있으면_깨어난_다음_달린다()
        {
            var w = new World();
            w.Doze();
            w.Idle = 0;
            w.Tick(typed: 1);
            Assert.Equal(Mood.Wake, w.Mood);
            w.Type(0.8, 6, () => Assert.Equal(Mood.Wake, w.Mood));
            w.Type(1.4, 6);
            Assert.Equal(Mood.Wheel, w.Mood);
        }

        [Fact]
        public void 만지거나_부르면_깨고_바로_다시_잠들지_않는다()
        {
            foreach (var wake in new Action<Brain>[] { b => b.Stroke(5), b => b.Touch() })
            {
                var w = new World();
                w.Doze();
                wake(w.Brain);
                w.Tick();
                Assert.Equal(Mood.Wake, w.Mood);
                w.Run(4, () => Assert.False(w.Mood == Mood.Burrow || w.Mood == Mood.Sleep));
                Assert.True(w.RunUntil(() => w.Mood == Mood.Sleep, 20));
            }
        }

        // ---- 들기와 떨어지기 ----

        [Fact]
        public void 들면_잡은_자리_그대로_커서를_따라간다()
        {
            var w = new World();
            var start = w.Brain.Position;
            var held = new Point(start.X + 10, start.Y - 60);
            w.Brain.Grab(held);
            Assert.Equal(Mood.Held, w.Mood);
            w.Brain.Drag(new Point(held.X + 200, held.Y - 300));
            w.Tick();
            Assert.Equal(start.X + 200, w.Brain.Position.X, 6);
            Assert.Equal(start.Y - 300, w.Brain.Position.Y, 6);
        }

        [Fact]
        public void 배율이_다른_모니터로_들고_가도_잡은_부위가_같다()
        {
            var w = new World();
            var start = w.Brain.Position;
            var held = new Point(start.X, start.Y - 60);
            w.Brain.Grab(held);
            w.PixelSize = Size * 2;
            w.Tick();
            Assert.Equal(held.Y + 120, w.Brain.Position.Y, 6);
        }

        [Fact]
        public void 들고_움직이면_흔들리고_가만히_있으면_잦아든다()
        {
            var w = new World();
            var x = w.Brain.Position.X;
            w.Brain.Grab(w.Brain.Position);
            for (var i = 0; i < 30; i++)
            {
                x += 12;
                w.Brain.Drag(new Point(x, 600));
                w.Tick();
            }
            Assert.InRange(w.View.Swing, -1, -0.3);
            w.Run(3);
            Assert.Equal(0, w.View.Swing, 2);
        }

        [Fact]
        public void 놓으면_떨어져_내려앉고_쉰다()
        {
            var w = new World();
            w.LiftTo(900, 400);
            w.Brain.Release();
            Assert.Equal(Mood.Fall, w.Mood);
            var y = w.Brain.Position.Y;
            Assert.True(w.RunUntil(() =>
            {
                var down = w.Brain.Position.Y >= y;
                y = w.Brain.Position.Y;
                Assert.True(down);
                return w.Mood != Mood.Fall;
            }, 3));
            Assert.Equal(Mood.Land, w.Mood);
            Assert.InRange(w.Brain.Position.X, 899, 901);
            Assert.Equal(1000, w.Brain.Position.Y);
            w.Run(0.5);
            Assert.Equal(Mood.Dizzy, w.Mood);
            w.Run(MoodTimes.Of(Mood.Dizzy)!.Value);
            Assert.Equal(Mood.Idle, w.Mood);
        }

        [Fact]
        public void 살짝_던지면_옆으로_날아가되_바닥_끝에서_멈춘다()
        {
            var w = new World();
            w.LiftTo(900, 400);
            var x = 900.0;
            for (var i = 0; i < 12; i++)
            {
                x += 8;
                w.Brain.Drag(new Point(x, 400));
                w.Tick();
            }
            w.Brain.Release();
            Assert.True(w.RunUntil(() => w.Mood == Mood.Land, 3));
            Assert.InRange(w.Brain.Position.X, x + 50, x + 500);

            w.LiftTo(1700, 200);
            w.Brain.Drag(new Point(1790, 200));
            w.Tick();
            w.Brain.Release();
            w.RunUntil(() =>
            {
                Assert.True(w.Brain.Position.X <= 1800);
                return w.Mood == Mood.Land;
            }, 3);
            Assert.Equal(1800, w.Brain.Position.X);
        }

        [Fact]
        public void 바닥보다_아래나_바깥에서_놓아도_바닥에_선다()
        {
            foreach (var spot in new[] { new Point(900, 1040), new Point(900, 9000), new Point(-3000, 1500), new Point(5000, -800) })
            {
                var w = new World();
                w.LiftTo(spot.X, spot.Y);
                w.Brain.Release();
                Assert.True(w.RunUntil(() => w.Mood == Mood.Land, 5));
                Assert.InRange(w.Brain.Position.X, 100, 1800);
                Assert.Equal(1000, w.Brain.Position.Y);
            }
        }

        [Fact]
        public void 다른_모니터에서_놓으면_그_바닥에_선다()
        {
            var w = new World();
            w.LiftTo(3000, 200);
            w.Floor = new Floor { Left = 2000, Right = 4400, Y = 1380, Scale = 1.5 };
            w.PixelSize = Size * 1.5;
            w.Brain.Release();
            Assert.True(w.RunUntil(() => w.Mood == Mood.Land, 5));
            Assert.Equal(1380, w.Brain.Position.Y);
            Assert.InRange(w.Brain.Position.X, 2000, 4400);
        }

        [Fact]
        public void 들지_않았는데_끌거나_놓으면_아무_일도_없다()
        {
            var w = new World();
            var before = w.Brain.Position;
            w.Brain.Drag(new Point(5, 5));
            w.Brain.Release();
            Assert.Equal(before, w.Brain.Position);
            Assert.Equal(Mood.Idle, w.Mood);
        }

        // ---- 쓰다듬기, 먹기, 꺼내기 ----

        [Fact]
        public void 충분히_쓰다듬어야_좋아한다()
        {
            var w = new World();
            w.Brain.Stroke(Size);
            w.Run(3, () => Assert.NotEqual(Mood.Petted, w.Mood));
            for (var i = 0; i < 30; i++)
            {
                w.Brain.Stroke(5);
                w.Run(0.2, () => Assert.NotEqual(Mood.Petted, w.Mood));
            }

            for (var i = 0; i < 60; i++)
            {
                w.Brain.Stroke(10);
                w.Tick();
            }
            Assert.Equal(Mood.Petted, w.Mood);
            Assert.True(w.RunUntil(() => w.Mood == Mood.Idle, 4));
        }

        [Fact]
        public void 먹이를_주면_삼_초쯤_먹는다()
        {
            var w = new World();
            w.Brain.Feed();
            w.Tick();
            w.Run(2.8, () => Assert.Equal(Mood.Eat, w.Mood));
            w.Run(0.3);
            Assert.Equal(Mood.Idle, w.Mood);
        }

        [Fact]
        public void 먹다가_볼에_넣으면_남은_만큼만_마저_먹는다()
        {
            var w = new World();
            w.Brain.Feed();
            w.Run(2);
            w.Tick(copied: 1);
            Assert.Equal(Mood.Stuff, w.Mood);
            w.Run(1);
            Assert.Equal(Mood.Eat, w.Mood);
            Assert.InRange(w.View.MoodTime, 1.9, 2.3);
            w.Run(1.2);
            Assert.Equal(Mood.Idle, w.Mood);
        }

        [Fact]
        public void 꺼내면_볼이_줄고_기뻐한다()
        {
            var w = new World();
            w.Fullness = 0.8;
            w.Run(3);
            w.Fullness = 0.4;
            w.Brain.Took();
            w.Tick();
            Assert.Equal(Mood.Cheer, w.Mood);
            Assert.InRange(w.View.Cheeks, 0.7, 0.8);
            w.Run(2);
            Assert.Equal(0.4, w.View.Cheeks, 2);
            Assert.Equal(Mood.Idle, w.Mood);
        }

        // ---- 머물기 ----

        [Fact]
        public void 머무는_동안에는_산책도_잠도_없다()
        {
            for (var seed = 0; seed < 10; seed++)
            {
                var w = new World(seed);
                w.Brain.Stay = true;
                w.Idle = 500;
                var x = w.Brain.Position.X;
                w.Run(120, () =>
                {
                    Assert.DoesNotContain(w.Mood, new[] { Mood.Walk, Mood.Burrow, Mood.Sleep });
                    Assert.Equal(x, w.Brain.Position.X);
                });
                w.Brain.Stay = false;
                Assert.True(w.RunUntil(() => w.Mood == Mood.Sleep, 20));
                w.Brain.Stay = true;
                w.Tick();
                Assert.Equal(Mood.Wake, w.Mood);
                w.Run(20, () => Assert.DoesNotContain(w.Mood, new[] { Mood.Walk, Mood.Burrow, Mood.Sleep }));
            }
        }

        [Fact]
        public void 걷다가_머물라_하거나_부르면_서서히_멈춘다()
        {
            foreach (var halt in new Action<Brain>[] { b => b.Stay = true, b => b.Touch() })
            {
                var w = new World();
                Assert.True(w.RunUntil(() => w.Mood == Mood.Walk && w.View.Speed > 0.5, 200));
                halt(w.Brain);
                var x = w.Brain.Position.X;
                var speed = w.View.Speed;
                w.RunUntil(() =>
                {
                    Assert.True(w.View.Speed <= speed);
                    Assert.True(speed - w.View.Speed < 0.1);
                    speed = w.View.Speed;
                    return w.Mood != Mood.Walk;
                }, 1);
                Assert.Equal(Mood.Idle, w.Mood);
                Assert.InRange(Math.Abs(w.Brain.Position.X - x), 1, Size);
            }
        }

        [Fact]
        public void 돌아서던_중에_머물라_하면_마저_돌고_걷지_않는다()
        {
            var w = new World();
            Assert.True(w.RunUntil(() => w.Mood == Mood.Walk && Math.Abs(w.View.Facing) < 0.3, 600));
            w.Brain.Stay = true;
            var x = w.Brain.Position.X;
            w.Run(0.5);
            Assert.Equal(1, Math.Abs(w.View.Facing), 6);
            Assert.Equal(x, w.Brain.Position.X);
            Assert.True(w.Mood < Mood.Walk);
        }

        [Fact]
        public void 머물러도_달리고_넣고_먹고_들린다()
        {
            var w = new World();
            w.Brain.Stay = true;
            w.Type(2, 6);
            Assert.Equal(Mood.Wheel, w.Mood);
            w.Tick(copied: 1);
            Assert.Equal(Mood.Stuff, w.Mood);
            w.Run(4);
            w.Brain.Feed();
            w.Tick();
            Assert.Equal(Mood.Eat, w.Mood);
            w.LiftTo(900, 500);
            Assert.Equal(Mood.Held, w.Mood);
            w.Brain.Release();
            Assert.True(w.RunUntil(() => w.Mood == Mood.Land, 3));
        }

        // ---- 동작 사이의 이음새 ----

        [Fact]
        public void 동작이_바뀌거나_다시_시작되면_직전_동작을_남긴다()
        {
            var w = new World();
            w.Run(0.5);
            var time = w.View.MoodTime;
            w.Brain.Grab(w.Brain.Position);
            Assert.Equal(Mood.Idle, w.View.Before);
            Assert.Equal(time, w.View.BeforeTime);
            Assert.Equal(0, w.View.MoodTime);
            w.Brain.Drag(new Point(900, 500));
            w.Run(0.5);
            time = w.View.MoodTime;
            w.Brain.Release();
            Assert.Equal(Mood.Held, w.View.Before);
            Assert.Equal(time, w.View.BeforeTime);

            w.RunUntil(() => w.Mood == Mood.Idle, 5);
            w.Tick(copied: 2);
            w.RunUntil(() => w.View.Before == Mood.Stuff, 1);
            Assert.Equal(Mood.Stuff, w.Mood);
            Assert.InRange(w.View.BeforeTime, 0.39, 0.45);
            Assert.InRange(w.View.MoodTime, 0, 0.02);
        }

        [Fact]
        public void 직전_동작은_모든_전환에서_맞는다()
        {
            var w = new World();
            var mood = w.Mood;
            var time = w.View.MoodTime;
            for (var i = 0; i < 40000; i++)
            {
                w.Idle = i % 9000 > 5000 ? 100 : 0;
                w.Loudness = i % 7000 > 6000 ? 0.5 : 0;
                w.Tick(typed: i % 3000 < 200 ? 1 : 0, copied: i % 1700 == 0 ? 2 : 0);
                if (w.Mood != mood || w.View.MoodTime < time)
                {
                    Assert.Equal(mood, w.View.Before);
                    Assert.InRange(w.View.BeforeTime, time, time + Frame * 1.01);
                }
                mood = w.Mood;
                time = w.View.MoodTime;
            }
        }

        [Fact]
        public void 걷기와_달리기는_속도를_줄인_다음_끝난다()
        {
            for (var seed = 0; seed < 10; seed++)
            {
                var w = new World(seed);
                var ends = 0;
                var mood = w.Mood;
                var speed = w.View.Speed;
                for (var i = 0; i < 60000 && ends < 6; i++)
                {
                    // 걷는 중에 잠들 때가 되거나 음악이 나와도 먼저 멈춰야 한다.
                    w.Idle = i % 9000 > 5000 ? 100 : 0;
                    w.Loudness = i % 7000 > 6000 ? 0.5 : 0;
                    var typed = i % 5000 > 4000 && i % 5000 < 4300 ? 1 : 0;
                    w.Tick(typed: typed);
                    var ended = w.Mood != mood && w.Mood != Mood.Wheel && (mood == Mood.Walk || mood == Mood.Wheel);
                    if (ended && w.Mood != Mood.Trip && w.Mood != Mood.Tumble)
                    {
                        ends++;
                        Assert.InRange(speed, 0, 0.05);
                        Assert.InRange(w.View.Speed, 0, 0.05);
                    }
                    mood = w.Mood;
                    speed = w.View.Speed;
                }
                Assert.True(ends > 5);
            }
        }

        // ---- 우선순위 ----

        [Fact]
        public void 더_급한_일이_먼저다()
        {
            var w = new World();
            w.Loudness = 0.5;
            w.Run(4);
            Assert.Equal(Mood.Sing, w.Mood);
            w.Tick(typed: 2);
            Assert.Equal(Mood.Sing, w.Mood);
            w.Type(2, 6);
            Assert.Equal(Mood.Wheel, w.Mood);
            w.Brain.Feed();
            w.Tick(typed: 2);
            Assert.Equal(Mood.Eat, w.Mood);
            w.Tick(typed: 2, copied: 1);
            Assert.Equal(Mood.Stuff, w.Mood);
            w.Brain.Grab(w.Brain.Position);
            w.Brain.Drag(new Point(900, 500));
            w.Tick(typed: 2, copied: 1);
            Assert.Equal(Mood.Held, w.Mood);
            w.Brain.Release();
            w.Tick(typed: 2, copied: 1);
            Assert.Equal(Mood.Fall, w.Mood);
        }

        // ---- 눈길 ----

        [Fact]
        public void 가까운_커서만_부드럽게_바라본다()
        {
            var w = new World();
            w.Brain.Touch();
            var at = w.Brain.Position;
            w.Cursor = new Point(at.X + 150, at.Y - 200);
            w.Tick();
            Assert.InRange(w.View.Look.X, 0.001, 0.3);
            w.Run(1);
            Assert.InRange(w.View.Look.X, 0.4, 1);
            Assert.InRange(w.View.Look.Y, -1, -0.3);

            w.Cursor = new Point(at.X + 5000, at.Y);
            Assert.InRange(w.View.Look.X, 0.4, 1);
            Assert.True(w.RunUntil(() => w.Mood == Mood.Idle && w.View.Look.Length < 0.01, 10));
        }

        // ---- 시간 간격과 마구잡이 입력 ----

        [Theory]
        [InlineData(0.001)]
        [InlineData(0.007)]
        [InlineData(0.1)]
        [InlineData(0.5)]
        public void 프레임_간격이_달라도_같은_일이_일어난다(double dt)
        {
            var w = new World();
            w.Tick(dt, copied: 1);
            Assert.Equal(Mood.Stuff, w.Mood);
            Assert.True(w.RunUntil(() => w.Mood == Mood.Idle, 1.6, dt));

            w.LiftTo(900, 300);
            w.Brain.Release();
            Assert.True(w.RunUntil(() => w.Mood != Mood.Fall, 2.6, dt));
            Assert.Equal(1000, w.Brain.Position.Y);

            w.Idle = 100;
            Assert.True(w.RunUntil(() => w.Mood == Mood.Sleep, 12, dt));
        }

        [Fact]
        public void 이상한_시간과_값에도_망가지지_않는다()
        {
            var bad = new[] { 0, -1, 1e9, double.NaN, double.PositiveInfinity, double.NegativeInfinity };
            var w = new World();
            foreach (var v in bad)
            {
                w.Loudness = v;
                w.Idle = v;
                w.Fullness = v;
                w.PixelSize = v;
                w.Cursor = new Point(v, v);
                w.Brain.Stroke(v);
                w.Tick(v);
                CheckValues(w.Brain);
                w.Brain.Grab(new Point(v, v));
                w.Brain.Drag(new Point(v, v));
                w.Tick(v);
                CheckValues(w.Brain);
                w.Brain.Release();
                w.Tick();
                CheckValues(w.Brain);
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        public void 오래_마구_다뤄도_규칙을_지킨다(int seed)
        {
            var random = new Random(seed);
            var w = new World(seed);
            var held = false;
            var typing = 0.0;
            var stroking = 0.0;
            var timed = new Dictionary<Mood, double>
            {
                { Mood.LookAround, 4 },
                { Mood.Groom, 5 },
                { Mood.Walk, 40 },
                { Mood.Stuff, 1 },
                { Mood.Eat, 3.1 },
                { Mood.Fall, 6 },
                { Mood.Land, 0.5 },
                { Mood.Burrow, 1.7 },
                { Mood.Wake, 1.1 },
            };
            var seen = new HashSet<Mood>();

            for (var i = 0; i < 60000; i++)
            {
                var dt = random.Next(5) == 0 ? 0.001 + random.NextDouble() * 0.499 : 0.001 + random.NextDouble() * 0.03;
                if (random.Next(2000) == 0) w.Brain.Stay = !w.Brain.Stay;
                switch (random.Next(700))
                {
                    case 0:
                        typing = random.NextDouble() * 20;
                        break;
                    case 1:
                        typing = 0;
                        break;
                    case 2:
                        w.Loudness = random.NextDouble();
                        break;
                    case 3:
                    case 4:
                        w.Loudness = 0;
                        break;
                    case 5:
                        w.Idle = 100;
                        typing = 0;
                        break;
                    case 6:
                        w.Idle = 0;
                        break;
                    case 7:
                        w.Brain.Feed();
                        break;
                    case 8:
                        w.Brain.Took();
                        break;
                    case 9:
                        stroking = 1;
                        break;
                    case 10:
                        w.Brain.Grab(w.Brain.Position);
                        held = true;
                        break;
                    case 11:
                        w.Fullness = random.NextDouble();
                        break;
                    case 12:
                        w.Brain.Touch();
                        break;
                    case 13:
                        var left = random.Next(-3000, 3000);
                        var scale = 1 + random.Next(5) * 0.25;
                        w.Floor = new Floor { Left = left, Right = left + random.Next(0, 3000), Y = random.Next(300, 2200), Scale = scale };
                        w.PixelSize = Size * scale;
                        break;
                }
                if (held)
                {
                    w.Brain.Drag(w.Brain.Position + new Vector(random.Next(-80, 81), random.Next(-60, 61)));
                    if (random.Next(60) == 0)
                    {
                        w.Brain.Release();
                        held = false;
                    }
                }
                if (stroking > 0)
                {
                    stroking -= dt;
                    w.Brain.Stroke(random.NextDouble() * 40);
                }
                w.Cursor = new Point(random.Next(-3000, 6000), random.Next(-100, 2300));
                var typed = random.NextDouble() < typing * dt ? 1 + random.Next(2) : 0;
                w.Tick(dt, typed, random.Next(300) == 0 ? random.Next(1, 4) : 0);

                CheckValues(w.Brain);
                if (w.Mood != Mood.Held && w.Mood != Mood.Fall)
                {
                    Assert.InRange(w.Brain.Position.X, w.Floor.Left, w.Floor.Right);
                    Assert.Equal(w.Floor.Y, w.Brain.Position.Y);
                }
                Assert.Equal(held, w.Mood == Mood.Held);

                seen.Add(w.Mood);
                if (timed.TryGetValue(w.Mood, out var most)) Assert.InRange(w.View.MoodTime, 0, most);
            }

            foreach (Mood mood in Enum.GetValues(typeof(Mood)))
            {
                if (mood <= Mood.Wake) Assert.Contains(mood, seen);
                if (mood < Mood.Nuzzle) continue;
                var touched = new World(seed);
                touched.Brain.Play(mood, BodyPart.Head, 0.5);
                Assert.Equal(mood, touched.Mood);
                touched.Run((MoodTimes.Of(mood) ?? 0.5) + 0.1, () => CheckValues(touched.Brain));
                Assert.NotEqual(mood, touched.Mood);
            }

            if (held) w.Brain.Release();
            w.Brain.Stay = false;
            w.Loudness = 0;
            w.Idle = 100;
            Assert.True(w.RunUntil(() => w.Mood == Mood.Sleep, 40));
        }

        static void CheckValues(Brain brain)
        {
            var v = brain.View;
            foreach (var unit in new[] { v.Speed, v.WheelShown, v.Cheeks, v.Loudness }) Assert.InRange(unit, 0, 1);
            foreach (var signed in new[] { v.Facing, v.Swing, v.Look.X, v.Look.Y }) Assert.InRange(signed, -1, 1);
            foreach (var any in new[] { brain.Position.X, brain.Position.Y, v.MoodTime, v.Clock, v.WheelAngle })
            {
                Assert.False(double.IsNaN(any) || double.IsInfinity(any));
            }
        }
    }
}
