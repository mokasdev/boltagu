using System;
using System.Collections.Generic;
using System.Windows;
using Boltagu.Ui;
using Xunit;

namespace Boltagu.Tests
{
    public class UiPlacementTests
    {
        /// 작업 영역 네 곳(주 모니터, 왼쪽 음수 좌표, 위쪽 음수 좌표, 작은 세로 화면)과 배율 다섯 가지.
        public static IEnumerable<object[]> Screens()
        {
            var works = new[]
            {
                new Rect(0, 0, 1920, 1032),
                new Rect(-2560, 120, 2560, 1392),
                new Rect(300, -2160, 3840, 2100),
                new Rect(1920, 0, 1080, 1872),
            };
            foreach (var work in works)
            {
                foreach (var scale in new[] { 1, 1.25, 1.5, 2, 3 })
                {
                    yield return new object[] { work, scale };
                }
            }
        }

        [Theory]
        [MemberData(nameof(Screens))]
        public void 바닥_어디에_있든_작업_영역_안에서_위에_뜬다(Rect work, double scale)
        {
            var card = new Size(330 * scale, 200 * scale);
            for (var x = work.Left; x <= work.Right; x += 37)
            {
                var pet = new Rect(x - 55 * scale, work.Bottom - 110 * scale, 110 * scale, 110 * scale);
                var spot = Placement.Near(pet, card, work, scale);
                Assert.True(work.Contains(spot.Card), spot.Card + " / " + work);
                Assert.False(spot.Under);
                Assert.True(spot.Card.Bottom <= pet.Top);
                Assert.InRange(spot.Tail, 18 * scale, card.Width - 18 * scale);
            }
        }

        [Fact]
        public void 꼬리는_햄스터_한가운데를_가리킨다()
        {
            var pet = new Rect(800, 922, 110, 110);
            var spot = Placement.Near(pet, new Size(330, 200), new Rect(0, 0, 1920, 1032), 1);
            Assert.Equal(855, spot.Card.Left + spot.Tail);
        }

        [Fact]
        public void 위에_자리가_없으면_아래에_뜬다()
        {
            var work = new Rect(0, 48, 1920, 1032);
            var icon = new Rect(1700, 16, 16, 16);
            var spot = Placement.Near(icon, new Size(330, 400), work, 1);
            Assert.True(spot.Under);
            Assert.True(spot.Card.Top >= icon.Bottom);
            Assert.True(work.Contains(spot.Card));
        }

        [Theory]
        [MemberData(nameof(Screens))]
        public void 알려_준_높이만큼_커도_대상을_가리지_않는다(Rect work, double scale)
        {
            for (var y = work.Top + 110 * scale; y <= work.Bottom; y += 53)
            {
                var pet = new Rect(work.Left + 200, y - 110 * scale, 110 * scale, 110 * scale);
                var room = Placement.Limit(pet, work, scale);
                var spot = Placement.Near(pet, new Size(Math.Min(room.Width, 330 * scale), room.Height), work, scale);
                Assert.True(work.Contains(spot.Card));
                Assert.True(spot.Card.Bottom <= pet.Top || spot.Card.Top >= pet.Bottom);
            }
        }
    }
}
