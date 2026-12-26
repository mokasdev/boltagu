using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Boltagu.Sense
{
    /// 복사된 것을 담아도 되는지, 너무 크지는 않은지 정한다.
    static class CopyRules
    {
        public const string ExcludeFormat = "ExcludeClipboardContentFromMonitorProcessing";
        public const string ViewerIgnoreFormat = "Clipboard Viewer Ignore";
        public const string HistoryFormat = "CanIncludeInClipboardHistory";
        public const string CloudFormat = "CanUploadToCloudClipboard";

        public const int MaxTextLength = 1000000;
        public const int MaxFiles = 10000;
        public const int MaxPixels = 20000000;
        public const int MaxPngBytes = 40 * 1024 * 1024;
        /// 파일 목록 하나의 경로 길이를 모두 더한 값.
        public const int MaxFileChars = 2000000;
        /// 하나가 가장 클 때. 가장 큰 그림과 그 PNG 원본이다.
        public const long MaxItemBytes = MaxPixels * 4L + MaxPngBytes;
        /// .NET 문자열 하나에 글자 말고 더 드는 바이트.
        const long StringOverhead = 40;

        /// 비밀번호 관리자처럼 남기지 말라고 표시한 복사인지 본다.
        public static bool MayKeep(Func<string, bool> has, Func<string, byte[]?> read)
        {
            if (has(ExcludeFormat)) return false;
            if (has(ViewerIgnoreFormat)) return false;
            return !Forbids(HistoryFormat, has, read);
        }

        /// 다른 기기로 보내지 말라고 표시한 복사인지 본다. 담되, 되돌려 놓을 때 이 표시도 함께 올려야 한다.
        public static bool IsLocalOnly(Func<string, bool> has, Func<string, byte[]?> read)
        {
            return Forbids(CloudFormat, has, read);
        }

        static bool Forbids(string format, Func<string, bool> has, Func<string, byte[]?> read)
        {
            if (!has(format)) return false;
            // 표시는 있는데 값을 못 읽으면 막은 것으로 친다.
            var value = read(format);
            return value == null || value.Take(4).All(b => b == 0);
        }

        public static bool ImageFits(long width, long height)
        {
            return width > 0 && height > 0 && width <= MaxPixels && height <= MaxPixels && width * height <= MaxPixels;
        }

        public static PouchEntry? FromText(string text, DateTime at)
        {
            if (text.Length == 0 || text.Length > MaxTextLength) return null;
            var item = new PouchItem { Kind = PouchKind.Text, At = at, Text = text };
            return new PouchEntry(item, Hash(text), text.Length * 2L);
        }

        public static PouchEntry? FromFiles(IReadOnlyList<string> files, DateTime at)
        {
            if (files.Count == 0 || files.Count > MaxFiles || files.Sum(f => (long)f.Length) > MaxFileChars) return null;
            var item = new PouchItem { Kind = PouchKind.Files, At = at, Files = Array.AsReadOnly(files.ToArray()) };
            // 파일 이름에 쓸 수 없는 글자로 이어 붙여야 서로 다른 목록이 같아지지 않는다.
            var joined = string.Join("|", files);
            return new PouchEntry(item, Hash(joined), files.Sum(f => f.Length * 2L + StringOverhead));
        }

        static string Hash(string text)
        {
            using (var sha = new SHA256Cng())
            {
                return Convert.ToBase64String(sha.ComputeHash(Encoding.Unicode.GetBytes(text)));
            }
        }
    }
}
