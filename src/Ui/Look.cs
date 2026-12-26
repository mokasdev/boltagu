using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Boltagu.Art;

namespace Boltagu.Ui
{
    /// 창들이 함께 쓰는 색, 글자, 작은 부품.
    internal static class Look
    {
        static readonly ResourceDictionary Parts = (ResourceDictionary)XamlReader.Parse(LookParts.Xaml);

        static readonly FontFamily Font = new FontFamily("Malgun Gothic, Segoe UI");

        public static Brush Paper => Paint("Paper");
        public static Brush Line => Paint("Line");
        public static Brush Tint => Paint("Tint");
        public static Brush Ink => Paint("Ink");
        public static Brush SoftInk => Paint("SoftInk");
        public static Brush Accent => Paint("Accent");

        static Brush Paint(string name) => (Brush)Parts[name];

        public static Style Style(string name) => (Style)Parts[name];

        /// 창의 가장 바깥 요소에 글꼴과 부품 모양을 물려준다.
        public static void Dress(FrameworkElement root)
        {
            root.Resources.MergedDictionaries.Add(Parts);
            TextElement.SetFontFamily(root, Font);
            TextElement.SetFontSize(root, 13);
            TextElement.SetForeground(root, Ink);
            root.UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(root, TextFormattingMode.Ideal);
        }

        public static TextBlock Words(string text, double size = 13, bool bold = false, bool soft = false)
        {
            var words = new TextBlock
            {
                Text = text,
                FontSize = size,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = Math.Round(size * 1.5),
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            };
            if (bold) words.FontWeight = FontWeights.Bold;
            if (soft) words.Foreground = SoftInk;
            return words;
        }

        /// 도형 하나로 그린 작은 그림. data는 16×16 칸 안의 선이다.
        public static Path Sign(string data, Brush stroke, double size = 16)
        {
            return new Path
            {
                Data = Geometry.Parse(data),
                Stroke = stroke,
                StrokeThickness = 1.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Width = 16,
                Height = 16,
                LayoutTransform = new ScaleTransform(size / 16, size / 16),
            };
        }

        /// 네 배로 그려 두어 확대 비율이 높은 화면에서도 흐려지지 않는다.
        public static Image Face(Faces faces, Coat coat, double size, Window owner)
        {
            var face = new Image { Width = size, Height = size };
            RenderOptions.SetBitmapScalingMode(face, BitmapScalingMode.HighQuality);
            var wish = faces.Show(coat, (int)(size * 4), b => face.Source = b);
            owner.Closed += (s, e) => wish.Dispose();
            return face;
        }

        /// 어떤 그림이든 정사각형 비트맵으로 바꾼다.
        public static BitmapSource Raster(ImageSource source, int pixels)
        {
            if (source is BitmapSource ready && ready.PixelWidth == pixels && ready.PixelHeight == pixels) return ready;
            var visual = new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
            using (var g = visual.RenderOpen())
            {
                g.DrawImage(source, new Rect(0, 0, pixels, pixels));
            }
            var bitmap = new RenderTargetBitmap(pixels, pixels, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }
    }
}
