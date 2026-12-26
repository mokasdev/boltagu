using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Boltagu.Sense
{
    /// 볼주머니 항목과, 화면에 내보이지 않는 부속 정보.
    sealed class PouchEntry
    {
        public readonly PouchItem Item;
        /// 같은 내용인지 가리는 해시.
        public readonly string Fingerprint;
        /// 메모리에서 차지하는 크기(바이트).
        public readonly long Cost;
        /// 복사될 때 받은 PNG 원본. 투명도까지 그대로 되돌려 주는 데 쓴다.
        public readonly byte[]? Png;
        /// 다른 기기와 나누지 말라는 표시가 붙어 왔다.
        public bool LocalOnly;

        public PouchEntry(PouchItem item, string fingerprint, long cost, byte[]? png = null)
        {
            Item = item;
            Fingerprint = fingerprint;
            Cost = cost;
            Png = png;
        }

        public bool SameAs(PouchEntry other)
        {
            return Item.Kind == other.Item.Kind && Fingerprint == other.Fingerprint;
        }
    }

    /// 무엇을 어떤 순서로 얼마나 담아 둘지 정한다.
    sealed class PouchShelf
    {
        public const long MaxTotalBytes = 160L * 1024 * 1024;

        /// 이 안에 같은 내용이 다시 오면 한 번의 복사로 본다.
        /// 여러 번 나눠 쓰는 프로그램과, 내용을 다시 써 넣는 클립보드 관리 프로그램 때문이다.
        public static readonly TimeSpan SameCopy = TimeSpan.FromSeconds(1);

        readonly List<PouchEntry> entries = new List<PouchEntry>();
        readonly ConditionalWeakTable<PouchItem, PouchEntry> everHeld = new ConditionalWeakTable<PouchItem, PouchEntry>();
        readonly long maxTotal;
        string lastFingerprint = "";
        TimeSpan lastAt;

        public int Limit { get; private set; }
        public IReadOnlyList<PouchItem> Items { get; private set; } = Array.Empty<PouchItem>();
        public double Fullness => Math.Min(1.0, (double)entries.Count / Limit);

        public PouchShelf(int limit, long maxTotal = MaxTotalBytes)
        {
            Limit = limit;
            this.maxTotal = maxTotal;
        }

        /// 새로운 복사로 치면 true. 이미 센 복사의 되풀이거나 혼자서 전체 용량을 넘으면 목록을 바꾸지 않고 false.
        public bool Add(PouchEntry entry, TimeSpan now)
        {
            if (entry.Cost > maxTotal) return false;
            var known = entries.Find(e => e.SameAs(entry));
            // 제한 표시가 뒤늦게 붙는 일도 있어 되풀이된 알림에서도 챙긴다. 한 번 붙은 제한은 풀지 않는다.
            if (known != null) known.LocalOnly |= entry.LocalOnly;
            if (known == null)
            {
                var pinned = entries.Where(e => e.Item.Pinned).ToArray();
                if (pinned.Length >= Limit || pinned.Sum(e => e.Cost) + entry.Cost > maxTotal) return false;
            }

            var repeated = entry.Fingerprint == lastFingerprint && now - lastAt < SameCopy;
            lastFingerprint = entry.Fingerprint;
            lastAt = now;
            if (repeated) return false;

            if (known != null)
            {
                entries.Remove(known);
                known.Item.At = entry.Item.At;
                entry = known;
            }
            else
            {
                everHeld.Add(entry.Item, entry);
            }
            entries.Insert(0, entry);
            Trim();
            Publish();
            return true;
        }

        /// 이 항목을 방금 클립보드에 되돌려 놓았다. 다른 프로그램이 곧바로 다시 써 넣어도 새 복사가 아니다.
        public void MarkTaken(PouchItem item, TimeSpan now)
        {
            var entry = Recall(item);
            if (entry == null) return;
            lastFingerprint = entry.Fingerprint;
            lastAt = now;
        }

        /// 이미 빠진 항목이라도 누가 들고 있는 동안에는 부속 정보를 찾아 준다.
        public PouchEntry? Recall(PouchItem item)
        {
            return everHeld.TryGetValue(item, out var entry) ? entry : null;
        }

        public bool Remove(PouchItem item)
        {
            var entry = entries.Find(e => ReferenceEquals(e.Item, item));
            if (entry == null) return false;
            entries.Remove(entry);
            Publish();
            return true;
        }

        public bool Clear()
        {
            if (entries.Count == 0) return false;
            entries.Clear();
            Publish();
            return true;
        }

        public bool SetLimit(int limit)
        {
            if (limit == Limit && entries.Count <= limit) return false;
            Limit = limit;
            Trim();
            Publish();
            return true;
        }

        void Trim()
        {
            var total = entries.Sum(e => e.Cost);
            while (entries.Count > Limit || total > maxTotal)
            {
                var oldest = entries.FindLastIndex(e => !e.Item.Pinned);
                if (oldest < 0) break;
                total -= entries[oldest].Cost;
                entries.RemoveAt(oldest);
            }
        }

        // 받아 간 목록을 훑는 도중에 항목을 지워도 괜찮도록 매번 새 목록을 낸다.
        void Publish()
        {
            Items = Array.AsReadOnly(entries.Select(e => e.Item).ToArray());
        }
    }
}
