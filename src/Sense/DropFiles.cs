using System;
using System.Collections.Generic;
using System.Text;

namespace Boltagu.Sense
{
    /// 파일 목록의 클립보드 형식. DROPFILES 구조체 뒤에 널로 끝나는 이름들이 오고 빈 이름으로 끝난다.
    /// DragQueryFile은 이름마다 처음부터 다시 세므로 목록이 길면 클립보드를 오래 붙잡게 된다. 그래서 직접 읽는다.
    static class DropFiles
    {
        const int Header = 20;
        const int WideFlag = 16;

        public const long MaxBytes = Header + (CopyRules.MaxFileChars + CopyRules.MaxFiles + 1) * 2L;

        public static byte[] Write(IReadOnlyList<string> files)
        {
            var names = Encoding.Unicode.GetBytes(string.Join("\0", files) + "\0\0");
            var bytes = new byte[Header + names.Length];
            bytes[0] = Header;
            bytes[WideFlag] = 1;
            Buffer.BlockCopy(names, 0, bytes, Header, names.Length);
            return bytes;
        }

        /// 모양이 틀렸거나 너무 많으면 빈 목록.
        public static IReadOnlyList<string> Read(byte[] bytes)
        {
            var files = new List<string>();
            if (bytes.Length < Header) return files;
            var start = BitConverter.ToInt32(bytes, 0);
            if (start < Header || start > bytes.Length) return files;
            var wide = BitConverter.ToInt32(bytes, WideFlag) != 0;
            var names = (wide ? Encoding.Unicode : Encoding.Default).GetString(bytes, start, bytes.Length - start);
            for (var at = 0; at < names.Length;)
            {
                var end = names.IndexOf('\0', at);
                if (end < 0) end = names.Length;
                if (end == at) break;
                if (files.Count == CopyRules.MaxFiles) return Array.Empty<string>();
                files.Add(names.Substring(at, end - at));
                at = end + 1;
            }
            return files;
        }
    }
}
