using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Boltagu.Art
{
    /// 3D 햄스터를 그림으로 내놓는다. 좌표 단위는 화면 그림의 단위이고, 바닥 한가운데가 (Width / 2, GroundY)이다.
    public static class HamsterArt
    {
        public const double Width = 260, Height = 240, GroundY = 205;
        /// 서 있을 때의 키. 설정의 크기를 배율로 바꿀 때 쓴다.
        public const double StandingHeight = 120;

        /// 그래픽카드 없이 그릴 때 한 단위에 쓰는 픽셀의 한도. 이보다 크면 작게 그려서 늘린다.
        const double SoftwareDetail = 0.75;

        /// 지금 모습을 그린다. 크기가 같으면 넘겨받은 비트맵을 다시 쓰고, 아니면 새로 만든다. 비트맵을 만든 스레드에서 부른다.
        public static WriteableBitmap Render(PetView v, double pixelsPerUnit, WriteableBitmap? reuse = null) => Render(v, pixelsPerUnit, reuse, null);

        /// viewer가 있으면 GpuCanvas.RenderBehind로 그려서 한 프레임 전의 모습이 나올 수 있다.
        internal static WriteableBitmap Render(PetView v, double pixelsPerUnit, WriteableBitmap? reuse, object? viewer)
        {
            var width = (int)Math.Ceiling(Width * pixelsPerUnit);
            var height = (int)Math.Ceiling(Height * pixelsPerUnit);
            var picture = reuse;
            if (picture == null || picture.PixelWidth != width || picture.PixelHeight != height)
            {
                picture = new WriteableBitmap(width, height, 96, 96, PixelFormats.Pbgra32, null);
            }

            var rig = new Rig(v);
            picture.Lock();
            try
            {
                if (GpuCanvas.Shared.Software && pixelsPerUnit > SoftwareDetail)
                {
                    RenderSmall(rig, picture, pixelsPerUnit);
                }
                else
                {
                    var constants = rig.Pack(-Width / 2, GroundY, 1 / pixelsPerUnit, false);
                    Draw(viewer, constants, width, height, picture.BackBuffer, picture.BackBufferStride);
                }
                picture.AddDirtyRect(new Int32Rect(0, 0, width, height));
            }
            finally
            {
                picture.Unlock();
            }
            return picture;
        }

        /// 마우스로 잡거나 누를 수 있는 몸통 영역.
        public static bool Hit(PetView v, Point p) => PartAt(v, p) != BodyPart.None;

        /// 이 점에서 가장 앞에 보이는 몸의 부위. 몸 밖이면 None이다.
        public static BodyPart PartAt(PetView v, Point p) => new Rig(v).PartAt(p.X - Width / 2, GroundY - p.Y);

        /// 얼굴만 담은 아이콘. 얼려 두어서 어느 스레드에서나 쓸 수 있다.
        public static ImageSource Icon(Coat coat, int pixels) => Portrait(coat, pixels, null);

        public static BitmapSource CornerIcon(Coat coat, int pixels, Expression expression) =>
            Portrait(coat, pixels, expression);

        static BitmapSource Portrait(Coat coat, int pixels, Expression? peek)
        {
            // 작은 아이콘은 크게 그려서 줄여야 눈과 외곽선이 또렷하다.
            var fine = 1;
            while (pixels * fine < 96) fine++;
            var side = pixels * fine;

            // 작을수록 눈과 외곽선을 키우고 수염은 뺀다.
            var tiny = Curve.Unit((48.0 - pixels) / 32);
            var across = peek.HasValue ? 105 - 5 * tiny : 112 - 6 * tiny;
            var rig = peek.HasValue ? Rig.Peek(coat, tiny, peek.Value) : Rig.Portrait(coat, tiny);
            var constants = rig.Pack(peek.HasValue ? -90 + tiny : -across / 2,
                peek.HasValue ? 105 + tiny : across / 2 + 4.5, across / side, false, Rig.Outline + 1.2 * tiny);

            var large = new byte[side * side * 4];
            var pinned = GCHandle.Alloc(large, GCHandleType.Pinned);
            try
            {
                Draw(null, constants, side, side, pinned.AddrOfPinnedObject(), side * 4);
            }
            finally
            {
                pinned.Free();
            }

            var icon = BitmapSource.Create(pixels, pixels, 96, 96, PixelFormats.Pbgra32, null, Bitmaps.Shrink(large, side, fine), pixels * 4);
            icon.Freeze();
            return icon;
        }

        static void Draw(object? viewer, float[] constants, int width, int height, IntPtr target, int stride)
        {
            var shader = GpuShader.Load("hamster");
            if (viewer == null) GpuCanvas.Shared.Render(shader, constants, width, height, target, stride);
            else GpuCanvas.Shared.RenderBehind(viewer, shader, constants, width, height, target, stride);
        }

        static void RenderSmall(Rig rig, WriteableBitmap picture, double pixelsPerUnit)
        {
            var scale = pixelsPerUnit / SoftwareDetail;
            var width = (int)Math.Ceiling(picture.PixelWidth / scale);
            var height = (int)Math.Ceiling(picture.PixelHeight / scale);
            var small = new byte[width * height * 4];
            var pinned = GCHandle.Alloc(small, GCHandleType.Pinned);
            try
            {
                var constants = rig.Pack(-Width / 2, GroundY, 1 / SoftwareDetail, true);
                Draw(null, constants, width, height, pinned.AddrOfPinnedObject(), width * 4);
            }
            finally
            {
                pinned.Free();
            }
            Bitmaps.Stretch(small, width, height, picture, scale);
        }
    }
}
