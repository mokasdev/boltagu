using System;
using System.Linq;
using System.Text;
using Boltagu.Sense;
using Xunit;

namespace Boltagu.Tests
{
    public class SenseCopyWaitTests
    {
        readonly CopyWait wait = new CopyWait();

        [Fact]
        public void 오래_잠겨_있어도_같은_내용이면_결국_읽는다()
        {
            Assert.Equal(CopyWait.SettleMs, wait.Changed(7));
            var waited = 0u;
            for (var i = 0; i < 100; i++)
            {
                var next = wait.Blocked();
                Assert.InRange(next, 1u, CopyWait.SlowRetryMs);
                waited += next;
            }
            Assert.True(waited > 30000);
            Assert.Equal(CopyWait.SlowRetryMs, wait.Blocked());
            Assert.True(wait.StillThere(7));
        }

        [Fact]
        public void 잠긴_사이_내용이_바뀌면_새_내용을_처음부터_기다린다()
        {
            wait.Changed(7);
            for (var i = 0; i < 50; i++) wait.Blocked();
            Assert.False(wait.StillThere(9));
            Assert.Equal(CopyWait.RetryMs, wait.Blocked());
            Assert.True(wait.StillThere(9));
        }
    }

    public class SenseDropFilesTests
    {
        [Fact]
        public void 쓴_목록을_그대로_읽는다()
        {
            var files = new[] { @"C:\가 나.txt", @"\\server\b" };
            Assert.Equal(files, DropFiles.Read(DropFiles.Write(files)));
        }

        [Fact]
        public void 옛_방식의_한_바이트_이름도_읽는다()
        {
            var names = Encoding.ASCII.GetBytes("C:\\a\0C:\\b\0\0junk");
            var bytes = new byte[20 + names.Length];
            bytes[0] = 20;
            names.CopyTo(bytes, 20);
            Assert.Equal(new[] { @"C:\a", @"C:\b" }, DropFiles.Read(bytes));
        }

        [Fact]
        public void 망가지거나_너무_많은_목록은_비어_있다()
        {
            Assert.Empty(DropFiles.Read(new byte[5]));
            Assert.Empty(DropFiles.Read(new byte[40]));
            var outside = DropFiles.Write(new[] { "a" });
            outside[1] = 0x7F;
            Assert.Empty(DropFiles.Read(outside));
            Assert.Empty(DropFiles.Read(DropFiles.Write(Enumerable.Repeat("a", CopyRules.MaxFiles + 1).ToArray())));
        }

        [Fact]
        public void 규칙이_허락하는_목록은_읽기_한도_안에_든다()
        {
            var files = Enumerable.Repeat(new string('x', CopyRules.MaxFileChars / CopyRules.MaxFiles), CopyRules.MaxFiles).ToArray();
            Assert.NotNull(CopyRules.FromFiles(files, DateTime.Now));
            Assert.InRange(DropFiles.Write(files).Length, 0, DropFiles.MaxBytes);
        }
    }
}
