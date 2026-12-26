using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace Boltagu.Ui
{
    /// 햄스터나 트레이 아이콘을 가리키는 말풍선 창. 다른 곳을 누르면 닫힌다.
    internal abstract class BubbleWindow : Window
    {
        const double ShadowRoom = 20;
        /// 너비를 여기까지는 줄이고, 더 좁으면 통째로 작게 그린다.
        const double Narrowest = 230;

        readonly Bubble shadow = new Bubble();
        readonly Bubble bubble = new Bubble();
        readonly DispatcherTimer follow = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        readonly double tallest;
        Func<Rect> target = () => Rect.Empty;
        IntPtr previous;
        bool leaving;
        FrameworkElement? body;
        double bodyWidth;

        /// 앞에 있던 창으로 초점을 돌려준 뒤에도 잠시 남아 있는다.
        protected bool Lingers;

        /// 닫히기 시작했다. 사라지는 움직임이 끝나야 오는 Closed보다 먼저 한 번 불린다.
        public event Action? Leaving;

        /// tallest는 카드가 가장 클 때의 높이, 96dpi 기준.
        protected BubbleWindow(string name, double tallest)
        {
            this.tallest = tallest;
            Title = name;
            AutomationProperties.SetName(this, name);
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = null;
            ShowInTaskbar = false;
            Topmost = true;

            shadow.Child = new Border();
            shadow.IsHitTestVisible = false;
            shadow.Effect = new DropShadowEffect
            {
                BlurRadius = 18,
                ShadowDepth = 3,
                Direction = 270,
                Opacity = 0.22,
                Color = Color.FromRgb(0x4A, 0x33, 0x24),
            };
            Root = new Grid { Margin = new Thickness(ShadowRoom) };
            Look.Dress(Root);
            Root.Children.Add(shadow);
            Root.Children.Add(bubble);
            Content = Root;

            follow.Tick += (s, e) => PointTail();
        }

        internal Grid Root { get; }

        protected bool IsLeaving => leaving;

        /// 내용이 스스로 스크롤하지 않으면 scroll을 켜서 낮은 화면에서도 끝까지 볼 수 있게 한다.
        protected void Fill(FrameworkElement body, bool scroll)
        {
            this.body = body;
            bodyWidth = body.Width;
            if (!scroll)
            {
                bubble.Child = body;
                return;
            }
            bubble.Child = new ScrollViewer
            {
                Content = body,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Focusable = false,
            };
        }

        /// where는 가리킬 것의 화면 영역(물리 픽셀)을 그때그때 알려 준다.
        public void ShowBy(Func<Rect> where, bool activate = true)
        {
            target = where;
            ShowActivated = activate;
            previous = activate ? Native.WindowInUse() : IntPtr.Zero;
            var handle = new WindowInteropHelper(this).EnsureHandle();
            Native.AddStyle(handle, activate ? Native.ToolWindow : Native.ToolWindow | Native.NoActivate);
            // 크기를 재기 전에 보일 모니터로 옮겨야 그 모니터의 확대 비율을 쓴다.
            Native.Move(handle, Middle(where()));
            Settle();
            Motion.Appear(Root);
            Show();
            Settle();
            follow.Start();
            if (!activate) return;
            Activate();
            Native.SetForegroundWindow(handle);
        }

        static Point Middle(Rect r) => new Point(r.Left + r.Width / 2, r.Top + r.Height / 2);

        /// 내용에 맞춰 크기와 자리를 다시 잡는다.
        protected void Settle()
        {
            var handle = new WindowInteropHelper(this).Handle;
            if (handle == IntPtr.Zero || leaving) return;
            var at = target();
            var screen = Screen.At(Middle(at));
            var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
            var limit = Placement.Limit(at, screen.Work, screen.Scale);
            var size = MeasureCard(new Size(limit.Width / scale, limit.Height / scale));
            // 픽셀에 맞추며 깎인 너비 때문에 마지막 글자가 다음 줄로 밀리지 않게 한 칸 더 준다.
            var card = new Size(
                Math.Min(limit.Width, Math.Ceiling(size.Width * scale) + 1),
                Math.Min(limit.Height, Math.Ceiling(size.Height * scale)));
            var spot = Placement.Near(at, card, screen.Work, screen.Scale);
            shadow.Under = bubble.Under = spot.Under;
            shadow.Tail = bubble.Tail = spot.Tail / scale;
            Root.RenderTransformOrigin = new Point(spot.Tail / card.Width, spot.Under ? 0 : 1);
            var bounds = spot.Card;
            var margin = Math.Round(ShadowRoom * scale);
            bounds.Inflate(margin, margin);
            Native.Place(handle, bounds);
        }

        /// limit 안에 들어가는 카드의 크기. 너비를 줄이고, 그래도 넘치면 내용을 작게 그린다.
        internal Size MeasureCard(Size limit)
        {
            var frame = ShadowRoom * 2;
            var height = Math.Min(tallest, limit.Height) + frame;
            if (body != null && !double.IsNaN(bodyWidth))
            {
                var room = limit.Width - body.Margin.Left - body.Margin.Right;
                body.Width = Math.Min(bodyWidth, Math.Max(Narrowest, room));
            }
            var card = (FrameworkElement)bubble.Child;
            card.LayoutTransform = Transform.Identity;
            // 깊은 곳에서 바뀐 크기가 바깥까지 올라온 뒤에 재야 한다.
            Root.UpdateLayout();
            Root.Measure(new Size(double.PositiveInfinity, height));
            var over = (Root.DesiredSize.Width - frame) / limit.Width;
            if (over > 1)
            {
                card.LayoutTransform = new ScaleTransform(1 / over, 1 / over);
                Root.UpdateLayout();
                Root.Measure(new Size(limit.Width + frame, height));
            }
            return new Size(Root.DesiredSize.Width - frame, Root.DesiredSize.Height - frame);
        }

        /// 햄스터가 걸어가면 카드는 그대로 두고 꼬리만 따라간다. 카드까지 움직이면 누르기 어렵다.
        void PointTail()
        {
            var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
            var bounds = Native.Bounds(new WindowInteropHelper(this).Handle);
            if (bounds.IsEmpty) return;
            bounds.Inflate(-ShadowRoom * scale, -ShadowRoom * scale);
            shadow.Tail = bubble.Tail = Placement.Tail(Middle(target()).X, bounds.Left, bounds.Width, scale) / scale;
        }

        protected override void OnDpiChanged(DpiScale before, DpiScale after)
        {
            base.OnDpiChanged(before, after);
            // WPF가 창을 새 비율로 늘린 다음에 다시 놓는다.
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(Settle));
        }

        protected override void OnDeactivated(EventArgs e)
        {
            base.OnDeactivated(e);
            if (!Lingers) Leave(false);
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Key != Key.Escape) return;
            e.Handled = true;
            Leave(true);
        }

        /// 쓰던 프로그램이 다시 입력을 받게 한다.
        protected void GiveBackFocus()
        {
            if (IsActive && previous != IntPtr.Zero) Native.SetForegroundWindow(previous);
        }

        public void Leave(bool giveBack)
        {
            if (leaving) return;
            if (giveBack) GiveBackFocus();
            // 초점을 돌려주는 순간 이미 닫히기 시작했을 수 있다.
            if (leaving) return;
            StartLeaving();
            Motion.Vanish(Root, Close);
        }

        void StartLeaving()
        {
            if (leaving) return;
            leaving = true;
            follow.Stop();
            Root.IsHitTestVisible = false;
            Leaving?.Invoke();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            // 끝낼 때는 Leave를 거치지 않고 바로 닫힌다.
            StartLeaving();
            base.OnClosing(e);
        }
    }
}
