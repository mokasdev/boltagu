using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Boltagu.Sense
{
    /// 내용을 올릴 클립보드. 시험에서는 가짜로 바꿔 끼운다.
    interface IClipboardTarget
    {
        bool Open();
        bool Empty();
        /// 성공하면 메모리는 받은 쪽의 것이 된다.
        bool Set(uint format, IntPtr memory);
        void Close();
    }

    /// 클립보드에 올릴 것을 메모리에 모두 꾸려 둔 꾸러미. 남의 클립보드는 다 꾸린 뒤에만 비운다.
    sealed class ClipboardParcel : IDisposable
    {
        public static readonly uint Png = Native.RegisterClipboardFormatW("PNG");
        /// 우리가 올린 것이라는 표시. 이것이 있으면 새 복사로 세지 않는다.
        public static readonly uint Ours = Native.RegisterClipboardFormatW("Boltagu.Taken");
        public static readonly uint Cloud = Native.RegisterClipboardFormatW(CopyRules.CloudFormat);

        struct Block
        {
            public uint Format;
            public IntPtr Memory;
        }

        readonly List<Block> payload = new List<Block>();
        readonly List<Block> limits = new List<Block>();
        readonly List<Block> marker = new List<Block>();

        ClipboardParcel()
        {
        }

        /// 하나라도 준비하지 못하면 null.
        public static ClipboardParcel? Pack(PouchItem item, byte[]? png, bool localOnly)
        {
            var parcel = new ClipboardParcel();
            try
            {
                if (parcel.Fill(item, png, localOnly)) return parcel;
            }
            catch (Exception)
            {
                // 메모리 부족부터 그림 코덱의 오류까지 무엇이든, 아직 클립보드를 건드리지 않았으니 그만두면 된다.
            }
            parcel.Dispose();
            return null;
        }

        bool Fill(PouchItem item, byte[]? png, bool localOnly)
        {
            switch (item.Kind)
            {
                case PouchKind.Text:
                    if (item.Text.Length == 0) return false;
                    Add(payload, Native.CF_UNICODETEXT, Encoding.Unicode.GetBytes(item.Text + "\0"));
                    break;
                case PouchKind.Files:
                    if (item.Files.Count == 0) return false;
                    Add(payload, Native.CF_HDROP, DropFiles.Write(item.Files));
                    break;
                case PouchKind.Image:
                    if (item.Image == null) return false;
                    if (png != null) Add(payload, Png, png);
                    var dib = ClipboardImage.ToDib(item.Image, out var transparent);
                    Add(payload, transparent ? Native.CF_DIBV5 : Native.CF_DIB, dib);
                    break;
                default:
                    return false;
            }
            if (localOnly) Add(limits, Cloud, new byte[4]);
            Add(marker, Ours, new byte[] { 1 });
            return true;
        }

        public bool Deliver(IClipboardTarget target)
        {
            if (!target.Open()) return false;
            try
            {
                if (!target.Empty()) return false;
                if (!Hand(target, payload) || !Hand(target, limits))
                {
                    // 제한을 못 붙인 내용을 남겨 두면 다른 기기로 퍼질 수 있다.
                    target.Empty();
                    return false;
                }
                // 표시가 빠져도 내용은 제대로 올라갔다.
                Hand(target, marker);
                return true;
            }
            finally
            {
                target.Close();
            }
        }

        static bool Hand(IClipboardTarget target, List<Block> blocks)
        {
            while (blocks.Count > 0)
            {
                if (!target.Set(blocks[0].Format, blocks[0].Memory)) return false;
                blocks.RemoveAt(0);
            }
            return true;
        }

        static void Add(List<Block> blocks, uint format, byte[] bytes)
        {
            const uint movable = 0x0002;
            if (format == 0) throw new InvalidOperationException();
            var handle = Native.GlobalAlloc(movable, new UIntPtr((uint)bytes.Length));
            if (handle == IntPtr.Zero) throw new OutOfMemoryException();
            blocks.Add(new Block { Format = format, Memory = handle });
            var memory = Native.GlobalLock(handle);
            if (memory == IntPtr.Zero) throw new OutOfMemoryException();
            Marshal.Copy(bytes, 0, memory, bytes.Length);
            Native.GlobalUnlock(handle);
        }

        /// 넘겨주지 못한 메모리만 해제한다.
        public void Dispose()
        {
            foreach (var blocks in new[] { payload, limits, marker })
            {
                foreach (var block in blocks)
                {
                    Native.GlobalFree(block.Memory);
                }
                blocks.Clear();
            }
        }
    }
}
