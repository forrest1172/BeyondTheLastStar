using BeyondTheLastStar.Core.Power;
using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    // Geometry stays in the cabin frame, independent of exterior origin shifts.
    internal sealed class DoorView
    {
        private readonly Transform[] leaves = new Transform[2];
        private readonly Renderer[] buttons = new Renderer[2];
        private readonly AudioSource source;
        private readonly AudioClip open, close;
        private readonly float span;
        private float last = -1;
        private DoorMode mode = (DoorMode)255;
        private bool opening;
        private static readonly Color Steel = new(.22f,.32f,.38f);
        private static readonly Color Ink = new(.025f,.055f,.085f);
        private static readonly Color Cyan = new(.08f,.88f,.86f);

        internal static Transform Box(Transform parent, Material material, string name, Vector3 point,
            Vector3 size, Color color, bool solid = false)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = point;
            cube.transform.localScale = size;
            cube.GetComponent<Collider>().enabled = solid;
            var renderer = cube.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            Tint(renderer, color);
            return cube.transform;
        }

        internal static void Tint(Renderer renderer, Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_EmissionColor", color * .16f);
            renderer.SetPropertyBlock(block);
        }

        public static Transform Panel(Transform ship, Material material, Vector3 position, int deck, Material lettering, Material indicator, bool lift = false, string station = null)
        {
            var root = new GameObject($"D0{deck+1} deck console").transform;
            root.SetParent(ship, false);
            root.position = position;
            Box(root, material, "Housing", Vector3.zero, new(.24f,.84f,1.04f), Steel, true);
            Box(root, material, "Screen", new(.13f,0,0), new(.04f,.72f,.94f), Ink);
            Box(root, indicator, "Battery", new(.16f,.31f,0), new(.02f,.035f,.88f), Cyan);
            var label = new GameObject("Deck controls").AddComponent<TextMesh>();
            label.transform.SetParent(root,false);
            label.transform.localPosition = new(.16f,0,0);
            label.transform.localRotation = Quaternion.Euler(0,-90,0);
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 52;
            label.characterSize = .019f;
            label.color = Cyan;
            // Default TextMesh lettering ignores depth. Use the same one-sided atlas as the hull.
            label.GetComponent<MeshRenderer>().sharedMaterial = lettering;
            label.text = $"D0{deck+1}   /   E\n" + (station ?? (lift ? "LIFT + DECK" : "DECK CONTROL"));
            return root;
        }

        public DoorView(Transform room, Material material, Vector3 center, float width, AudioClip up, AudioClip down, Material indicator)
        {
            open = up;
            close = down;
            span = width / 2;
            var frame = new GameObject(room.name + " hydraulics").transform;
            frame.SetParent(room,false);
            frame.position = center;
            for (int i = 0; i < 2; i++)
            {
                int sign = i * 2 - 1;
                var leaf = Box(frame, material, "Sliding leaf", Vector3.zero, Vector3.one, Steel, true);
                leaves[i] = leaf;
                Box(leaf, material, "Recess", Vector3.zero, new(1.04f,.65f,.78f), Ink);
                Box(leaf, material, "Armor", new(0,-.06f,0), new(1.07f,.46f,.71f), Steel);
                Box(leaf, material, "Safety stripe", new(0,.235f,0), new(1.09f,.04f,.78f), new(.96f,.54f,.12f));
                Box(leaf, material, "Seal", new(0,0,-sign*.475f), new(1.08f,1,.05f), Ink);
                Box(frame, material, "Switch housing", new(sign*.16f,.13f,span+.28f), new(.14f,.44f,.30f), Ink);
                buttons[i] = Box(frame, indicator, "E switch", new(sign*.24f,.13f,span+.28f),
                    new(.04f,.29f,.19f), Cyan).GetComponent<Renderer>();
            }
            if (!Application.isBatchMode)
            {
                source = frame.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1;
                source.dopplerLevel = 0;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 1;
                source.maxDistance = 8;
            }
            Set(DoorMode.Active, false, 0, false);
        }

        public void Set(DoorMode next, bool target, float travel, bool play)
        {
            if (mode != next)
            {
                mode = next;
                foreach (var button in buttons)
                    Tint(button, mode == DoorMode.Active ? Cyan :
                        mode == DoorMode.SoftLock ? new Color(1,.56f,.05f) : new Color(1,.075f,.03f));
            }
            if (target != opening)
            {
                opening = target;
                if (play && source)
                {
                    source.clip = target ? open : close;
                    source.Play();
                }
            }
            if (last == travel) return;
            last = travel;
            float length = Mathf.Max(.01f, span * (1 - travel));
            for (int i = 0; i < 2; i++)
            {
                leaves[i].localScale = new(.16f,2.59f,length);
                leaves[i].localPosition = new(0,0,(i * 2 - 1) * (span - length / 2));
            }
        }
    }
}
