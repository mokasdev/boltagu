using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Boltagu.Art;
using Boltagu.Life;
using Boltagu.Updates;
using System.Threading;

namespace Boltagu.Ui
{
    /// 트레이 아이콘과 창들을 묶는다.
    public sealed class Shell : IDisposable
    {
        readonly Application app;
        readonly Settings settings;
        readonly PetWindow pet;
        readonly IPouch pouch;
        readonly Tray tray;
        internal SettingsSaver Saver { get; }
        PouchWindow? pouchWindow;
        MenuWindow? menu;
        HintWindow? hint;
        SettingsWindow? settingsWindow;
        DateTime pouchClosedAt;
        bool closedByPress;
        CancellationTokenSource? checking;
        Version? pending;
        readonly DispatcherTimer delivery = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        HintWindow? updateHint;

        public Shell(Application app, Settings settings, PetWindow pet, IPouch pouch)
        {
            this.app = app;
            this.settings = settings;
            this.pet = pet;
            this.pouch = pouch;
            Saver = new SettingsSaver(settings);
            Saver.Finished += saved =>
            {
                if (!saved) Hint(HintWindow.NotSaved());
            };

            tray = new Tray(settings.Coat, initial: settings.TrayExpression);
            // 트레이를 누르는 순간 볼주머니가 초점을 잃고 닫힌다. 그때 닫힌 것을 떼면서 다시 열지 않는다.
            tray.Pressing += () => closedByPress = (DateTime.UtcNow - pouchClosedAt).TotalMilliseconds < 300;
            tray.Clicked += TrayClicked;
            tray.MenuAsked += () => OpenMenu(TrayCorner());
            settings.Changed += SettingsChanged;
            pet.Poked += PetPoked;
            pet.Placed += Saver.Save;
            pet.MenuAsked += PetMenuAsked;
            pet.Closed += PetClosed;
            tray.Show();
            delivery.Tick += Notify;
            if (settings.AutoUpdate && UpdateInstall.Managed)
                app.Dispatcher.BeginInvoke(new Action(() => Check(false)));
        }

        bool automatic;
        bool disposed;
        void SettingsChanged()
        {
            tray.Wear(settings.Coat, settings.TrayExpression);
            if (!settings.AutoUpdate && automatic)
            {
                checking?.Cancel();
                delivery.Stop();
                updateHint?.Leave(false);
            }
        }

        async void Check(bool manual)
        {
            if (disposed || checking != null || (!manual && !settings.AutoUpdate)) return;
            automatic = !manual;
            using (var cancel = checking = new CancellationTokenSource())
            {
                try
                {
                    pending = await UpdateFeed.CheckAsync(manual, cancel.Token);
                    if (cancel.IsCancellationRequested) return;
                    if (pending != null)
                    {
                        if (!manual) delivery.Start();
                        else Offer();
                    }
                    else if (manual) Hint(HintWindow.Message("최신 버전이에요", $"볼따구 {UpdateFeed.Current}을 사용하고 있어요."));
                }
                catch (Exception)
                {
                    if (manual && !cancel.IsCancellationRequested)
                        Hint(HintWindow.Message("업데이트를 확인하지 못했어요", "연결이나 파일 검증에 문제가 있어요. 나중에 다시 시도하거나 boltagu.com에서 직접 받아 주세요."));
                }
                finally { checking = null; }
            }
        }

        void Notify(object sender, EventArgs e)
        {
            if (updateHint != null)
            {
                if (!pet.CanNotify) updateHint.Leave(false);
                return;
            }
            if (hint == null && menu == null && pouchWindow == null && settingsWindow == null && pet.TryDeliver()) Offer();
        }

        void Offer()
        {
            var window = HintWindow.Update(pending!, settings.AutoUpdate, () =>
            {
                if (UpdateInstall.Request()) app.Shutdown();
                else Hint(HintWindow.Message("업데이트를 시작하지 못했어요", "boltagu.com에서 설치 파일을 받아 직접 설치해 주세요."));
            });
            window.Closed += (s, e) => { updateHint = null; delivery.Stop(); };
            updateHint = window;
            Hint(window);
        }

        void PetPoked(Rect body)
        {
            if (pouchWindow != null) pouchWindow.Leave(true);
            else OpenPouch(PetBody);
        }

        void PetMenuAsked()
        {
            if (menu != null) menu.Leave(true);
            else OpenMenu(PetBody);
        }

        /// 다른 프로그램이 창을 닫으라고 했을 때 햄스터 없이 트레이만 남지 않게 한다.
        void PetClosed(object sender, EventArgs e) => app.Shutdown();

        void TrayClicked()
        {
            if (closedByPress)
            {
                closedByPress = false;
                return;
            }
            if (pouchWindow != null) pouchWindow.Leave(true);
            else OpenPouch(PetOr(TrayCorner()));
        }

        Func<Rect> PetOr(Func<Rect> other) => pet.IsVisible ? PetBody : other;

        /// 햄스터 창은 그림판 크기 그대로라서 창의 자리로 몸이 어디 있는지 알 수 있다.
        Rect PetBody()
        {
            var canvas = Native.Bounds(new WindowInteropHelper(pet).Handle);
            if (canvas.IsEmpty) return Corner();
            var zoom = canvas.Width / HamsterArt.Width;
            var tall = HamsterArt.StandingHeight * zoom;
            var ground = canvas.Top + HamsterArt.GroundY * zoom;
            return new Rect(canvas.Left + (canvas.Width - tall) / 2, ground - tall, tall, tall);
        }

        /// 방금 누른 트레이 아이콘의 자리.
        static Func<Rect> TrayCorner()
        {
            var cursor = Screen.Cursor;
            var spot = new Rect(cursor.X - 8, cursor.Y - 8, 16, 16);
            return () => spot;
        }

        static Rect Corner()
        {
            var work = Screen.Primary.Work;
            return new Rect(work.Right - 60, work.Bottom, 16, 16);
        }

        void OpenPouch(Func<Rect> where)
        {
            hint?.Leave(false);
            menu?.Leave(false);
            var window = new PouchWindow(pouch, Saver, Faces.Shared);
            window.Taken += pet.Took;
            window.Missed += () => Hint(HintWindow.Message("꺼내지 못했어요", "다른 앱에서 클립보드를 쓰고 있어요. 잠시 뒤 다시 꺼내 주세요."));
            window.Closed += (s, e) =>
            {
                pet.Stay = false;
                pouchWindow = null;
                pouchClosedAt = DateTime.UtcNow;
            };
            pouchWindow = window;
            pet.Stay = true;
            window.ShowBy(where);
        }

        void OpenMenu(Func<Rect> where)
        {
            hint?.Leave(false);
            pouchWindow?.Leave(false);
            menu?.Leave(false);
            var window = new MenuWindow()
                .Add("볼따구 꾸미기", () => ShowSettings(true), opens: true)
                .Add("볼주머니 열기", () => OpenPouch(PetOr(where)), opens: true);
            if (pet.CanPlay)
                window.Add("씨앗 주기", Feed)
                    .Add("여기로 부르기…", ChooseSpot, opens: true);
            window.Add(pet.Out ? "잠깐 숨기기" : "다시 부르기", () => pet.Out = !pet.Out)
                .AddLine();
            if (pet.Quiet) window.Add("조용히 있기 끝내기", () => SetQuiet(false));
            else window.Add("한 시간 조용히 있기", pet.QuietForHour)
                       .Add("계속 조용히 있기", () => SetQuiet(true));
            window.Add("이렇게 놀아 주세요", () => Hint(HintWindow.Play()))
                .Add("설정", OpenSettings, opens: true)
                .Add(pending != null ? $"{pending} 설치하기" : checking != null ? "업데이트 확인 중…" : "업데이트 확인",
                    () => { if (pending != null) Offer(); else Check(true); }, opens: true)
                .Add("끝내기", app.Shutdown);
            window.Closed += (s, e) => { if (menu == window) menu = null; };
            menu = window;
            window.ShowBy(where);
        }

        void ChooseSpot()
        {
            var spot = new Window
            {
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                Topmost = true,
                Cursor = System.Windows.Input.Cursors.Cross,
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(1, 0, 0, 0)),
            };
            var bounds = System.Windows.Forms.SystemInformation.VirtualScreen;
            var handle = new WindowInteropHelper(spot).EnsureHandle();
            Native.Place(handle, new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height));
            spot.MouseLeftButtonDown += (s, e) =>
            {
                var point = Screen.Cursor;
                spot.Close();
                pet.Call(point);
            };
            spot.MouseRightButtonDown += (s, e) => spot.Close();
            spot.PreviewKeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape) spot.Close(); };
            void Cancel(object sender, EventArgs e) => spot.Close();
            spot.Deactivated += Cancel;
            spot.Closing += (s, e) => spot.Deactivated -= Cancel;
            spot.Show();
            spot.Activate();
        }

        void SetQuiet(bool quiet)
        {
            pet.Resume();
            settings.Quiet = quiet;
            Saver.Save();
        }

        void Feed()
        {
            // 숨어 있을 때 씨앗을 주면 받으러 나온다.
            pet.Out = true;
            pet.Feed();
        }

        void OpenSettings() => ShowSettings(false);

        void ShowSettings(bool customize)
        {
            if (settingsWindow == null)
            {
                settingsWindow = new SettingsWindow(Saver, Faces.Shared, () => pet.LastProgram);
                settingsWindow.Closed += (s, e) => settingsWindow = null;
                settingsWindow.ShowPage(customize);
                settingsWindow.Show();
            }
            else settingsWindow.ShowPage(customize);
            if (settingsWindow.WindowState == WindowState.Minimized) settingsWindow.WindowState = WindowState.Normal;
            settingsWindow.Activate();
        }

        /// 이미 켜져 있는데 또 켰다. 어디 있는지 몰라서일 수 있으니 햄스터도 다시 부른다.
        public void Summon()
        {
            pet.Out = true;
            OpenSettings();
        }

        /// 처음 켰을 때의 인사. 햄스터가 자리를 잡을 틈을 준다.
        public void Greet(bool lost = false)
        {
            var wait = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
            wait.Tick += (s, e) =>
            {
                wait.Stop();
                if (hint != null || pouchWindow != null || menu != null) return;
                Hint(lost ? HintWindow.LostSettings(OpenSettings) : HintWindow.Greeting(() =>
                {
                    settings.Collect = true;
                    Saver.Save();
                }));
            };
            wait.Start();
        }

        void Hint(HintWindow window)
        {
            hint?.Leave(false);
            window.Closed += (s, e) => { if (hint == window) hint = null; };
            hint = window;
            window.ShowBy(PetOr(Corner), activate: false);
        }

        public void Dispose()
        {
            disposed = true;
            checking?.Cancel();
            delivery.Stop();
            delivery.Tick -= Notify;
            settings.Changed -= SettingsChanged;
            pet.Poked -= PetPoked;
            pet.Placed -= Saver.Save;
            pet.MenuAsked -= PetMenuAsked;
            pet.Closed -= PetClosed;
            pouchWindow?.Leave(false);
            menu?.Leave(false);
            hint?.Leave(false);
            settingsWindow?.Close();
            tray.Dispose();
        }
    }
}
