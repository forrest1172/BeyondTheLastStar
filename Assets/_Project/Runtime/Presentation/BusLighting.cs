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
        private readonly List<(Renderer surface, int deck)> surfaces = new();
        private VesselFlight ship;
        private TextMesh status;
        private Material lamp;
        public Material Indicator => lamp;
        private Light sun;
        private Color ambient;
        private float reflections;
        private AmbientMode ambientMode;
        private bool kestrel;
        private int lastState = -1;
        private bool fault;

        public void Initialize(VesselFlight vessel, KestrelBridge bridge = null)
        {
            ship = vessel;
            block = new MaterialPropertyBlock();
            if (!bridge) status = transform.Find("Bus status").GetComponent<TextMesh>();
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
            if (bridge)
            {
                kestrel = true;
                RenderSettings.ambientLight = new Color(.025f,.032f,.046f);
                RenderSettings.reflectionIntensity = .008f;
                lamp = new Material(bridge.Guide);
                lamp.EnableKeyword("_EMISSION");
                lamp.SetColor("_BaseColor", new Color(.64f,.77f,.85f));
                foreach (var lamp in bridge.Lighting.GetComponentsInChildren<Light>())
                {
                    // Replace the old three widely spaced pools leading to the bridge.
                    if (lamp.transform.position.z < 30)
                    {
                        lamp.enabled = false;
                        continue;
                    }
                    lamp.range = 5.8f;
                    lamp.spotAngle = 158;
                    lights.Add((lamp, 0, 10));
                }
                foreach (var surface in bridge.Hull.GetComponentsInChildren<Renderer>())
                {
                    if (surface.name.Contains("_BUTTON_")) continue;
                    int deck = System.Array.FindIndex(KestrelBridge.Groups, group => surface.name.StartsWith(group + "_"));
                    if (deck >= 0) surfaces.Add((surface,deck));
                }
                for (int deck = 0; deck < 4; deck++)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        float y = 2.65f - 5 * deck;
                        if (deck < 3) Ceiling(new Vector3(15.2f * side, y, 4.4f), deck, 8);
                        if (deck > 0) Ceiling(new Vector3(15.2f * side, y, -4.6f), deck, 8);
                    }
                    // Small local fills illuminate vertical surfaces without reaching the next deck.
                    Fill(KestrelBridge.Landing(deck) + new Vector3(.4f,1.1f,-.45f),deck);
                    for (int z = -34; z <= 36; z += 6)
                    {
                        if ((deck == 2 && z == -10) || ((deck == 1 || deck == 2) && z == 14)) continue;
                        if (deck < 3 && z < 14) Ceiling(new Vector3(0, 3.3f - 5*deck, z), deck, 9);
                        foreach (int side in new[] { -1, 1 })
                        {
                            Ceiling(new Vector3(14*side, 3.3f - 5*deck, z), deck, 9);
                            Ceiling(new Vector3(7*side, 3.3f - 5*deck, z), deck, 9);
                        }
                    }
                }
                Passageways();
                AddFixtureLights();
                // Follow the command dome seating arc between the existing corridor rows.
                for (int i = 0; i < 10; i++)
                {
                    float angle = i * Mathf.PI / 5;
                    Ceiling(new Vector3(5.6f * Mathf.Sin(angle), 3.25f, 7.2f * Mathf.Cos(angle)), 0, 11);
                }
                foreach (int side in new[] { -1, 1 })
                    for (int end = -1; end <= 1; end += 2)
                        Fill(new Vector3(side * 2.8f, 2.45f, end * 2.8f), 0, 4, 4.6f);
                Fill(new Vector3(0,2.35f,28),0);
                Fill(new Vector3(0,2.35f,31.4f),0);
                return;
            }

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

        // Panel centres measured in the imported hull. A single strip lights both lanes.
        private void Passageways()
        {
            // Soft reflected light above the Forum approaches reaches lintels and rails
            // outside the downward cones. Keep the radius within the deck spacing.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -3; i <= 3; i++)
                {
                    Fill(new Vector3(i * 4.5f, 2.8f, side * 13.5f), 0, 3, 4.5f);
                    if (Mathf.Abs(i) < 3)
                        Fill(new Vector3(side * 13.5f, 2.8f, i * 4.5f), 0, 3, 4.5f);
                }
                for (int z = -11; z <= 9; z += 4)
                    Fill(new Vector3(side * 18, 2.8f, z), 0, 2, 4);
            }

            foreach (float z in new[] { 14.29f, 17.58f, 20.9f, 24.22f })
                Strip(0, 0, z);
            Strip(0, 0, 27.55f, ceiling: 4.29f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int z = -11; z <= 9; z += 4) Strip(0, side * 18, z);
                for (int deck = 1; deck <= 2; deck++)
                    for (int i = -2; i <= 2; i++) Strip(deck, side * 18, .96f + i * 3.84f);
            }
            for (int deck = 1; deck <= 2; deck++)
            {
                for (int i = -4; i <= 4; i++) Strip(deck, i * 3.96f, 14.22f, true);
                for (int i = 0; i < 8; i++) Strip(deck, 0, 19.55f + i * 3.407f);
            }
            foreach (float z in new[] { -27.62f, -24.39f, -19.73f, -15, -11.44f, -7.36f, -3.44f,
                .48f, 4.4f, 8.32f, 12.44f, 15.62f, 19.56f, 23.5f, 27.45f, 31.39f, 35.33f, 39.28f, 43.22f })
                Strip(3, 0, z);
            // Aft service passages have a higher ceiling than the inset centre panels.
            for (int i = -4; i <= 4; i++) Strip(2, i * 4, -10, true, 4.64f);
        }

        private void Strip(int deck, float x, float z, bool across = false, float ceiling = 4.18f)
        {
            var point = new Vector3(x, ceiling - 5 * deck, z);
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Passage light";
            panel.GetComponent<Collider>().enabled = false;
            panel.transform.SetParent(transform.root, false);
            panel.transform.position = point + Vector3.down * .035f;
            panel.transform.localScale = across ? new Vector3(1.54f,.06f,.24f) : new Vector3(.24f,.06f,1.54f);
            var surface = panel.GetComponent<Renderer>();
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.sharedMaterial = lamp;
            fixtures.Add((surface, deck));

            // Keep the cone above eye level and its falloff beyond the floor midpoint.
            var light = Ceiling(point + Vector3.down * .19f, deck, 15);
            light.range = ceiling + 1.55f;
            light.innerSpotAngle = 80;
            light.spotAngle = 126;
        }

        private void AddFixtureLights()
        {
            // Group paired strips and continuous runs so each pool covers several modules.
            foreach (int side in new[] { -1, 1 })
            {
                for (int z = 32; z <= 52; z += 5)
                    Ceiling(new Vector3(4.9f * side, 3.45f, z), 0, 8);
                for (int x = 4; x <= 16; x += 3)
                    Ceiling(new Vector3(x * side, 2.47f, -37.65f), 0, 4);
                for (int z = 15; z <= 41; z += 5)
                {
                    Ceiling(new Vector3(16.5f * side, -11.55f, z), 3, 9);
                    Ceiling(new Vector3(3.5f * side, -11.55f, z), 3, 7);
                }
                for (int deck = 0; deck <= 2; deck++)
                {
                    float y = 3.45f - 5 * deck;
                    for (int z = 38; z <= 43; z += 5)
                        Ceiling(new Vector3(13 * side, y, z), deck, 10);
                }
            }
            foreach (float x in new[] { -9.9f, -2.1f, 1.9f, 12.1f })
                for (int z = -2; z <= 8; z += 5)
                    Ceiling(new Vector3(x, -1.55f, z), 1, 7);
            for (int z = -40; z <= -20; z += 5)
            {
                Ceiling(new Vector3(4.2f, -1.55f, z), 1, 9);
                Ceiling(new Vector3(13.8f, -1.55f, z), 1, 9);
                Ceiling(new Vector3(10, -6.55f, z), 2, 14);
                Fill(new Vector3(10, -7.45f, z), 2, 5.5f, 3.85f);
            }
            for (int i = 0; i < 14; i++)
            {
                float angle = i * Mathf.PI / 7;
                Ceiling(new Vector3(10.25f * Mathf.Cos(angle), 3.35f, 10.25f * Mathf.Sin(angle)), 0, 7);
            }
            Ceiling(new Vector3(-16, 3.2f, 34.4f), 0, 10);
            Fill(new Vector3(-16.5f, 2.3f, 33.15f), 0, 4, 3.6f);
            Fill(new Vector3(-16.5f, 2.3f, 35.55f), 0, 4, 3.6f);
            // Desk height bounce at the watch stations, workshop and reactor controls.
            Fill(new Vector3(-13, 2.2f, 37.7f), 0, 4, 3.4f);
            Fill(new Vector3(12.6f, -2.8f, 18.2f), 1);
            Fill(new Vector3(-9.3f, -7.8f, -6.9f), 2);
        }

        private void Fill(Vector3 point, int deck, float strength = 3.5f, float range = 2.6f)
        {
            var light = new GameObject("Panel light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.position = point;
            light.type = LightType.Point;
            light.range = range;
            light.color = new Color(.75f,.89f,1);
            lights.Add((light,deck,strength));
        }

        private Light Ceiling(Vector3 point, int deck, float strength)
        {
            var light = new GameObject("Cabin downlight").AddComponent<Light>();
            light.transform.SetParent(transform.root, false);
            light.transform.SetPositionAndRotation(point, Quaternion.Euler(90,0,0));
            light.type = LightType.Spot;
            // At 3.3 m high the centre of a 7 x 6 m room grid cell is 5.67 m away.
            // Keep short pools at low landings to limit spill through the stairs.
            light.range = kestrel && point.y + 5 * deck >= 3 ? 6.2f : 4.2f;
            light.spotAngle = 142;
            light.innerSpotAngle = 80;
            light.color = new Color(.74f,.88f,1);
            light.shadows = LightShadows.None;
            lights.Add((light,deck,kestrel ? strength * 1.4f : strength));
            return light;
        }

        public void AimStar(double3 delta, Quaternion attitude, int temperature)
        {
            // The sky is in astronomical axes. Light rays point away from its stellar disc.
            Vector3 direction = Quaternion.Inverse(attitude) * (Vector3)(float3)math.normalizesafe(delta);
            if (direction.sqrMagnitude < .5f) return;
            sun.transform.rotation = Quaternion.LookRotation(-direction);
            sun.color = OrbitalSky.StarColor(temperature);
            sun.intensity = (float)math.clamp(2.4 * 1.44e22 / math.lengthsq(delta), .04, 5);
        }

        private void LateUpdate()
        {
            var grid = ship.Grid;
            // Distance culling preserves sightlines through stairs and lift openings.
            var camera = kestrel ? Camera.main : null;
            var eye = camera ? camera.transform.position : Vector3.zero;
            for (int i = 0; i < levels.Length; i++)
            {
                float level = ship.Decks.Lights(i) ? grid.LampLevel(i) : 0;
                if (levels[i] == level) continue;
                levels[i] = level;
                block.SetColor("_EmissionColor", Color.white * (.55f * level));
                foreach (var item in surfaces)
                    if (item.deck == i) item.surface.SetPropertyBlock(block);
                block.SetColor("_EmissionColor", (kestrel ? new Color(.85f,1.05f,1.2f) : new Color(.32f,.62f,.8f)) * level);
                foreach (var item in fixtures)
                {
                    if (item.deck != i) continue;
                    item.fixture.enabled = level > 0;
                    item.fixture.SetPropertyBlock(block);
                }
            }
            foreach (var item in lights)
            {
                float level = levels[item.deck];
                if (camera && level > 0)
                {
                    float distanceSquared = (eye - item.light.transform.position).sqrMagnitude;
                    level *= 1 - Mathf.InverseLerp(20 * 20, 26 * 26, distanceSquared);
                }
                bool on = level > 0;
                if (item.light.enabled != on) item.light.enabled = on;
                float intensity = item.intensity * level;
                if (on && !Mathf.Approximately(item.light.intensity, intensity)) item.light.intensity = intensity;
            }
            if (!status || (lastState == grid.State && fault == ship.Fault)) return;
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
