using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Boltagu.Ui
{
    /// 디스크에 적는 일을 화면과 다른 스레드에서 차례대로 한다. 저장 장치가 느려도 햄스터가 멈추지 않는다.
    internal sealed class DiskQueue
    {
        public static readonly DiskQueue Shared = new DiskQueue();

        readonly Queue<Action> jobs = new Queue<Action>();
        bool busy;

        public Task<T> Run<T>(Func<T> job)
        {
            var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (jobs)
            {
                jobs.Enqueue(() =>
                {
                    try
                    {
                        result.SetResult(job());
                    }
                    catch (Exception e)
                    {
                        result.SetException(e);
                    }
                });
                if (busy) return result.Task;
                busy = true;
            }
            // 배경 스레드가 아니라서, 끝내는 중이어도 적던 것을 다 적을 때까지 프로세스가 남는다.
            new Thread(Work) { Name = "Boltagu disk", IsBackground = false }.Start();
            return result.Task;
        }

        void Work()
        {
            while (true)
            {
                Action job;
                lock (jobs)
                {
                    if (jobs.Count == 0)
                    {
                        busy = false;
                        Monitor.PulseAll(jobs);
                        return;
                    }
                    job = jobs.Dequeue();
                }
                job();
            }
        }

        /// 맡은 일이 모두 끝나면 true, 기다리다 지치면 false.
        public bool Wait(TimeSpan limit)
        {
            var watch = Stopwatch.StartNew();
            lock (jobs)
            {
                while (busy)
                {
                    var left = limit - watch.Elapsed;
                    if (left <= TimeSpan.Zero) return false;
                    Monitor.Wait(jobs, left);
                }
                return true;
            }
        }
    }
}
