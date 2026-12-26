using System;
using System.Windows;

namespace Boltagu.Ui
{
    /// 말풍선이 놓일 자리. 모두 물리 픽셀이다.
    internal struct Spot
    {
        public Rect Card;
        /// 말풍선이 대상보다 아래에 있어서 꼬리가 위로 난다.
        public bool Under;
        /// 카드 왼쪽 끝에서 꼬리 끝까지의 거리.
        public double Tail;
    }

    internal static class Placement
    {
        /// 대상과 화면 끝에서 띄우는 거리와 꼬리가 모서리에 닿지 않을 거리, 96dpi 기준.
        const double Gap = 4, Edge = 8, Corner = 30;

        /// 최소한 제목과 항목 한 줄은 보여야 한다.
        const double Shortest = 100;

        /// 카드가 이보다 크지 않으면 작업 영역을 넘지 않는다. 자리가 넉넉하면 대상도 가리지 않는다.
        public static Size Limit(Rect target, Rect work, double scale)
        {
            var edges = 2 * Edge * scale;
            var beside = Math.Max(Above(target, work, scale), Below(target, work, scale));
            var height = Math.Max(beside, Math.Min(Shortest * scale, work.Height - edges));
            return new Size(Math.Max(1, work.Width - edges), Math.Max(1, height));
        }

        public static Spot Near(Rect target, Size card, Rect work, double scale)
        {
            var edge = Edge * scale;
            var above = Above(target, work, scale);
            var under = card.Height > above && Below(target, work, scale) > above;
            var center = target.Left + target.Width / 2;
            var top = under ? target.Bottom + Gap * scale : target.Top - Gap * scale - card.Height;
            var left = Within(center - card.Width / 2, work.Left + edge, work.Right - edge - card.Width);
            top = Within(top, work.Top + edge, work.Bottom - edge - card.Height);
            return new Spot
            {
                Card = new Rect(Math.Round(left), Math.Round(top), card.Width, card.Height),
                Under = under,
                Tail = Tail(center, Math.Round(left), card.Width, scale),
            };
        }

        /// 대상이 움직여도 꼬리는 카드의 둥근 모서리를 넘지 않는다.
        public static double Tail(double center, double left, double width, double scale)
        {
            return Within(center - left, Corner * scale, width - Corner * scale);
        }

        static double Above(Rect target, Rect work, double scale)
        {
            return Math.Min(target.Top, work.Bottom) - Gap * scale - Edge * scale - work.Top;
        }

        static double Below(Rect target, Rect work, double scale)
        {
            return work.Bottom - Edge * scale - Gap * scale - Math.Max(target.Bottom, work.Top);
        }

        static double Within(double value, double min, double max) => Math.Max(min, Math.Min(max, value));
    }
}
