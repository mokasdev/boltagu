using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using Boltagu.Life;
using Boltagu.Sense;
using Boltagu.Ui;
using Boltagu.Updates;

namespace Boltagu
{
    static class Program
    {
        const int AnyProcess = -1;

        static int told;

        [STAThread]
        static int Main(string[] args)
        {
            var quiet = args.Contains(SignIn.Quiet, StringComparer.OrdinalIgnoreCase);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                if (e.ExceptionObject is Exception error) Tell(error, "문제가 생겨서 볼따구를 끝낼게요. 다시 켜 주세요.");
            };

            // 제거할 때 설치 관리자가 부른다. 시작 프로그램에 남긴 항목을 지운다.
            if (args.Contains("--uninstall"))
            {
                if (SignIn.IsOn()) SignIn.Set(false);
                return 0;
            }
            const string instance = @"Local\Boltagu.LOCAL";
            using (var called = new EventWaitHandle(false, EventResetMode.AutoReset, instance + ".Called"))
            using (new Mutex(true, instance, out var first))
            {
                if (!first)
                {
                    if (quiet) return 0;
                    // 앞으로 나설 권리는 방금 켜진 이쪽에 있어서 먼저 켜진 쪽에 넘겨준다.
                    Ui.Native.AllowSetForegroundWindow(AnyProcess);
                    called.Set();
                    return 0;
                }
                Run(called, quiet);
            }
            UpdateInstall.Install(quiet);
            return 0;
        }

        static void Run(EventWaitHandle called, bool quiet)
        {
            var settings = Settings.Load();
            if (UpdateInstall.OnLaunch(settings.AutoUpdate)) return;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.DispatcherUnhandledException += (s, e) =>
            {
                e.Handled = true;
                // 그리는 도중에 난 오류라면 그 자리에서 창을 띄울 수 없다.
                app.Dispatcher.BeginInvoke(new Action(() => Tell(e.Exception, "문제가 생겼어요. 볼따구가 이상하게 움직이면 껐다가 다시 켜 주세요.")));
            };

            var firstTime = !File.Exists(Path.Combine(Settings.Folder, "settings.json"));
            // 처음 켠 사람에게는 인사에서 물어본 뒤에 담는다.
            if (firstTime) settings.Collect = false;
            using (var pouch = new Pouch(settings))
            using (var senses = new WindowsSenses(settings, pouch))
            {
                var pet = new PetWindow(settings, senses, pouch);
                using (var shell = new Shell(app, settings, pet, pouch))
                {
                    var waiting = ThreadPool.RegisterWaitForSingleObject(
                        called,
                        (state, timedOut) => app.Dispatcher.BeginInvoke(new Action(shell.Summon)),
                        null,
                        Timeout.Infinite,
                        false);
                    pet.Show();
                    if (SettingsSaver.WasUnreadable(settings, SettingsSaver.FilePath)) shell.Greet(true);
                    else if (firstTime && !quiet)
                    {
                        shell.Greet();
                        shell.Saver.Save();
                    }
                    app.Run();
                    waiting.Unregister(null);
                }
            }
        }

        static async void Tell(Exception error, string words)
        {
            var written = ErrorLog.Write(error);
            if (Interlocked.Exchange(ref told, 1) != 0) return;
            if (await written) words += "\n\n자세한 내용은 여기에 적어 두었어요. 복사한 내용은 적지 않아요.\n" + ErrorLog.FilePath;
            MessageBox.Show(words, "볼따구", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
