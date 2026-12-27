using System;
using Unity.Mathematics;

namespace BeyondTheLastStar.Core.Astronomy
{
    public sealed class StarSystem
    {
        public const int Version = 1;
        public const int DefaultSeed = 7307;
        public const int Home = 2;
        public const int CatalogVersion = 2;
        public const int MaxPlanets = 7;
        public const int Capacity = 1 + MaxPlanets * 4;
        public readonly int Seed, PlanetCount, Count;
        public readonly string SpectralClass;
        public readonly int Temperature;
        public enum Phenomenon { None, IonVeil, SupernovaRemnant }
        public readonly Phenomenon Event;
        public string SkyReport => Event == Phenomenon.IonVeil ? "Ion veil" :
            Event == Phenomenon.SupernovaRemnant ? "Supernova remnant" : "Quiet sky";
        private readonly Body[] bodies = new Body[Capacity];
        private readonly int[] planets = new int[MaxPlanets + 1];
        public int PlanetId(int slot) => planets[slot];
        private static readonly string[] Classes = { "M", "K", "G", "F", "A", "B" };
        private static readonly int[] Kelvin = { 2700, 3700, 5200, 6000, 7500, 10000, 23000 };
        private readonly double3 star;
        public Body this[int id] => (uint)id < Count ? bodies[id] : throw new ArgumentOutOfRangeException(nameof(id));

        // Independent of the orbital generator and mining save version.
        public const int AppearanceVersion = 1;
        public enum World { Star, Rocky, Ocean, Mixed, Giant, IceMoon, RockMoon }

        public readonly struct Body
        {
            public readonly string Name;
            public readonly int Slot, Satellite;
            public string Label => Satellite == 0 ? $"Planet {Slot}" : $"Moon {Slot}{(char)('a' + Satellite - 1)}";
            public readonly World Kind;
            public readonly bool Rings;
            public readonly double TiltDegrees, Water;
            public string Description => Kind switch
            {
                World.Giant => Rings ? "Ringed gas giant" : "Gas giant",
                World.IceMoon => "Icy moon",
                World.RockMoon => "Rocky moon",
                World.Mixed => "Mixed",
                World.Rocky => "Rocky",
                World.Ocean => "Ocean",
                _ => "Star"
            };
            public readonly int Parent;
            public readonly double Radius, Orbit, Period, Phase, Tilt, Tint;

            public Body(string name, int parent, double radius, double orbit, double period,
                double phase, double tilt, double tint, World kind = World.Star, bool rings = false, double axis = 0, double water = 0, int slot = 0, int satellite = 0)
            {
                Kind = kind;
                Rings = rings;
                TiltDegrees = axis;
                Water = water;
                Name = name;
                Slot = slot;
                Satellite = satellite;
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

        public static Body Generate(int seed, int id) => new StarSystem(seed, double3.zero)[id];

        private Body Create(int id, int slot, int satellite = 0)
        {
            int seed = Seed;
            double Pick(int key) => Draw(seed, id, key);
            double tint = Pick(1);
            if (id == 0)
                return new Body($"K-{seed}", -1, 8e8 + Pick(2) * 5e8, 0, 0, 0, 0, tint);
            bool moon = satellite > 0;
            string name = $"K-{seed} / {slot}";
            double Appearance(int body, int key) => Draw(seed, body, key + 32 * (AppearanceVersion - 1));
            double axis = 12 + 25 * Appearance(id, 8);
            if (moon)
            {
                int parent = planets[slot];
                double parentRadius = bodies[parent].Radius;
                double distance = parentRadius * (5 + 5 * (satellite - 1) + 4 * Pick(3));
                return new Body(name + (char)('a' + satellite - 1), parent, parentRadius * (.09 + .12 * Pick(2)), distance,
                    180000 * Math.Pow(distance / 1e8, 1.5), slot == Home && satellite == 1 ? 1.04 + .13 * Pick(4) : Pick(4) * 2 * Math.PI,
                    .08 + .19 * Pick(5), tint,
                    slot == 1 || (slot != 4 && Appearance(id, 6) < .5) ? World.RockMoon : World.IceMoon, false, axis, 0, slot, satellite);
            }
            // Home already has the largest radius. Rotate the three terrestrial classes.
            int index = (slot == 1 ? 0 : slot - 2) + (int)(3 * Appearance(0, 6));
            var kind = slot == Home || (slot > 4 && Pick(10) < .45) ? World.Giant : (World)(1 + index % 3);
            double water = kind == World.Ocean ? 1 : kind == World.Mixed ? .35 + .35 * Appearance(id, 9) : 0;
            double orbit = 6e10 * Math.Pow(2, slot - 1) * (.92 + .16 * Pick(3));
            return new Body(name, 0, (kind == World.Giant ? 2e7 : 4e6) * (1 + Pick(2)), orbit,
                31557600 * Math.Pow(orbit / 1.496e11, 1.5), slot == Home ? -1.1 + .1 * Pick(4) : Pick(4) * 2 * Math.PI,
                .02 + .13 * Pick(5), tint, kind, kind == World.Giant && Appearance(id, 7) > .5, axis, water, slot);
        }

        public StarSystem(int seed, double3 departure)
        {
            Seed = seed;
            double Catalog(int slot, int key) => Draw(seed, slot, CatalogVersion * 100 + key);
            PlanetCount = 4 + (int)(4 * Catalog(0, 1));
            double roll = Catalog(0, 2);
            int spectral = roll < .26 ? 0 : roll < .48 ? 1 : roll < .73 ? 2 : roll < .88 ? 3 : roll < .97 ? 4 : 5;
            SpectralClass = Classes[spectral];
            Temperature = Kelvin[spectral] + (int)((Kelvin[spectral+1] - Kelvin[spectral]) * Catalog(0, 3));
            double rarity = Catalog(0, 4);
            Event = rarity < .04 ? Phenomenon.SupernovaRemnant : rarity < .10 ? Phenomenon.IonVeil : Phenomenon.None;

            // Reserve IDs 1-4 and 5-8 for the original planets and their first moons.
            bodies[0] = Create(0, 0);
            int next = 9;
            for (int slot = 1; slot <= PlanetCount; slot++)
            {
                int id = slot <= 4 ? slot : next++;
                planets[slot] = id;
                bodies[id] = Create(id, slot);
            }
            for (int slot = 1; slot <= PlanetCount; slot++)
            {
                int moons = slot == Home ? 2 + (int)(2 * Catalog(slot, 5)) : 1 + (int)(3 * Catalog(slot, 5));
                for (int m = 1; m <= moons; m++)
                {
                    int id = slot <= 4 && m == 1 ? slot + 4 : next++;
                    bodies[id] = Create(id, slot, m);
                }
            }
            Count = next;
            // Start near planet 2 with its lit limb in view for any seed.
            var home = bodies[Home];
            star = departure + home.Radius * new double3(.84, .12, 3.6) - home.Offset(0);
        }

        public double3 Position(int id, double seconds)
        {
            if ((uint)id >= Count) throw new ArgumentOutOfRangeException(nameof(id));
            double3 result = star;
            for (int i = id; i > 0; i = bodies[i].Parent) result += bodies[i].Offset(seconds);
            return result;
        }
    }
}
