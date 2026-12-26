using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Boltagu.Art;
using Boltagu.Ui;

namespace Boltagu.Life
{
    /// 바탕화면 위에 햄스터를 띄우는 투명한 창.
    public sealed class PetWindow : Window
    {
        // Windows 타이머는 약 15.6밀리초씩 움직이므로 그 배수보다 조금 짧게 잡는다.
        const int Smooth = 23;
        const int Steady = 31;
        const int Calm = 90;
        const int Sleepy = 235;
        const int Hidden = 250;

        /// 이만큼(96dpi 픽셀) 움직이기 전에는 끌기가 아니라 누르기로 본다.
        const double DragThreshold = 5;
        const double RiseEvery = 0.5;

        readonly Settings settings;
        readonly ISenses senses;
        readonly IPouch pouch;
        readonly Brain brain = new Brain(Environment.TickCount);
        readonly Stage stage = new Stage();
        readonly RenderThread picture;
        readonly Pulse pulse;

        Coat coat;
        double size;
        bool hideInFullScreen;
        bool isOut = true;

        IntPtr handle;
        Floor floor = new Floor { Scale = 1 };
        /// 그림의 1단위가 몇 물리 픽셀인지.
        double zoom = 1;
        Point corner;
        Point shownCorner;
        double shownZoom;
        Rig? shownRig;
        double sinceRise;

        bool pressed;
        bool dragging;
        Point pressedAt;
        Point? lastCursor;
        BodyPart pressedPart;
        bool pinch, active, quiet, hidden, doubleTap, overDrop;
        double dwell, pressedFor, nextTap, beg;
        int pouchCount;
        Point? fixedPlace;
        IntPtr perch;
        double ledge;
        DateTime quietUntil;
        public bool Quiet => settings.Quiet || DateTime.UtcNow < quietUntil;
        internal bool CanPlay => !Quiet && !quiet && (!hidden || !isOut);
        internal event Action? Placed;
        public void QuietForHour() => quietUntil = DateTime.UtcNow.AddHours(1);
        public void Resume() => quietUntil = default;

        public PetWindow(Settings settings, ISenses senses, IPouch pouch)
        {
            this.settings = settings;
            this.senses = senses;
            this.pouch = pouch;
            pouchCount = pouch.Items.Count;
            picture = new RenderThread(Present);
            pulse = new Pulse(Frame);

            Title = "볼따구";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            AllowsTransparency = true;
            Background = null;
            ShowInTaskbar = false;
            ShowActivated = false;
            Focusable = false;
            Topmost = true;
            Cursor = Cursors.Hand;
            Content = stage;
            AllowDrop = true;
            DragOver += FoodOver;
            DragLeave += (s, e) => { overDrop = false; brain.StopContact(); };
            Drop += FoodDrop;

            TakeSettings();
            settings.Changed += OnSettingsChanged;
        }

        /// 끌지 않고 눌렀다. 볼주머니를 열 자리로 햄스터의 화면 영역(물리 픽셀)을 넘긴다.
        public event Action<Rect>? Poked;
        /// 오른쪽 단추로 눌렀다.
        public event Action? MenuAsked;

        public void Feed() => beg = 5;

        internal bool CanNotify => IsVisible && isOut && !hidden && !quiet && !Quiet && !pressed && !overDrop;
        internal bool TryDeliver()
        {
            if (!CanNotify || brain.Visiting || beg > 0 || brain.View.Mood != Mood.Idle) return false;
            if (SystemParameters.ClientAreaAnimation) brain.Play(Mood.Delivery);
            return true;
        }
        internal string? LastProgram => (senses as Sense.WindowsSenses)?.LastProgram;

        /// 볼주머니에서 하나를 꺼냈다.
        public void Took() => brain.Took();

        /// 잠시 숨기거나 다시 부른다.
        public bool Out
        {
            get => isOut;
            set
            {
                if (!isOut && value) brain.Greet();
                isOut = value;
                if (handle != IntPtr.Zero) pulse.Pace(Smooth);
            }
        }

        /// 켜 두면 산책하거나 잠들지 않고 그 자리에 머문다. 볼주머니 창이 열려 있는 동안 쓴다.
        public bool Stay
        {
            get => brain.Stay;
            set => brain.Stay = value;
        }

        internal void Poke(Rect r) => Poked?.Invoke(r);
        internal void AskMenu() => MenuAsked?.Invoke();

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            handle = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(handle).AddHook(OnMessage);
            Desktop.StayInBackground(handle);

            // 처음 보이는 순간부터 제자리에 있도록 창이 뜨기 전에 한 번 놓는다.
            brain.Position = Desktop.Cursor();
            if (settings.StayWherePut && settings.PlaceX is double x && settings.PlaceY is double y)
            {
                var saved = new Point(x, y);
                if (Ease.Finite(saved) && Desktop.WorkArea(saved, out var area, out _) && area.Contains(saved))
                    fixedPlace = brain.Position = saved;
            }
            FindFloor();
            brain.Step(0, new SenseFrame(), floor, PixelSize, pouch.Fullness);
            brain.Greet();
            pulse.Pace(Smooth);
        }

        protected override void OnClosed(EventArgs e)
        {
            pulse.Dispose();
            picture.Dispose();
            settings.Changed -= OnSettingsChanged;
            base.OnClosed(e);
        }

        IntPtr OnMessage(IntPtr window, int message, IntPtr w, IntPtr l, ref bool handled)
        {
            if (message == 0x84 && !pressed && (!active || !Over(Desktop.Cursor())))
            {
                handled = true;
                return new IntPtr(-1);
            }
            if (message != Desktop.MouseActivateMessage) return IntPtr.Zero;
            handled = true;
            return new IntPtr(Desktop.NoActivate);
        }

        void OnSettingsChanged()
        {
            TakeSettings();
            if (handle != IntPtr.Zero) pulse.Pace(Smooth);
        }

        void TakeSettings()
        {
            coat = settings.Coat;
            size = settings.Size;
            brain.View.Expression = settings.Expression;
            brain.View.Accessory = settings.Accessory;
            brain.Style = settings;
            hideInFullScreen = settings.HideInFullScreen;
            if (!settings.StayWherePut) fixedPlace = null;
        }

        // ---- 한 프레임 ----

        void Frame(double passed)
        {
            var s = senses.Read();
            hidden = !isOut || ((s.Away || s.Scene == Scene.FullScreen) && hideInFullScreen);
            if (hidden)
            {
                Conceal();
                pulse.Pace(Hidden);
                return;
            }
            quiet = Quiet || s.Scene != Scene.Normal || s.Away;
            if (quiet)
            {
                if (pressed) LetGo();
                nextTap = 0;
                overDrop = false;
                s.Scene = Scene.Focus;
                beg = 0;
            }
            else if (s.Called.HasValue && !pressed) Call(s.Called.Value);
            FindFloor();
            brain.View.Coat = coat;
            brain.Hour = DateTime.Now.TimeOfDay.TotalHours;
            if (!quiet && pouchCount > 0 && pouch.Items.Count == 0) brain.Play(Mood.SpitOut);
            pouchCount = pouch.Items.Count;
            HandlePointer(s.Cursor, passed);
            brain.Step(passed, s, floor, PixelSize, pouch.Fullness);
            Draw(passed);
            if (!IsVisible) Show();

            sinceRise += passed;
            if (sinceRise >= RiseEvery && !s.Away)
            {
                sinceRise = 0;
                Desktop.RiseAboveTaskbar(handle);
            }

            pulse.Pace(Tempo(s.Cursor));
        }

        int Tempo(Point cursor)
        {
            if (quiet) return Sleepy;
            if (pressed || brain.Lively || brain.Visiting || beg > 0) return Smooth;
            if (brain.View.Mood == Mood.Sleep && !Area.Contains(cursor)) return Sleepy;
            if (brain.View.Mood == Mood.Idle && !Area.Contains(cursor)) return Calm;
            return Steady;
        }

        void Conceal()
        {
            if (!IsVisible) return;
            LetGo();
            nextTap = beg = 0;
            overDrop = false;
            brain.StopContact();
            active = false;
            dwell = 0;
            lastCursor = null;
            Desktop.LetMouseThrough(handle, true);
            Hide();
        }

        // ---- 자리 ----

        double PixelSize => size * floor.Scale;

        Rect Area => new Rect(corner.X, corner.Y, HamsterArt.Width * zoom, HamsterArt.Height * zoom);

        void FindFloor()
        {
            if (!quiet && !dragging && perch != IntPtr.Zero)
            {
                if (Desktop.Perch(perch, out var bounds))
                {
                    brain.Position.X += bounds.Left - ledge;
                    ledge = bounds.Left;
                    brain.Position.Y = bounds.Top;
                }
                else perch = IntPtr.Zero;
            }
            // 들고 있을 때는 커서가 있는 모니터를, 아니면 몸 한가운데가 있는 모니터를 따른다.
            // 발끝은 화면 맨 아랫줄에 걸쳐 옆 모니터로 읽힐 수 있다.
            var at = dragging ? Desktop.Cursor() : brain.Position - new Vector(0, PixelSize / 2);
            if (!Ease.Finite(at)) return;
            if (!Desktop.WorkArea(at, out var area, out var scale)) return;

            // 쳇바퀴까지 화면 안에 들어오도록 양쪽을 비워 둔다.
            var margin = Math.Min(0.9 * size * scale, area.Width / 2);
            floor = new Floor
            {
                Left = area.Left + margin,
                Right = area.Right - margin,
                Y = area.Bottom,
                Scale = scale,
            };
            if (quiet || dragging || brain.Visiting) return;
            if (perch != IntPtr.Zero && Desktop.Perch(perch, out var edge))
            {
                floor.Left = Math.Max(floor.Left, edge.Left + PixelSize * 0.38);
                floor.Right = Math.Min(floor.Right, edge.Right - PixelSize * 0.38);
                if (edge.Top >= area.Top + PixelSize && floor.Left <= floor.Right) floor.Y = edge.Top;
                else perch = IntPtr.Zero;
            }
            else if (fixedPlace is Point place)
            {
                floor.Left = floor.Right = Ease.Clamp(place.X, floor.Left, floor.Right);
                floor.Y = Ease.Clamp(place.Y, area.Top + PixelSize, area.Bottom);
            }
        }

        public void Call(Point target)
        {
            if (quiet || !Ease.Finite(target) || !Desktop.WorkArea(target, out var area, out var scale)) return;
            target = BoundPlace(target, area, size * scale);
            perch = IntPtr.Zero;
            Out = true;
            brain.Call(target);
        }

        void Draw(double passed)
        {
            zoom = PixelSize / HamsterArt.StandingHeight;
            corner = new Point(
                Math.Round(brain.Position.X - HamsterArt.Width / 2 * zoom),
                Math.Round(brain.Position.Y - HamsterArt.GroundY * zoom));
            picture.Request(brain.View, zoom, passed);
            if (dragging)
            {
                shownCorner = corner;
                Desktop.Place(handle, (int)corner.X, (int)corner.Y, (int)Math.Ceiling(Area.Width), (int)Math.Ceiling(Area.Height));
            }
        }

        void Present(BitmapSource bitmap, PetView view)
        {
            if (hidden || !isOut || bitmap.PixelWidth != Math.Ceiling(Area.Width) || bitmap.PixelHeight != Math.Ceiling(Area.Height)) return;
            shownCorner = corner;
            shownZoom = zoom;
            shownRig = new Rig(view);
            Desktop.Place(handle, (int)corner.X, (int)corner.Y, bitmap.PixelWidth, bitmap.PixelHeight);
            // 다른 모니터로 옮기면 배율이 바뀌므로 창을 놓은 다음에 묻는다.
            stage.Show(bitmap, VisualTreeHelper.GetDpi(this).DpiScaleX);
            if (!pressed) UpdateHitTarget(Over(Desktop.Cursor()));
        }

        bool Over(Point screen) => Part(screen) != BodyPart.None;

        BodyPart Part(Point screen)
        {
            if (shownRig == null || !Ease.Finite(screen)) return BodyPart.None;
            var p = (screen - shownCorner) / shownZoom;
            if (p.X < 0 || p.X > HamsterArt.Width || p.Y < 0 || p.Y > HamsterArt.Height) return BodyPart.None;
            return shownRig.PartAt(p.X - HamsterArt.Width / 2, HamsterArt.GroundY - p.Y);
        }

        // ---- 마우스 ----

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            var cursor = Desktop.Cursor();
            if (!active || !Over(cursor)) return;
            var part = Part(cursor);
            doubleTap = part == pressedPart && e.ClickCount == 2;
            pressedPart = part;
            pressedFor = 0;
            if (doubleTap) nextTap = 0;
            pressed = true;
            dragging = false;
            pressedAt = cursor;
            CaptureMouse();
            pulse.Pace(Smooth);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var cursor = Desktop.Cursor();
            if (!Ease.Finite(cursor)) return;
            if (pressed) MoveHeld(cursor);
        }

        void MoveHeld(Point cursor)
        {
            var delta = cursor - pressedAt;
            if (!dragging)
            {
                if (!pinch && delta.Length < DragThreshold * floor.Scale) return;
                var cheek = pressedPart == BodyPart.CheekL || pressedPart == BodyPart.CheekR;
                if (cheek && delta.Length < 0.48 * PixelSize && (pinch || pressedFor > 0.13))
                {
                    pinch = true;
                    brain.Pinch(pressedPart, delta / zoom);
                    return;
                }
                pinch = false;
                dragging = true;
                fixedPlace = null;
                perch = IntPtr.Zero;
                brain.Grab(pressedAt);
            }
            brain.Drag(cursor);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (!pressed) return;
            FinishPress(Desktop.Cursor());
        }

        void FinishPress(Point cursor)
        {
            MoveHeld(cursor);
            var poked = !dragging && !pinch;
            LetGo();
            if (!poked) return;
            if (nextTap > 0) OpenPendingPouch();
            if (doubleTap) brain.Trick();
            else if (brain.Tap(pressedPart)) nextTap = System.Windows.Forms.SystemInformation.DoubleClickTime / 1000.0;
        }

        void OpenPendingPouch()
        {
            nextTap = 0;
            var tall = PixelSize;
            Poke(new Rect(brain.Position.X - tall / 2, brain.Position.Y - tall, tall, tall));
        }

        protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseRightButtonUp(e);
            if (pressed || !active || !Over(Desktop.Cursor())) return;
            brain.Touch();
            AskMenu();
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!active || pressed || !Over(Desktop.Cursor())) return;
            brain.Play(e.Delta > 0 ? Mood.Roll : Mood.Dance);
            e.Handled = true;
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (pressed && !Desktop.LeftDown) FinishPress(Desktop.Cursor());
        }

        void HandlePointer(Point cursor, double dt)
        {
            var part = Part(cursor);
            var over = part != BodyPart.None;
            var delta = cursor - (lastCursor ?? cursor);
            lastCursor = cursor;
            if (pressed)
            {
                pressedFor += dt;
                if (Desktop.LeftDown) MoveHeld(cursor);
                else FinishPress(cursor);
            }
            if (!pressed && nextTap > 0 && (nextTap -= dt) <= 0 && !quiet) OpenPendingPouch();
            if (beg > 0)
            {
                beg -= dt;
                if (over || beg <= 0)
                {
                    beg = 0;
                    brain.StopContact();
                    brain.Feed();
                }
                else brain.Play(Mood.Beg, hold: 0.2);
            }
            if (!pressed)
            {
                var down = Desktop.LeftDown || Desktop.OtherDown;
                if (!over || quiet)
                {
                    dwell = 0;
                    if (!overDrop && beg <= 0 && brain.View.Mood != Mood.Tickle) brain.StopContact();
                }
                else
                {
                    dwell += dt;
                    if (!down && !overDrop && beg <= 0) brain.Hover(part, delta, dt);
                }
                UpdateHitTarget(over);
            }
        }

        void UpdateHitTarget(bool over)
        {
            if (!over || quiet) dwell = 0;
            active = !quiet && over && (!settings.StepAside || dwell >= 0.35 || overDrop);
            stage.Opacity = quiet || (over && !active) ? 0.52 : 1;
            Desktop.LetMouseThrough(handle, !active);
        }

        void FoodOver(object sender, DragEventArgs e)
        {
            overDrop = !quiet && Over(Desktop.Cursor()) && (e.AllowedEffects & DragDropEffects.Copy) != 0;
            if (overDrop) brain.Play(Mood.Open, hold: 0.5);
            e.Effects = overDrop ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        void FoodDrop(object sender, DragEventArgs e)
        {
            var accepted = overDrop && !quiet && Over(Desktop.Cursor()) && pouch.Put(e.Data);
            overDrop = false;
            brain.StopContact();
            if (!accepted) brain.Play(Mood.Full);
            e.Effects = accepted ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        void SetDown()
        {
            var pos = brain.Position;
            if (!settings.StayWherePut)
            {
                perch = Desktop.PerchAt(pos, PixelSize, handle);
                if (!Desktop.Perch(perch, out var bounds))
                {
                    perch = IntPtr.Zero;
                    brain.Release();
                    return;
                }
                ledge = bounds.Left;
                pos.Y = bounds.Top;
            }
            else
            {
                if (!Desktop.WorkArea(pos - new Vector(0, PixelSize / 2), out var area, out var scale))
                {
                    brain.Release();
                    return;
                }
                pos = BoundPlace(pos, area, size * scale);
                fixedPlace = pos;
                settings.PlaceX = pos.X;
                settings.PlaceY = pos.Y;
                Placed?.Invoke();
            }
            brain.Place(pos);
        }

        internal static Point BoundPlace(Point point, Rect area, double height)
        {
            var margin = Math.Min(area.Width / 2, height * 0.9);
            return new Point(Ease.Clamp(point.X, area.Left + margin, area.Right - margin),
                Ease.Clamp(point.Y, Math.Min(area.Bottom, area.Top + height), area.Bottom));
        }

        /// 누르기나 끌기를 끝낸다. 캡처를 놓으면 OnLostMouseCapture로 다시 들어오므로 상태를 먼저 비운다.
        void LetGo()
        {
            var wasDragging = dragging;
            pressed = false;
            dragging = false;
            if (pinch) brain.StopContact();
            pinch = false;
            if (IsMouseCaptured) ReleaseMouseCapture();
            if (wasDragging) SetDown();
        }
    }
}
