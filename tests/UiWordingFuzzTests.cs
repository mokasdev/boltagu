using System;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Boltagu.Ui;
using Xunit;

namespace Boltagu.Tests
{
    public class UiWordingFuzzTests
    {
        const int Huge = 20000000;

        static readonly string[] Pieces =
        {
            "\u0301", "\u0E31", "\u20DD", "\uFE0F", "\u200D", "\uD83D", "\uDC39", "🐹", "👨‍👩‍👧", "𝟘", "\U000E0101",
            "\0", "\u0007", "\u001B", "\r\n", "\t", " ", "\u3000", "\u2028", "\u200B", "\uFEFF", "\uFFFF", "\u202E",
            "\\", "/", ":", ".", "..", ".hwpx", "가", "각", "a", "0", "…", "\u1100\u1161\u11A8",
        };

        static string Random(Random dice)
        {
            var text = new StringBuilder();
            var count = dice.Next(5) == 0 ? dice.Next(400) : dice.Next(45);
            // 한 조각만 길게 이어지는 경우가 자를 자리를 찾기 가장 어렵다.
            var same = dice.Next(3) == 0 ? Pieces[dice.Next(Pieces.Length)] : null;
            for (var i = 0; i < count; i++)
            {
                if (same != null && dice.Next(20) != 0) text.Append(same);
                else if (dice.Next(4) == 0) text.Append((char)dice.Next(0x10000));
                else text.Append(Pieces[dice.Next(Pieces.Length)]);
            }
            return text.ToString();
        }

        static void AssertShowable(string text, int longest)
        {
            Assert.InRange(text.Length, 1, longest);
            for (var i = 0; i < text.Length; i++)
            {
                Assert.False(char.IsControl(text[i]));
                if (!char.IsSurrogate(text[i])) continue;
                Assert.True(i + 1 < text.Length && char.IsSurrogatePair(text[i], text[i + 1]));
                i++;
            }
        }

        static void CheckAll(string[] texts, DateTime at, DateTime now)
        {
            foreach (var text in texts)
            {
                Assert.InRange(Wording.Tidy(text).Length, 0, Wording.TextLimit + 1);
                for (var limit = 1; limit < 12; limit++) Assert.InRange(Wording.Tidy(text, limit).Length, 0, limit + 1);
                Wording.FileName(text);
            }
            var copied = new PouchItem { Kind = PouchKind.Text, Text = texts[0], At = at };
            var files = new PouchItem { Kind = PouchKind.Files, Files = texts, At = at };
            foreach (var item in new[] { copied, files })
            {
                AssertShowable(Wording.Title(item), 200);
                AssertShowable(Wording.Detail(item, now), 60);
                AssertShowable(Wording.Spoken(item, now), 280);
            }
            foreach (var line in Wording.FileList(texts).Split('\n')) Assert.InRange(line.Length, 0, Wording.TextLimit + 1);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void 아무_글자나_섞여도_실패하지_않는다(int seed)
        {
            var dice = new Random(seed);
            for (var round = 0; round < 8000; round++)
            {
                var texts = Enumerable.Range(0, dice.Next(1, 16)).Select(_ => Random(dice)).ToArray();
                var at = new DateTime((long)(dice.NextDouble() * DateTime.MaxValue.Ticks), (DateTimeKind)dice.Next(3));
                var now = new DateTime((long)(dice.NextDouble() * DateTime.MaxValue.Ticks), (DateTimeKind)dice.Next(3));
                try
                {
                    CheckAll(texts, at, now);
                }
                catch (Exception e)
                {
                    var codes = string.Join(" | ", texts.Select(t => string.Join(" ", t.Select(c => ((int)c).ToString("X4")))));
                    throw new InvalidOperationException("seed " + seed + " round " + round + ": " + codes, e);
                }
            }
        }

        [Fact]
        public void 조합_기호로_끝나는_긴_이름도_줄인다()
        {
            var name = Wording.Files(new[] { @"C:\" + new string('가', 25) + new string('\u0301', 200) });
            Assert.StartsWith("가", name, StringComparison.Ordinal);
            Assert.Contains("…", name, StringComparison.Ordinal);
        }

        [Fact]
        public void 파일이_없거나_이름이_비어도_말할_것이_있다()
        {
            Assert.Equal("파일", Wording.Files(new string[0]));
            Assert.Equal("이름 없는 파일", Wording.Files(new[] { "" }));
            Assert.Equal("", Wording.FileList(new string[0]));
        }

        [Fact]
        public void 아주_길어도_금방_끝난다()
        {
            // 짝 없는 서로게이트는 테스트 인자로 넘기면 다른 글자로 바뀌어서 안에서 돌린다.
            foreach (var piece in new[] { "\u0301", " ", "\u200B", "\uD83D", "\0", "\\", ":", "가", "a\u0301", "🐹" })
            {
                var text = new StringBuilder().Insert(0, piece, Huge / piece.Length).ToString();
                var watch = Stopwatch.StartNew();
                CheckAll(new[] { text, text }, DateTime.Now, DateTime.Now);
                Assert.True(watch.Elapsed.TotalSeconds < 3, ((int)piece[0]).ToString("X4") + " " + watch.Elapsed);
            }
        }

        [Fact]
        public void 시간의_양_끝에서도_말한다()
        {
            foreach (var kind in new[] { DateTimeKind.Local, DateTimeKind.Utc, DateTimeKind.Unspecified })
            {
                var first = DateTime.SpecifyKind(DateTime.MinValue, kind);
                var last = DateTime.SpecifyKind(DateTime.MaxValue, kind);
                Assert.EndsWith("일 전", Wording.Ago(first, last));
                Assert.Equal("방금", Wording.Ago(last, first));
            }
        }
    }
}
