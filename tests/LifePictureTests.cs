using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Boltagu.Life;
using Xunit;

namespace Boltagu.Tests
{
    public class LifePictureTests
    {
        static WriteableBitmap Blank(int width = 4, int height = 3) =>
            new WriteableBitmap(width, height, 96, 96, PixelFormats.Pbgra32, null);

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

        [Theory]
        [InlineData(1, 131, 120)]
        [InlineData(1.25, 298, 275)]
        [InlineData(1.5, 358, 331)]
        [InlineData(1.75, 417, 385)]
        [InlineData(2.25, 537, 496)]
        public void 어느_배율에서나_비트맵이_점_하나까지_그대로_보인다(double scale, int width, int height)
        {
            OnSta(() =>
            {
                var pixels = new byte[width * height * 4];
                new Random(1).NextBytes(pixels);
                for (var i = 3; i < pixels.Length; i += 4) pixels[i] = 255;
                var bitmap = Blank(width, height);
                bitmap.WritePixels(new Int32Rect(0, 0, width, height), pixels, width * 4, 0);

                var stage = new Stage();
                stage.Show(bitmap, scale);
                var area = new Size(width / scale, height / scale);
                stage.Measure(area);
                stage.Arrange(new Rect(area));
                var screen = new RenderTargetBitmap(width, height, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
                screen.Render(stage);

                var seen = new byte[pixels.Length];
                screen.CopyPixels(seen, width * 4, 0);
                Assert.Equal(pixels, seen);
            });
        }

        [Fact]
        public void 직전_비트맵을_돌려주며_그린다()
        {
            var given = new List<WriteableBitmap?>();
            var made = Blank();
            var picture = new Picture(
                (view, zoom, reuse) =>
                {
                    given.Add(reuse);
                    return reuse ?? made;
                },
                e => throw e);
            picture.Paint(new PetView(), 1, 0);
            picture.Paint(new PetView(), 1, 0.016);
            Assert.Equal(new[] { null, made }, given);
            Assert.Same(made, picture.Latest);
        }

        [Fact]
        public void 그리지_못하면_마지막_그림을_두고_쉬었다가_다시_하고_한_번만_알린다()
        {
            var broken = false;
            var tries = 0;
            var reports = 0;
            WriteableBitmap? given = null;
            var picture = new Picture(
                (view, zoom, reuse) =>
                {
                    tries++;
                    given = reuse;
                    if (broken) throw new InvalidOperationException("장치를 잃었다");
                    return reuse ?? Blank();
                },
                e => reports++);
            picture.Paint(new PetView(), 1, 0);
            var last = picture.Latest;

            broken = true;
            for (var i = 0; i < 600; i++) picture.Paint(new PetView(), 1, 1.0 / 60);
            Assert.Same(last, picture.Latest);
            Assert.InRange(tries, 8, 13);
            Assert.Equal(1, reports);

            broken = false;
            for (var i = 0; i < 61; i++) picture.Paint(new PetView(), 1, 1.0 / 60);
            Assert.NotNull(picture.Latest);
            Assert.NotSame(last, picture.Latest);
            Assert.Same(picture.Latest, given);
        }

        [Fact]
        public void 처음부터_그리지_못해도_견딘다()
        {
            var picture = new Picture((view, zoom, reuse) => throw new InvalidOperationException(), e => { });
            for (var i = 0; i < 100; i++) picture.Paint(new PetView(), 1, 0.1);
            Assert.Null(picture.Latest);
        }
    }
}