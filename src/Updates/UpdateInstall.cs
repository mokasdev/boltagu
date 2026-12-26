using System;
using System.Diagnostics;
using System.IO;
using Boltagu.Ui;

namespace Boltagu.Updates
{
    /// 서명을 확인한 설치 파일을 Windows Installer에 넘긴다. 파일 교체와 설치 실패 복구는 Windows가 맡는다.
    internal static class UpdateInstall
    {
        static readonly string Installed = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Boltagu", "Boltagu.exe");

        /// 설치 파일로 깐 앱만 스스로 업데이트한다. 다른 곳의 실행 파일이면 두 벌이 생긴다.
        internal static bool Managed => string.Equals(SignIn.ExePath, Installed, StringComparison.OrdinalIgnoreCase);

        static bool requested;

        /// 켤 때 부른다. 받아 둔 새 버전이 있으면 true이고, 창을 만들지 말고 끝내야 한다.
        internal static bool OnLaunch(bool auto)
        {
            try
            {
                var failed = File.Exists(UpdateFeed.Failed) ? File.ReadAllText(UpdateFeed.Failed) : null;
                if (failed != null && Version.TryParse(failed, out var old) && old <= UpdateFeed.Current)
                {
                    File.Delete(UpdateFeed.Failed);
                    foreach (var file in Directory.GetFiles(Settings.Folder, "Boltagu-Windows-*.msi")) File.Delete(file);
                }
                if (!auto || !Managed || !File.Exists(UpdateFeed.Cache)) return false;
                // 한 번 설치에 실패한 버전은 켤 때마다 되풀이하지 않는다.
                return UpdateFeed.ReadPending(out _).ToString() != failed && (requested = true);
            }
            catch (InvalidDataException) { File.Delete(UpdateFeed.Cache); }
            catch (Exception e) { _ = ErrorLog.Write(e); }
            return false;
        }

        internal static bool Request()
        {
            try
            {
                if (!Managed) return false;
                UpdateFeed.ReadPending(out _);
                return requested = true;
            }
            catch (Exception e) { _ = ErrorLog.Write(e); return false; }
        }

        /// 앱이 모두 정리된 뒤에 부른다.
        internal static void Install(bool quiet)
        {
            if (!requested) return;
            try
            {
                var version = UpdateFeed.ReadPending(out var msi);
                var file = Path.Combine(Settings.Folder, $"Boltagu-Windows-{version}.msi");
                File.WriteAllBytes(file, msi);
                File.WriteAllText(UpdateFeed.Failed, version.ToString());
                DiskQueue.Shared.Wait(TimeSpan.FromSeconds(10));
                using (Process.Start(Command(file, SignIn.ExePath, quiet))) { }
            }
            catch (Exception e) { _ = ErrorLog.Write(e); }
        }

        /// 설치가 실패하면 Windows가 이전 버전을 되돌리므로, 결과와 상관없이 앱을 다시 켠다.
        internal static ProcessStartInfo Command(string msi, string app, bool quiet)
        {
            var system = Environment.SystemDirectory;
            var again = $"start \"\" \"{app}\"" + (quiet ? " " + SignIn.Quiet : "");
            return new ProcessStartInfo(Path.Combine(system, "cmd.exe"),
                $"/d /s /c \"\"{Path.Combine(system, "msiexec.exe")}\" /i \"{msi}\" /passive /norestart & {again}\"")
                { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = system };
        }
    }
}
