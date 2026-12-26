using System;
using System.IO;
using System.Linq;
using Boltagu.Ui;
using Xunit;

namespace Boltagu.Tests
{
    public class UiWordingTests
    {
        static readonly DateTime Now = new DateTime(2026, 5, 4, 12, 0, 0, DateTimeKind.Local);

        [Theory]
        [InlineData(0, "방금")]
        [InlineData(59, "방금")]
        [InlineData(60, "1분 전")]
        [InlineData(3 * 60 + 40, "3분 전")]
        [InlineData(59 * 60 + 59, "59분 전")]
        [InlineData(3600, "1시간 전")]
        [InlineData(86399, "23시간 전")]
        [InlineData(86400, "1일 전")]
        [InlineData(5 * 86400, "5일 전")]
        public void 지난_시간을_짧게_말한다(int seconds, string expected)
        {
            Assert.Equal(expected, Wording.Ago(Now.AddSeconds(-seconds), Now));
        }

        [Fact]
        public void 시계가_뒤로_가도_방금이라고_한다()
        {
            Assert.Equal("방금", Wording.Ago(Now.AddHours(2), Now));
        }

        [Fact]
        public void 세계시로_적힌_때도_알맞게_센다()
        {
            Assert.Equal("5분 전", Wording.Ago(Now.ToUniversalTime().AddMinutes(-5), Now));
        }

        [Theory]
        [InlineData("  안녕\r\n\r\n\t하세요  ", "안녕 하세요")]
        [InlineData("한 줄", "한 줄")]
        [InlineData("\u200B\uFEFF \n", "")]
        [InlineData("앞\0뒤", "앞 뒤")]
        public void 공백을_한_칸으로_줄인다(string text, string expected)
        {
            Assert.Equal(expected, Wording.Tidy(text));
        }

        [Fact]
        public void 긴_글은_말줄임표까지_정한_길이에_맞춘다()
        {
            var text = Wording.Tidy(new string('가', 5000), 20);
            Assert.Equal(new string('가', 19) + "…", text);
            Assert.Equal(new string('가', 20), Wording.Tidy(new string('가', 20), 20));
        }

        [Fact]
        public void 이모지를_반으로_자르지_않는다()
        {
            var text = Wording.Tidy("가나다" + string.Concat(Enumerable.Repeat("🐹", 10)), 7);
            Assert.Equal("가나다🐹…", text);
        }

        [Fact]
        public void 빈칸만_복사했으면_그렇게_말한다()
        {
            Assert.Equal("빈칸만 있는 글", Wording.Title(new PouchItem { Text = " \r\n " }));
        }

        [Fact]
        public void 파일은_둘까지_이름을_말하고_나머지는_센다()
        {
            Assert.Equal("보고서.pdf", Wording.Files(new[] { @"C:\문서\보고서.pdf" }));
            Assert.Equal("a.txt, b.txt", Wording.Files(new[] { @"C:\a.txt", @"C:\b.txt" }));
            Assert.Equal("a.txt, b.txt 외 3개", Wording.Files(new[] { @"C:\a.txt", @"C:\b.txt", "c", "d", "e" }));
        }

        [Theory]
        [InlineData(@"C:\사진\", "사진")]
        [InlineData(@"C:\", @"C:\")]
        [InlineData(@"\\서버\공유\파일.txt", "파일.txt")]
        [InlineData("이름<만>.txt", "이름<만>.txt")]
        public void 경로에서_이름만_남긴다(string path, string expected)
        {
            Assert.Equal(expected, Wording.FileName(path));
        }

        [Fact]
        public void 긴_파일_이름은_확장자를_남긴다()
        {
            var name = Wording.Files(new[] { @"C:\" + new string('나', 80) + ".hwpx" });
            Assert.EndsWith(".hwpx", name);
            Assert.Contains("…", name);
            Assert.True(name.Length <= 30);
        }

        [Fact]
        public void 파일_수와_시간을_함께_말한다()
        {
            var item = new PouchItem { Kind = PouchKind.Files, Files = new[] { "a", "b", "c" }, At = Now.AddMinutes(-3) };
            Assert.Equal("파일 3개 · 3분 전", Wording.Detail(item, Now));
            Assert.Equal("a, b 외 1개, 파일 3개, 3분 전", Wording.Spoken(item, Now));
        }

        [Fact]
        public void 시작_명령은_경로를_따옴표로_감싼다()
        {
            var exe = @"C:\내 프로그램\Boltagu.exe";
            Assert.Equal("\"C:\\내 프로그램\\Boltagu.exe\" --background", SignIn.Command(exe));
            Assert.True(SignIn.IsOurs(SignIn.Command(exe).ToUpperInvariant(), exe));
        }

        [Fact]
        public void 다른_자리의_값이면_꺼진_것으로_본다()
        {
            var exe = @"C:\새 자리\Boltagu.exe";
            Assert.False(SignIn.IsOurs(null, exe));
            Assert.False(SignIn.IsOurs(exe, exe));
            Assert.False(SignIn.IsOurs(SignIn.Command(@"C:\옛 자리\Boltagu.exe"), exe));
        }

        [Fact]
        public void 작업_관리자에서_끈_것을_알아본다()
        {
            Assert.True(SignIn.IsBlocked(new byte[] { 3, 0, 0, 0 }));
            Assert.False(SignIn.IsBlocked(new byte[] { 2, 0, 0, 0 }));
            Assert.False(SignIn.IsBlocked(null));
        }

        [Fact]
        public void 오류_기록에_메시지를_적지_않는다()
        {
            var text = ErrorLog.Describe(new InvalidOperationException("비밀 글", new IOException("다른 비밀")));
            Assert.DoesNotContain("비밀", text);
            Assert.Contains("InvalidOperationException", text);
            Assert.Contains("IOException", text);
        }
    }
}
