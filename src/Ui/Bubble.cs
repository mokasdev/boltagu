using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Boltagu.Ui
{
    /// 꼬리가 달린 둥근 카드.
    internal sealed class Bubble : Decorator
    {
        public const double TailHeight = 10;
        const double TailHalf = 11, Radius = 18;

        double tail = 60;
        bool under;

        /// 카드 왼쪽 끝에서 꼬리 끝까지의 거리.
        public double Tail
        {
            get => tail;
            set
            {
                if (Math.Abs(tail - value) < 0.1) return;
                tail = value;
                InvalidateVisual();
            }
        }

        /// 꼬리가 위쪽에 난다.
        public bool Under
        {
            get => under;
            set
            {
                if (under == value) return;
                under = value;
                InvalidateArrange();
                InvalidateVisual();
            }
        }

        protected override Size MeasureOverride(Size limit)
        {
            Child.Measure(new Size(limit.Width, Math.Max(0, limit.Height - TailHeight)));
            return new Size(Child.DesiredSize.Width, Child.DesiredSize.Height + TailHeight);
        }

        protected override Size ArrangeOverride(Size size)
        {
            Child.Arrange(new Rect(0, Under ? TailHeight : 0, size.Width, Math.Max(0, size.Height - TailHeight)));
            return size;
        }

        protected override void OnRender(DrawingContext g)
        {
            if (ActualWidth < Radius * 2 || ActualHeight < Radius * 2 + TailHeight) return;
            g.DrawGeometry(Look.Paper, new Pen(Look.Line, 1), Outline());
        }

        Geometry Outline()
        {
            // 1픽셀 선이 두 픽셀에 걸쳐 흐려지지 않게 반 칸 들인다.
            var left = 0.5;
            var right = ActualWidth - 0.5;
            var top = (Under ? TailHeight : 0) + 0.5;
            var bottom = ActualHeight - (Under ? 0 : TailHeight) - 0.5;
            var round = new Size(Radius, Radius);
            var shape = new StreamGeometry();
            using (var g = shape.Open())
            {
                g.BeginFigure(new Point(left + Radius, top), true, true);
                if (Under) AddTail(g, top, 1);
                g.LineTo(new Point(right - Radius, top), true, false);
                g.ArcTo(new Point(right, top + Radius), round, 0, false, SweepDirection.Clockwise, true, false);
                g.LineTo(new Point(right, bottom - Radius), true, false);
                g.ArcTo(new Point(right - Radius, bottom), round, 0, false, SweepDirection.Clockwise, true, false);
                if (!Under) AddTail(g, bottom, -1);
                g.LineTo(new Point(left + Radius, bottom), true, false);
                g.ArcTo(new Point(left, bottom - Radius), round, 0, false, SweepDirection.Clockwise, true, false);
                g.LineTo(new Point(left, top + Radius), true, false);
                g.ArcTo(new Point(left + Radius, top), round, 0, false, SweepDirection.Clockwise, true, false);
            }
            shape.Freeze();
            return shape;
        }

        /// 끝이 둥근 꼬리. way는 선이 나아가는 방향이고 꼬리는 카드 바깥으로 난다.
        void AddTail(StreamGeometryContext g, double edge, double way)
        {
            var tip = edge - way * TailHeight;
            g.LineTo(new Point(Tail - way * TailHalf, edge), true, false);
            g.LineTo(new Point(Tail - way * 3, tip + way * 2.5), true, true);
            g.QuadraticBezierTo(new Point(Tail, tip), new Point(Tail + way * 3, tip + way * 2.5), true, true);
            g.LineTo(new Point(Tail + way * TailHalf, edge), true, true);
        }
    }
}
