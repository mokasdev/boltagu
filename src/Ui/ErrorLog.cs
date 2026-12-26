using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using System.Text;
using System.Threading.Tasks;

namespace Boltagu.Ui
{
    /// 예상하지 못한 오류를 뒤에서 파일에 적는다.
    internal static class ErrorLog
    {
        const long Largest = 256 * 1024;
        static readonly HashSet<string> written = new HashSet<string>();

        public static string FilePath => Path.Combine(Settings.Folder, "errors.txt");

        /// 적었거나 이미 맡아 둔 오류면 true, 적지 못했으면 false.
        public static Task<bool> Write(Exception error)
        {
            var body = Describe(error);
            lock (written)
            {
                // 매 프레임 되풀이되는 오류로 디스크를 채우지 않는다.
                if (!written.Add(body)) return Task.FromResult(true);
            }
            var at = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            return DiskQueue.Shared.Run(() => Append(at + Environment.NewLine + body + Environment.NewLine));
        }

        static bool Append(string entry)
        {
            try
            {
                Directory.CreateDirectory(Settings.Folder);
                var file = new FileInfo(FilePath);
                if (file.Exists && file.Length > Largest) file.Delete();
                File.AppendAllText(FilePath, entry);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is SecurityException)
            {
                return false;
            }
        }

        /// 오류 메시지에는 복사한 내용이 섞일 수 있어서 종류와 난 자리만 적는다.
        public static string Describe(Exception error)
        {
            var text = new StringBuilder();
            for (var e = error; e != null; e = e.InnerException)
            {
                text.Append(e.GetType().FullName).Append(" 0x").AppendLine(e.HResult.ToString("X8"));
                text.AppendLine(e.StackTrace);
            }
            return text.ToString();
        }
    }
}
