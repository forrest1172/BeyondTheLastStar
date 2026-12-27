using System;
using Unity.Mathematics;

namespace BeyondTheLastStar.Core.Astronomy
{
    // Site coordinates are metres from the drive exit in its reference attitude.
    public readonly struct AsteroidField
    {
        public const int Version = 1;
        public const double DiscoveryRange = 150;
        private readonly int seed;
        public readonly string Name;
        public readonly int Count;
        public readonly double3 Center;

        public AsteroidField(int seed)
        {
            this.seed = seed;
            Name = $"AF-{(int)(100 + 900 * Draw(seed, -1, 0))}";
            Count = 22 + (int)(Draw(seed, -1, 1) * 11);
            Center = new double3(160 * Draw(seed, -1, 2) - 80, 40 * Draw(seed, -1, 3) - 20,
                340 + 140 * Draw(seed, -1, 4));
        }

        private static double Draw(int seed, int slot, int key) =>
            math.hash(new uint4(unchecked((uint)seed), unchecked((uint)slot), (uint)key, 0x41460000u + Version)) / 4294967296.0;

        public double3 Position(int slot)
        {
            // Stagger around a clear central approach lane.
            double angle = slot * 2.39996323 + Draw(seed, slot, 0) * .32;
            double radius = 115 + 110 * Draw(seed, slot, 1);
            return Center + new double3(radius * Math.Cos(angle), radius * Math.Sin(angle),
                380 * Draw(seed, slot, 2) - 190);
        }

        public float Scale(int slot) => (float)(.24 + 1.05 * Draw(seed, slot, 3));
    }
}
