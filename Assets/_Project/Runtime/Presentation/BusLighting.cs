using System.Collections.Generic;
using BeyondTheLastStar.Simulation;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeyondTheLastStar.Presentation
{
    public sealed class BusLighting : MonoBehaviour
    {
        private readonly List<(Renderer fixture, int deck)> fixtures = new();
        private readonly List<(Light light, int deck, float intensity)> lights = new();
        private readonly List<Renderer> machines = new();
        private readonly float[] levels = { -1,-1,-1,-1 };
        private MaterialPropertyBlock block;
        private VesselFlight ship;
        private TextMesh status;
        private Material lamp;
        public Material Indicator => lamp;
        private Light sun;
        private Color ambient;
        private float reflections;
        private AmbientMode ambientMode;
        private int lastState = -1;
        private bool fault;

        public void Initialize(VesselFlight vessel)
        {
            ship = vessel;
            block = new MaterialPropertyBlock();
            status = transform.Find("Bus status").GetComponent<TextMesh>();
            ambientMode = RenderSettings.ambientMode;
            ambient = RenderSettings.ambientLight;
            reflections = RenderSettings.reflectionIntensity;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.047f,.061f,.09f);
            RenderSettings.reflectionIntensity = .05f;
            sun = GameObject.Find("Directional Light").GetComponent<Light>();
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1;
            sun.shadowNormalBias = .15f;
            sun.shadowBias = .035f;
            RenderSettings.sun = sun;

            foreach (var pool in transform.root.GetComponentsInChildren<Light>())
                if (pool.type == LightType.Point) lights.Add((pool,0,pool.intensity));

            foreach (var part in transform.root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!part.sharedMaterial || part.transform.IsChildOf(transform)) continue;
                var group = part.transform;
                while (group.parent && group.parent != transform.root) group = group.parent;
                int deck = DeckSystems.DeckIndex(group);
                string material = part.sharedMaterial.name;
                if (material == "Lamp")
                {
                    if (!lamp)
                    {
                        lamp = new Material(part.sharedMaterial);
                        lamp.EnableKeyword("_EMISSION");
                    }
                    part.sharedMaterial = lamp;
                    fixtures.Add((part,deck));
                    // One downlight per room. Stair treads and long corridor strips are not emitters.
                    var center = part.bounds.center;
                    if (Mathf.Abs(center.x) > 4 && center.y + deck * 4 > 3.3f)
                        Ceiling(center + Vector3.down * .22f, deck, 19);
                }
                else if (part.transform.parent && (part.transform.parent.name == "ENGINE ROOM" ||
                         part.transform.parent.name == "PROCESSING") && (material == "Ice" || material == "Amber"))
                    machines.Add(part);
            }
            for (int deck = 0; deck < 4; deck++)
            {
                float y = 3.08f - 4 * deck;
                for (int i = 0; i < 6; i++) Ceiling(new Vector3(0,y,3 - 4*i),deck,16);
                Ceiling(new Vector3(0,y-.8f,-20),deck,9);
            }
        }

        private void Ceiling(Vector3 point, int deck, float strength)
        {
            var light = new GameObject("Cabin downlight").AddComponent<Light>();
            light.transform.SetParent(transform.root, false);
            light.transform.SetPositionAndRotation(point, Quaternion.Euler(90,0,0));
            light.type = LightType.Spot;
            light.range = 4.2f;
            light.spotAngle = 142;
            light.innerSpotAngle = 80;
            light.color = new Color(.74f,.88f,1);
            light.shadows = LightShadows.None;
            lights.Add((light,deck,strength));
        }

        public void AimStar(double3 delta, Quaternion attitude, double tint)
        {
            // The sky is in astronomical axes. Light rays point away from its stellar disc.
            Vector3 direction = Quaternion.Inverse(attitude) * (Vector3)(float3)math.normalizesafe(delta);
            if (direction.sqrMagnitude < .5f) return;
            sun.transform.rotation = Quaternion.LookRotation(-direction);
            sun.color = OrbitalSky.StarColor(tint);
            sun.intensity = (float)math.clamp(2.4 * 1.44e22 / math.lengthsq(delta), .04, 5);
        }

        private void LateUpdate()
        {
            var grid = ship.Grid;
            for (int i = 0; i < levels.Length; i++)
            {
                float level = ship.Decks.Lights(i) ? grid.LampLevel(i) : 0;
                if (levels[i] == level) continue;
                levels[i] = level;
                foreach (var item in lights)
                {
                    if (item.deck != i) continue;
                    item.light.enabled = level > 0;
                    item.light.intensity = item.intensity * level;
                }
                block.SetColor("_EmissionColor", new Color(.32f,.62f,.8f) * level);
                foreach (var item in fixtures)
                {
                    if (item.deck != i) continue;
                    item.fixture.enabled = level > 0;
                    item.fixture.SetPropertyBlock(block);
                }
            }
            if (lastState == grid.State && fault == ship.Fault) return;
            fault = ship.Fault;
            lastState = grid.State;
            foreach (var item in machines) item.enabled = grid.Machinery;
            status.text = grid.Tripped ? "BATTERY   /   RESTART" :
                !grid.Gravity ? "GRAVITY OFF" : fault ? "CHECK REGULATOR" : $"{grid.Draw} / {grid.Supply} kW";
        }

        private void OnDestroy()
        {
            if (lamp) Destroy(lamp);
            if (RenderSettings.sun != sun) return;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambient;
            RenderSettings.reflectionIntensity = reflections;
            RenderSettings.sun = null;
        }
    }
}
