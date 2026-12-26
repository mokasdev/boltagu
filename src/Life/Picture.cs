using System;
using System.Windows.Media.Imaging;

namespace Boltagu.Life
{
    delegate WriteableBitmap Painter(PetView view, double pixelsPerUnit, WriteableBitmap? reuse);

    /// 햄스터 그림을 받아 온다. 그리지 못하면 마지막 그림을 그대로 두고 잠시 뒤에 다시 해 본다.
    sealed class Picture
    {
        /// 그래픽 장치가 돌아올 때까지 매 프레임 헛일을 하지 않게 한다.
        const double RetryAfter = 1;

        readonly Painter paint;
        readonly Action<Exception> report;
        WriteableBitmap? reuse;
        double wait;
        bool reported;

        public Picture(Painter paint, Action<Exception> report)
        {
            this.paint = paint;
            this.report = report;
        }

        /// 마지막으로 제대로 그린 그림.
        public WriteableBitmap? Latest { get; private set; }
        public PetView? Painted { get; private set; }

        public void Paint(PetView view, double pixelsPerUnit, double passed)
        {
            wait -= passed;
            if (wait > 0) return;
            try
            {
                reuse = paint(view, pixelsPerUnit, reuse);
                Latest = reuse;
                Painted = view;
            }
            catch (Exception e)
            {
                // 그리다 만 비트맵은 잠긴 채일 수 있어서 다시 쓰지 않는다.
                reuse = null;
                wait = RetryAfter;
                if (reported) return;
                reported = true;
                report(e);
            }
        }
    }
}