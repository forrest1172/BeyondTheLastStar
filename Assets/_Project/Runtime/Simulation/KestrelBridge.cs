using BeyondTheLastStar.Core.Power;
using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    public sealed class KestrelBridge : MonoBehaviour
    {
        [SerializeField] private Material alloy, lettering;
        [SerializeField] private Transform lighting;
        [SerializeField] private Material guide;
        public Material Guide => guide;
        public Transform Lighting => lighting;
        public Transform Hull { get; private set; }
        public static readonly string[] Groups = { "Command", "Ore", "Systems", "Flight" };
        public static readonly int[] First = { 0, 16, 21, 28, 34 };
        private static readonly Vector3 CorridorPanel = new(-2.6f, 1.52f, 29.10f);
        private static readonly Vector3 BridgePanel = new(2.7f, 1.52f, 30.18f);
        private readonly Door[] doors = new Door[KestrelDoorModes.Count];

        public static Vector3 Spawn(int slot) =>
            new(slot % 2 == 0 ? -.62f : .62f, 1.16f, 25f - 1.4f * (slot / 2));

        // Keep the legacy landing frame for ships without the recessed Flight deck.
        internal static bool SideEntry { get; private set; }
        internal static Quaternion LiftRotation => SideEntry ? Quaternion.Euler(0,-90,0) : Quaternion.identity;
        internal static Vector3 LiftOrigin => SideEntry
            ? new Vector3(-17.25f,0,9.45f) - LiftRotation * new Vector3(-14.91f,0,9.45f)
            : Vector3.zero;
        internal static Vector3 InLiftFrame(Vector3 p) => Quaternion.Inverse(LiftRotation) * (p - LiftOrigin);
        internal static void ConfigureLift() => SideEntry = GameObject.Find("Flight_XVI_Recess") != null;
        public static Vector3 Landing(int deck) => LiftOrigin + LiftRotation * new Vector3(-14.91f, 1.16f - 5 * deck, 6);
        private static Vector3 LiftPanel(int deck) => Landing(deck) + LiftRotation * new Vector3(1.86f,.36f,1.26f);

        public Transform Navigation { get; private set; }
        public Transform Power { get; private set; }
        public Transform Printer { get; private set; }
        public Transform Pump { get; private set; }
        public Transform Regulator { get; private set; }
        private TextMesh regulatorLabel, navigationLabel, powerLabel;
        private bool? warning;

        public void ShowFault(bool active)
        {
            if (warning == active) return;
            warning = active;
            var color = active ? new Color(1,.58f,.1f) : new Color(.08f,.88f,.86f);
            regulatorLabel.color = navigationLabel.color = powerLabel.color = color;
            regulatorLabel.text = active ? "D22   /   F\nRESET REG" : "D22   /   REG\nONLINE";
            navigationLabel.text = active ? "NAV   /   F\nD22 FAULT" : "D01   /   F\nNAVIGATION";
            powerLabel.text = active ? "POWER   /   F\nD22 FAULT" : "D03   /   F\nPOWER";
        }

        private Transform Station(string name, int deck, float x, float z)
        {
            var panel = DoorView.Panel(transform, alloy, new Vector3(x, 1.52f - deck * 5, z),
                deck, lettering, alloy, station: name);
            panel.rotation = Quaternion.Euler(0,90,0);
            panel.name = name + " HMI";
            return panel;
        }

        public static bool AtStation(Vector3 p, Transform panel) =>
            Vector3.Dot(p - panel.position, panel.right) > .18f && VesselFlight.InReach(p, panel.position) &&
            !Physics.Linecast(p, panel.position + panel.right * .23f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

        private void SecurityRack()
        {
            // Facing the open aisle, along the port wall inside D03 Security.
            var rack = new GameObject("Security / equipment rack").transform;
            rack.SetParent(transform, false);
            rack.position = new Vector3(-18.36f, 0, 34.35f);
            var steel = new Color(.17f,.23f,.3f);
            var ochre = new Color(.9f,.43f,.08f);
            foreach (float y in new[] { .25f, 2.25f, 2.94f })
                DoorView.Box(rack, alloy, "Shelf", new(.39f,y,0), new(.86f,.12f,4.65f), steel, true);
            for (int i = -2; i <= 2; i++)
                DoorView.Box(rack, alloy, "Divider", new(.35f,1.58f,i*1.14f), new(.8f,2.65f,.07f), steel, true);
            for (int i = 0; i < 8; i++)
            {
                float z = (i - 3.5f) * .57f;
                DoorView.Box(rack, alloy, "Cradle", new(.24f,.47f,z), new(.46f,.3f,.39f), steel);
                DoorView.Box(rack, alloy, "Retention clip", new(.17f,1.64f,z), new(.29f,.12f,.27f), ochre);
            }
            DoorView.Box(rack, alloy, "Safety stripe", new(.83f,2.25f,0), new(.025f,.07f,4.6f), ochre);
        }

        public void Initialize()
        {
            Hull = GameObject.Find("Kestrel").transform;
            ConfigureLift();
            if (!SideEntry || !GameObject.Find("Command_Security_Rack")) SecurityRack();
            Navigation = Station("NAVIGATION", 0, -4.5f, 42.25f);
            // Inside D17 Workshop and D21 Reactor, facing forward from the entrance walls.
            Printer = Station("3D PRINTER", 1, 12.6f, 16.81f);
            Printer.rotation = Quaternion.Euler(0, -90, 0);
            Power = Station("POWER", 2, -9.3f, -8.24f);
            Power.rotation = Quaternion.Euler(0, -90, 0);
            Regulator = Station("REGULATOR", 2, 3.7f, -8.8f);
            regulatorLabel = Regulator.GetComponentInChildren<TextMesh>();
            navigationLabel = Navigation.GetComponentInChildren<TextMesh>();
            powerLabel = Power.GetComponentInChildren<TextMesh>();
            ShowFault(false);
            Pump = Station("COOLANT", 2, -12.28f, 3);
            Pump.rotation = Quaternion.Euler(0,180,0);
            DoorView.Panel(transform, alloy, CorridorPanel, 0, lettering, alloy).rotation = Quaternion.Euler(0,90,0);
            DoorView.Panel(transform, alloy, BridgePanel, 0, lettering, alloy).rotation = Quaternion.Euler(0,-90,0);
            for (int deck = 0; deck < 4; deck++)
            {
                DoorView.Panel(transform, alloy, LiftPanel(deck), deck, lettering, alloy, true).rotation = LiftRotation * Quaternion.Euler(0,90,0);
            }

            foreach (var button in Hull.GetComponentsInChildren<Renderer>())
            {
                int split = button.name.IndexOf("_BUTTON_A_", System.StringComparison.Ordinal);
                if (split < 0) continue;
                string prefix = button.name.Substring(0, split);
                int n = int.Parse(prefix.Substring(prefix.Length - 2));
                if (n == 1 || n == 32) continue; // exterior locks
                int id = n >= 33 ? n - 21 : n <= 13 ? n - 2 : n + 2;
                doors[id] = new Door(prefix, button, Hull);
            }
        }

        public int PanelAt(Vector3 p)
        {
            if ((p.z < CorridorPanel.z && Vector3.Distance(p, CorridorPanel) < 1.52f) ||
                (p.z > BridgePanel.z && Vector3.Distance(p, BridgePanel) < 1.52f)) return 0;
            return LiftAt(p);
        }

        public static int LiftAt(Vector3 p)
        {
            for (int i = 0; i < 4; i++)
                if (Vector3.Dot(p - LiftPanel(i), LiftRotation * Vector3.forward) < 0 && Vector3.Distance(p, LiftPanel(i)) < 1.85f) return i;
            return -1;
        }

        public int ButtonAt(Vector3 p)
        {
            for (int i = 0; i < doors.Length; i++)
                if (doors[i].AtButton(p)) return i;
            return -1;
        }

        public Door this[int id] => doors[id];

        public sealed class Door
        {
            private readonly Renderer left, right, a, b;
            private readonly Vector3 leftOpen, rightOpen, axis;
            public readonly Vector3 Center;
            public readonly string Name;
            private readonly HydraulicAudio audio;
            private bool opening;
            private DoorMode mode = (DoorMode)255;
            private float last = -1;

            public Door(string prefix, Renderer button, Transform hull)
            {
                left = GameObject.Find(prefix + "_L").GetComponent<Renderer>();
                right = GameObject.Find(prefix + "_R").GetComponent<Renderer>();
                a = button;
                b = GameObject.Find(a.name.Replace("_BUTTON_A_", "_BUTTON_B_")).GetComponent<Renderer>();
                Name = prefix.Substring(prefix.Length - 3) + " " + a.name.Substring(prefix.Length + 10).Replace('_',' ');
                leftOpen = left.transform.position;
                rightOpen = right.transform.position;
                Center = (left.bounds.center + right.bounds.center) * .5f;
                axis = (right.bounds.center - left.bounds.center).normalized;
                audio = new HydraulicAudio(hull, Center);
            }

            public bool AtButton(Vector3 p)
            {
                var normal = Vector3.Cross(axis, Vector3.up);
                var side = Vector3.Dot(p - Center, normal) * Vector3.Dot(a.bounds.center - Center, normal);
                return Vector3.Distance(p, (side > 0 ? a : b).bounds.center) < 1.65f;
            }

            public void Sense(Vector3 delta, ref bool near, ref bool blocked)
            {
                if (Mathf.Abs(delta.y) >= 2 || Mathf.Abs(Vector3.Dot(delta, axis)) >= 2.3f) return;
                float distance = Mathf.Abs(delta.x * axis.z - delta.z * axis.x);
                near |= distance < 4;
                blocked |= distance < 1.05f;
            }

            public void Present(DoorMode next, bool target, float travel, bool play)
            {
                if (last != travel)
                {
                    var offset = axis * (1.32f * (1 - Mathf.SmoothStep(0, 1, travel)));
                    left.transform.position = leftOpen + offset;
                    right.transform.position = rightOpen - offset;
                    last = travel;
                }
                if (mode != next)
                {
                    mode = next;
                    var color = mode == DoorMode.Active ? Color.cyan :
                        mode == DoorMode.SoftLock ? new Color(1,.55f,.05f) : Color.red;
                    DoorView.Tint(a, color);
                    DoorView.Tint(b, color);
                }
                if (play && target != opening) audio.Play(target);
                opening = target;
            }
        }
    }

    // Anchor at the actual opening. Imported mesh pivots can be at the hull origin.
    internal sealed class HydraulicAudio
    {
        private readonly AudioSource source;
        private readonly AudioClip open, close;
        private int direction;

        public HydraulicAudio(Transform parent, Vector3 center)
        {
            if (Application.isBatchMode) return;
            open = Resources.Load<AudioClip>("Hydraulics/Open");
            close = Resources.Load<AudioClip>("Hydraulics/Close");
            source = new GameObject("Hydraulic actuator").AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.transform.position = center;
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.maxDistance = 8;
        }

        public void Play(bool opening)
        {
            if (!source) return;
            source.clip = opening ? open : close;
            source.Play();
        }

        public void Travel(float before, float after, bool audible = true)
        {
            int next = after > before ? 1 : after < before ? -1 : 0;
            if (next == 0) return;
            if (audible && next != direction) Play(next > 0);
            direction = next;
        }
    }
}
