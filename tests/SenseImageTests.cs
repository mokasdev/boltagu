using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Boltagu.Sense;
using Xunit;

namespace Boltagu.Tests
{
    public class SenseImageTests
    {
        const uint Red = 0xFFFF0000, Green = 0xFF00FF00, Blue = 0xFF0000FF, HalfRed = 0x80FF0000;

        // 너비 3, 높이 2. 줄이나 색 순서가 뒤집히면 드러난다.
        static readonly uint[] opaque = { Red, Green, Blue, Blue, Red, Red };
        static readonly uint[] glassy = { HalfRed, Green, Blue, 0, Red, Red };

        static BitmapSource Image(uint[] pixels)
        {
            return BitmapSource.Create(3, 2, 96, 96, PixelFormats.Bgra32, null, pixels, 12);
        }

        static byte[] Png(uint[] pixels)
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(Image(pixels)));
            using (var stream = new MemoryStream())
            {
                encoder.Save(stream);
                return stream.ToArray();
            }
        }

        static uint[] Pixels(PouchEntry? entry)
        {
            var image = entry!.Item.Image!;
            Assert.True(image.IsFrozen);
            var pixels = new uint[6];
            new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 12, 0);
            return pixels;
        }

        [Fact]
        public void PNG를_투명도까지_읽는다()
        {
            var png = Png(glassy);
            var entry = ClipboardImage.FromPng(png, DateTime.Now);
            Assert.Equal(glassy, Pixels(entry));
            Assert.Same(png, entry!.Png);
            Assert.Equal(24 + png.Length, entry.Cost);
        }

        [Fact]
        public void 내놓은_그림을_다시_읽으면_같다()
        {
            var first = ClipboardImage.FromPng(Png(opaque), DateTime.Now)!;
            var dib = ClipboardImage.ToDib(first.Item.Image!, out var transparent);
            var second = ClipboardImage.FromDib(dib, DateTime.Now)!;
            Assert.False(transparent);
            Assert.Equal(40 + 24, dib.Length);
            Assert.Equal(opaque, Pixels(second));
            Assert.True(first.SameAs(second));
        }

        [Fact]
        public void 투명한_그림은_투명도가_있는_형식으로_내놓는다()
        {
            var image = ClipboardImage.FromPng(Png(glassy), DateTime.Now)!.Item.Image!;
            var dib = ClipboardImage.ToDib(image, out var transparent);
            Assert.True(transparent);
            Assert.Equal(124, BitConverter.ToInt32(dib, 0));
            Assert.Equal(0x80, dib[124 + 12 + 3]);
        }

        [Fact]
        public void DIB의_네_번째_바이트가_0이어도_그림이_보인다()
        {
            var dib = ClipboardImage.ToDib(Image(opaque), out _);
            var plain = new byte[40 + 24];
            Buffer.BlockCopy(dib, 124, plain, 40, 24);
            plain[0] = 40;
            plain[4] = 3;
            plain[8] = 2;
            plain[12] = 1;
            plain[14] = 32;
            for (var i = 43; i < plain.Length; i += 4) plain[i] = 0;
            Assert.Equal(opaque, Pixels(ClipboardImage.FromDib(plain, DateTime.Now)));
        }

        [Theory]
        [InlineData(3)]
        [InlineData(0)]
        public void 투명도가_있는_DIBV5를_그대로_읽는다(byte compression)
        {
            var dib = ClipboardImage.ToDib(ClipboardImage.FromPng(Png(glassy), DateTime.Now)!.Item.Image!, out _);
            dib[16] = compression;
            Assert.True(ClipboardImage.DeclaresAlpha(dib));
            var entry = ClipboardImage.FromDib(dib, DateTime.Now)!;
            Assert.Equal(PixelFormats.Bgra32, entry.Item.Image!.Format);
            Assert.Equal(glassy, Pixels(entry));
        }

        [Fact]
        public void 투명도가_모두_0이거나_적혀_있지_않으면_불투명한_그림이다()
        {
            var dib = ClipboardImage.ToDib(Image(opaque), out _);
            for (var i = 124 + 3; i < dib.Length; i += 4) dib[i] = 0;
            Assert.Equal(opaque, Pixels(ClipboardImage.FromDib(dib, DateTime.Now)));

            // Windows가 CF_DIB에서 지어낸 CF_DIBV5의 모양.
            dib = ClipboardImage.ToDib(Image(opaque), out _);
            dib[16] = 0;
            for (var i = 40; i < 56; i++) dib[i] = 0;
            dib[124 + 3] = 0x40;
            Assert.False(ClipboardImage.DeclaresAlpha(dib));
            Assert.Equal(opaque, Pixels(ClipboardImage.FromDib(dib, DateTime.Now)));
        }

        [Fact]
        public void 비트_마스크가_따로_붙은_DIB도_읽는다()
        {
            var dib = new byte[40 + 12 + 24];
            dib[0] = 40;
            dib[4] = 3;
            dib[8] = 2;
            dib[12] = 1;
            dib[14] = 32;
            dib[16] = 3;
            dib[42] = 0xFF;
            dib[45] = 0xFF;
            dib[48] = 0xFF;
            Buffer.BlockCopy(ClipboardImage.ToDib(Image(opaque), out _), 124, dib, 52, 24);
            Assert.Equal(opaque, Pixels(ClipboardImage.FromDib(dib, DateTime.Now)));
        }

        [Fact]
        public void 색상표를_쓰는_DIB도_읽는다()
        {
            // 1비트, 색 두 개, 한 줄은 4바이트.
            var dib = new byte[40 + 8 + 8];
            dib[0] = 40;
            dib[4] = 3;
            dib[8] = 2;
            dib[12] = 1;
            dib[14] = 1;
            dib[42] = 0xFF;
            dib[44] = 0xFF;
            dib[48] = 0x40;
            dib[52] = 0x80;
            Assert.Equal(new[] { Blue, Red, Red, Red, Blue, Red }, Pixels(ClipboardImage.FromDib(dib, DateTime.Now)));
        }

        [Fact]
        public void 망가지거나_너무_큰_그림은_조용히_버린다()
        {
            Assert.Null(ClipboardImage.FromPng(new byte[10], DateTime.Now));
            Assert.Null(ClipboardImage.FromPng(new byte[100], DateTime.Now));
            var broken = Png(opaque);
            for (var i = 33; i < broken.Length; i++) broken[i] = 7;
            Assert.Null(ClipboardImage.FromPng(broken, DateTime.Now));
            var huge = Png(opaque);
            huge[16] = 0x7F;
            Assert.Null(ClipboardImage.FromPng(huge, DateTime.Now));

            Assert.Null(ClipboardImage.FromDib(new byte[10], DateTime.Now));
            Assert.Null(ClipboardImage.FromDib(new byte[100], DateTime.Now));
            var dib = ClipboardImage.ToDib(Image(opaque), out _);
            dib[7] = 0x7F;
            Assert.Null(ClipboardImage.FromDib(dib, DateTime.Now));
        }
    }
}
