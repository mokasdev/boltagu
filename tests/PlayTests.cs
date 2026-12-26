using System;
using System.Windows;
using Boltagu.Art;
using Boltagu.Life;
using Boltagu.Sense;
using Xunit;

namespace Boltagu.Tests
{
    public class PlayTests
    {
        readonly Brain pet = new Brain(12);
        readonly Floor floor = new Floor { Left = 120, Right = 1800, Y = 900, Scale = 1 };
        const double Frame = 1.0 / 60;

        public PlayTests() => Step(1);

        [Fact]
        public void 볼_강도는_비어_있을_때_부풀리지_않는다()
        {
            pet.Style.CheekScale = 1.25;
            Step(120);
            Assert.Equal(0, pet.View.Cheeks);
            Step(120, full: 0.4);
            Assert.Equal(0.5, pet.View.Cheeks, 2);
            Step(120, full: 1);
            Assert.Equal(1, pet.View.Cheeks);
        }

        [Fact]
        public void 장난꾸러기와_선호_동작은_산책할_수_없는_자리도_지킨다()
        {
            var whims = new Whims(new Random(12));
            var scene = new Whims.Scene { Lingering = true, Personality = Personality.Playful, Favorite = Mood.Wave };
            int waves = 0;
            for (int i = 0; i < 120; i++)
            {
                var mood = whims.Next(scene);
                Assert.NotEqual(Mood.Walk, mood);
                if (mood == Mood.Wave) waves++;
            }
            Assert.True(waves > 0);
        }

        [Fact]
        public void 작업표시줄에_놓아도_저장하는_발끝은_작업영역에_있다()
        {
            var work = new Rect(-1920, 0, 1920, 1032);
            var placed = PetWindow.BoundPlace(new Point(-800, 1064), work, 150);
            Assert.Equal(new Point(-800, 1032), placed);
            Assert.True(work.Contains(placed));
            Assert.Equal(placed, PetWindow.BoundPlace(placed, work, 150));
        }

        void Step(int frames, SenseFrame sense = default, double full = 0)
        {
            for (var i = 0; i < frames; i++) pet.Step(Frame, sense, floor, 120, full);
        }

        [Fact]
        public void 씨앗을_연이어_먹을수록_볼이_차고_삼키면_원래대로_돌아온다()
        {
            Step(120, full: 0.25);
            pet.Feed();
            Step(240, full: 0.25);
            var first = pet.View.Cheeks;
            Assert.True(first > 0.25);
            pet.Feed();
            Step(240, full: 0.25);
            Assert.True(pet.View.Cheeks > first);
            Step(3600, full: 0.25);
            Assert.Equal(0.25, pet.View.Cheeks, 3);
        }

        [Theory]
        [InlineData(BodyPart.Head, Mood.Nuzzle)]
        [InlineData(BodyPart.Back, Mood.Nuzzle)]
        [InlineData(BodyPart.Chin, Mood.ChinUp)]
        [InlineData(BodyPart.CheekR, Mood.ChinUp)]
        [InlineData(BodyPart.Belly, Mood.Tickle)]
        public void 지나가기와_문지르기를_구별한다(BodyPart part, Mood expected)
        {
            for (int i = 0; i < 6; i++)
            {
                pet.Hover(part, new Vector(4, 0), Frame);
                Step(1);
                Assert.NotEqual(expected, pet.View.Mood);
            }
            pet.Hover(part, new Vector(-4, 0), Frame);
            Step(1);
            Assert.Equal(expected, pet.View.Mood);
            for (int i = 0; i < 300; i++)
            {
                pet.Hover(part, new Vector(i % 10 < 5 ? 4 : -4, 0), Frame);
                Step(1);
            }
            Assert.True(pet.View.MoodTime > 4);
            Step(40);
            Assert.Equal(Mood.Idle, pet.View.Mood);
        }

        [Fact]
        public void 먹는_도중에_그래픽_작업을_하면_쉬었다가_마저_먹는다()
        {
            pet.Feed();
            Step(100);
            Assert.Equal(Mood.Eat, pet.View.Mood);
            Step(300, new SenseFrame { Scene = Scene.Focus });
            Assert.Equal(Mood.Flop, pet.View.Mood);
            Assert.Equal(0, pet.View.Cheeks);
            Step(180);
            Assert.True(pet.View.Cheeks > 0);
        }

        [Theory]
        [InlineData(BodyPart.Nose, Mood.Boop)]
        [InlineData(BodyPart.EarR, Mood.EarFlick)]
        [InlineData(BodyPart.HandL, Mood.HighFive)]
        public void 볼주머니를_열지_않고_부위별로_반응한다(BodyPart part, Mood expected)
        {
            Assert.False(pet.Tap(part));
            Step(1);
            Assert.Equal(expected, pet.View.Mood);
            Assert.Equal(part, pet.View.Touched);
        }

        [Fact]
        public void 부르면_이동하고_잠시_머문_다음_내려온다()
        {
            var at = new Point(490, 360);
            pet.Call(at);
            Assert.Equal(Mood.Hear, pet.View.Mood);
            Step(240);
            Assert.Equal(at, pet.Position);
            Step(420);
            Assert.False(pet.Visiting);
            Assert.Equal(floor.Y, pet.Position.Y);
        }

        [Fact]
        public void 집중할_때는_타이핑과_음악도_무시한다()
        {
            Step(180, new SenseFrame { Typed = 1 });
            Assert.Equal(Mood.Wheel, pet.View.Mood);
            var focus = new SenseFrame { Scene = Scene.Focus, Typed = 3, Copied = 1, Loudness = 1 };
            Step(1, focus, 0.5);
            Assert.InRange(pet.View.Cheeks, 0.001, 0.49);
            Step(599, focus, 0.5);
            Assert.Equal(Mood.Flop, pet.View.Mood);
            Assert.Equal(0, pet.View.WheelShown);
            Assert.Equal(0.5, pet.View.Cheeks, 6);
            Assert.True(pet.Position.X == floor.Left || pet.Position.X == floor.Right);
            Step(150);
            Assert.Equal(Mood.Idle, pet.View.Mood);
        }

        [Fact]
        public void 볼을_당겼다_놓으면_놓은_쪽에서_원래대로_돌아온다()
        {
            pet.Pinch(BodyPart.CheekR, new Vector(35, 0));
            Step(7);
            Assert.True(Motion.At(pet.View)[J.PullRX] > 10);
            pet.StopContact();
            Step(60);
            Assert.InRange(Math.Abs(Motion.At(pet.View)[J.PullRX]), 0, 0.1);
        }

        [Fact]
        public void 빈_볼부터_하나씩_커진다()
        {
            Assert.Equal(0, pet.View.Cheeks);
            for (int i = 1; i <= 12; i++)
            {
                var before = pet.View.Cheeks;
                Step(120, full: i / 12.0);
                Assert.True(pet.View.Cheeks > before);
            }
            Assert.Equal(1, pet.View.Cheeks, 3);
        }

        [Fact]
        public void 편집기와_추가한_프로그램만_조용히_한다()
        {
            var extra = new[] { "Editor" };
            Assert.True(FrontWatch.Focus("PHOTOshop", extra));
            Assert.True(FrontWatch.Focus("editor", extra));
            Assert.False(FrontWatch.Focus("Editor2", extra));
            Assert.False(FrontWatch.Focus(null, extra));
        }
    }
}
