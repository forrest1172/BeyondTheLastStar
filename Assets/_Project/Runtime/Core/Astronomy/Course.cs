using System;
using Unity.Mathematics;

namespace BeyondTheLastStar.Core.Astronomy
{
    public readonly struct Course
    {
        // For route comparison only. No propulsion, acceleration or orbital intercept in Phase 3E.
        public const double PlanningKmPerSecond = 100000;
        public readonly double Km, Bearing, Elevation;
        public double Estimate => Km / PlanningKmPerSecond;

        public Course(double3 offset, quaternion attitude)
        {
            Km = math.length(offset) / 1000;
            float3 direction = math.rotate(math.inverse(attitude), (float3)math.normalizesafe(offset));
            Bearing = Math.Atan2(direction.x, direction.z) * 180 / Math.PI;
            Elevation = Math.Asin(math.clamp(direction.y, -1, 1)) * 180 / Math.PI;
        }

        public static bool CanPlot(int target, int expected, int current, bool atStation) =>
            atStation && expected == current && target > 0 && target < StarSystem.Count;
    }
}
