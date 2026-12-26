using System;
using System.Collections.Generic;

namespace Boltagu.Life
{
    /// 혼자 있을 때 다음에 할 짓을 고른다. 방금 한 짓일수록 덜 고른다.
    sealed class Whims
    {
        public struct Scene
        {
            /// 자리를 옮기지 않는다.
            public bool Lingering;
            public bool Late;
            public bool Drowsy;
            public double Cheeks;
            public double Tired;
            public Personality Personality;
            public Mood Favorite;
        }

        /// 한 번 한 짓은 이만큼 다른 짓을 하는 사이에 서서히 다시 끌린다.
        const int Memory = 6;

        readonly Random random;
        readonly Dictionary<Mood, int> turnOf = new Dictionary<Mood, int>();
        int turn;

        public Whims(Random random) => this.random = random;

        /// Mood.Idle은 다른 쪽으로 돌아앉는 것이다.
        public Mood Next(Scene scene)
        {
            var choices = Weigh(scene);
            var total = 0.0;
            foreach (var choice in choices) total += choice.Value;
            var pick = random.NextDouble() * total;

            var chosen = Mood.LookAround;
            foreach (var choice in choices)
            {
                chosen = choice.Key;
                pick -= choice.Value;
                if (pick < 0) break;
            }
            turn++;
            turnOf[chosen] = turn;
            return chosen;
        }

        List<KeyValuePair<Mood, double>> Weigh(Scene scene)
        {
            var list = new List<KeyValuePair<Mood, double>>();
            void Add(Mood mood, double weight)
            {
                if (scene.Personality == Personality.Calm)
                {
                    if (mood == Mood.Walk || mood == Mood.Dance || mood == Mood.Roll) weight *= 0.3;
                    if (mood == Mood.Groom || mood == Mood.Flop || mood == Mood.Stretch) weight *= 2;
                }
                if (scene.Personality == Personality.Playful &&
                    (mood == Mood.Roll || mood == Mood.Dance || mood == Mood.Wave)) weight += 10;
                if (scene.Personality == Personality.Curious &&
                    (mood == Mood.Sniff || mood == Mood.LookAround || mood == Mood.Walk)) weight *= 2;
                if (mood != Mood.Idle && mood == scene.Favorite) weight += 28;
                weight *= Freshness(mood);
                if (weight > 0) list.Add(new KeyValuePair<Mood, double>(mood, weight));
            }

            Add(Mood.Walk, scene.Lingering ? 0 : 30 * (1 - 0.6 * scene.Tired));
            Add(Mood.LookAround, 20);
            Add(Mood.Groom, 17);
            Add(Mood.Sniff, 11);
            Add(Mood.Scratch, 9);
            Add(Mood.Idle, 8);
            Add(Mood.Yawn, 2.5 + (scene.Late ? 14 : 0) + (scene.Drowsy ? 14 : 0));
            Add(Mood.Flop, 3 + 12 * scene.Tired);
            Add(Mood.Count, scene.Cheeks > 0.05 ? 7 : 0);
            Add(Mood.Roll, 2.5);
            Add(Mood.Stretch, 2);
            Add(Mood.Sneeze, 0.8);
            Add(Mood.Dance, 0.6);
            Add(Mood.Wave, 0);
            return list;
        }

        double Freshness(Mood mood)
        {
            if (!turnOf.TryGetValue(mood, out var at)) return 1;
            // 바로 이어서는 절대 되풀이하지 않는다.
            return Math.Min(1, (turn - at) / (double)Memory);
        }
    }
}
