using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Boltagu.Art;

namespace Boltagu.Ui
{
    /// 창과 트레이에 얼굴을 내준다. 그릴 수 없으면 대신할 얼굴을 먼저 주고, 나중에 그려지면 바꿔 준다.
    internal sealed class Faces
    {
        static readonly TimeSpan Soon = TimeSpan.FromSeconds(2), Rarely = TimeSpan.FromMinutes(1);
        /// 얼굴 여러 개를 한꺼번에 부탁받았을 때, 하나가 막 실패했으면 나머지까지 기다리게 하지 않는다.
        static readonly TimeSpan SameTrouble = TimeSpan.FromSeconds(1);

        static Faces? shared;
        public static Faces Shared => shared ??= new Faces(HamsterArt.Icon, e => ErrorLog.Write(e));

        sealed class Wish : IDisposable
        {
            readonly Faces faces;
            public readonly Coat Coat;
            public readonly int Pixels;
            public readonly Action<BitmapSource> Put;

            public Wish(Faces faces, Coat coat, int pixels, Action<BitmapSource> put)
            {
                this.faces = faces;
                Coat = coat;
                Pixels = pixels;
                Put = put;
            }

            public void Dispose() => faces.waiting.Remove(this);
        }

        readonly Func<Coat, int, ImageSource> source;
        readonly Action<Exception> report;
        readonly List<Wish> waiting = new List<Wish>();
        readonly DispatcherTimer later = new DispatcherTimer { Interval = Soon };
        readonly Stopwatch sinceTrouble = new Stopwatch();

        public Faces(Func<Coat, int, ImageSource> source, Action<Exception> report)
        {
            this.source = source;
            this.report = report;
            later.Tick += (s, e) => Retry();
        }

        internal int Waiting => waiting.Count;

        /// put은 바로 한 번 불리고, 그때 준 것이 대신할 얼굴이었다면 진짜가 그려졌을 때 한 번 더 불린다.
        /// 돌려준 것을 Dispose하면 더 부르지 않는다.
        public IDisposable Show(Coat coat, int pixels, Action<BitmapSource> put)
        {
            var wish = new Wish(this, coat, pixels, put);
            var failing = sinceTrouble.IsRunning && sinceTrouble.Elapsed < SameTrouble;
            var face = failing ? null : Draw(wish);
            if (face == null)
            {
                if (waiting.Count == 0) later.Interval = Soon;
                waiting.Add(wish);
                later.Start();
            }
            put(face ?? SpareFace.Draw(coat, pixels));
            return wish;
        }

        internal void Retry()
        {
            later.Stop();
            try
            {
                foreach (var wish in waiting.ToArray())
                {
                    if (!waiting.Remove(wish)) continue;
                    var face = Draw(wish);
                    if (face == null)
                    {
                        // 이 얼굴만 안 그려지는 것일 수 있어서 다음에는 다른 것부터 해 본다.
                        waiting.Add(wish);
                        later.Interval = TimeSpan.FromTicks(Math.Min(later.Interval.Ticks * 2, Rarely.Ticks));
                        return;
                    }
                    wish.Put(face);
                }
            }
            finally
            {
                if (waiting.Count > 0) later.Start();
            }
        }

        BitmapSource? Draw(Wish wish)
        {
            try
            {
                var face = Look.Raster(source(wish.Coat, wish.Pixels), wish.Pixels);
                sinceTrouble.Reset();
                return face;
            }
            // 그래픽 드라이버가 어떤 오류를 낼지 다 알 수 없다. 얼굴 하나 때문에 볼따구가 꺼져서는 안 되므로 적어 두고 넘어간다.
            catch (Exception e)
            {
                sinceTrouble.Restart();
                report(e);
                return null;
            }
        }
    }
}
