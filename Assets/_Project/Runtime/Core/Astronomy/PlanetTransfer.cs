using Unity.Mathematics;

namespace BeyondTheLastStar.Core.Astronomy
{
    public static class PlanetTransfer
    {
        public const int FieldPlanet = 3;
        public static bool Supported(StarSystem system, int id) => id > 0 && id < system.Count;

        // Prototype FTL. Cross below the orbital plane between two vertical legs.
        public static double Duration(double km) => 12 + math.clamp(km / 20000000.0, 8.0, 48.0);

        public static double3 Approach(StarSystem system, int id, double time)
        {
            var center = system.Position(id, time);
            var sun = math.normalize(system.Position(0, time) - center);
            return center + math.normalize(new double3(0, -1, 0) + .5 * sun) * (3.6 * system[id].Radius);
        }

        public static double3 Sample(StarSystem system, int from, int id, double3 start, double begin, double end, double time)
        {
            var target = Approach(system, id, time);
            // A planet and its moons share a short crossing below their local orbits.
            // For longer trips clear even the inclined outer orbits of the largest catalog.
            double plane = system[from].Slot == system[id].Slot
                ? system.Position(system.PlanetId(system[id].Slot), time).y - 12 * system[system.PlanetId(system[id].Slot)].Radius
                : system.Position(0, time).y - math.max(8e10, .18 * system[system.PlanetId(system.PlanetCount)].Orbit);
            var lowStart = new double3(start.x, plane, start.z);
            var lowEnd = new double3(target.x, plane, target.z);
            if (time < begin + 6) return math.lerp(start, lowStart, Ease((time - begin) / 6));
            if (time > end - 6) return math.lerp(target, lowEnd, Ease((end - time) / 6));
            return math.lerp(lowStart, lowEnd, Ease((time - begin - 6) / (end - begin - 12)));
        }

        private static double Ease(double t)
        {
            t = math.saturate(t);
            return t * t * t * t * (35 - t * (84 - t * (70 - 20 * t)));
        }
    }
}
