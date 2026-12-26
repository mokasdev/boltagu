using System;
using System.Windows;

namespace Boltagu.Life
{
    public sealed partial class Brain
    {
        double contactLeft, insistence, surpriseAfter;
        Vector previousMotion;
        double strokeDistance;
        BodyPart previousPart;
        bool resting;
        Point? visit;
        Point departure;
        double travel, journey;
        public bool Visiting => visit.HasValue;
        public bool AtDestination => visit.HasValue && travel >= journey && journey > 0;

        public void Call(Point point)
        {
            if (View.Mood == Mood.Held || !Ease.Finite(point)) return;
            CancelPlay();
            justReleased = false;
            visit = point;
            departure = Position;
            travel = 0;
            journey = Ease.Clamp((point - departure).Length / (size * 6), 0.5, 2.6);
            heading = point.X >= Position.X ? 1 : -1;
            Enter(Mood.Hear);
        }

        bool Visit(double dt)
        {
            if (!visit.HasValue) return false;
            if (View.Mood == Mood.Hear)
            {
                if (View.MoodTime < MoodTimes.Of(Mood.Hear)) return true;
                Enter(Mood.Walk);
            }
            travel += dt;
            if (travel >= journey)
            {
                Position = visit.Value;
                if (View.Mood == Mood.Walk) Enter(Mood.Wave);
                if (travel >= journey + LingerTime) visit = null;
                else
                {
                    linger = LingerTime;
                    React(dt);
                }
                return true;
            }
            var f = Ease.Smooth(travel / journey);
            Position = departure + (visit.Value - departure) * f;
            Position.Y -= 0.18 * size * Math.Sin(Math.PI * f);
            pace = TopGait * size * Math.Sin(Math.PI * f);
            return true;
        }

        public void Place(Point at)
        {
            if (!Ease.Finite(at)) return;
            CancelPlay();
            placed = true;
            Position = at;
            justReleased = false;
            velocity = new Vector();
            Enter(Mood.Land);
            Touch();
        }

        void CancelPlay()
        {
            visit = null;
            View.Pull = View.Stroke = previousMotion = new Vector();
            View.Touched = previousPart = BodyPart.None;
            View.Touch = strokeDistance = contactLeft = 0;
        }

        void Rest(double dt)
        {
            if (!resting)
            {
                CancelPlay();
                resting = placed = true;
                justReleased = cheering = waving = false;
                copies = 0;
                happy = petting = 0;
                wheel.Reset();
                Enter(Mood.Flop);
            }
            Position = new Point(Position.X < (floor.Left + floor.Right) / 2 ? floor.Left : floor.Right, floor.Y);
            View.Clock += dt;
            View.MoodTime += dt;
            View.Look = new Vector();
            tired = Math.Max(0, tired - dt / RestTime);
            cheeks.Move(Filled, 9, 0.58, dt);
            Show();
        }

        public void Play(Mood mood, BodyPart part = BodyPart.None, double hold = 0)
        {
            if (Airborne || resting || (Visiting && !AtDestination)) return;
            Touch();
            if (part != BodyPart.None) View.Touched = part;
            contactLeft = hold;
            if (View.Mood != mood) Enter(mood);
        }

        public void Pinch(BodyPart part, Vector pull)
        {
            Play(Mood.Pinch, part, 0.18);
            if (View.Mood != Mood.Pinch) return;
            View.Touch = 1;
            View.Pull = pull;
        }

        public void StopContact()
        {
            contactLeft = 0;
            strokeDistance = 0;
            previousMotion = default;
            previousPart = BodyPart.None;
        }

        public void Trick()
        {
            var tricks = new[] { Mood.Roll, Mood.Dance, Mood.Cheer, Mood.Wave, Mood.Stretch };
            Play(tricks[random.Next(tricks.Length)]);
        }

        public bool Tap(BodyPart part)
        {
            Touch();
            insistence += 1;
            if (insistence >= 4)
            {
                insistence = 0;
                Play(Mood.Sulk);
                return false;
            }
            switch (part)
            {
                case BodyPart.Nose: Play(Mood.Boop, part); break;
                case BodyPart.EarL:
                case BodyPart.EarR: Play(Mood.EarFlick, part); break;
                case BodyPart.HandL:
                case BodyPart.HandR: Play(Mood.HighFive, part); break;
                case BodyPart.FootL:
                case BodyPart.FootR: Play(Mood.Tickle, part, 1.2); break;
                case BodyPart.Tail: Play(Mood.Startle, part); break;
                default: return true;
            }
            View.Touch = 1;
            return false;
        }

        static Mood Rub(BodyPart part)
        {
            switch (part)
            {
                case BodyPart.Belly: return Mood.Tickle;
                case BodyPart.CheekL:
                case BodyPart.CheekR:
                case BodyPart.Chin: return Mood.ChinUp;
                default: return Mood.Nuzzle;
            }
        }

        public void Hover(BodyPart part, Vector motion, double dt)
        {
            if (Airborne || resting || part == BodyPart.None || dt <= 0) return;
            if (previousPart == BodyPart.None && motion.Length > 13 * size * dt && View.Clock > surpriseAfter)
            {
                surpriseAfter = View.Clock + 18;
                if (Chance(0.25)) Play(Mood.Startle);
            }
            if (View.Mood == Mood.Pinch || View.Mood == Mood.Open || View.Mood == Mood.Beg || View.Mood == Mood.Sulk) return;
            var distance = motion.Length / size;
            previousPart = part;
            if (distance < 0.005 || distance > 0.6) return;
            var rubbing = View.Mood == Mood.Nuzzle || View.Mood == Mood.ChinUp || View.Mood == Mood.Tickle;
            var reversed = Vector.Multiply(motion, previousMotion) < -0.35 * previousMotion.Length * motion.Length;
            previousMotion = motion;
            strokeDistance += distance;
            if (!rubbing && (!reversed || strokeDistance < 0.15)) return;
            var where = rubbing && View.Touched != BodyPart.None ? View.Touched : part;
            Play(Rub(where), where, 0.42);
            View.Touch = Math.Min(1, View.Touch + distance * 4);
            View.Stroke = Ease.Toward(View.Stroke, motion / Math.Max(size * dt * 2, motion.Length), 21, dt);
        }

        void Relax(double dt)
        {
            insistence = Math.Max(0, insistence - 0.7 * dt);
            contactLeft -= dt;
            strokeDistance = Math.Max(0, strokeDistance - dt * 0.16);
            View.Stroke = Ease.Toward(View.Stroke, default, 5, dt);
            if (contactLeft > 0) return;
            View.Pull = Ease.Toward(View.Pull, default, 18, dt);
            View.Touch = Ease.Toward(View.Touch, 0, 10, dt);
            if (View.Touch < 0.01 && View.Mood < Mood.Nuzzle) View.Touched = BodyPart.None;
        }
    }
}
