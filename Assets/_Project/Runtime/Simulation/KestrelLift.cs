using BeyondTheLastStar.Core.Power;
using BeyondTheLastStar.Networking;
using Unity.Netcode;
using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    public sealed class KestrelLift
    {
        private const float X = -14.91f;
        private readonly LiftState state = new();
        private readonly Transform car;
        private readonly Gate[] landings = new Gate[4];
        private readonly Gate doors;
        private readonly HydraulicAudio gateAudio;
        private bool received;
        public float Height { get; private set; }
        public int Docked { get; private set; }
        public float Aperture { get; private set; }
        public int Target { get; private set; }
        public bool Open => Docked >= 0 && Aperture == 1;
        public string Status => Docked < 0 ? $"Travelling to D0{Target+1}" :
            $"D0{Docked+1}    /    " + (Open ? "Open" : "Cycling");

        private static BoxCollider Box(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var box = new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(parent,false);
            box.center = center;
            box.size = size;
            return box;
        }

        private sealed class Gate
        {
            private readonly Transform left, right;
            private readonly Vector3 leftShut, rightShut;
            private readonly BoxCollider barrier;
            private readonly float travel;

            public Gate(string prefix, Transform parent, float y, float z, float halfWidth, float distance)
            {
                left = GameObject.Find(prefix + "_L").transform;
                right = GameObject.Find(prefix + "_R").transform;
                leftShut = Align(left, -halfWidth);
                rightShut = Align(right, halfWidth);
                travel = distance;
                barrier = Box(parent, "Lift gate",new Vector3(X,y+1.65f,z),new Vector3(3.2f,3.3f,.15f));
            }

            private static Vector3 Align(Transform leaf, float offset)
            {
                if (leaf.TryGetComponent<Collider>(out var collider)) collider.enabled = false;
                var bounds = leaf.GetComponent<Renderer>().bounds;
                leaf.position += (KestrelBridge.LiftRotation * Vector3.right) * (X + offset - KestrelBridge.InLiftFrame(bounds.center).x);
                return leaf.localPosition;
            }

            public void Set(float aperture)
            {
                barrier.enabled = aperture < 1;
                // Imported transforms have rotated/scaled parents. Travel is measured in ship metres.
                var delta = KestrelBridge.LiftRotation * Vector3.right * (travel * aperture);
                left.position = left.parent.TransformPoint(leftShut) - delta;
                right.position = right.parent.TransformPoint(rightShut) + delta;
            }
        }

        public KestrelLift(Transform root)
        {
            KestrelBridge.ConfigureLift();
            if (KestrelBridge.SideEntry)
            {
                var frame = new GameObject("Lift coordinates").transform;
                frame.SetParent(root, false);
                frame.localPosition = KestrelBridge.LiftOrigin;
                frame.localRotation = KestrelBridge.LiftRotation;
                root = frame;
            }
            car = new GameObject("Lift car frame").transform;
            car.SetParent(root,false);
            var model = GameObject.Find("Kestrel_Car").transform;
            for (int i = model.childCount - 1; i >= 0; i--)
            {
                var part = model.GetChild(i);
                if (part.name != "Car_Shaft") part.SetParent(car,true);
            }
            Box(car,"Car floor",new(X,0,9.45f),new(3.22f,.24f,3.4f));
            Box(car,"Car ceiling",new(X,3.14f,9.45f),new(3.22f,.2f,3.4f));
            Box(car,"Car rear",new(X,1.6f,10.87f),new(3.2f,3.2f,.2f));
            foreach (int side in new[] { -1, 1 })
            {
                Box(car,"Car wall",new(X+side*1.5f,1.6f,9.45f),new(.2f,3.2f,3.4f));
                Box(root,"Shaft side",new(X+side*1.68f,-5.8f,9.45f),new(.15f,20,3.5f));
            }
            Box(root,"Shaft rear",new(X,-5.8f,11.2f),new(3.5f,20,.15f));
            for (int i = 0; i < 4; i++)
                landings[i] = new Gate($"{KestrelBridge.Groups[i]}_Landing_gate_0{i+1}_1",root,-5*i,7.67f,
                    i == 0 ? .375f : .46f,.85f);
            // Car and landing gates move together. Use one source for the pair.
            gateAudio = new HydraulicAudio(car, car.TransformPoint(new Vector3(X,1.65f,7.78f)));
            doors = new Gate("Car_Car_gate_1",car,0,7.88f,.275f,.8f);
            if (!Application.isBatchMode)
            {
                var light = new GameObject("Lift emergency light").AddComponent<Light>();
                light.transform.SetParent(car,false);
                light.transform.localPosition = new Vector3(X,2.65f,9.5f);
                light.range = 2.9f;
                light.intensity = 3.2f;
                light.color = new Color(.74f,.91f,1);
            }
            Reset();
        }

        public void Reset()
        {
            state.Reset();
            Apply(0,0,0,1, false);
            received = false;
        }

        public bool Inside(Vector3 point) => InCabin(KestrelBridge.InLiftFrame(point));
        private bool InCabin(Vector3 p) => Mathf.Abs(p.x-X) < 1.43f && p.z >= 8.36f &&
            p.z < 10.85f && p.y > Height && p.y < Height + 3.1f;

        public static int LandingAt(Vector3 p)
        {
            p = KestrelBridge.InLiftFrame(p);
            int deck = Mathf.RoundToInt((1.13f-p.y)/5);
            return (uint)deck < 4 && Mathf.Abs(p.y + 5*deck - 1.13f) < 1.15f &&
                Mathf.Abs(p.x-X) < 1.18f && p.z > 5.8f && p.z < 7.6f ? deck : -1;
        }

        public bool Request(Vector3 p, int deck, bool powered)
        {
            if (!Inside(p) && (deck != LandingAt(p) && deck != KestrelBridge.LiftAt(p))) return false;
            return state.Request(deck, powered);
        }

        public void Step(NetworkManager net, float dt, bool powered)
        {
            bool blocked = false;
            foreach (var client in net.ConnectedClientsList)
            {
                if (!client.PlayerObject) continue;
                var p = KestrelBridge.InLiftFrame(client.PlayerObject.transform.position);
                if (Mathf.Abs(p.x-X) < 1.6f && Mathf.Abs(p.y-Height-1.55f) < 1.7f &&
                    p.z > 7.05f && p.z < 8.36f) blocked = true;
            }
            state.Step(dt,powered,blocked);
            float delta = state.Height - Height;
            if (delta != 0)
                foreach (var client in net.ConnectedClientsList)
                    if (client.PlayerObject && Inside(client.PlayerObject.transform.position))
                        client.PlayerObject.GetComponent<CrewPlayer>().CarryLift(delta);
            Apply(state.Height,state.Moving ? -1 : state.Floor,state.Target,state.Aperture);
        }

        public void Apply(float height, int docked, int target, float aperture, bool snapshot = true)
        {
            bool moved = height != Height;
            Height = height;
            Docked = docked;
            Target = target;
            gateAudio.Travel(Aperture, aperture, received && snapshot);
            received = true;
            Aperture = aperture;
            car.localPosition = Vector3.up * height;
            // The motor casts during FixedUpdate, before Unity synchronizes moved colliders.
            if (moved) Physics.SyncTransforms();
            doors.Set(aperture);
            for (int i = 0; i < 4; i++) landings[i].Set(docked == i ? aperture : 0);
        }
    }
}
