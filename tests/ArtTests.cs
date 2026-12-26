using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Media.Imaging;
using Boltagu.Art;
using Xunit;

namespace Boltagu.Tests
{
    public class ArtTests
    {
        static readonly Mood[] Moods = (Mood[])Enum.GetValues(typeof(Mood));

        public static IEnumerable<object[]> EveryMood => Moods.Select(m => new object[] { m });

        static void OnSta(Action work)
        {
            Exception? error = null;
            var thread = new Thread(() =>
            {
                try
                {
                    work();
                }
                catch (Exception e)
                {
                    error = e;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (error != null) ExceptionDispatchInfo.Capture(error).Throw();
        }

        static double Length(Mood mood)
        {
            switch (mood)
            {
                case Mood.Stuff: return 0.9;
                case Mood.Eat: return 3;
                case Mood.Land: return 0.4;
                case Mood.Burrow: return 1.6;
                case Mood.Wake: return 1;
                default: return 2.3;
            }
        }

        static PetView View(Mood mood, double time, double cheeks = 0, Coat coat = Coat.Golden) => new PetView
        {
            Mood = mood,
            MoodTime = time,
            Before = mood == Mood.Land ? Mood.Fall : mood == Mood.Wake ? Mood.Sleep : Mood.Idle,
            BeforeTime = 1,
            Clock = 10 + time,
            Cheeks = cheeks,
            Coat = coat,
            Speed = mood == Mood.Walk || mood == Mood.Wheel ? 0.8 : 0,
            WheelAngle = 40 + time * 8,
            WheelShown = mood == Mood.Wheel ? 1 : 0,
            Loudness = mood == Mood.Sing ? 0.7 : 0,
        };

        sealed class Shot
        {
            public readonly int Width, Height;
            public readonly byte[] Pixels;

            public Shot(BitmapSource picture)
            {
                Width = picture.PixelWidth;
                Height = picture.PixelHeight;
                Pixels = new byte[Width * Height * 4];
                picture.CopyPixels(Pixels, Width * 4, 0);
            }

            public byte Alpha(int x, int y) => Pixels[(y * Width + x) * 4 + 3];

            public int Solid => Pixels.Where((_, i) => i % 4 == 3).Count(a => a > 250);

            /// 진하게 칠한 가장 왼쪽 점과 오른쪽 점 사이의 너비.
            public int Span(int top, int bottom)
            {
                int left = Width, right = -1;
                for (int y = top; y < bottom; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        if (Alpha(x, y) < 200) continue;
                        left = Math.Min(left, x);
                        right = Math.Max(right, x);
                    }
                }
                return right - left + 1;
            }

            public double Change(Shot other)
            {
                double sum = 0;
                for (int i = 0; i < Pixels.Length; i++) sum += Math.Abs(Pixels[i] - other.Pixels[i]);
                return sum / Pixels.Length;
            }

            public void AssertInside(string what)
            {
                Assert.True(Solid > Width * Height / 60, what + ": 그린 것이 거의 없다");
                int cut = 0, bright = 0;
                for (int x = 0; x < Width; x++) cut = Math.Max(cut, Math.Max(Alpha(x, 0), Alpha(x, Height - 1)));
                for (int y = 0; y < Height; y++) cut = Math.Max(cut, Math.Max(Alpha(0, y), Alpha(Width - 1, y)));
                for (int i = 0; i < Pixels.Length; i += 4)
                {
                    bright = Math.Max(bright, Math.Max(Pixels[i], Math.Max(Pixels[i + 1], Pixels[i + 2])) - Pixels[i + 3]);
                }
                Assert.True(cut < 3, what + ": 가장자리가 잘렸다");
                Assert.True(bright <= 1, what + ": 색이 알파보다 크다");
            }
        }

        static Shot Draw(PetView v, double scale = 1) => new Shot(HamsterArt.Render(v, scale));

        [Theory, MemberData(nameof(EveryMood))]
        public void 어떤_동작이든_화면_안에_그려진다(Mood mood) => OnSta(() =>
        {
            foreach (Coat coat in Enum.GetValues(typeof(Coat)))
            {
                foreach (var cheeks in new[] { 0, 0.5, 1 })
                {
                    foreach (var part in new[] { 0, 0.13, 0.4, 0.7, 1 })
                    {
                        Draw(View(mood, part * Length(mood), cheeks, coat)).AssertInside($"{mood} {coat} 볼 {cheeks} 때 {part}");
                    }
                }
            }
        });

        [Theory, MemberData(nameof(EveryMood))]
        public void 끝까지_치우친_값에도_잘리지_않는다(Mood mood) => OnSta(() =>
        {
            foreach (var facing in new[] { -1.0, 1 })
            {
                foreach (var end in new[] { -1.0, 1 })
                {
                    foreach (var wheel in new[] { 0, 0.4, 1 })
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            var v = View(mood, 0.05 + i * Length(mood) / 3, 1);
                            v.Facing = facing;
                            v.Swing = end;
                            v.Look = new Vector(end, -end);
                            v.Speed = v.Loudness = 1;
                            v.WheelShown = wheel;
                            v.Clock = 1e6 + i * 0.37;
                            Draw(v).AssertInside($"{mood} 방향 {facing} 끝 {end} 바퀴 {wheel} 때 {i}");
                        }
                    }
                }
            }
        });

        [Theory, MemberData(nameof(EveryMood))]
        public void 장식을_착용하고_양쪽을_볼_때도_잘리지_않는다(Mood mood) => OnSta(() =>
        {
            foreach (var facing in new[] { -1, 1 })
            {
                var view = View(mood, Length(mood) * 0.45, 1);
                view.Facing = view.Swing = facing;
                view.Look = new Vector(facing, -1);
                var plain = Draw(view);
                foreach (var item in new[] { Accessory.Hat, Accessory.Ribbon, Accessory.Glasses })
                {
                    view.Accessory = item;
                    var dressed = Draw(view);
                    dressed.AssertInside($"{mood} 방향 {facing} 장식 {item}");
                    if (mood == Mood.Idle) Assert.True(plain.Change(dressed) > 0, $"{item}이 보이지 않는다");
                }
            }
        });

        [Fact]
        public void 셰이더에_넘기는_값은_모두_유한하다()
        {
            var random = new Random(5);
            for (int i = 0; i < 4000; i++)
            {
                var v = new PetView
                {
                    Mood = Moods[random.Next(Moods.Length)],
                    Before = Moods[random.Next(Moods.Length)],
                    MoodTime = random.NextDouble() * random.NextDouble() * 200,
                    BeforeTime = random.NextDouble() * 200,
                    Clock = random.NextDouble() * 1e7,
                    Facing = random.NextDouble() * 2 - 1,
                    Speed = random.Next(2),
                    WheelAngle = random.NextDouble() * 1e6,
                    WheelShown = random.NextDouble(),
                    Cheeks = random.NextDouble(),
                    Loudness = random.NextDouble(),
                    Look = new Vector(random.NextDouble() * 2 - 1, random.NextDouble() * 2 - 1),
                    Swing = random.NextDouble() * 2 - 1,
                };
                var constants = new Rig(v).Pack(-130, 216, 1, false);
                Assert.Equal(0, constants.Length % 4);
                Assert.DoesNotContain(constants, x => float.IsNaN(x) || float.IsInfinity(x));
            }
        }

        [Fact]
        public void 볼이_차면_훨씬_넓어진다() => OnSta(() =>
        {
            var empty = Draw(View(Mood.Idle, 1)).Span(100, 170);
            var half = Draw(View(Mood.Idle, 1, 0.5)).Span(100, 170);
            var full = Draw(View(Mood.Idle, 1, 1)).Span(100, 170);
            Assert.True(half > empty + 10, $"{empty} {half}");
            Assert.True(full > empty * 1.35, $"{empty} {full}");
        });

        [Fact]
        public void 몸과_머리는_잡히고_바깥은_잡히지_않는다()
        {
            var v = View(Mood.Idle, 1);
            Assert.True(HamsterArt.Hit(v, new Point(130, HamsterArt.GroundY - 30)));
            Assert.True(HamsterArt.Hit(v, new Point(134, HamsterArt.GroundY - 75)));
            Assert.False(HamsterArt.Hit(v, new Point(130, 40)));
            Assert.False(HamsterArt.Hit(v, new Point(30, HamsterArt.GroundY - 75)));
            Assert.False(HamsterArt.Hit(v, new Point(230, HamsterArt.GroundY - 10)));
        }

        [Fact]
        public void 가득_찬_볼도_잡힌다()
        {
            var beside = new Point(130 - 53, HamsterArt.GroundY - 56);
            Assert.False(HamsterArt.Hit(View(Mood.Idle, 1), beside));
            Assert.True(HamsterArt.Hit(View(Mood.Idle, 1, 1), beside));
        }

        [Theory, MemberData(nameof(EveryMood))]
        public void 잡히는_자리에는_그림이_있다(Mood mood) => OnSta(() =>
        {
            foreach (var cheeks in new[] { 0, 1.0 })
            {
                var v = View(mood, 0.6 * Length(mood), cheeks);
                var shot = Draw(v);
                int hits = 0, drawn = 0;
                for (int y = 2; y < shot.Height; y += 4)
                {
                    for (int x = 2; x < shot.Width; x += 4)
                    {
                        if (!HamsterArt.Hit(v, new Point(x + 0.5, y + 0.5))) continue;
                        hits++;
                        if (shot.Alpha(x, y) > 100) drawn++;
                    }
                }
                Assert.True(hits > 200, $"{mood} {hits}");
                Assert.True(drawn > hits * 0.93, $"{mood} {drawn}/{hits}");
            }
        });

        [Theory]
        [InlineData(16)]
        [InlineData(32)]
        [InlineData(256)]
        public void 구석에서_나오는_아이콘은_표정이_구별되고_왼쪽_위가_투명하다(int size)
        {
            var usual = new Shot(HamsterArt.CornerIcon(Coat.Golden, size, Expression.Natural));
            Assert.Equal(0, usual.Alpha(0, 0));
            Assert.True(usual.Solid > size * size / 2);
            foreach (var look in new[] { Expression.Smile, Expression.Wink, Expression.Sleepy })
                Assert.True(usual.Change(new Shot(HamsterArt.CornerIcon(Coat.Golden, size, look))) > 0.1);
        }

        [Theory]
        [InlineData(16)]
        [InlineData(20)]
        [InlineData(32)]
        [InlineData(64)]
        [InlineData(256)]
        public void 아이콘은_달라는_크기로_나오고_어디서나_쓸_수_있다(int pixels)
        {
            var icons = new List<Shot>();
            foreach (Coat coat in Enum.GetValues(typeof(Coat)))
            {
                var icon = Assert.IsAssignableFrom<BitmapSource>(HamsterArt.Icon(coat, pixels));
                Assert.True(icon.IsFrozen);
                Assert.Equal(pixels, icon.PixelWidth);
                Assert.Equal(pixels, icon.PixelHeight);
                var shot = new Shot(icon);
                Assert.True(shot.Solid > pixels * pixels / 3);
                Assert.Equal(0, shot.Alpha(0, 0));
                icons.Add(shot);
            }
            for (int i = 1; i < icons.Count; i++) Assert.True(icons[0].Change(icons[i]) > 4);
        }

        [Fact]
        public void 동작이_바뀌는_순간에_튀지_않는다() => OnSta(() =>
        {
            foreach (var from in Moods)
            {
                foreach (var to in Moods)
                {
                    if (from == to) continue;
                    var last = View(from, Length(from), 0.4);
                    last.Before = from;
                    last.Speed = 0.5;
                    last.Loudness = 0.4;
                    var first = View(to, 0, 0.4);
                    first.Before = from;
                    first.BeforeTime = last.MoodTime;
                    first.Clock = last.Clock;
                    first.Speed = last.Speed;
                    first.Loudness = last.Loudness;
                    first.WheelAngle = last.WheelAngle;
                    first.WheelShown = last.WheelShown;
                    var change = Draw(last).Change(Draw(first));
                    Assert.True(change < 0.35, $"{from} → {to}: {change}");
                }
            }
        });

        [Theory, MemberData(nameof(EveryMood))]
        public void 한_프레임_사이에_크게_달라지지_않는다(Mood mood) => OnSta(() =>
        {
            Shot? before = null;
            for (double t = 0; t < Length(mood); t += 1 / 60.0)
            {
                var v = View(mood, t);
                v.WheelShown = 0;
                var now = Draw(v);
                // 가장 빠른 것은 톱밥에서 튀어나올 때로 5를 조금 넘는다.
                if (before != null) Assert.True(now.Change(before) < 7, $"{mood} {t}: {now.Change(before)}");
                before = now;
            }
        });

        [Fact]
        public void 같은_상태는_같은_그림이다() => OnSta(() =>
        {
            foreach (var mood in Moods)
            {
                var one = Draw(View(mood, 0.31, 0.7), 1.375);
                Draw(View(Mood.Fall, 0.2), 1.375);
                Assert.Equal(one.Pixels, Draw(View(mood, 0.31, 0.7), 1.375).Pixels);
            }
        });

        [Fact]
        public void 크기가_같으면_비트맵을_다시_쓴다() => OnSta(() =>
        {
            var first = HamsterArt.Render(View(Mood.Idle, 1), 1.25);
            Assert.Equal(325, first.PixelWidth);
            Assert.Equal(300, first.PixelHeight);
            Assert.Same(first, HamsterArt.Render(View(Mood.Idle, 2), 1.25, first));
            Assert.NotSame(first, HamsterArt.Render(View(Mood.Idle, 2), 1.5, first));
        });

        [Fact]
        public void 이어_그리다_쉬고_나면_지금_모습이_나온다() => OnSta(() =>
        {
            var live = new LiveHamster();
            WriteableBitmap? picture = null;
            for (int i = 0; i < 8; i++) picture = live.Render(View(Mood.Walk, i / 60.0), 1, picture);
            Thread.Sleep(60);
            var now = View(Mood.Idle, 2);
            picture = live.Render(now, 1, picture);
            Assert.Equal(Draw(now).Pixels, new Shot(picture).Pixels);

            // 다시 빨라져도 쉬기 전에 보내 둔 그림으로 되돌아가지 않는다.
            picture = live.Render(now, 1, picture);
            Assert.Equal(Draw(now).Pixels, new Shot(picture).Pixels);
        });
    }
}
