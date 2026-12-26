using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Boltagu.Ui
{
    /// 진짜 얼굴을 그릴 수 없을 때 쓰는 납작한 얼굴. 그래픽 장치가 없어도 되도록 픽셀을 직접 칠한다.
    internal static class SpareFace
    {
        const uint Eye = 0x3B2A22, Nose = 0xD9826F, InnerEar = 0xF2B8A6, White = 0xFFFBF4;

        public static BitmapSource Draw(Coat coat, int pixels)
        {
            Colors(coat, out var fur, out var ear, out var line, out var patch);
            var canvas = new Canvas(pixels);
            foreach (var side in new[] { -1, 1 })
            {
                canvas.Oval(0.5 + side * 0.28, 0.27, 0.15, 0.15, line);
                canvas.Oval(0.5 + side * 0.28, 0.27, 0.12, 0.12, ear);
                canvas.Oval(0.5 + side * 0.28, 0.28, 0.07, 0.07, InnerEar);
            }
            canvas.Oval(0.5, 0.56, 0.47, 0.37, line);
            canvas.Oval(0.5, 0.56, 0.44, 0.34, fur);
            canvas.Oval(0.5, 0.71, 0.24, 0.17, White);
            foreach (var side in new[] { -1, 1 })
            {
                canvas.Oval(0.5 + side * 0.2, 0.51, 0.11, 0.12, patch);
                canvas.Oval(0.5 + side * 0.2, 0.51, 0.065, 0.075, Eye);
                canvas.Oval(0.5 + side * 0.2 + 0.02, 0.485, 0.02, 0.02, White);
            }
            canvas.Oval(0.5, 0.65, 0.055, 0.04, Nose);
            return canvas.Finish();
        }

        static void Colors(Coat coat, out uint fur, out uint ear, out uint line, out uint patch)
        {
            switch (coat)
            {
                case Coat.Cream:
                    fur = ear = patch = 0xFBE3BD;
                    line = 0xB98A5A;
                    break;
                case Coat.Gray:
                    fur = ear = patch = 0xB4B9C6;
                    line = 0x646A7C;
                    break;
                case Coat.Panda:
                    fur = White;
                    ear = line = patch = 0x5A5058;
                    break;
                default:
                    fur = ear = patch = 0xF3B562;
                    line = 0xA9692C;
                    break;
            }
        }

        sealed class Canvas
        {
            readonly int side;
            readonly double[] paint;

            public Canvas(int side)
            {
                this.side = side;
                paint = new double[side * side * 4];
            }

            /// 자리와 크기는 그림 한 변을 1로 본 값이다. 가장자리 한 픽셀은 걸친 만큼만 칠한다.
            public void Oval(double x, double y, double wide, double tall, uint color)
            {
                for (var row = 0; row < side; row++)
                {
                    for (var column = 0; column < side; column++)
                    {
                        var dx = ((column + 0.5) / side - x) / wide;
                        var dy = ((row + 0.5) / side - y) / tall;
                        var outside = (Math.Sqrt(dx * dx + dy * dy) - 1) * Math.Min(wide, tall) * side;
                        var cover = Math.Max(0, Math.Min(1, 0.5 - outside));
                        if (cover > 0) Blend((row * side + column) * 4, color, cover);
                    }
                }
            }

            void Blend(int at, uint color, double cover)
            {
                for (var i = 0; i < 3; i++)
                {
                    paint[at + i] = paint[at + i] * (1 - cover) + (color >> (i * 8) & 0xFF) * cover;
                }
                paint[at + 3] = paint[at + 3] * (1 - cover) + 255 * cover;
            }

            public BitmapSource Finish()
            {
                var bytes = new byte[paint.Length];
                for (var i = 0; i < bytes.Length; i++) bytes[i] = (byte)Math.Round(paint[i]);
                var bitmap = BitmapSource.Create(side, side, 96, 96, PixelFormats.Pbgra32, null, bytes, side * 4);
                bitmap.Freeze();
                return bitmap;
            }
        }
    }
}
