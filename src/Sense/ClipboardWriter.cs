using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Boltagu.Sense
{
    /// 클립보드에 올리는 일을 맡은 스레드. 큰 그림을 꾸리거나 잠긴 클립보드를 기다려도 화면은 멈추지 않는다.
    /// 읽는 스레드와 나눈 까닭은, 그쪽이 다른 프로그램의 늦은 답을 기다리는 동안에도 꺼낼 수 있어야 하기 때문이다.
    sealed class ClipboardWriter : IClipboardTarget, IDisposable
    {
        const uint Work = Native.WM_APP + 1;
        const int Tries = 10;
        const int RetryMs = 50;

        sealed class Job
        {
            public PouchItem Item = new PouchItem();
            public byte[]? Png;
            public bool LocalOnly;
            public readonly TaskCompletionSource<bool> Done =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        readonly ConcurrentQueue<Job> jobs = new ConcurrentQueue<Job>();
        readonly MessageThread thread;

        public ClipboardWriter()
        {
            thread = new MessageThread("Boltagu clipboard writer", _ => { }, Received, _ => { });
        }

        public Task<bool> Put(PouchItem item, byte[]? png, bool localOnly)
        {
            // 주인 없는 클립보드는 비워지기만 하고 새 내용을 받지 않는다.
            if (thread.Window == IntPtr.Zero) return Task.FromResult(false);
            var job = new Job { Item = item, Png = png, LocalOnly = localOnly };
            jobs.Enqueue(job);
            thread.Post(Work);
            return job.Done.Task;
        }

        void Received(Native.MSG message)
        {
            if (message.Message != Work || !jobs.TryDequeue(out var job)) return;
            using (var parcel = ClipboardParcel.Pack(job.Item, job.Png, job.LocalOnly))
            {
                job.Done.TrySetResult(parcel != null && parcel.Deliver(this));
            }
        }

        bool IClipboardTarget.Open()
        {
            for (var i = 0; i < Tries; i++)
            {
                if (i > 0) Thread.Sleep(RetryMs);
                if (Native.OpenClipboard(thread.Window)) return true;
            }
            return false;
        }

        bool IClipboardTarget.Empty() => Native.EmptyClipboard();

        bool IClipboardTarget.Set(uint format, IntPtr memory) => Native.SetClipboardData(format, memory) != IntPtr.Zero;

        void IClipboardTarget.Close() => Native.CloseClipboard();

        public void Dispose()
        {
            thread.Dispose();
            while (jobs.TryDequeue(out var job)) job.Done.TrySetResult(false);
        }
    }
}
