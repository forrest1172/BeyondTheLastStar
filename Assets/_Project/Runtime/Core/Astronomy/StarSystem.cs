using System;
using Unity.Mathematics;

namespace BeyondTheLastStar.Core.Astronomy
{
    public sealed class StarSystem
    {
        public const int Version = 1;
        public const int DefaultSeed = 7307;
        public const int Home = 2;
        public const int Planets = 4;
        public const int Count = 1 + Planets * 2;
        public readonly int Seed;
        private readonly Body[] bodies = new Body[Count];
        private readonly double3 star;
        public Body this[int id] => bodies[id];

        public readonly struct Body
        {
            public readonly string Name;
            public readonly int Parent;
            public readonly double Radius, Orbit, Period, Phase, Tilt, Tint;

            public Body(string name, int parent, double radius, double orbit, double period,
                double phase, double tilt, double tint)
            {
                Name = name;
                Parent = parent;
                Radius = radius;
                Orbit = orbit;
                Period = period;
                Phase = phase;
                Tilt = tilt;
                Tint = tint;
            }

            public double OrbitalKmPerSecond => Period > 0 ? 2 * Math.PI * Orbit / (1000 * Period) : 0;

            public double3 Offset(double seconds)
            {
                if (Parent < 0) return double3.zero;
                double theta = Phase + 2 * Math.PI * (seconds % Period) / Period;
                return Orbit * new double3(Math.Cos(theta), Math.Sin(theta) * Math.Sin(Tilt),
                    Math.Sin(theta) * Math.Cos(Tilt));
            }
        }

        // A keyed 32-bit mixer. Adding samples never advances another body's stream.
        private static double Draw(int seed, int id, int purpose)
        {
            unchecked
            {
                uint x = (uint)seed ^ ((uint)id * 0x9e3779b9u) ^ ((uint)purpose * 0x85ebca6bu) ^ Version;
                x = (x ^ (x >> 16)) * 0x7feb352du;
                x = (x ^ (x >> 15)) * 0x846ca68bu;
                return (x ^ (x >> 16)) / 4294967296.0;
            }
        }

        public static Body Generate(int seed, int id)
        {
            if ((uint)id >= Count) throw new ArgumentOutOfRangeException(nameof(id));
            double Pick(int key) => Draw(seed, id, key);
            double tint = Pick(1);
            if (id == 0)
                return new Body($"K-{seed}", -1, 8e8 + Pick(2) * 5e8, 0, 0, 0, 0, tint);
            bool moon = id > Planets;
            int slot = moon ? id - Planets : id;
            string name = $"K-{seed} / {slot}";
            if (moon)
            {
                double parentRadius = Generate(seed, slot).Radius;
                double distance = parentRadius * (5 + 4 * Pick(3));
                return new Body(name + "a", slot, parentRadius * (.09 + .12 * Pick(2)), distance,
                    180000 * Math.Pow(distance / 1e8, 1.5), slot == Home ? 1.04 + .13 * Pick(4) : Pick(4) * 2 * Math.PI,
                    .08 + .19 * Pick(5), tint);
            }
            double orbit = 6e10 * Math.Pow(2, slot - 1) * (.92 + .16 * Pick(3));
            return new Body(name, 0, (slot == Home ? 2e7 : 4e6) * (1 + Pick(2)), orbit,
                31557600 * Math.Pow(orbit / 1.496e11, 1.5), slot == Home ? -1.1 + .1 * Pick(4) : Pick(4) * 2 * Math.PI,
                .02 + .13 * Pick(5), tint);
        }

        public StarSystem(int seed, double3 departure)
        {
            Seed = seed;
            for (int i = 0; i < Count; i++) bodies[i] = Generate(seed, i);
            // Start near planet 2 with its lit limb in view for any seed.
            var home = bodies[Home];
            star = departure + home.Radius * new double3(.84, .12, 3.6) - home.Offset(0);
        }

        public double3 Position(int id, double seconds)
        {
            double3 result = star;
            for (int i = id; i > 0; i = bodies[i].Parent) result += bodies[i].Offset(seconds);
            return result;
        }
    }
}
