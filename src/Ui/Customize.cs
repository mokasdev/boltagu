using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Boltagu.Art;

namespace Boltagu.Ui
{
    internal sealed partial class SettingsWindow
    {
        readonly List<Action> refresh = new List<Action>();
        readonly StackPanel stylePage = new StackPanel();
        readonly StackPanel optionsPage = new StackPanel();
        readonly ScrollViewer scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        readonly RadioButton customize = new RadioButton { Content = "꾸미기" };
        readonly RadioButton options = new RadioButton { Content = "일반 설정" };
        readonly Border preview = new Border { Background = Look.Tint, CornerRadius = new CornerRadius(18), Margin = new Thickness(26, 0, 26, 0) };
        bool syncing;
        Image? model, trayPreview;

        void BuildPages()
        {
            var tabs = new UniformGrid { Rows = 1, Margin = new Thickness(22, 12, 22, 12) };
            foreach (var tab in new[] { customize, options })
            {
                tab.Style = Look.Style("CoatTile");
                tab.Margin = new Thickness(4, 0, 4, 0);
                tabs.Children.Add(tab);
            }
            DockPanel.SetDock(tabs, Dock.Top);
            DockPanel.SetDock(preview, Dock.Top);
            Root.Children.Add(tabs);
            Root.Children.Add(preview);
            Root.Children.Add(scroll);
            scroll.Content = page;
            Appearance();
            var content = page;
            content.Children.Add(stylePage);
            content.Children.Add(optionsPage);
            page = optionsPage;
            FillPage();
            page = stylePage;
            StyleOptions();
            page = content;
            customize.Checked += (s, e) => SwitchPage(true);
            options.Checked += (s, e) => SwitchPage(false);
            settings.Changed += UpdateSample;
            Closed += (s, e) => settings.Changed -= UpdateSample;
            ShowPage(false);
        }

        public void ShowPage(bool style) => (style ? customize : options).IsChecked = true;

        void SwitchPage(bool style)
        {
            stylePage.Visibility = preview.Visibility = style ? Visibility.Visible : Visibility.Collapsed;
            optionsPage.Visibility = style ? Visibility.Collapsed : Visibility.Visible;
            scroll.ScrollToTop();
            if (!style) return;
            if (model == null)
            {
                model = new Image { Width = 170, Height = 126, Stretch = Stretch.UniformToFill };
                trayPreview = new Image { Width = 36, Height = 36 };
                RenderOptions.SetBitmapScalingMode(model, BitmapScalingMode.HighQuality);
                RenderOptions.SetBitmapScalingMode(trayPreview, BitmapScalingMode.HighQuality);
                var sample = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
                sample.Children.Add(new Border { Width = 170, Height = 126, ClipToBounds = true, Child = model });
                var small = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                small.Children.Add(trayPreview);
                small.Children.Add(Look.Words("트레이", 12, soft: true));
                sample.Children.Add(small);
                preview.Child = sample;
            }
            UpdateSample();
        }

        void UpdateSample()
        {
            if (model == null || trayPreview == null || customize.IsChecked != true) return;
            try
            {
                var shot = HamsterArt.Render(new PetView {
                    Coat = settings.Coat, Expression = settings.Expression, Accessory = settings.Accessory,
                    MoodTime = 1, Clock = 1, Facing = -0.2, Cheeks = 0.42 * settings.CheekScale
                }, 1.5);
                model.Source = new System.Windows.Media.Imaging.CroppedBitmap(shot, new Int32Rect(69, 93, 252, 232));
                trayPreview.Source = HamsterArt.CornerIcon(settings.Coat, 96, settings.TrayExpression);
                preview.Visibility = Visibility.Visible;
            }
            catch (Exception error)
            {
                ErrorLog.Write(error);
                preview.Visibility = Visibility.Collapsed;
            }
        }

        void StyleOptions()
        {
            Choices("장식", new[] { "없음", "모자", "리본", "안경" }, () => (int)settings.Accessory, i => settings.Accessory = (Accessory)i);
            var looks = new[] { "기본", "활짝", "윙크", "졸림" };
            Choices("평소 표정", looks, () => (int)settings.Expression, i => settings.Expression = (Expression)i);
            Choices("트레이 표정", looks, () => (int)settings.TrayExpression, i => settings.TrayExpression = (Expression)i);
            AddHeading("볼이 부푸는 정도");
            page.Children.Add(Look.Words("미리보기는 볼을 조금 채운 모습이에요. 비어 있을 때는 부풀지 않아요.", 12, soft: true));
            page.Children.Add(Dial("볼 크기", 50, 125, 5, 10, settings.CheekScale * 100, n => n + "%",
                n => { settings.CheekScale = n / 100; settings.Preview(); }, () => settings.CheekScale * 100));
            Choices("성격", new[] { "균형", "느긋", "장난꾸러기", "호기심" }, () => (int)settings.Personality, i => settings.Personality = (Personality)i);
            AddHeading("혼자 노는 빈도");
            page.Children.Add(Dial("활동량", 50, 200, 5, 25, settings.Activity * 100, n => n + "%",
                n => { settings.Activity = n / 100; settings.Preview(); }, () => settings.Activity * 100));
            var moods = new[] { Mood.Idle, Mood.Wave, Mood.Roll, Mood.Dance, Mood.Groom, Mood.Stretch, Mood.Sniff };
            Choices("좋아하는 동작", new[] { "골고루", "인사", "구르기", "춤", "세수", "기지개", "킁킁" },
                () => Array.IndexOf(moods, settings.Favorite), i => settings.Favorite = moods[i]);
            AddHeading("내 스타일");
            for (int i = 0; i < settings.Presets.Length; i++) AddSlot(i);
        }

        void Choices(string title, string[] names, Func<int> get, Action<int> set)
        {
            AddHeading(title);
            var row = new UniformGrid { Columns = 4, Margin = new Thickness(-3, 0, -3, 0) };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                var button = new RadioButton
                {
                    Content = names[i], IsChecked = i == get(), Style = Look.Style("CoatTile"),
                    Margin = new Thickness(3, 2, 3, 2)
                };
                AutomationProperties.SetName(button, title + " " + names[i]);
                refresh.Add(() => button.IsChecked = get() == index);
                button.Checked += (s, e) => { if (!syncing) { set(index); Save(); } };
                row.Children.Add(button);
            }
            page.Children.Add(row);
        }

        void AddSlot(int index)
        {
            var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            var load = new Button { Style = Look.Style("Flat") };
            var store = new Button { Style = Look.Style("Main") };
            var clear = new Button { Content = "삭제", Style = Look.Style("Flat") };
            void Display()
            {
                var saved = settings.Presets[index] != null;
                clear.Content = "삭제";
                load.Content = (index + 1) + "번  " + (saved ? "불러오기" : "빈자리");
                load.IsEnabled = clear.IsEnabled = saved;
                store.Content = saved ? "덮어쓰기" : "저장";
            }
            void Confirm(Button button, Action commit)
            {
                if (settings.Presets[index] != null && (string)button.Content != "확인")
                {
                    button.Content = "확인";
                    return;
                }
                commit();
                Save();
                Display();
            }
            void Cancel(object s, RoutedEventArgs e) { clear.Content = "삭제"; Display(); }
            clear.LostKeyboardFocus += Cancel;
            store.LostKeyboardFocus += Cancel;
            store.Click += (s, e) => Confirm(store, () => settings.SavePreset(index));
            clear.Click += (s, e) => Confirm(clear, () => settings.Presets[index] = null);
            load.Click += (s, e) =>
            {
                settings.LoadPreset(index);
                syncing = true;
                try { foreach (var update in refresh) update(); }
                finally { syncing = false; }
                WearIcon();
                Save();
            };
            Display();
            DockPanel.SetDock(clear, Dock.Right);
            DockPanel.SetDock(store, Dock.Right);
            row.Children.Add(clear);
            row.Children.Add(store);
            row.Children.Add(load);
            page.Children.Add(row);
        }
    }
}
