using System;
using System.Diagnostics;
using System.Threading;
using Boltagu.Sense;
using Xunit;

namespace Boltagu.Tests
{
    public class SenseTypingTests
    {
        readonly TypingGuess guess = new TypingGuess();
        uint now = 100000;
        uint input = 90000;

        public SenseTypingTests() => guess.Observe(now, input, false);

        int Frames(int count, bool blind = false)
        {
            var typed = 0;
            for (var i = 0; i < count; i++)
            {
                unchecked { now += 16; }
                typed += guess.Observe(now, input, blind);
            }
            return typed;
        }

        [Fact]
        public void 마우스가_조용할_때_생긴_입력은_타이핑이다()
        {
            var typed = 0;
            for (var i = 0; i < 5; i++)
            {
                input = now + 10;
                typed += Frames(6);
            }
            Assert.Equal(5, typed + Frames(10));
            Assert.Equal(0, Frames(100));
        }

        [Fact]
        public void 시작하기_전의_입력은_세지_않는다()
        {
            var fresh = new TypingGuess();
            for (uint t = 0; t < 1000; t += 16) Assert.Equal(0, fresh.Observe(5000 + t, 4990, false));
        }

        [Fact]
        public void 마우스_소식이_먼저_와도_나중에_와도_세지_않는다()
        {
            input = now + 10;
            guess.Pointer(input);
            Assert.Equal(0, Frames(10));
            input = now + 10;
            var typed = Frames(2);
            guess.Pointer(input + 3);
            Assert.Equal(0, typed + Frames(10));
        }

        [Fact]
        public void UI가_밀린_사이_마우스가_더_움직였어도_세지_않는다()
        {
            input = now + 10;
            for (uint t = 0; t < 200; t += 8) guess.Pointer(input + t);
            now += 210;
            Assert.Equal(0, Frames(10));
        }

        [Fact]
        public void 오래전_마우스는_타이핑을_가리지_않는다()
        {
            guess.Pointer(now);
            Frames(20);
            input = now + 10;
            Assert.Equal(1, Frames(10));
        }

        [Fact]
        public void 관리자_창이_앞에_있으면_세지_않는다()
        {
            input = now + 10;
            var typed = Frames(1);
            for (var i = 0; i < 10; i++)
            {
                input = now + 10;
                typed += Frames(3, true);
            }
            // 관리자 창에서 빠져나오게 한 클릭.
            input = now + 10;
            typed += Frames(20);
            Assert.Equal(0, typed);
            input = now + 10;
            Assert.Equal(1, Frames(10));
        }

        [Fact]
        public void 시각이_뒤로_가면_새_입력이_아니다()
        {
            input -= 20;
            Assert.Equal(0, Frames(10));
        }

        [Fact]
        public void 사십구일이_지나_시각이_0으로_돌아가도_이어진다()
        {
            now = uint.MaxValue - 40;
            input = now;
            var fresh = new TypingGuess();
            fresh.Observe(now, input, false);
            input = 5;
            var typed = 0;
            for (uint t = 10; t < 200; t += 16) typed += fresh.Observe(t, input, false);
            Assert.Equal(1, typed);
            fresh.Pointer(300);
            typed = 0;
            for (uint t = 304; t < 500; t += 16) typed += fresh.Observe(t, 300, false);
            Assert.Equal(0, typed);
        }
    }

    public class SenseFullScreenTests
    {
        static WindowFacts Covering(string name = "Game")
        {
            var screen = new Native.RECT { Left = -1920, Top = 0, Right = 0, Bottom = 1080 };
            return new WindowFacts { ClassName = name, Window = screen, Monitor = screen, Visible = true };
        }

        [Fact]
        public void 테두리_없이_화면을_덮으면_전체_화면이다()
        {
            Assert.True(FullScreenRule.IsAway(Covering(), 5));
            var facts = Covering();
            facts.Maximized = true;
            Assert.True(FullScreenRule.IsAway(facts, 5));
        }

        [Fact]
        public void 최대화만_한_창은_아니다()
        {
            var facts = Covering();
            facts.Maximized = true;
            facts.Framed = true;
            Assert.False(FullScreenRule.IsAway(facts, 5));
        }

        [Fact]
        public void 화면을_다_덮지_않으면_아니다()
        {
            var facts = Covering();
            facts.Window.Bottom -= 1;
            Assert.False(FullScreenRule.IsAway(facts, 5));
        }

        [Fact]
        public void 바탕화면과_우리_창과_안_보이는_창은_아니다()
        {
            Assert.False(FullScreenRule.IsAway(Covering("Progman"), 5));
            Assert.False(FullScreenRule.IsAway(Covering("WorkerW"), 3));
            var own = Covering();
            own.Own = true;
            Assert.False(FullScreenRule.IsAway(own, 5));
            var hidden = Covering();
            hidden.Visible = false;
            Assert.False(FullScreenRule.IsAway(hidden, 5));
            var minimized = Covering();
            minimized.Minimized = true;
            Assert.False(FullScreenRule.IsAway(minimized, 5));
        }

        [Theory]
        [InlineData(3, true)]
        [InlineData(4, true)]
        [InlineData(2, false)]
        public void Windows가_알려_주는_발표와_전체_화면_게임도_따른다(int state, bool away)
        {
            var facts = Covering();
            facts.Window.Bottom = 500;
            Assert.Equal(away, FullScreenRule.IsAway(facts, state));
        }
    }

    public class SenseLoudnessTests
    {
        sealed class FakeSpeaker : IPeakSource
        {
            public volatile float Value;
            public volatile bool Default = true;
            public volatile bool Disposed;
            public ManualResetEventSlim? Stuck;

            public float Peak()
            {
                Stuck?.Wait();
                return Value;
            }

            public bool IsDefault() => Default;
            public void Dispose() => Disposed = true;
        }

        static void Until(Func<bool> done)
        {
            Assert.True(SpinWait.SpinUntil(done, 5000));
        }

        [Fact]
        public void 부드럽게_커지고_더_천천히_작아진다()
        {
            var smoother = new LoudnessSmoother();
            var up = smoother.Next(1, 0.05);
            Assert.InRange(up, 0.5, 0.8);
            for (var i = 0; i < 60; i++) smoother.Next(1, 0.016);
            Assert.InRange(smoother.Value, 0.99, 1);
            Assert.InRange(smoother.Next(0, 0.05), 0.7, 0.9);
            for (var i = 0; i < 200; i++) smoother.Next(0, 0.016);
            Assert.Equal(0, smoother.Value);
        }

        [Fact]
        public void 이상한_값이_와도_0과_1_사이다()
        {
            var smoother = new LoudnessSmoother();
            Assert.Equal(0, smoother.Next(double.NaN, 0.1));
            Assert.InRange(smoother.Next(9, 100), 0, 1);
            Assert.InRange(smoother.Next(-9, 100), 0, 1);
            Assert.Equal(0, smoother.Next(1, -5));
        }

        [Fact]
        public void 장치가_바뀌거나_사라지면_새_장치를_따라간다()
        {
            var first = new FakeSpeaker { Value = 0.2f };
            var second = new FakeSpeaker { Value = 0.4f };
            var third = new FakeSpeaker { Value = 0.6f };
            var opened = 0;
            using (var meter = new LoudnessMeter(() => new IPeakSource?[] { first, second, null, third }[Math.Min(opened++, 3)]))
            {
                meter.Listen(true);
                Until(() => meter.Peak == 0.2f);
                first.Default = false;
                Until(() => meter.Peak == 0.4f);
                Assert.True(first.Disposed);
                second.Value = -1;
                Until(() => meter.Peak == 0.6f);
                Assert.True(second.Disposed);
            }
            Assert.True(third.Disposed);
        }

        [Fact]
        public void 드라이버가_멈추면_조용해지고_닫을_때도_기다리지_않는다()
        {
            var speaker = new FakeSpeaker { Value = 0.5f };
            var meter = new LoudnessMeter(() => speaker);
            meter.Listen(true);
            Until(() => meter.Peak == 0.5f);
            var gate = new ManualResetEventSlim();
            speaker.Stuck = gate;
            Until(() => meter.Peak == 0);
            var watch = Stopwatch.StartNew();
            meter.Dispose();
            Assert.InRange(watch.ElapsedMilliseconds, 0, 2000);
            gate.Set();
            Until(() => speaker.Disposed);
        }

        [Fact]
        public void 드라이버가_멈춘_채_껐다_켜도_스레드가_쌓이지_않는다()
        {
            var opened = 0;
            var inside = 0;
            var gate = new ManualResetEventSlim();
            var speaker = new FakeSpeaker { Value = 0.5f };
            using (var meter = new LoudnessMeter(() =>
            {
                Interlocked.Increment(ref opened);
                Interlocked.Increment(ref inside);
                gate.Wait();
                Interlocked.Decrement(ref inside);
                return speaker;
            }))
            {
                meter.Listen(true);
                Until(() => opened == 1);
                for (var i = 0; i < 100; i++)
                {
                    meter.Listen(false);
                    meter.Listen(true);
                }
                Thread.Sleep(100);
                Assert.Equal(1, opened);
                Assert.Equal(1, inside);
                gate.Set();
                Until(() => meter.Peak == 0.5f);
            }
            Until(() => speaker.Disposed);
        }

        [Fact]
        public void 끄면_장치를_놓고_다시_켜면_다시_듣는다()
        {
            var opened = 0;
            FakeSpeaker? current = null;
            using (var meter = new LoudnessMeter(() =>
            {
                opened++;
                return current = new FakeSpeaker { Value = 0.5f };
            }))
            {
                Assert.Equal(0, meter.Peak);
                for (var i = 1; i <= 3; i++)
                {
                    meter.Listen(true);
                    Until(() => meter.Peak == 0.5f);
                    var used = current!;
                    meter.Listen(false);
                    Assert.Equal(0, meter.Peak);
                    Until(() => used.Disposed);
                    Assert.Equal(i, opened);
                }
            }
        }
    }
}
