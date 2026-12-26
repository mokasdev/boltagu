using System;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace Boltagu.Art
{
    /// 미리 곱한 BGRA 그림의 크기를 바꾼다.
    static class Bitmaps
    {
        /// 정사각형 그림을 by분의 1로 줄인다.
        public static byte[] Shrink(byte[] from, int side, int by)
        {
            var small = side / by;
            var to = new byte[small * small * 4];
            for (int y = 0; y < small; y++)
            {
                for (int x = 0; x < small; x++)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        var sum = 0;
                        for (int dy = 0; dy < by; dy++)
                        {
                            for (int dx = 0; dx < by; dx++) sum += from[((y * by + dy) * side + x * by + dx) * 4 + c];
                        }
                        to[(y * small + x) * 4 + c] = (byte)((sum + by * by / 2) / (by * by));
                    }
                }
            }
            return to;
        }

        /// 잠가 둔 비트맵에 scale배로 늘려 적는다.
        public static unsafe void Stretch(byte[] from, int width, int height, WriteableBitmap to, double scale)
        {
            var target = (byte*)to.BackBuffer;
            var stride = to.BackBufferStride;
            int wide = to.PixelWidth, tall = to.PixelHeight;

            var left = new int[wide];
            var mix = new int[wide];
            for (int x = 0; x < wide; x++)
            {
                var at = Curve.Clamp((x + 0.5) / scale - 0.5, 0, width - 1.001);
                left[x] = (int)at * 4;
                mix[x] = (int)((at - (int)at) * 256);
            }

            Parallel.For(0, tall, y =>
            {
                var at = Curve.Clamp((y + 0.5) / scale - 0.5, 0, height - 1.001);
                var down = (int)((at - (int)at) * 256);
                fixed (byte* source = from)
                {
                    var upper = source + (int)at * width * 4;
                    var lower = upper + width * 4;
                    var row = target + y * stride;
                    for (int x = 0; x < wide; x++)
                    {
                        byte* a = upper + left[x], b = lower + left[x];
                        var across = mix[x];
                        for (int c = 0; c < 4; c++)
                        {
                            var high = a[c] * (256 - across) + a[c + 4] * across;
                            var low = b[c] * (256 - across) + b[c + 4] * across;
                            row[x * 4 + c] = (byte)((high * (256 - down) + low * down + 32768) >> 16);
                        }
                    }
                }
            });
        }
    }
}
