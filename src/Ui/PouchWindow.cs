using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Boltagu.Ui
{
    /// 볼주머니에 든 것들을 보여 주고 하나를 꺼내는 말풍선.
    internal sealed class PouchWindow : BubbleWindow
    {
        const double CardWidth = 330;
        /// 누르고 있는 줄의 Tag. LookParts의 PouchRow가 이 값을 보고 색을 바꾼다.
        const string Held = "held";
        const string TextSign = "M3,4 H13 M3,8 H13 M3,12 H9";
        const string FileSign = "M4,1.5 H9.5 L12.5,4.5 V14.5 H4 Z M9.5,1.5 V4.5 H12.5";
        const string CrossSign = "M4.5,4.5 L11.5,11.5 M11.5,4.5 L4.5,11.5";
        const string SeedShape = "M4.5,0 C7.5,3.5 9,8 4.5,12 C0,8 1.5,3.5 4.5,0 Z";

        sealed class Row : ListBoxItem
        {
            public readonly PouchItem Item;
            public readonly TextBlock Detail;

            public Row(PouchItem item, TextBlock detail)
            {
                Item = item;
                Detail = detail;
            }
        }

        readonly IPouch pouch;
        readonly SettingsSaver saver;
        readonly Faces faces;
        readonly ListBox list = new ListBox();
        readonly TextBox search = new TextBox { Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(6), ToolTip = "볼주머니 검색" };
        Point pressAt;
        bool draggingOut;
        readonly TextBlock count = Look.Words("", 12, soft: true);
        readonly TextBlock clearWords = Look.Words("모두 비우기", 12);
        readonly Button clear;
        readonly Border trouble;
        readonly TextBlock troubleWords = Look.Words("", 12);
        readonly StackPanel empty = new StackPanel { Margin = new Thickness(20, 6, 20, 20) };
        readonly FrameworkElement offStrip;
        readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        readonly DispatcherTimer goodbye = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.4) };
        Row? pressed;
        bool clearAsked;
        bool taking;
        /// 금방 꺼내지지 않아서 기다리는 중이라고 보여 줄 것.
        PouchItem? slow;

        /// 하나를 꺼내 클립보드에 올렸다.
        public event Action? Taken;
        /// 꺼내지 못했는데 말풍선이 이미 닫혀서 여기에는 말할 수 없다.
        public event Action? Missed;

        public PouchWindow(IPouch pouch, SettingsSaver saver, Faces faces) : base("볼주머니", 470)
        {
            this.pouch = pouch;
            this.saver = saver;
            this.faces = faces;
            offStrip = OffStrip();

            clear = new Button { Content = clearWords, Style = Look.Style("Flat") };
            clear.Click += (s, e) => AskClear();
            clear.LostKeyboardFocus += (s, e) => ForgetClear();
            clear.MouseLeave += (s, e) => ForgetClear();

            AutomationProperties.SetName(list, "볼주머니에 든 것");
            list.AddHandler(MouseLeftButtonUpEvent, new MouseButtonEventHandler(Released), true);
            KeyboardNavigation.SetDirectionalNavigation(list, KeyboardNavigationMode.Contained);

            trouble = new Border
            {
                Background = Look.Tint,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 7, 12, 7),
                Margin = new Thickness(4, 6, 4, 4),
                Child = troubleWords,
                Visibility = Visibility.Collapsed,
            };
            AutomationProperties.SetLiveSetting(troubleWords, AutomationLiveSetting.Assertive);

            Fill(Body(), scroll: false);
            AutomationProperties.SetName(search, "볼주머니 검색");
            search.TextChanged += (s, e) => RefreshInPlace();
            AllowDrop = true;
            PreviewDragOver += (s, e) =>
            {
                e.Effects = draggingOut ? DragDropEffects.None : e.AllowedEffects & DragDropEffects.Copy;
                e.Handled = true;
            };
            PreviewDrop += (s, e) =>
            {
                var ok = !draggingOut && (e.AllowedEffects & DragDropEffects.Copy) != 0 && pouch.Put(e.Data);
                e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
                if (!ok && !draggingOut) Say("이 항목은 담을 수 없어요. 크기와 고정된 항목을 확인해 주세요.");
            };
            Refresh();

            pouch.Changed += PouchChanged;
            saver.Settings.Changed += RefreshInPlace;
            clock.Tick += (s, e) => TellTimes();
            clock.Start();
            goodbye.Tick += (s, e) => Leave(false);
            Closed += (s, e) =>
            {
                pouch.Changed -= PouchChanged;
                saver.Settings.Changed -= RefreshInPlace;
                clock.Stop();
                goodbye.Stop();
            };
        }

        FrameworkElement Body()
        {
            var title = Look.Words("볼주머니", 15, bold: true);
            count.Margin = new Thickness(8, 0, 0, 0);
            count.VerticalAlignment = VerticalAlignment.Center;
            var names = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            names.Children.Add(title);
            names.Children.Add(count);
            var head = new DockPanel { Margin = new Thickness(10, 4, 2, 6), LastChildFill = false, MinHeight = 28 };
            DockPanel.SetDock(clear, Dock.Right);
            head.Children.Add(names);
            head.Children.Add(clear);

            var body = new Grid { Width = CardWidth, Margin = new Thickness(8) };
            body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            // 화면이 낮아도 빈 상태의 단추까지 닿을 수 있어야 한다.
            var emptyRoom = new ScrollViewer
            {
                Content = empty,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Focusable = false,
            };
            Grid.SetRow(offStrip, 1);
            Grid.SetRow(list, 2);
            Grid.SetRow(emptyRoom, 2);
            Grid.SetRow(trouble, 3);
            body.Children.Add(new StackPanel { Children = { head, search } });
            body.Children.Add(offStrip);
            body.Children.Add(list);
            body.Children.Add(emptyRoom);
            body.Children.Add(trouble);
            return body;
        }

        /// 든 것이 있어도 담기가 꺼져 있으면 새로 들어오지 않는 까닭을 알 수 있게 한다.
        FrameworkElement OffStrip()
        {
            var words = Look.Words("담기가 꺼져 있어요", 12, soft: true);
            words.VerticalAlignment = VerticalAlignment.Center;
            var on = new Button { Content = "켜기", Style = Look.Style("Flat"), Foreground = Look.Accent, Padding = new Thickness(10, 3, 10, 3) };
            AutomationProperties.SetName(on, "담기 켜기");
            on.Click += (s, e) => TurnOn();
            var line = new DockPanel();
            DockPanel.SetDock(on, Dock.Right);
            line.Children.Add(on);
            line.Children.Add(words);
            return new Border
            {
                BorderBrush = Look.Line,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 3, 4, 3),
                Margin = new Thickness(4, 0, 4, 6),
                Child = line,
            };
        }

        void TurnOn()
        {
            saver.Settings.Collect = true;
            saver.Save();
        }
        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            FocusSelected();
        }

        void PouchChanged()
        {
            if (Dispatcher.CheckAccess()) RefreshInPlace();
            else Dispatcher.BeginInvoke(new Action(RefreshInPlace));
        }

        void RefreshInPlace()
        {
            // 꺼냈다는 말을 보여 주는 동안에는 목록이 화면에 없다.
            if (goodbye.IsEnabled || IsLeaving) return;
            Refresh();
            Settle();
        }

        /// 그대로인 줄은 건드리지 않아서 고른 줄과 스크롤 자리가 남는다.
        void Refresh()
        {
            var many = pouch.Items.Count > 8;
            search.Visibility = many ? Visibility.Visible : Visibility.Collapsed;
            var term = many ? search.Text.Trim() : "";
            var items = term.Length == 0 ? pouch.Items : pouch.Items.Where(item =>
                item.Text.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                item.Files.Any(file => file.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) ||
                Wording.Title(item).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            var chosen = list.SelectedItem as Row;
            var place = Math.Max(0, list.SelectedIndex);
            var focused = list.IsKeyboardFocusWithin;
            var rows = list.Items.Cast<Row>().ToDictionary(r => r.Item);

            foreach (var gone in rows.Values.Where(r => !items.Contains(r.Item)).ToList())
            {
                list.Items.Remove(gone);
            }
            for (var i = 0; i < items.Count; i++)
            {
                if (i < list.Items.Count && ((Row)list.Items[i]).Item == items[i]) continue;
                if (rows.TryGetValue(items[i], out var row)) list.Items.Remove(row);
                else row = MakeRow(items[i]);
                list.Items.Insert(i, row);
            }

            if (chosen != null && list.Items.Contains(chosen)) list.SelectedItem = chosen;
            else list.SelectedIndex = Math.Min(place, list.Items.Count - 1);
            if (focused) FocusSelected();

            var any = items.Count > 0;
            count.Text = term.Length > 0 ? items.Count + "개 검색됨" : any ? items.Count + " / " + saver.Settings.PouchLimit : "";
            clear.Visibility = any && term.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            list.Visibility = any ? Visibility.Visible : Visibility.Collapsed;
            empty.Visibility = any ? Visibility.Collapsed : Visibility.Visible;
            offStrip.Visibility = any && !saver.Settings.Collect ? Visibility.Visible : Visibility.Collapsed;
            if (!any && term.Length > 0)
            {
                empty.Children.Clear();
                empty.Children.Add(Look.Words("일치하는 항목이 없어요."));
            }
            else if (!any) FillEmpty();
            TellTimes();
        }

        void FocusSelected()
        {
            if (!(list.SelectedItem is Row row)) return;
            row.UpdateLayout();
            row.Focus();
        }

        void FillEmpty()
        {
            empty.Children.Clear();
            var on = saver.Settings.Collect;
            var line = Look.Words(on ? "볼이 텅 비었어요" : "담기가 꺼져 있어요", 15, bold: true);
            var more = Look.Words(
                on ? "글이나 그림, 파일을 복사하면\n볼에 쏙 넣어 둘게요." : "지금은 복사해도 담지 않아요.\n켜면 그때부터 볼에 넣어 둘게요.",
                soft: true);
            line.TextAlignment = TextAlignment.Center;
            more.TextAlignment = TextAlignment.Center;
            more.Margin = new Thickness(0, 4, 0, 0);
            empty.Children.Add(EmptyPicture(on));
            empty.Children.Add(line);
            empty.Children.Add(more);
            if (on) return;
            var button = new Button
            {
                Content = "담기 켜기",
                Style = Look.Style("Main"),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 14, 0, 0),
            };
            button.Click += (s, e) => TurnOn();
            empty.Children.Add(button);
        }

        /// 둥근 접시 앞에 앉은 얼굴. 켜져 있으면 씨앗을 기다리고, 꺼져 있으면 흐리게 쉬고 있다.
        FrameworkElement EmptyPicture(bool on)
        {
            var picture = new Grid { Width = 150, Height = 100, Margin = new Thickness(0, 0, 0, 12) };
            picture.Children.Add(new Ellipse { Width = 100, Height = 100, Fill = on ? Look.Tint : Look.Line });
            var face = Look.Face(faces, saver.Settings.Coat, 72, this);
            face.Opacity = on ? 1 : 0.5;
            picture.Children.Add(face);
            if (!on) return picture;
            picture.Children.Add(Seed(4, 72, -28));
            picture.Children.Add(Seed(20, 86, 18));
            picture.Children.Add(Seed(132, 78, 32));
            return picture;
        }

        static FrameworkElement Seed(double x, double y, double turn)
        {
            return new Path
            {
                Data = Geometry.Parse(SeedShape),
                Fill = Look.SoftInk,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(x, y, 0, 0),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(turn),
            };
        }

        Row MakeRow(PouchItem item)
        {
            var title = Look.Words(Wording.Title(item));
            title.TextTrimming = TextTrimming.CharacterEllipsis;
            title.MaxHeight = title.LineHeight * 2;
            var detail = Look.Words("", 12, soft: true);
            detail.Margin = new Thickness(0, 1, 0, 0);
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(11, 0, 4, 0) };
            words.Children.Add(title);
            words.Children.Add(detail);

            var remove = new Button
            {
                Content = Look.Sign(CrossSign, Look.SoftInk),
                Style = Look.Style("Flat"),
                Padding = new Thickness(5),
                VerticalAlignment = VerticalAlignment.Center,
                // 키보드로는 Delete를 쓴다. 단추가 초점을 가져가면 화살표로 옮겨 다닐 수 없다.
                Focusable = false,
                ToolTip = "볼에서 빼기",
            };
            AutomationProperties.SetName(remove, "볼에서 빼기: " + Wording.Title(item));
            remove.Click += (s, e) => pouch.Remove(item);

            var line = new DockPanel();
            var picture = Picture(item);
            var pin = new Button { Style = Look.Style("Flat"), Padding = new Thickness(4), Focusable = false, Content = item.Pinned ? "해제" : "고정" };
            pin.Click += (s, e) =>
            {
                pouch.Pin(item, !item.Pinned);
                pin.Content = item.Pinned ? "해제" : "고정";
            };
            DockPanel.SetDock(pin, Dock.Right);
            DockPanel.SetDock(picture, Dock.Left);
            DockPanel.SetDock(remove, Dock.Right);
            line.Children.Add(picture);
            line.Children.Add(remove);
            line.Children.Add(pin);
            line.Children.Add(words);

            var row = new Row(item, detail) { Content = line, Style = Look.Style("PouchRow") };
            if (item.Kind == PouchKind.Files && item.Files.Count > 1) row.ToolTip = Wording.FileList(item.Files);
            row.PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (InButton(e.OriginalSource, row)) return;
                pressed = row;
                pressAt = e.GetPosition(this);
                row.Tag = Held;
            };
            row.PreviewMouseMove += (s, e) =>
            {
                if (pressed != row || e.LeftButton != MouseButtonState.Pressed || taking) return;
                var delta = e.GetPosition(this) - pressAt;
                if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
                var data = pouch.Package(item);
                if (data == null) return;
                pressed = null;
                row.Tag = null;
                draggingOut = true;
                try { DragDrop.DoDragDrop(row, data, DragDropEffects.Copy); }
                finally { draggingOut = false; }
            };
            row.MouseLeave += (s, e) => row.Tag = null;
            return row;
        }

        static bool InButton(object source, Row row)
        {
            for (var at = source as DependencyObject; at != null && at != row; at = VisualTreeHelper.GetParent(at))
            {
                if (at is ButtonBase) return true;
            }
            return false;
        }

        static FrameworkElement Picture(PouchItem item)
        {
            var frame = new Border
            {
                Width = item.Kind == PouchKind.Image ? 72 : 38,
                Height = item.Kind == PouchKind.Image ? 50 : 38,
                CornerRadius = new CornerRadius(9),
                Background = Look.Tint,
                BorderBrush = Look.Line,
                BorderThickness = new Thickness(1),
                VerticalAlignment = VerticalAlignment.Center,
            };
            if (item.Kind == PouchKind.Image && item.Image != null)
            {
                frame.Background = new ImageBrush(Small(item.Image)) { Stretch = Stretch.UniformToFill };
                frame.ToolTip = new Image { Source = item.Image, MaxWidth = 320, MaxHeight = 240, Stretch = Stretch.Uniform };
                RenderOptions.SetBitmapScalingMode(frame, BitmapScalingMode.HighQuality);
            }
            else
            {
                frame.Child = Look.Sign(item.Kind == PouchKind.Files ? FileSign : TextSign, Look.Accent, 19);
            }
            return frame;
        }

        /// 큰 그림을 그릴 때마다 줄이지 않도록 한 번만 줄여 둔다. 확대 비율이 높아도 또렷할 만큼은 남긴다.
        static BitmapSource Small(BitmapSource image)
        {
            var scale = Math.Max(216.0 / image.PixelWidth, 150.0 / image.PixelHeight);
            if (scale >= 1) return image;
            var small = new CachedBitmap(
                new TransformedBitmap(image, new ScaleTransform(scale, scale)),
                BitmapCreateOptions.None,
                BitmapCacheOption.OnLoad);
            small.Freeze();
            return small;
        }

        void TellTimes()
        {
            var now = DateTime.Now;
            foreach (Row row in list.Items)
            {
                row.Detail.Text = row.Item == slow ? "꺼내는 중이에요…" : Wording.Detail(row.Item, now);
                AutomationProperties.SetName(row, Wording.Spoken(row.Item, now));
            }
        }

        void Released(object sender, MouseButtonEventArgs e)
        {
            var row = pressed;
            pressed = null;
            if (row == null) return;
            row.Tag = null;
            if (new Rect(row.RenderSize).Contains(e.GetPosition(row))) Take(row.Item);
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Handled || goodbye.IsEnabled) return;
            var row = list.SelectedItem as Row;
            if (row == null) return;
            if (!list.IsKeyboardFocusWithin)
            {
                if (e.Key != Key.Down && e.Key != Key.Up) return;
                FocusSelected();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                e.Handled = true;
                if (!e.IsRepeat) Take(row.Item);
            }
            else if (e.Key == Key.Delete)
            {
                e.Handled = true;
                pouch.Remove(row.Item);
            }
        }

        internal async void Take(PouchItem item)
        {
            // 두 번 눌러도 한 번만 꺼낸다.
            if (taking || goodbye.IsEnabled || IsLeaving) return;
            taking = true;
            bool done;
            try
            {
                var job = pouch.TakeAsync(item);
                if (await Task.WhenAny(job, Task.Delay(200)) != job)
                {
                    slow = item;
                    TellTimes();
                }
                done = await job;
            }
            finally
            {
                taking = false;
                slow = null;
                TellTimes();
            }

            if (done) Taken?.Invoke();
            if (IsLeaving)
            {
                if (!done) Missed?.Invoke();
                return;
            }
            if (done) ShowTaken();
            else Say("꺼내지 못했어요. 다른 프로그램이 클립보드를 쓰고 있을 수 있어요. 잠시 뒤에 다시 눌러 주세요.");
        }

        void Say(string words)
        {
            troubleWords.Text = words;
            trouble.Visibility = Visibility.Visible;
            Announce(troubleWords);
            Settle();
        }

        static void Announce(TextBlock words)
        {
            var peer = UIElementAutomationPeer.CreatePeerForElement(words);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }

        void ShowTaken()
        {
            goodbye.Start();
            var face = Look.Face(faces, saver.Settings.Coat, 34, this);
            var words = Look.Words("꺼냈어요! 붙여넣기 하세요", 14, bold: true);
            AutomationProperties.SetLiveSetting(words, AutomationLiveSetting.Assertive);
            words.TextWrapping = TextWrapping.NoWrap;
            words.VerticalAlignment = VerticalAlignment.Center;
            words.Margin = new Thickness(9, 0, 0, 0);
            var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 9, 20, 9) };
            line.Children.Add(face);
            line.Children.Add(words);
            Fill(line, scroll: false);
            Settle();
            Motion.Hop(face);
            Announce(words);
            // 말풍선이 남아 있어도 바로 Ctrl+V를 누를 수 있게 초점부터 돌려준다.
            Lingers = true;
            GiveBackFocus();
        }

        void AskClear()
        {
            if (!clearAsked)
            {
                clearAsked = true;
                clearWords.Text = "한 번 더 누르면 비워요";
                clearWords.Foreground = Look.Accent;
                return;
            }
            ForgetClear();
            pouch.Clear();
        }

        void ForgetClear()
        {
            clearAsked = false;
            clearWords.Text = "모두 비우기";
            clearWords.ClearValue(TextBlock.ForegroundProperty);
        }
    }
}
