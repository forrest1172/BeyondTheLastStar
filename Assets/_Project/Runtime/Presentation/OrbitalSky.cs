using BeyondTheLastStar.Core.Astronomy;
using Unity.Mathematics;
using UnityEngine;

namespace BeyondTheLastStar.Presentation
{
    // Sky directions stay in the astronomical axes of the exterior root.
    public sealed class OrbitalSky
    {
        private readonly Renderer sky;
        private readonly MaterialPropertyBlock block = new();
        private readonly Vector4[] discs = new Vector4[StarSystem.Count];
        private readonly Vector4[] colours = new Vector4[StarSystem.Count];
        private readonly Vector4[] illumination = new Vector4[StarSystem.Count];
        private readonly Vector4[] worlds = new Vector4[StarSystem.Count];
        private readonly double[] distances = new double[StarSystem.Count];

        public OrbitalSky(Transform exterior) => sky = exterior.Find("Sky").GetComponent<Renderer>();

        public static Color StarColor(double tint) =>
            Color.Lerp(new Color(1,.62f,.32f), new Color(.65f,.86f,1), (float)tint);

        public void Draw(StarSystem system, double time, double3 viewer)
        {
            double3 star = system.Position(0, time);
            for (int id = 0; id < StarSystem.Count; id++)
            {
                var body = system[id];
                double3 point = system.Position(id, time);
                double3 delta = point - viewer;
                double range = math.max(1, math.length(delta));
                int index = id;
                // Composite distant bodies first so closer discs eclipse them.
                while (index > 0 && distances[index - 1] < range)
                {
                    distances[index] = distances[index - 1];
                    discs[index] = discs[index - 1];
                    colours[index] = colours[index - 1];
                    worlds[index] = worlds[index - 1];
                    illumination[index] = illumination[index - 1];
                    index--;
                }
                distances[index] = range;
                Vector3 direction = (float3)(delta / range);
                worlds[index] = new Vector4((int)body.Kind, body.Rings ? 1 : 0,
                    (float)body.TiltDegrees * Mathf.Deg2Rad, (float)body.Water);
                discs[index] = new Vector4(direction.x, direction.y, direction.z, (float)(body.Radius / range));
                bool moon = id > StarSystem.Planets;
                Color colour = id == 0 ? StarColor(body.Tint)
                    : Color.HSVToRGB((float)body.Tint, moon ? .14f : .58f, moon ? .65f : .94f);
                colours[index] = new Vector4(colour.r, colour.g, colour.b, id == 0 ? 0 : moon ? 2 : 1);
                Vector3 sun = (float3)math.normalizesafe(star - point);
                illumination[index] = new Vector4(sun.x, sun.y, sun.z, (float)body.Tint);
            }
            block.SetVectorArray("_Worlds", worlds);
            block.SetVectorArray("_Discs", discs);
            block.SetVectorArray("_Colours", colours);
            block.SetVectorArray("_LightDir", illumination);
            sky.SetPropertyBlock(block);
        }
    }
}
