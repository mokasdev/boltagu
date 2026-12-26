using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Boltagu.Sense
{
    /// 최근에 복사한 것들. 메모리에만 있고 파일로 남기지 않는다.
    public sealed class Pouch : IPouch, IDisposable
    {
        readonly Settings settings;
        readonly IClipboardDoor door;
        readonly Func<TimeSpan> clock;
        readonly Dispatcher ui = Dispatcher.CurrentDispatcher;
        readonly PouchShelf shelf;
        readonly PendingCopies pending = new PendingCopies();
        bool collecting;
        /// 이 번호까지의 복사는 잊기로 했다.
        uint? forgotten;
        int newCount;
        bool disposed;

        public Pouch(Settings settings) : this(settings, new ClipboardDoor(), MonotonicClock())
        {
        }

        internal Pouch(Settings settings, IClipboardDoor door, Func<TimeSpan> clock)
        {
            this.settings = settings;
            this.door = door;
            this.clock = clock;
            shelf = new PouchShelf(settings.PouchLimit);
            settings.Changed += SettingsChanged;
            door.Copied += Arrived;
            collecting = settings.Collect;
            door.Listen(collecting);
        }

        public IReadOnlyList<PouchItem> Items => shelf.Items;
        public double Fullness => shelf.Fullness;
        public event Action? Changed;

        public void Pin(PouchItem item, bool pinned)
        {
            if (disposed || !Items.Contains(item) || item.Pinned == pinned) return;
            item.Pinned = pinned;
            shelf.SetLimit(settings.PouchLimit);
            Changed?.Invoke();
        }

        public bool Put(IDataObject data)
        {
            if (disposed) return false;
            try
            {
                bool Has(string format) => data.GetDataPresent(format, false);
                byte[]? Flag(string format)
                {
                    var value = data.GetData(format, false);
                    if (value is Stream stream)
                    {
                        var bytes = new byte[4];
                        return stream.Read(bytes, 0, 4) == 4 ? bytes : null;
                    }
                    return value as byte[];
                }
                if (!CopyRules.MayKeep(Has, Flag)) return false;
                var at = DateTime.Now;
                PouchEntry? entry = null;
                if (Has(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop, false) is string[] files)
                    entry = CopyRules.FromFiles(files, at);
                else if (Has("PNG") && data.GetData("PNG", false) is MemoryStream png && png.Length <= CopyRules.MaxPngBytes)
                    entry = ClipboardImage.FromPng(png.ToArray(), at);
                else if (Has(DataFormats.Bitmap) && data.GetData(DataFormats.Bitmap, false) is BitmapSource image && CopyRules.ImageFits(image.PixelWidth, image.PixelHeight))
                    entry = ClipboardImage.Pack(image, at, null);
                else if (Has(DataFormats.UnicodeText) && data.GetData(DataFormats.UnicodeText, false) is string text)
                    entry = CopyRules.FromText(text, at);
                if (entry == null) return false;
                entry.LocalOnly = CopyRules.IsLocalOnly(Has, Flag);
                if (!shelf.Add(entry, clock())) return false;
            }
            catch (Exception e) when (e is System.Runtime.InteropServices.ExternalException || e is IOException ||
                e is ArgumentException || e is InvalidOperationException || e is NotSupportedException || e is FormatException)
            {
                return false;
            }
            newCount++;
            Changed?.Invoke();
            return true;
        }

        public IDataObject? Package(PouchItem item)
        {
            if (disposed || !Items.Contains(item)) return null;
            var entry = shelf.Recall(item);
            if (entry == null) return null;
            var data = new DataObject();
            if (item.Kind == PouchKind.Files) data.SetData(DataFormats.FileDrop, item.Files.ToArray());
            else if (item.Kind == PouchKind.Text) data.SetText(item.Text);
            else if (item.Image != null)
            {
                data.SetImage(item.Image);
                if (entry.Png != null) data.SetData("PNG", new MemoryStream(entry.Png, false));
            }
            else return null;
            if (entry.LocalOnly) data.SetData(CopyRules.CloudFormat, new MemoryStream(new byte[4]));
            return data;
        }

        /// 지난번에 물어본 뒤 새로 들어온 개수.
        public int TakeNewCount()
        {
            var count = newCount;
            newCount = 0;
            return count;
        }

        /// 클립보드가 잠겨 있거나 그림이 크면 그동안 화면이 멈춘다. UI에서는 TakeAsync를 쓴다.
        public bool Take(PouchItem item)
        {
            return !disposed && Taken(item, Put(item).GetAwaiter().GetResult());
        }

        /// UI 스레드에서 부른다. 기다리는 동안 화면은 멈추지 않는다.
        public async Task<bool> TakeAsync(PouchItem item)
        {
            return !disposed && Taken(item, await Put(item));
        }

        Task<bool> Put(PouchItem item)
        {
            var entry = shelf.Recall(item);
            return door.Put(item, entry?.Png, entry != null && entry.LocalOnly);
        }

        bool Taken(PouchItem item, bool done)
        {
            if (done) shelf.MarkTaken(item, clock());
            return done;
        }

        public void Remove(PouchItem item)
        {
            ForgetPending();
            if (shelf.Remove(item)) Changed?.Invoke();
        }

        public void Clear()
        {
            ForgetPending();
            if (shelf.Clear()) Changed?.Invoke();
        }

        /// 지금까지의 복사는 아직 읽는 중이더라도 받지 않는다.
        void ForgetPending()
        {
            forgotten = door.Stamp;
        }

        void Arrived(PouchEntry entry, uint stamp)
        {
            var first = pending.Offer(new PendingCopy { Entry = entry, Stamp = stamp, At = clock() });
            if (ui.CheckAccess()) StorePending();
            else if (first) ui.BeginInvoke(new Action(StorePending));
        }

        void StorePending()
        {
            foreach (var copy in pending.TakeAll())
            {
                Store(copy);
            }
        }

        void Store(PendingCopy copy)
        {
            // 읽는 사이에 모으기를 껐을 수 있다.
            if (disposed || !settings.Collect) return;
            // 번호는 끝까지 가면 0으로 돌아가므로 뺄셈으로 견준다.
            if (forgotten != null && unchecked((int)(copy.Stamp - forgotten.Value)) <= 0) return;
            if (!shelf.Add(copy.Entry, copy.At)) return;
            newCount++;
            Changed?.Invoke();
        }

        void SettingsChanged()
        {
            if (settings.Collect != collecting)
            {
                collecting = settings.Collect;
                // 켤 때도 부른다. 꺼져 있는 동안의 복사가 뒤늦게 들어오면 안 된다.
                ForgetPending();
                door.Listen(collecting);
            }
            if (shelf.SetLimit(settings.PouchLimit)) Changed?.Invoke();
        }

        static Func<TimeSpan> MonotonicClock()
        {
            var watch = Stopwatch.StartNew();
            return () => watch.Elapsed;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            settings.Changed -= SettingsChanged;
            door.Copied -= Arrived;
            door.Dispose();
        }
    }
}
