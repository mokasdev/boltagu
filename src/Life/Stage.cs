using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Boltagu.Life
{
    /// 비트맵의 한 점을 화면의 한 점에 그대로 올린다.
    sealed class Stage : FrameworkElement
    {
        readonly DrawingVisual picture = new DrawingVisual();
        BitmapSource? shown;
        double scale;

        public Stage()
        {
            // 확대 비율을 되돌리는 계산에 남는 소수점 때문에 흐려지지 않게 한다.
            RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.NearestNeighbor);
            RenderOptions.SetEdgeMode(picture, EdgeMode.Aliased);
            AddVisualChild(picture);
        }

        protected override int VisualChildrenCount => 1;

        protected override Visual GetVisualChild(int index) => picture;

        /// 어디를 잡을 수 있는지는 창이 HamsterArt.Hit으로 정하므로 여기서는 모두 받는다.
        protected override HitTestResult HitTestCore(PointHitTestParameters p) => new PointHitTestResult(this, p.HitPoint);

        /// scale은 WPF가 이 창을 확대하는 비율. 같은 비트맵의 내용이 바뀐 것은 WPF가 알아서 다시 그린다.
        public void Show(BitmapSource bitmap, double scale)
        {
            if (shown == bitmap && this.scale == scale) return;
            shown = bitmap;
            this.scale = scale;
            using (var g = picture.RenderOpen())
            {
                g.DrawImage(bitmap, new Rect(0, 0, bitmap.PixelWidth / scale, bitmap.PixelHeight / scale));
            }
        }
    }
}