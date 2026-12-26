using System.Diagnostics;
using System.Windows.Media.Imaging;

namespace Boltagu.Art
{
    /// 쉬지 않고 움직이는 햄스터 그림. 빠르게 이어 그릴 때는 한 프레임 전의 그림을 받아 그래픽카드를 기다리지 않는다.
    sealed class LiveHamster
    {
        /// 이보다 뜸하게 부르면 움직임이 느리거나 한동안 숨어 있던 것이다. 그때는 지금 모습을 기다려 받는다.
        const long LongestGap = 40;

        readonly Stopwatch since = new Stopwatch();
        object? viewer;

        public WriteableBitmap Render(PetView view, double pixelsPerUnit, WriteableBitmap? reuse)
        {
            var quick = since.IsRunning && since.ElapsedMilliseconds < LongestGap;
            since.Restart();
            // 다시 빨라질 때 새 viewer를 써야 멈추기 전에 보내 둔 옛 그림을 받지 않는다.
            viewer = quick ? viewer ?? new object() : null;
            return HamsterArt.Render(view, pixelsPerUnit, reuse, viewer);
        }
    }
}
