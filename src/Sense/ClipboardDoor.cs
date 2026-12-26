using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Boltagu.Sense
{
    /// 볼주머니와 진짜 클립보드 사이의 문. 시험에서는 가짜로 바꿔 끼운다.
    interface IClipboardDoor : IDisposable
    {
        /// 담아도 되는 복사와, 그것을 읽을 때의 Stamp. 아무 스레드에서나 부를 수 있다.
        event Action<PouchEntry, uint>? Copied;
        /// 클립보드가 바뀔 때마다 커지는 번호.
        uint Stamp { get; }
        void Listen(bool on);
        /// 기다리지 않고 돌아온다. 올리는 일은 다른 스레드가 한다.
        Task<bool> Put(PouchItem item, byte[]? png, bool localOnly);
    }

    sealed class ClipboardDoor : IClipboardDoor
    {
        const uint StartListening = Native.WM_APP + 1;
        const uint StopListening = Native.WM_APP + 2;
        static readonly UIntPtr Timer = new UIntPtr(1);

        readonly ClipboardWriter writer = new ClipboardWriter();
        readonly CopyWait wait = new CopyWait();
        readonly MessageThread thread;
        bool listening;
        uint handled = Native.GetClipboardSequenceNumber();

        public event Action<PouchEntry, uint>? Copied;

        public uint Stamp => Native.GetClipboardSequenceNumber();

        public ClipboardDoor()
        {
            thread = new MessageThread("Boltagu clipboard", _ => { }, Received, Unlisten);
        }

        public void Listen(bool on)
        {
            thread.Post(on ? StartListening : StopListening);
        }

        void Received(Native.MSG message)
        {
            switch (message.Message)
            {
                case StartListening:
                    if (!listening) listening = Native.AddClipboardFormatListener(message.Window);
                    break;
                case StopListening:
                    Unlisten(message.Window);
                    break;
                case Native.WM_CLIPBOARDUPDATE:
                    if (!listening) break;
                    Native.SetTimer(message.Window, Timer, wait.Changed(Stamp), IntPtr.Zero);
                    break;
                case Native.WM_TIMER:
                    Native.KillTimer(message.Window, Timer);
                    if (listening) Look(message.Window);
                    break;
            }
        }

        void Unlisten(IntPtr window)
        {
            if (!listening) return;
            Native.RemoveClipboardFormatListener(window);
            Native.KillTimer(window, Timer);
            listening = false;
        }

        void Look(IntPtr window)
        {
            if (Native.GetClipboardSequenceNumber() == handled) return;
            if (!Native.OpenClipboard(window))
            {
                Native.SetTimer(window, Timer, wait.Blocked(), IntPtr.Zero);
                return;
            }

            Func<PouchEntry?>? unpack;
            bool localOnly;
            uint stamp;
            try
            {
                stamp = Native.GetClipboardSequenceNumber();
                if (!wait.StillThere(stamp))
                {
                    Native.SetTimer(window, Timer, CopyWait.SettleMs, IntPtr.Zero);
                    return;
                }
                handled = stamp;
                unpack = Grab(out localOnly);
                // 미뤄 둔 내용을 꺼내면 번호가 오를 수 있다. 우리가 올린 것이지 새 복사가 아니다.
                handled = Native.GetClipboardSequenceNumber();
            }
            catch (OutOfMemoryException)
            {
                return;
            }
            finally
            {
                Native.CloseClipboard();
            }

            // 시간이 걸리는 해석은 클립보드를 놓아준 다음에 한다.
            PouchEntry? entry;
            try
            {
                entry = unpack?.Invoke();
            }
            catch (OutOfMemoryException)
            {
                return;
            }
            if (entry == null) return;
            entry.LocalOnly = localOnly;
            Copied?.Invoke(entry, stamp);
        }

        /// 클립보드가 열려 있는 동안 날것만 꺼내고, 나머지 일은 돌려주는 함수에 맡긴다.
        static Func<PouchEntry?>? Grab(out bool localOnly)
        {
            localOnly = false;
            if (Native.IsClipboardFormatAvailable(ClipboardParcel.Ours)) return null;
            if (!CopyRules.MayKeep(Has, Flag)) return null;
            localOnly = CopyRules.IsLocalOnly(Has, Flag);

            var at = DateTime.Now;
            if (Native.IsClipboardFormatAvailable(Native.CF_HDROP))
            {
                var list = Bytes(Native.CF_HDROP, DropFiles.MaxBytes);
                if (list == null) return null;
                return () => CopyRules.FromFiles(DropFiles.Read(list), at);
            }
            // 표 계산 프로그램은 글자와 함께 그 그림도 올리므로 글자를 먼저 본다.
            if (Native.IsClipboardFormatAvailable(Native.CF_UNICODETEXT))
            {
                var bytes = Bytes(Native.CF_UNICODETEXT, (CopyRules.MaxTextLength + 1) * 2L);
                if (bytes == null) return null;
                var text = UntilNull(bytes);
                if (text.Length > 0) return () => CopyRules.FromText(text, at);
            }
            if (Native.IsClipboardFormatAvailable(ClipboardParcel.Png))
            {
                var bytes = Bytes(ClipboardParcel.Png, CopyRules.MaxPngBytes);
                if (bytes == null) return null;
                return () => ClipboardImage.FromPng(bytes, at);
            }
            if (Native.IsClipboardFormatAvailable(Native.CF_DIB))
            {
                var bytes = Bytes(OffersAlpha() ? Native.CF_DIBV5 : Native.CF_DIB, CopyRules.MaxPixels * 4L + 4096);
                if (bytes == null) return null;
                return () => ClipboardImage.FromDib(bytes, at);
            }
            return null;
        }

        static bool Has(string name)
        {
            return Native.IsClipboardFormatAvailable(Native.RegisterClipboardFormatW(name));
        }

        static byte[]? Flag(string name)
        {
            return Bytes(Native.RegisterClipboardFormatW(name), 64);
        }

        static byte[]? Bytes(uint format, long max, long count = long.MaxValue)
        {
            var handle = Native.GetClipboardData(format);
            if (handle == IntPtr.Zero) return null;
            var size = (long)Native.GlobalSize(handle).ToUInt64();
            if (size == 0 || size > max) return null;
            var memory = Native.GlobalLock(handle);
            if (memory == IntPtr.Zero) return null;
            try
            {
                var bytes = new byte[Math.Min(size, count)];
                Marshal.Copy(memory, bytes, 0, bytes.Length);
                return bytes;
            }
            finally
            {
                Native.GlobalUnlock(handle);
            }
        }

        internal static string UntilNull(byte[] bytes)
        {
            var text = Encoding.Unicode.GetString(bytes, 0, bytes.Length / 2 * 2);
            var end = text.IndexOf('\0');
            return end < 0 ? text : text.Substring(0, end);
        }

        /// 복사한 프로그램이 투명도가 있는 그림을 직접 올렸는지 머리말만 꺼내 본다.
        static bool OffersAlpha()
        {
            if (!Native.IsClipboardFormatAvailable(Native.CF_DIBV5)) return false;
            var header = Bytes(Native.CF_DIBV5, long.MaxValue, ClipboardImage.V5Header);
            return header != null && ClipboardImage.DeclaresAlpha(header);
        }

        public Task<bool> Put(PouchItem item, byte[]? png, bool localOnly)
        {
            return writer.Put(item, png, localOnly);
        }

        public void Dispose()
        {
            thread.Dispose();
            writer.Dispose();
        }
    }
}
