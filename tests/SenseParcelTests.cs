using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Boltagu.Sense;
using Xunit;

namespace Boltagu.Tests
{
    public class SenseParcelTests
    {
        /// 받은 순서를 적어 두는 가짜 클립보드. 메모리를 받지 않은 척하지 않으므로 받은 것은 직접 해제한다.
        sealed class FakeTarget : IClipboardTarget
        {
            public readonly List<string> Log = new List<string>();
            public bool Opens = true;
            public uint Refuses;

            public bool Open()
            {
                Log.Add("열기");
                return Opens;
            }

            public bool Empty()
            {
                Log.Add("비우기");
                return true;
            }

            public bool Set(uint format, IntPtr memory)
            {
                if (format == Refuses) return false;
                Log.Add(Name(format));
                Native.GlobalFree(memory);
                return true;
            }

            public void Close() => Log.Add("닫기");

            static string Name(uint format)
            {
                if (format == ClipboardParcel.Ours) return "표시";
                if (format == ClipboardParcel.Cloud) return "제한";
                if (format == ClipboardParcel.Png) return "PNG";
                return format.ToString();
            }
        }

        static readonly PouchItem text = new PouchItem { Kind = PouchKind.Text, Text = "가" };

        static bool Deliver(FakeTarget target, PouchItem item, bool localOnly = false, byte[]? png = null)
        {
            using (var parcel = ClipboardParcel.Pack(item, png, localOnly))
            {
                return parcel != null && parcel.Deliver(target);
            }
        }

        [Fact]
        public void 내용_제한_표시_순서로_올린다()
        {
            var target = new FakeTarget();
            Assert.True(Deliver(target, text, true));
            Assert.Equal(new[] { "열기", "비우기", "13", "제한", "표시", "닫기" }, target.Log);

            target = new FakeTarget();
            var image = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgr32, null, new byte[4], 4);
            Assert.True(Deliver(target, new PouchItem { Kind = PouchKind.Image, Image = image }, false, new byte[9]));
            Assert.Equal(new[] { "열기", "비우기", "PNG", "8", "표시", "닫기" }, target.Log);
        }

        [Fact]
        public void 준비하지_못하면_클립보드를_건드리지_않는다()
        {
            var broken = new[]
            {
                new PouchItem { Kind = PouchKind.Text },
                new PouchItem { Kind = PouchKind.Text, Text = null! },
                new PouchItem { Kind = PouchKind.Files },
                new PouchItem { Kind = PouchKind.Image },
                // 주소가 정해지지 않은 그림은 픽셀을 꺼낼 때 예외를 낸다.
                new PouchItem { Kind = PouchKind.Image, Image = new BitmapImage() },
                new PouchItem { Kind = (PouchKind)99 },
            };
            foreach (var item in broken)
            {
                var target = new FakeTarget();
                Assert.False(Deliver(target, item, true, new byte[9]));
                Assert.Empty(target.Log);
            }
        }

        [Fact]
        public void 클립보드가_잠겨_있으면_비우지_않는다()
        {
            var target = new FakeTarget { Opens = false };
            Assert.False(Deliver(target, text));
            Assert.Equal(new[] { "열기" }, target.Log);
        }

        [Fact]
        public void 제한을_못_붙이면_내용도_남기지_않는다()
        {
            var target = new FakeTarget { Refuses = ClipboardParcel.Cloud };
            Assert.False(Deliver(target, text, true));
            Assert.Equal(new[] { "열기", "비우기", "13", "비우기", "닫기" }, target.Log);
        }

        [Fact]
        public void 표시만_못_붙이면_성공이다()
        {
            var target = new FakeTarget { Refuses = ClipboardParcel.Ours };
            Assert.True(Deliver(target, text));
            Assert.Equal("13", target.Log.Last(l => l != "닫기"));
        }
    }
}
