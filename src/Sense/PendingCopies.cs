using System;
using System.Collections.Generic;
using System.Linq;

namespace Boltagu.Sense
{
    struct PendingCopy
    {
        public PouchEntry Entry;
        public uint Stamp;
        public TimeSpan At;
    }

    /// 읽기는 끝났지만 UI 스레드가 바빠 아직 볼주머니에 넣지 못한 복사들.
    /// UI가 오래 멈춰도 메모리가 끝없이 늘지 않게 오래된 것부터 버린다.
    sealed class PendingCopies
    {
        public const int MaxCount = 30;

        readonly object gate = new object();
        readonly List<PendingCopy> waiting = new List<PendingCopy>();
        readonly long maxBytes;

        public PendingCopies(long maxBytes = CopyRules.MaxItemBytes)
        {
            this.maxBytes = maxBytes;
        }

        /// 비어 있다가 처음 들어왔으면 true. 그때만 UI 스레드를 부르면 된다.
        public bool Offer(PendingCopy copy)
        {
            lock (gate)
            {
                var first = waiting.Count == 0;
                if (copy.Entry.Cost > maxBytes) return false;
                waiting.Add(copy);
                while (waiting.Count > MaxCount || waiting.Sum(w => w.Entry.Cost) > maxBytes)
                {
                    waiting.RemoveAt(0);
                }
                return first;
            }
        }

        public PendingCopy[] TakeAll()
        {
            lock (gate)
            {
                var all = waiting.ToArray();
                waiting.Clear();
                return all;
            }
        }
    }
}
