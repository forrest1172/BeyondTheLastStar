using System.Collections.Generic;

namespace BeyondTheLastStar.Core.Power
{
    public sealed class LiftState
    {
        private readonly Queue<int> requests = new();
        private float dwell, elapsed, duration;
        public int Floor { get; private set; }
        public int Target { get; private set; }
        public float Height { get; private set; }
        public float Aperture { get; private set; } = 1;
        public bool Moving => Floor != Target;
        public bool OpenAt(int deck) => !Moving && Floor == deck && Aperture == 1;

        public void Reset()
        {
            requests.Clear();
            Floor = Target = 0;
            Height = elapsed = dwell = duration = 0;
            Aperture = 1;
        }

        public bool Request(int deck, bool powered)
        {
            if (!powered || (uint)deck >= 4) return false;
            if (deck == Target) return true;
            if (!requests.Contains(deck)) requests.Enqueue(deck);
            return true;
        }

        public void Step(float dt, bool powered, bool blocked)
        {
            // A committed trip has emergency power to reach its landing.
            if (Moving)
            {
                elapsed += dt;
                float t = System.Math.Min(1, elapsed / duration);
                Height = -5 * (Floor + (Target - Floor) * t*t*(3 - 2*t));
                if (t >= 1)
                {
                    Floor = Target;
                    dwell = 3;
                }
                return;
            }
            if (!powered) requests.Clear();
            if (blocked || requests.Count == 0 || dwell > 0)
            {
                Aperture = System.Math.Min(1, Aperture + dt * 2);
                if (blocked) dwell = System.Math.Max(dwell, 1);
                else if (Aperture == 1 && dwell > 0) dwell -= dt;
                return;
            }
            Aperture = System.Math.Max(0, Aperture - dt * 2);
            if (Aperture > 0) return;
            Target = requests.Dequeue();
            duration = 1 + System.Math.Abs(Target - Floor) * 1.6f;
            elapsed = 0;
        }
    }
}
