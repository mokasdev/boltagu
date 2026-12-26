using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Boltagu.Sense;
using Xunit;

namespace Boltagu.Tests
{
    /// 진짜 클립보드 대신 끼우는 가짜. 시험이 쓰는 사람의 클립보드를 건드리면 안 된다.
    sealed class FakeDoor : IClipboardDoor
    {
        public event Action<PouchEntry, uint>? Copied;
        public uint Stamp { get; set; } = 10;
        public bool Listening;
        public bool PutWorks = true;
        public bool Disposed;
        public PouchItem? LastPut;
        public bool LastLocalOnly;

        public void Listen(bool on) => Listening = on;

        /// 있으면 이것이 끝날 때까지 올리는 중이다.
        public TaskCompletionSource<bool>? Slow;

        public Task<bool> Put(PouchItem item, byte[]? png, bool localOnly)
        {
            if (Slow != null) return Slow.Task;
            if (!PutWorks) return Task.FromResult(false);
            LastPut = item;
            LastLocalOnly = localOnly;
            return Task.FromResult(true);
        }

        /// 복사는 지금 일어나고, 돌려준 함수를 부를 때 볼주머니에 도착한다.
        public Action Begin(PouchEntry entry)
        {
            unchecked { Stamp++; }
            var stamp = Stamp;
            return () => Copied?.Invoke(entry, stamp);
        }

        public Action Begin(string text) => Begin(CopyRules.FromText(text, DateTime.Now)!);
        public void Copy(PouchEntry entry) => Begin(entry)();
        public void Copy(string text) => Begin(text)();
        public void Dispose() => Disposed = true;
    }

    // Settings.Apply가 쓰는 폴더는 환경 변수로 정해지므로 SettingsTests와 동시에 돌면 안 된다.
    // 그래서 여기서는 Apply 대신 이벤트만 일으킨다.
    public class SensePouchTests
    {
        readonly Settings settings = new Settings { PouchLimit = 3 };
        readonly FakeDoor door = new FakeDoor();
        readonly Pouch pouch;
        TimeSpan now = TimeSpan.FromMinutes(1);
        int changes;

        public SensePouchTests()
        {
            pouch = new Pouch(settings, door, () => now);
            pouch.Changed += () => changes++;
        }

        string[] Texts => pouch.Items.Select(i => i.Text).ToArray();

        [Fact]
        public void 모두_고정하면_새_항목이_기존_것을_밀어내지_않는다()
        {
            Copy("가");
            Copy("나");
            Copy("다");
            foreach (var item in pouch.Items) pouch.Pin(item, true);
            Copy("라");
            Assert.Equal(new[] { "다", "나", "가" }, Texts);
            pouch.Pin(pouch.Items[1], false);
            Copy("마");
            Assert.Equal(new[] { "마", "다", "가" }, Texts);
        }

        [Fact]
        public void 끌어넣기는_복사_금지를_지키고_꺼내도_로컬_표지를_보존한다()
        {
            var data = new System.Windows.DataObject();
            data.SetText("직접 넣은 항목");
            data.SetData(CopyRules.CloudFormat, new System.IO.MemoryStream(new byte[4]));
            Assert.True(pouch.Put(data));
            var packed = pouch.Package(Assert.Single(pouch.Items));
            Assert.True(packed!.GetDataPresent(CopyRules.CloudFormat, false));
            Assert.Equal("직접 넣은 항목", packed.GetData(System.Windows.DataFormats.UnicodeText));
            data.SetText("무시");
            data.SetData(CopyRules.ExcludeFormat, new System.IO.MemoryStream(new byte[4]));
            Assert.False(pouch.Put(data));
            Assert.Single(pouch.Items);
        }

        void Copy(string text)
        {
            now += TimeSpan.FromSeconds(5);
            door.Copy(text);
        }

        void ApplySettings()
        {
            var field = typeof(Settings).GetField("Changed", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            ((Action?)field!.GetValue(settings))?.Invoke();
        }

        [Fact]
        public void 새로_복사한_것이_앞에_오고_오래된_것부터_빠진다()
        {
            foreach (var text in new[] { "가", "나", "다", "라" }) Copy(text);
            Assert.Equal(new[] { "라", "다", "나" }, Texts);
            Assert.Equal(1, pouch.Fullness);
            Assert.Equal(4, changes);
            Assert.Equal(4, pouch.TakeNewCount());
            Assert.Equal(0, pouch.TakeNewCount());
        }

        [Fact]
        public void 같은_것을_다시_복사하면_늘지_않고_앞으로_온다()
        {
            Copy("가");
            Copy("나");
            var first = pouch.Items[1];
            Copy("가");
            Assert.Equal(new[] { "가", "나" }, Texts);
            Assert.Same(first, pouch.Items[0]);
            Assert.Equal(3, pouch.TakeNewCount());
        }

        [Fact]
        public void 한_번_복사에_알림이_여러_번_와도_한_번만_센다()
        {
            Copy("가");
            now += TimeSpan.FromMilliseconds(300);
            door.Copy("가");
            Assert.Single(pouch.Items);
            Assert.Equal(1, pouch.TakeNewCount());
            Assert.Equal(1, changes);
        }

        [Fact]
        public void 지운_직후_늦은_알림이_와도_되살아나지_않는다()
        {
            Copy("가");
            pouch.Clear();
            door.Copy("가");
            Assert.Empty(pouch.Items);
        }

        [Fact]
        public void 모으기를_끄면_무시하지만_있던_것은_남는다()
        {
            Copy("가");
            settings.Collect = false;
            ApplySettings();
            Assert.False(door.Listening);
            Copy("나");
            Assert.Equal(new[] { "가" }, Texts);
            Assert.Equal(1, pouch.TakeNewCount());
            settings.Collect = true;
            ApplySettings();
            Assert.True(door.Listening);
        }

        [Fact]
        public void 한도를_줄이면_바로_덜어_낸다()
        {
            foreach (var text in new[] { "가", "나", "다" }) Copy(text);
            settings.PouchLimit = 2;
            ApplySettings();
            Assert.Equal(new[] { "다", "나" }, Texts);
            Assert.Equal(4, changes);
            settings.PouchLimit = 4;
            ApplySettings();
            Assert.Equal(0.5, pouch.Fullness);
            Assert.Equal(5, changes);
        }

        [Fact]
        public void 꺼낸_것은_새_복사로_세지_않는다()
        {
            Copy("가");
            Copy("나");
            pouch.TakeNewCount();
            var item = pouch.Items[1];
            now += TimeSpan.FromSeconds(5);
            Assert.True(pouch.Take(item));
            Assert.Same(item, door.LastPut);
            door.Copy("가");
            Assert.Equal(0, pouch.TakeNewCount());
            Assert.Equal(new[] { "나", "가" }, Texts);
        }

        [Fact]
        public void 클립보드에_못_올리면_실패를_알린다()
        {
            Copy("가");
            door.PutWorks = false;
            Assert.False(pouch.Take(pouch.Items[0]));
            Assert.Single(pouch.Items);
        }

        [Fact]
        public void 목록을_훑으면서_지워도_된다()
        {
            foreach (var text in new[] { "가", "나", "다" }) Copy(text);
            foreach (var item in pouch.Items) pouch.Remove(item);
            Assert.Empty(pouch.Items);
            Assert.Equal(0, pouch.Fullness);
            Assert.Equal(6, changes);
            pouch.Clear();
            pouch.Remove(new PouchItem());
            Assert.Equal(6, changes);
        }

        [Fact]
        public void 닫은_뒤에는_아무것도_받지_않는다()
        {
            pouch.Dispose();
            Copy("가");
            Assert.True(door.Disposed);
            Assert.Empty(pouch.Items);
            Assert.False(pouch.Take(new PouchItem()));
        }

        [Fact]
        public void 전체_용량을_넘으면_오래된_것이_빠지지만_새것은_남는다()
        {
            var shelf = new PouchShelf(10, 100);
            shelf.Add(Sized("a", 60), TimeSpan.FromSeconds(10));
            shelf.Add(Sized("b", 60), TimeSpan.FromSeconds(20));
            Assert.Equal("b", Assert.Single(shelf.Items).Text);
            Assert.False(shelf.Add(Sized("c", 101), TimeSpan.FromSeconds(30)));
            Assert.Equal("b", Assert.Single(shelf.Items).Text);
        }

        [Fact]
        public void 규칙이_허락하는_가장_큰_하나는_담을_수_있다()
        {
            Assert.True(CopyRules.MaxItemBytes <= PouchShelf.MaxTotalBytes);
        }

        [Fact]
        public void UI가_멈춘_동안_쌓이는_복사는_개수와_크기로_막는다()
        {
            var pending = new PendingCopies(100);
            bool Offer(string text, long cost) => pending.Offer(new PendingCopy { Entry = Sized(text, cost) });
            string[] Waiting() => pending.TakeAll().Select(c => c.Entry.Item.Text).ToArray();

            Assert.True(Offer("a", 40));
            Assert.False(Offer("b", 40));
            Assert.False(Offer("c", 40));
            Assert.False(Offer("너무 큼", 101));
            Assert.Equal(new[] { "b", "c" }, Waiting());

            Assert.True(Offer("0", 1));
            for (var i = 1; i < 50; i++) Offer(i.ToString(), 1);
            var left = Waiting();
            Assert.Equal(PendingCopies.MaxCount, left.Length);
            Assert.Equal("49", left.Last());
            Assert.Empty(Waiting());
        }

        [Fact]
        public void UI가_멈춘_동안의_복사도_온_순서와_시각대로_센다()
        {
            OnOtherThread(() =>
            {
                Copy("가");
                Copy("나");
                Copy("나");
                door.Copy("나");
            });
            Assert.Empty(pouch.Items);
            Pump();
            Assert.Equal(new[] { "나", "가" }, Texts);
            Assert.Equal(3, pouch.TakeNewCount());
        }

        [Fact]
        public async Task 꺼내기를_기다리는_동안_UI는_멈추지_않는다()
        {
            Copy("가");
            pouch.TakeNewCount();
            door.Slow = new TaskCompletionSource<bool>();
            now += TimeSpan.FromSeconds(5);
            Task<bool>? taking = null;
            var ui = Dispatcher.CurrentDispatcher;
            ui.Invoke(() => { taking = pouch.TakeAsync(pouch.Items[0]); });
            Assert.False(taking!.IsCompleted);

            // 답은 다른 스레드에서 오지만 나머지 일은 UI 스레드에서 이어진다.
            OnOtherThread(() => door.Slow.SetResult(true));
            Pump();
            Assert.True(taking.IsCompleted);
            Assert.True(await taking);
            door.Copy("가");
            Assert.Equal(0, pouch.TakeNewCount());
        }

        [Fact]
        public async Task 기다려서_꺼내도_실패와_닫힘을_알린다()
        {
            var item = new PouchItem { Text = "가" };
            Assert.True(await pouch.TakeAsync(item));
            door.PutWorks = false;
            Assert.False(await pouch.TakeAsync(item));
            door.PutWorks = true;
            pouch.Dispose();
            Assert.False(await pouch.TakeAsync(item));
        }

        [Theory]
        [InlineData("지우기")]
        [InlineData("빼기")]
        [InlineData("껐다 켜기")]
        public void 읽는_중이던_복사는_그만두게_한_뒤에_나타나지_않는다(string how)
        {
            Copy("가");
            var arrive = door.Begin("읽는 중");
            Stop(how);
            arrive();
            Assert.DoesNotContain("읽는 중", Texts);
            now += TimeSpan.FromSeconds(5);
            var next = door.Begin("다음");
            next();
            Assert.Equal("다음", Texts[0]);
        }

        [Theory]
        [InlineData("지우기", false)]
        [InlineData("빼기", false)]
        [InlineData("껐다 켜기", true)]
        public void 먼저_도착한_복사는_평소대로_다룬다(string how, bool stays)
        {
            door.Begin("가")();
            Stop(how);
            Assert.Equal(stays, Texts.Contains("가"));
        }

        [Fact]
        public void UI로_넘어오는_중이던_복사도_지운_뒤에는_나타나지_않는다()
        {
            var arrive = door.Begin("가");
            OnOtherThread(arrive);
            pouch.Clear();
            Pump();
            Assert.Empty(pouch.Items);

            OnOtherThread(door.Begin("나"));
            Pump();
            Assert.Equal(new[] { "나" }, Texts);
            pouch.Clear();
            Assert.Empty(pouch.Items);
        }

        [Fact]
        public void 꺼져_있는_동안의_복사는_켠_뒤에_도착해도_받지_않는다()
        {
            settings.Collect = false;
            ApplySettings();
            var arrive = door.Begin("가");
            settings.Collect = true;
            ApplySettings();
            arrive();
            Assert.Empty(pouch.Items);
        }

        [Fact]
        public void 다른_설정만_바뀌면_읽는_중이던_복사를_받는다()
        {
            var arrive = door.Begin("가");
            settings.PouchLimit = 5;
            ApplySettings();
            arrive();
            Assert.Single(pouch.Items);
        }

        [Fact]
        public void 번호가_끝을_지나_0으로_돌아가도_이어진다()
        {
            door.Stamp = uint.MaxValue;
            pouch.Clear();
            door.Copy("가");
            Assert.Equal(0u, door.Stamp);
            Assert.Single(pouch.Items);
        }

        [Fact]
        public void 다른_기기로_보내지_말라는_표시를_꺼낼_때_돌려준다()
        {
            Copy("가");
            pouch.Take(pouch.Items[0]);
            Assert.False(door.LastLocalOnly);

            now += TimeSpan.FromSeconds(5);
            door.Copy(LocalOnly("나"));
            Copy("나");
            var item = pouch.Items[0];
            pouch.Take(item);
            Assert.True(door.LastLocalOnly);

            door.LastLocalOnly = false;
            pouch.Remove(item);
            pouch.Take(item);
            Assert.True(door.LastLocalOnly);
        }

        [Fact]
        public void 제한_표시가_뒤늦게_붙어도_챙긴다()
        {
            Copy("가");
            door.Copy(LocalOnly("가"));
            pouch.Take(pouch.Items[0]);
            Assert.True(door.LastLocalOnly);
        }

        void Stop(string how)
        {
            switch (how)
            {
                case "지우기":
                    pouch.Clear();
                    break;
                case "빼기":
                    pouch.Remove(pouch.Items[0]);
                    break;
                default:
                    settings.Collect = false;
                    ApplySettings();
                    settings.Collect = true;
                    ApplySettings();
                    break;
            }
        }

        static PouchEntry LocalOnly(string text)
        {
            var entry = CopyRules.FromText(text, DateTime.Now)!;
            entry.LocalOnly = true;
            return entry;
        }

        static void OnOtherThread(Action action)
        {
            var thread = new Thread(() => action());
            thread.Start();
            thread.Join();
        }

        static void Pump()
        {
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);
        }

        static PouchEntry Sized(string text, long cost)
        {
            return new PouchEntry(new PouchItem { Text = text }, text, cost);
        }
    }

    public class SenseCopyRulesTests
    {
        static bool MayKeep(string? format, byte[]? value = null)
        {
            return CopyRules.MayKeep(name => name == format, _ => value);
        }

        [Fact]
        public void 비밀_표시가_없으면_담는다()
        {
            Assert.True(MayKeep(null));
            Assert.True(MayKeep("CanUploadToCloudClipboard", new byte[4]));
            Assert.True(MayKeep(CopyRules.HistoryFormat, new byte[] { 1, 0, 0, 0 }));
        }

        [Fact]
        public void 비밀번호_관리자의_복사는_담지_않는다()
        {
            Assert.False(MayKeep("ExcludeClipboardContentFromMonitorProcessing"));
            Assert.False(MayKeep("Clipboard Viewer Ignore"));
            Assert.False(MayKeep("CanIncludeInClipboardHistory", new byte[4]));
            Assert.False(MayKeep("CanIncludeInClipboardHistory", null));
        }

        [Fact]
        public void 다른_기기로_보내지_말라는_표시를_알아본다()
        {
            bool LocalOnly(string? format, byte[]? value) => CopyRules.IsLocalOnly(name => name == format, _ => value);
            Assert.True(LocalOnly("CanUploadToCloudClipboard", new byte[4]));
            Assert.True(LocalOnly("CanUploadToCloudClipboard", null));
            Assert.False(LocalOnly("CanUploadToCloudClipboard", new byte[] { 1, 0, 0, 0 }));
            Assert.False(LocalOnly(null, null));
        }

        [Fact]
        public void 빈_글과_너무_긴_글은_담지_않는다()
        {
            Assert.Null(CopyRules.FromText("", DateTime.Now));
            Assert.NotNull(CopyRules.FromText(new string('a', CopyRules.MaxTextLength), DateTime.Now));
            Assert.Null(CopyRules.FromText(new string('a', CopyRules.MaxTextLength + 1), DateTime.Now));
        }

        [Fact]
        public void 글도_파일도_대소문자를_가린다()
        {
            Assert.False(CopyRules.FromText("a", DateTime.Now)!.SameAs(CopyRules.FromText("A", DateTime.Now)!));
            Assert.True(Files(@"C:\a.txt").SameAs(Files(@"C:\a.txt")));
            Assert.False(Files(@"C:\a.txt").SameAs(Files(@"C:\A.txt")));
            Assert.False(Files(@"C:\a", @"C:\b").SameAs(Files(@"C:\a")));
            Assert.False(Files("같음").SameAs(CopyRules.FromText("같음", DateTime.Now)!));
        }

        static PouchEntry Files(params string[] files)
        {
            return CopyRules.FromFiles(files, DateTime.Now)!;
        }

        [Fact]
        public void 파일이_너무_많으면_담지_않는다()
        {
            Assert.Null(CopyRules.FromFiles(new string[0], DateTime.Now));
            Assert.Null(CopyRules.FromFiles(Enumerable.Repeat("x", CopyRules.MaxFiles + 1).ToList(), DateTime.Now));
            // 개수는 적어도 경로가 모두 길면 메모리를 많이 먹는다.
            var longPath = new string('x', 30000);
            Assert.NotNull(CopyRules.FromFiles(Enumerable.Repeat(longPath, 60).ToList(), DateTime.Now));
            Assert.Null(CopyRules.FromFiles(Enumerable.Repeat(longPath, 70).ToList(), DateTime.Now));
        }

        [Fact]
        public void 그림은_픽셀_수로_막는다()
        {
            Assert.True(CopyRules.ImageFits(7680, 2160));
            Assert.False(CopyRules.ImageFits(20000, 20000));
            Assert.False(CopyRules.ImageFits(0, 10));
            Assert.False(CopyRules.ImageFits(uint.MaxValue, uint.MaxValue));
        }

        [Fact]
        public void 글은_널_글자에서_끊는다()
        {
            Assert.Equal("안녕", ClipboardDoor.UntilNull(System.Text.Encoding.Unicode.GetBytes("안녕\0쓰레기")));
            Assert.Equal("안녕", ClipboardDoor.UntilNull(System.Text.Encoding.Unicode.GetBytes("안녕")));
        }

        [Fact]
        public void 파일_목록은_Windows가_읽는_모양이다()
        {
            var bytes = DropFiles.Write(new[] { @"C:\가", @"C:\나" });
            Assert.Equal(20, BitConverter.ToInt32(bytes, 0));
            Assert.Equal(1, BitConverter.ToInt32(bytes, 16));
            Assert.Equal("C:\\가\0C:\\나\0\0", System.Text.Encoding.Unicode.GetString(bytes, 20, bytes.Length - 20));
        }
    }
}
