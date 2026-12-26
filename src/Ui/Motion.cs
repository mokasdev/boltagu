using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Boltagu.Ui
{
    /// 말풍선이 나고 드는 움직임. Windows에서 애니메이션을 꺼 두었으면 움직이지 않는다.
    internal static class Motion
    {
        const double Small = 0.94;

        static bool Wanted => SystemParameters.ClientAreaAnimation;

        /// 꼬리 끝에서 부풀어 오른다. 어디서부터인지는 RenderTransformOrigin이 정한다.
        public static void Appear(FrameworkElement root)
        {
            if (!Wanted) return;
            var length = TimeSpan.FromMilliseconds(170);
            var size = new ScaleTransform();
            root.RenderTransform = size;
            Run(size, ScaleTransform.ScaleXProperty, Small, 1, length);
            Run(size, ScaleTransform.ScaleYProperty, Small, 1, length);
            Run(root, UIElement.OpacityProperty, 0, 1, length);
        }

        public static void Vanish(FrameworkElement root, Action gone)
        {
            if (!Wanted)
            {
                gone();
                return;
            }
            var length = TimeSpan.FromMilliseconds(110);
            var size = new ScaleTransform();
            root.RenderTransform = size;
            Run(size, ScaleTransform.ScaleXProperty, 1, Small, length);
            Run(size, ScaleTransform.ScaleYProperty, 1, Small, length);
            Run(root, UIElement.OpacityProperty, root.Opacity, 0, length, gone);
        }

        /// 기뻐서 두 번 폴짝 뛴다.
        public static void Hop(FrameworkElement what)
        {
            if (!Wanted) return;
            var place = new TranslateTransform();
            what.RenderTransform = place;
            var jump = new DoubleAnimationUsingKeyFrames();
            Add(jump, 0, 0, EasingMode.EaseIn);
            Add(jump, 150, -7, EasingMode.EaseOut);
            Add(jump, 300, 0, EasingMode.EaseIn);
            Add(jump, 410, -4, EasingMode.EaseOut);
            Add(jump, 520, 0, EasingMode.EaseIn);
            place.BeginAnimation(TranslateTransform.YProperty, jump);
        }

        static void Add(DoubleAnimationUsingKeyFrames jump, double at, double to, EasingMode ease)
        {
            var time = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(at));
            jump.KeyFrames.Add(new EasingDoubleKeyFrame(to, time, new QuadraticEase { EasingMode = ease }));
        }

        static void Run(IAnimatable what, DependencyProperty property, double from, double to, TimeSpan length, Action? done = null)
        {
            var change = new DoubleAnimation(from, to, length) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            if (done != null) change.Completed += (s, e) => done();
            what.BeginAnimation(property, change);
        }
    }
}
