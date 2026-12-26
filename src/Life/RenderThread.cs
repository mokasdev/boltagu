using System;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Boltagu.Art;
using Boltagu.Ui;

namespace Boltagu.Life
{
    sealed class RenderThread : IDisposable
    {
        readonly Dispatcher ui = Dispatcher.CurrentDispatcher;
        readonly Picture picture = new Picture(HamsterArt.Render, e => ErrorLog.Write(e));
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly Action<BitmapSource, PetView> show;
        volatile bool closed;
        bool busy;
        PetView? next;
        double scale, elapsed, pending;
        WriteableBitmap? frame;
        byte[] pixels = Array.Empty<byte>();

        public RenderThread(Action<BitmapSource, PetView> show)
        {
            this.show = show;
            var worker = new Thread(Run) { IsBackground = true, Name = "Boltagu 3D" };
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
        }

        public void Request(PetView view, double zoom, double dt)
        {
            pending += dt;
            if (busy || closed) return;
            busy = true;
            elapsed = pending;
            pending = 0;
            next = view.Snapshot();
            scale = zoom;
            wake.Set();
        }

        void Run()
        {
            while (true)
            {
                wake.WaitOne();
                if (closed) break;
                var bitmap = Draw();
                if (closed) continue;
                ui.BeginInvoke(new Action(() =>
                {
                    busy = false;
                    if (closed || bitmap == null) return;
                    var w = bitmap.Value.Width;
                    var h = bitmap.Value.Height;
                    if (frame == null || frame.PixelWidth != w || frame.PixelHeight != h)
                        frame = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
                    frame.WritePixels(bitmap.Value, pixels, w * 4, 0);
                    show(frame, picture.Painted!);
                }));
            }
            lock (wake) wake.Dispose();
            Dispatcher.FromThread(Thread.CurrentThread)?.InvokeShutdown();
        }

        Int32Rect? Draw()
        {
            try
            {
                picture.Paint(next!, scale, elapsed);
                var bitmap = picture.Latest;
                if (bitmap == null || picture.Painted != next) return null;
                int w = bitmap.PixelWidth, h = bitmap.PixelHeight;
                if (pixels.Length != w * h * 4) pixels = new byte[w * h * 4];
                bitmap.CopyPixels(pixels, w * 4, 0);
                return new Int32Rect(0, 0, w, h);
            }
            catch (Exception e)
            {
                ErrorLog.Write(e);
                return null;
            }
        }

        public void Dispose()
        {
            lock (wake)
            {
                if (closed) return;
                closed = true;
                wake.Set();
            }
        }
    }
}
