using System;
using System.Collections.Generic;
using static Boltagu.Art.Curve;

namespace Boltagu.Art
{
    /// 햄스터 둘레에 떠다니는 것 하나. 좌표는 카메라 좌표이고 원점은 바닥 한가운데다.
    readonly struct Floater
    {
        public const double Note = 1, Heart = 2, Snore = 3, Chip = 4;

        public readonly double X, Y, Size, Kind, Angle, Alpha;

        public Floater(double kind, double x, double y, double size, double angle, double alpha)
        {
            Kind = kind;
            X = x;
            Y = y;
            Size = size;
            Angle = angle;
            Alpha = alpha;
        }
    }

    /// 음표, 하트, z, 튀는 부스러기.
    static class Floaters
    {
        /// 셰이더가 그릴 수 있는 개수.
        public const int Most = 8;

        public static List<Floater> At(PetView v)
        {
            var all = new List<Floater>();
            var weight = Motion.Weight(v.MoodTime);
            Add(all, v, v.Mood, v.MoodTime, weight);
            if (weight < 1) Add(all, v, v.Before, v.BeforeTime + v.MoodTime, 1 - weight);
            all.RemoveAll(f => f.Alpha < 0.01);
            if (all.Count > Most) all.RemoveRange(Most, all.Count - Most);
            return all;
        }

        static void Add(List<Floater> to, PetView v, Mood mood, double t, double weight)
        {
            var side = Math.Abs(v.Facing) < 0.03 ? 1 : Clamp(v.Facing * 3, -1, 1);
            switch (mood)
            {
                case Mood.Dance:
                case Mood.Sing:
                    for (int i = 0; i < 3; i++)
                    {
                        if (!Cycle(t - 0.25, 2.1, i / 3.0, out var life, out var turn)) continue;
                        var way = side * (turn % 2 == 0 ? 1 : -1);
                        var x = way * (50 + 30 * life + 7 * Wave(life, 1.3, 0.1 * i));
                        var size = 10.5 * Puff(life);
                        to.Add(new Floater(Floater.Note, x, 100 + 72 * life, size, 0.18 * Wave(life, 1.6, i * 0.3), weight * Fade(life)));
                    }
                    break;

                case Mood.Nuzzle:
                case Mood.ChinUp:
                case Mood.Tickle:
                case Mood.Petted:
                    for (int i = 0; i < 3; i++)
                    {
                        if (!Cycle(t - 0.1, 1.5, i / 3.0, out var life, out var turn)) continue;
                        var way = (i - 1) + 0.35 * (turn % 2 == 0 ? 1 : -1);
                        var x = 40 * way + 5 * Wave(life, 1.2, i * 0.37);
                        to.Add(new Floater(Floater.Heart, x, 122 + 58 * life, (10.5 - 1.5 * (i % 2)) * Puff(life), 0.16 * Wave(life, 1.1, i * 0.4), weight * Fade(life)));
                    }
                    break;

                case Mood.Sleep:
                    for (int i = 0; i < 3; i++)
                    {
                        if (!Cycle(t - 0.4, 3.6, i / 3.0, out var life, out _)) continue;
                        var x = side * (34 + 40 * life) + 5 * Wave(life, 1.1);
                        to.Add(new Floater(Floater.Snore, x, 84 + 84 * life, (6 + 6 * life) * Rise(life, 0, 0.12), -0.2 + 0.18 * Wave(life, 1), weight * Fade(life)));
                    }
                    break;

                case Mood.Burrow:
                    Spray(to, t, 0.22, 0.95, weight, i => side * (18 + 9 * (i % 3)), 26, i => (i % 2 == 0 ? 1 : -1) * (46 + 17 * (i % 4)), 150);
                    break;

                case Mood.Wake:
                    Spray(to, t, 0.10, 0.62, weight, i => (i % 2 == 0 ? 1 : -1) * (24 + 5 * (i % 3)), 62, i => (i % 2 == 0 ? 1 : -1) * (62 + 20 * (i % 3)), 125);
                    break;

                case Mood.Cheer:
                case Mood.HighFive:
                    var leap = Hill(t, 0.24, 0.42, 0.74, 1.22);
                    for (int i = -1; i <= 1; i += 2)
                        to.Add(new Floater(6, i * (48 + t * 15), 102 + t * 30, 8 * leap, t * i, leap * weight));
                    break;
                case Mood.Sneeze:
                    var puff = Hill(t, 0.88, 0.96, 1.04, 1.24);
                    to.Add(new Floater(5, side * (38 + 54 * t), 58 - 16 * t, 13 * puff, 0, puff * weight));
                    break;
                case Mood.Eat:
                    Spray(to, t, 0.4, 2.3, weight, i => side * 27 + 5 * (i % 3 - 1), 33, i => side * 8 + 13 * (i % 3 - 1), 26, 0.5);
                    break;
            }
        }

        /// period마다 되풀이되는 것의 이번 수명(0~1)과 몇 번째인지. 아직 시작하지 않았으면 false.
        static bool Cycle(double t, double period, double shift, out double life, out int turn)
        {
            var at = t / period - shift;
            turn = (int)(Math.Max(at, 0) % 1000);
            life = at - Math.Floor(at);
            return at >= 0;
        }

        static double Puff(double life) => Rise(life, 0, 0.12) * (1 + 0.15 * Hill(life, 0.05, 0.13, 0.13, 0.25));

        static double Fade(double life) => 1 - Rise(life, 0.68, 1);

        /// from과 to 사이에 부스러기를 쏘아 올린다. 하나가 떨어지고 나면 같은 자리를 다시 쓴다.
        static void Spray(List<Floater> to, double t, double from, double until, double weight, Func<int, double> x, double y, Func<int, double> speed, double jump, double scale = 1)
        {
            const double Life = 0.55, Gravity = 520;
            for (int slot = 0; slot < 6; slot++)
            {
                var first = from + slot * Life / 6;
                if (t < first) continue;
                var round = (int)Math.Min((t - first) / Life, 1000);
                var start = first + round * Life;
                if (start > until) continue;
                var age = t - start;
                var i = slot + round * 5;
                var high = Math.Max(3, y + jump * (0.75 + 0.12 * (i % 4)) * age - Gravity * 0.5 * age * age);
                var alpha = weight * Rise(age, 0, 0.04) * (1 - Rise(age, 0.42, Life));
                to.Add(new Floater(Floater.Chip, x(i) + speed(i) * age, high, (5.5 + 1.2 * (i % 3)) * scale, i * 1.9 + (i % 2 == 0 ? 9 : -9) * age, alpha));
            }
        }
    }
}
