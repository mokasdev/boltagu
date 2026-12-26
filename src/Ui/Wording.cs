using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Boltagu.Ui
{
    /// 볼주머니에 든 것을 짧은 우리말로 옮긴다. 무엇이 복사될지 모르므로 어떤 글자가 와도 멈추거나 실패하지 않아야 한다.
    internal static class Wording
    {
        /// 두 줄에 들어갈 만큼보다 조금 넉넉하다. 나머지는 화면이 말줄임표로 자른다.
        public const int TextLimit = 160;
        const int NameLimit = 30, NameHead = 19, NameTail = 10;
        /// 빈칸만 끝없이 이어지는 글을 끝까지 훑지 않는다.
        const int LongestLook = 20000;
        /// 글자 하나에 조합 기호가 이보다 많이 붙었으면 그 사이를 잘라도 된다고 본다.
        const int LongestMark = 32;
        const char Ellipsis = '…', Broken = '\uFFFD';

        public static string Ago(DateTime at, DateTime now)
        {
            var passed = now.ToUniversalTime() - at.ToUniversalTime();
            if (passed.TotalMinutes < 1) return "방금";
            if (passed.TotalHours < 1) return (int)passed.TotalMinutes + "분 전";
            if (passed.TotalDays < 1) return (int)passed.TotalHours + "시간 전";
            return (int)passed.TotalDays + "일 전";
        }

        /// 줄바꿈과 잇단 공백을 한 칸으로 줄이고, 길면 자른다.
        public static string Tidy(string text, int limit = TextLimit)
        {
            var result = new StringBuilder();
            var gap = false;
            var i = 0;
            // 글자 하나가 여러 칸을 쓸 수 있어 여유를 두고 모은 뒤에 자른다.
            while (i < text.Length && i < LongestLook && result.Length <= limit + LongestMark)
            {
                var c = text[i];
                var paired = i + 1 < text.Length && char.IsSurrogatePair(c, text[i + 1]);
                i += paired ? 2 : 1;
                if (char.IsWhiteSpace(c) || char.IsControl(c))
                {
                    gap = result.Length > 0;
                    continue;
                }
                // 너비가 없는 글자만 든 복사는 빈칸처럼 보인다.
                if (c == '\u200B' || c == '\uFEFF') continue;
                if (gap) result.Append(' ');
                gap = false;
                if (paired) result.Append(c).Append(text[i - 1]);
                else result.Append(char.IsSurrogate(c) ? Broken : c);
            }
            if (result.Length > limit) return Cut(result.ToString(), limit);
            return i < text.Length ? result.ToString() + Ellipsis : result.ToString();
        }

        static string Cut(string text, int limit) => text.Substring(0, Seam(text, limit - 1)).TrimEnd() + Ellipsis;

        /// at이나 그 바로 앞에서 이모지나 조합 글자를 가르지 않고 자를 수 있는 자리.
        static int Seam(string text, int at)
        {
            for (var i = at; i > 0 && i > at - LongestMark; i--)
            {
                if (!Splits(text, i) && !IsMark(text, i)) return i;
            }
            return Splits(text, at) ? at - 1 : at;
        }

        static bool Splits(string text, int at) => at > 0 && char.IsSurrogatePair(text[at - 1], text[at]);

        static bool IsMark(string text, int at)
        {
            var kind = CharUnicodeInfo.GetUnicodeCategory(text, at);
            return kind == UnicodeCategory.NonSpacingMark
                || kind == UnicodeCategory.SpacingCombiningMark
                || kind == UnicodeCategory.EnclosingMark;
        }

        public static string FileName(string path)
        {
            var trimmed = path.TrimEnd('\\', '/');
            var name = trimmed.Substring(trimmed.LastIndexOfAny(new[] { '\\', '/' }) + 1);
            return name.Length == 0 || name.EndsWith(":", StringComparison.Ordinal) ? path : name;
        }

        /// 긴 이름은 가운데를 줄여서 확장자가 보이게 한다.
        static string ShortName(string path)
        {
            var name = FileName(path);
            if (name.Length > NameLimit)
            {
                var head = Seam(name, NameHead);
                var tail = Math.Max(head, Seam(name, name.Length - NameTail));
                name = name.Substring(0, head) + Ellipsis + name.Substring(tail);
            }
            name = Tidy(name);
            return name.Length == 0 ? "이름 없는 파일" : name;
        }

        /// 여러 파일의 이름을 한 줄에 하나씩.
        public static string FileList(IReadOnlyList<string> files, int most = 12)
        {
            var names = string.Join("\n", files.Take(most).Select(f => Tidy(FileName(f))));
            return files.Count > most ? names + "\n외 " + (files.Count - most) + "개" : names;
        }

        public static string Files(IReadOnlyList<string> files)
        {
            if (files.Count == 0) return "파일";
            var names = string.Join(", ", files.Take(2).Select(ShortName));
            return files.Count > 2 ? names + " 외 " + (files.Count - 2) + "개" : names;
        }

        public static string Title(PouchItem item)
        {
            switch (item.Kind)
            {
                case PouchKind.Image:
                    return "그림";
                case PouchKind.Files:
                    return Files(item.Files);
                default:
                    var text = Tidy(item.Text);
                    return text.Length == 0 ? "빈칸만 있는 글" : text;
            }
        }

        public static string Detail(PouchItem item, DateTime now)
        {
            var ago = Ago(item.At, now);
            if (item.Kind == PouchKind.Files) return "파일 " + item.Files.Count + "개 · " + ago;
            if (item.Kind == PouchKind.Image && item.Image != null)
            {
                return item.Image.PixelWidth + "×" + item.Image.PixelHeight + " · " + ago;
            }
            return ago;
        }

        /// 화면 낭독기가 읽는 이름.
        public static string Spoken(PouchItem item, DateTime now)
        {
            var kind = item.Kind == PouchKind.Text ? "글, " : "";
            return kind + Title(item) + ", " + Detail(item, now).Replace(" · ", ", ");
        }
    }
}
