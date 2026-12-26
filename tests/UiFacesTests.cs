using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Boltagu.Ui;
using Xunit;

namespace Boltagu.Tests
{
    public class UiFacesTests
    {
        /// 켜고 끌 수 있는 그림 공급원. 진짜 얼굴은 온통 파란색이라 대신한 얼굴과 구별된다.
        sealed class Artist
        {
            public bool Broken = true;
            public int Asked;
            public readonly List<Exception> Reports = new List<Exception>();
            public readonly Faces Faces;

            public Artist() => Faces = new Faces(Draw, Reports.Add);

            ImageSource Draw(Coat coat, int pixels)
            {
                Asked++;
                if (Broken) throw new InvalidOperationException("그래픽 장치가 없다");
                var blue = Enumerable.Range(0, pixels * pixels).SelectMany(_ => new byte[] { 255, 0, 0, 255 }).ToArray();
                return BitmapSource.Create(pixels, pixels, 96, 96, PixelFormats.Pbgra32, null, blue, pixels * 4);
            }
        }

        sealed class EmptyPouch : IPouch
        {
            public IReadOnlyList<PouchItem> Items => Array.Empty<PouchItem>();
            public double Fullness => 0;
            public event Action? Changed { add { } remove { } }
            public bool Take(PouchItem item) => false;
            public System.Threading.Tasks.Task<bool> TakeAsync(PouchItem item) => System.Threading.Tasks.Task.FromResult(false);
            public bool Put(System.Windows.IDataObject data) => false;
            public System.Windows.IDataObject? Package(PouchItem item) => null;
            public void Pin(PouchItem item, bool pinned) { }
            public void Remove(PouchItem item) { }
            public void Clear() { }
        }

        static void OnUiThread(Action test)
        {
            ExceptionDispatchInfo? failed = null;
            var thread = new Thread(() =>
            {
                try
                {
                    test();
                }
                catch (Exception e)
                {
                    failed = ExceptionDispatchInfo.Capture(e);
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            failed?.Throw();
        }

        static bool IsReal(ImageSource? face)
        {
            var bitmap = Assert.IsAssignableFrom<BitmapSource>(face);
            var pixel = new byte[4];
            bitmap.CopyPixels(new Int32Rect(bitmap.PixelWidth / 2, bitmap.PixelHeight / 2, 1, 1), pixel, 4, 0);
            Assert.Equal(255, pixel[3]);
            return pixel[0] == 255 && pixel[2] == 0;
        }

        static IEnumerable<Image> Images(DependencyObject at)
        {
            foreach (var child in LogicalTreeHelper.GetChildren(at).OfType<DependencyObject>())
            {
                if (child is Image image) yield return image;
                foreach (var deeper in Images(child)) yield return deeper;
            }
        }

        [Fact]
        public void 못_그리면_대신할_얼굴을_주고_나중에_바꿔_준다()
        {
            OnUiThread(() =>
            {
                var artist = new Artist();
                var given = new List<BitmapSource>();
                artist.Faces.Show(Coat.Golden, 32, given.Add);
                Assert.False(IsReal(Assert.Single(given)));
                Assert.Single(artist.Reports);

                artist.Faces.Retry();
                Assert.Single(given);

                artist.Broken = false;
                artist.Faces.Retry();
                Assert.Equal(2, given.Count);
                Assert.True(IsReal(given[1]));
                Assert.Equal(0, artist.Faces.Waiting);
                artist.Faces.Retry();
                Assert.Equal(2, given.Count);
            });
        }

        [Fact]
        public void 한꺼번에_부탁해도_실패는_한_번만_겪는다()
        {
            OnUiThread(() =>
            {
                var artist = new Artist();
                for (var i = 0; i < 5; i++) artist.Faces.Show(Coat.Gray, 16, _ => { });
                Assert.Equal(1, artist.Asked);
                Assert.Equal(5, artist.Faces.Waiting);
            });
        }

        [Fact]
        public void 트레이는_대신한_얼굴로_시작하고_나중에_바꾼다()
        {
            OnUiThread(() =>
            {
                var artist = new Artist();
                using (var tray = new Tray(Coat.Golden, artist.Faces))
                {
                    var first = Assert.IsType<System.Drawing.Icon>(tray.Face);
                    tray.Wear(Coat.Panda);
                    Assert.Equal(1, artist.Faces.Waiting);
                    artist.Broken = false;
                    artist.Faces.Retry();
                    Assert.NotSame(first, tray.Face);
                    using (var bitmap = tray.Face!.ToBitmap())
                    {
                        var middle = bitmap.GetPixel(bitmap.Width / 2, bitmap.Height / 2);
                        Assert.Equal((0, 0, 255), (middle.R, middle.G, middle.B));
                    }
                    artist.Broken = true;
                    tray.Wear(Coat.Gray);
                    Assert.Equal(1, artist.Faces.Waiting);
                }
                Assert.Equal(0, artist.Faces.Waiting);
            });
        }

        [Fact]
        public void 설정_창과_볼주머니도_열리고_나중에_얼굴을_바꾼다()
        {
            OnUiThread(() =>
            {
                var artist = new Artist();
                var settings = new SettingsWindow(new SettingsSaver(new Settings()), artist.Faces);
                var pouch = new PouchWindow(new EmptyPouch(), new SettingsSaver(new Settings()), artist.Faces);
                var images = Images(settings.Root).Concat(Images(pouch.Root)).ToList();
                Assert.Equal(5, images.Count);
                Assert.All(images, i => Assert.False(IsReal(i.Source)));
                Assert.False(IsReal(settings.Icon));

                artist.Broken = false;
                artist.Faces.Retry();
                Assert.All(images, i => Assert.True(IsReal(i.Source)));
                Assert.True(IsReal(settings.Icon));
            });
        }

        [Fact]
        public void 닫힌_창의_얼굴은_더_그리지_않는다()
        {
            OnUiThread(() =>
            {
                var artist = new Artist();
                var pouch = new PouchWindow(new EmptyPouch(), new SettingsSaver(new Settings()), artist.Faces);
                Assert.Equal(1, artist.Faces.Waiting);
                new WindowInteropHelper(pouch).EnsureHandle();
                pouch.Close();
                Assert.Equal(0, artist.Faces.Waiting);
            });
        }

        [Fact]
        public void 처음_인사에서_담아_달라고_해야만_담는다()
        {
            OnUiThread(() =>
            {
                var asked = 0;
                Press(HintWindow.Greeting(() => asked++), "담지 않을게요");
                Assert.Equal(0, asked);
                Press(HintWindow.Greeting(() => asked++), "담아 주세요");
                Assert.Equal(1, asked);
            });
        }

        static void Press(HintWindow hint, string name) =>
            Buttons(hint.Root).Single(b => (string)b.Content == name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        static IEnumerable<Button> Buttons(DependencyObject at)
        {
            foreach (var child in LogicalTreeHelper.GetChildren(at).OfType<DependencyObject>())
            {
                if (child is Button button) yield return button;
                foreach (var deeper in Buttons(child)) yield return deeper;
            }
        }
    }
}
