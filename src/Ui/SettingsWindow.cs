using System;
using System.IO;
using System.Linq;
using System.Security;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Boltagu.Ui
{
    internal sealed partial class SettingsWindow : Window
    {
        const double UsualSize = 110;
        const string NotSaved = "설정을 저장하지 못했어요. 디스크에 빈 공간이 있는지 확인해 주세요. 지금 바꾼 내용은 볼따구를 끄면 사라져요.";

        readonly Settings settings;
        readonly SettingsSaver saver;
        readonly Func<string?> currentApp;
        readonly Faces faces;
        IDisposable? iconWish;
        /// 슬라이더에서 손을 떼고 잠시 지나면 한 번만 저장한다.
        readonly DispatcherTimer settling = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        int? wantedLimit;
        StackPanel page = new StackPanel { Margin = new Thickness(26, 14, 26, 22) };
        readonly TextBlock troubleWords = Look.Words("", 12.5);
        readonly Border trouble;

        public SettingsWindow(SettingsSaver saver, Faces faces, Func<string?>? currentApp = null)
        {
            this.saver = saver;
            settings = saver.Settings;
            this.currentApp = currentApp ?? (() => null);
            saver.Finished += Saved;
            Closed += (s, e) => saver.Finished -= Saved;
            this.faces = faces;
            Title = "볼따구 설정";
            Width = 460;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.CanMinimize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Look.Paper;
            WearIcon();
            Closed += (s, e) => iconWish?.Dispose();

            trouble = new Border
            {
                Background = Look.Tint,
                Padding = new Thickness(26, 11, 26, 12),
                Child = troubleWords,
                Visibility = Visibility.Collapsed,
            };
            AutomationProperties.SetLiveSetting(troubleWords, AutomationLiveSetting.Assertive);

            Root = new DockPanel { Background = Look.Paper };
            Look.Dress(Root);
            DockPanel.SetDock(trouble, Dock.Bottom);
            Root.Children.Add(trouble);
            BuildPages();
            Content = Root;

            settling.Tick += (s, e) =>
            {
                if (Mouse.LeftButton == MouseButtonState.Released) Save();
            };
            Closing += (s, e) =>
            {
                if (settling.IsEnabled) Save();
            };
        }

        internal DockPanel Root { get; }

        void WearIcon()
        {
            iconWish?.Dispose();
            iconWish = faces.Show(settings.Coat, 64, b => Icon = b);
        }
        void Appearance()
        {
            AddHeading("털색", first: true);
            page.Children.Add(CoatPicker());

            AddHeading("크기");
            page.Children.Add(Dial(
                "햄스터 크기", 60, 220, 5, 20, settings.Size,
                v => Math.Round(v / UsualSize * 100) + "%",
                v =>
                {
                    settings.Size = v;
                    settings.Preview();
                }, () => settings.Size));

        }

        void FillPage()
        {
            AddHeading("함께 놀기", first: true);
            AddSwitch("타이핑하면 쳇바퀴 타기", null, settings.Typing, on => settings.Typing = on);
            AddSwitch("음악에 맞춰 노래하기", null, settings.Music, on => settings.Music = on);
            AddHeading("방해하지 않기");
            AddSwitch("전체 화면에서는 숨기기", "영화를 보거나 게임할 때 자리를 비켜 드려요.", settings.HideInFullScreen, on => settings.HideInFullScreen = on);
            AddSwitch("그림·편집 작업 중엔 조용히 있기", "편집 앱이나 펜을 쓸 때 구석에서 쉬어요.", settings.QuietWhenBusy, on => settings.QuietWhenBusy = on);
            AddSwitch("마우스가 지나가면 비켜주기", "잠깐 머물러야 쓰다듬거나 잡을 수 있어요.", settings.StepAside, on => settings.StepAside = on);
            QuietList();
            AddHeading("움직이기");
            AddSwitch("놓은 자리에 두기", "끌어서 놓은 자리에 머물러요.", settings.StayWherePut, on => settings.StayWherePut = on);
            AddSwitch("바탕화면을 오른쪽 클릭하면 달려오기", "아이콘이 없는 빈 곳에서만 불러요.", settings.ComeWhenCalled, on => settings.ComeWhenCalled = on);

            AddHeading("볼주머니");
            AddSwitch("복사한 것 볼에 담기", null, settings.Collect, on => settings.Collect = on);
            var limit = Look.Words("담아 둘 개수");
            limit.Margin = new Thickness(0, 6, 0, 0);
            page.Children.Add(limit);
            page.Children.Add(Look.Words("넘치면 오래된 것부터 빠져요.", 12, soft: true));
            page.Children.Add(Dial(
                "볼주머니에 담아 둘 개수", 3, 30, 1, 5, settings.PouchLimit,
                v => v + "개",
                // 개수를 줄이면 넘친 것이 바로 사라진다. 끌다가 지나친 값은 쓰지 않도록 저장할 때까지 미룬다.
                v => wantedLimit = (int)v));

            AddHeading("시작");
            AddSignInSwitch();
            AddSwitch("자동 업데이트", "실행할 때 새 버전을 확인하고, 검증한 업데이트는 다음 실행 때 설치해요.",
                settings.AutoUpdate, on => settings.AutoUpdate = on);

            page.Children.Add(PrivacyNote());
        }

        void QuietList()
        {
            var names = new WrapPanel();
            var input = new TextBox { MinWidth = 100, Padding = new Thickness(6), ToolTip = "프로그램 이름 또는 .exe 파일명" };
            var add = new Button { Content = "추가", Style = Look.Style("Flat") };
            var current = new Button { Content = "지금 쓰는 프로그램 추가", Style = Look.Style("Flat") };
            void ShowNames()
            {
                names.Children.Clear();
                foreach (var name in settings.QuietApps)
                {
                    var remove = new Button { Content = name + "  ×", Style = Look.Style("Flat"), ToolTip = "목록에서 빼기" };
                    remove.Click += (s, e) =>
                    {
                        settings.QuietApps = settings.QuietApps.Where(x => x != name).ToArray();
                        Save();
                        ShowNames();
                    };
                    names.Children.Add(remove);
                }
            }
            void Add(string? text)
            {
                var name = text?.Trim();
                if (string.IsNullOrEmpty(name) || name!.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
                if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4);
                if (name.Length == 0 || settings.QuietApps.Contains(name, StringComparer.OrdinalIgnoreCase)) return;
                settings.QuietApps = settings.QuietApps.Concat(new[] { name }).ToArray();
                input.Clear();
                Save();
                ShowNames();
            }
            add.Click += (s, e) => Add(input.Text);
            current.Click += (s, e) => Add(currentApp());
            page.Children.Add(Look.Words("추가로 조용히 있을 프로그램", 12, soft: true));
            page.Children.Add(new WrapPanel { Children = { input, add, current } });
            page.Children.Add(names);
            ShowNames();
        }

        void AddHeading(string text, bool first = false)
        {
            var heading = Look.Words(text, 12.5, bold: true);
            heading.Foreground = Look.Accent;
            heading.Margin = new Thickness(0, first ? 0 : 18, 0, 6);
            page.Children.Add(heading);
        }

        FrameworkElement CoatPicker()
        {
            var tiles = new UniformGrid { Rows = 1, Margin = new Thickness(-4, 0, -4, 0) };
            KeyboardNavigation.SetDirectionalNavigation(tiles, KeyboardNavigationMode.Cycle);
            AddCoat(tiles, Coat.Golden, "골든");
            AddCoat(tiles, Coat.Cream, "크림");
            AddCoat(tiles, Coat.Gray, "회색");
            AddCoat(tiles, Coat.Panda, "판다");
            return tiles;
        }

        void AddCoat(Panel tiles, Coat coat, string name)
        {
            var words = Look.Words(name, 12.5);
            words.TextAlignment = TextAlignment.Center;
            words.Margin = new Thickness(0, 4, 0, 0);
            var body = new StackPanel();
            body.Children.Add(Look.Face(faces, coat, 56, this));
            body.Children.Add(words);
            var tile = new RadioButton
            {
                Content = body,
                Style = Look.Style("CoatTile"),
                GroupName = "Coat",
                Margin = new Thickness(4, 0, 4, 0),
                IsChecked = settings.Coat == coat,
            };
            AutomationProperties.SetName(tile, name + " 햄스터");
            refresh.Add(() => tile.IsChecked = settings.Coat == coat);
            tile.Checked += (s, e) =>
            {
                if (syncing) return;
                settings.Coat = coat;
                WearIcon();
                Save();
            };
            tiles.Children.Add(tile);
        }

        FrameworkElement Dial(string name, double min, double max, double step, double leap, double value, Func<double, string> tell, Action<double> set, Func<double>? current = null)
        {
            var words = Look.Words(tell(value), bold: true);
            words.Width = 48;
            words.TextAlignment = TextAlignment.Right;
            words.VerticalAlignment = VerticalAlignment.Center;
            var slider = new Slider
            {
                Minimum = min,
                Maximum = max,
                SmallChange = step,
                LargeChange = leap,
                Value = value,
            };
            AutomationProperties.SetName(slider, name);
            AutomationProperties.SetHelpText(slider, tell(value));
            if (current != null) refresh.Add(() => slider.Value = current());
            slider.ValueChanged += (s, e) =>
            {
                var rounded = Math.Round(e.NewValue);
                words.Text = tell(rounded);
                AutomationProperties.SetHelpText(slider, words.Text);
                if (syncing) return;
                set(rounded);
                settling.Stop();
                settling.Start();
            };
            var line = new DockPanel { Margin = new Thickness(-2, 0, 0, 0) };
            DockPanel.SetDock(words, Dock.Right);
            line.Children.Add(words);
            line.Children.Add(slider);
            return line;
        }

        CheckBox AddSwitch(string name, string? more, bool on, Action<bool>? set)
        {
            var body = new StackPanel();
            body.Children.Add(Look.Words(name));
            if (more != null) body.Children.Add(Look.Words(more, 12, soft: true));
            var toggle = new CheckBox
            {
                Content = body,
                Style = Look.Style("Switch"),
                IsChecked = on,
                Margin = new Thickness(0, 5, 0, 5),
            };
            AutomationProperties.SetName(toggle, name);
            if (more != null) AutomationProperties.SetHelpText(toggle, more);
            if (set != null)
            {
                toggle.Click += (s, e) =>
                {
                    set(toggle.IsChecked == true);
                    Save();
                };
            }
            page.Children.Add(toggle);
            return toggle;
        }

        void AddSignInSwitch()
        {
            var toggle = AddSwitch("Windows에 로그인하면 함께 시작", null, SignIn.IsOn(), null);
            toggle.Click += (s, e) =>
            {
                Tell(SignIn.Set(toggle.IsChecked == true));
                toggle.IsChecked = SignIn.IsOn();
            };
            // 다른 곳에서 바꾸고 돌아왔을 수 있다.
            Activated += (s, e) => toggle.IsChecked = SignIn.IsOn();
        }

        static FrameworkElement PrivacyNote()
        {
            var body = new StackPanel();
            body.Children.Add(Look.Words("안심하세요", bold: true));
            var words = Look.Words(
                "어떤 키를 누르는지는 몰라요. 치고 있다는 것만 알아요.\n" +
                "복사한 것은 메모리에만 있고, 볼따구를 끄면 사라져요.\n" +
                "업데이트할 때만 공식 사이트와 GitHub에 연결해요. 복사한 내용은 보내지 않아요.\n" +
                "© 2026 Moka · AGPL-3.0-only · 보증 없음\n소스와 라이선스: boltagu.com/license.html",
                12.5,
                soft: true);
            words.Margin = new Thickness(0, 3, 0, 0);
            body.Children.Add(words);
            return new Border
            {
                BorderBrush = Look.Line,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(16, 12, 16, 13),
                Margin = new Thickness(0, 20, 0, 0),
                Child = body,
            };
        }

        void Save()
        {
            settling.Stop();
            if (wantedLimit is int limit) settings.PouchLimit = limit;
            wantedLimit = null;
            saver.Save();
        }

        void Saved(bool saved) => Tell(saved ? null : NotSaved);

        internal void Tell(string? words)
        {
            trouble.Visibility = words == null ? Visibility.Collapsed : Visibility.Visible;
            if (words == null) return;
            troubleWords.Text = words;
            var peer = UIElementAutomationPeer.CreatePeerForElement(troubleWords);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var handle = new WindowInteropHelper(this).Handle;
            Native.PaintCaption(handle, Bgr(Look.Paper), Bgr(Look.Ink));
            FitScreen();
        }

        static int Bgr(Brush brush)
        {
            var c = ((SolidColorBrush)brush).Color;
            return c.R | c.G << 8 | c.B << 16;
        }

        protected override void OnDpiChanged(DpiScale before, DpiScale after)
        {
            base.OnDpiChanged(before, after);
            FitScreen();
        }

        /// 작은 화면에서는 창이 넘치지 않고 안에서 스크롤된다.
        void FitScreen()
        {
            var at = Native.Bounds(new WindowInteropHelper(this).Handle);
            if (at.IsEmpty) return;
            var screen = Screen.At(new Point(at.Left + at.Width / 2, at.Top + at.Height / 2));
            MaxHeight = screen.Work.Height / screen.Scale;
            MaxWidth = screen.Work.Width / screen.Scale;
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Key == Key.Escape) Close();
        }
    }
}
