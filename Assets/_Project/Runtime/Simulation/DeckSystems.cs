using BeyondTheLastStar.Core.Power;
using Unity.Netcode;
using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    public enum DeckCommand : byte { Active, Soft, Hard, Override, Lights, Ventilation }

    // Six protocol slots per deck. D01 slot 5 is unused. Positions are in the cabin frame.
    public sealed class DeckSystems
    {
        public const int Slots = 6;
        private static readonly string[] DeckNames =
            { "D01 COMMAND", "D02 HABITATION", "D03 OPERATIONS", "D04 ENGINEERING" };

        public static int DeckIndex(Transform group) => System.Math.Max(0, System.Array.IndexOf(DeckNames, group.name));
        public readonly string[] Rooms =
        {
            "CAPTAIN", "BRIEFING", "CHART ROOM", "SECURITY", "LOCKERS", null,
            "BUNKS A", "MEDBAY", "KITCHEN", "BUNKS B", "MESS HALL", "GALLEY",
            "MINING BAY", "PROCESSING", "ORE STORE", "LANDER BAY", "AIRLOCK", "FREIGHT",
            "MONITORING", "REACTOR", "WATER", "OXYGEN", "GRAVITY", "ENGINE ROOM"
        };

        private readonly HydraulicDoor[] rules = new HydraulicDoor[24];
        private readonly DoorView[] views = new DoorView[24];
        private readonly Vector3[] centers = new Vector3[24];
        private readonly float[] widths = new float[24];
        private readonly Vector3[] panels = new Vector3[4];
        private bool received;
        public ulong Settings { get; private set; }
        public ulong UpperMotion { get; private set; }
        public ulong LowerMotion { get; private set; }
        public ulong ExtraMotion { get; private set; }
        public bool Kestrel => bridge;
        public int First(int deck) => bridge ? KestrelBridge.First[deck] : Slots * deck;
        private int DeckOf(int id) => bridge ? (id < First(1) ? 0 : id < First(2) ? 1 : id < First(3) ? 2 : 3) : id / Slots;
        private int BreakerShift => bridge ? 56 : 48;
        public byte Breakers => (byte)(Settings >> BreakerShift);
        public bool Lights(int deck) => (Breakers & (1 << deck)) == 0;
        public bool Vent(int deck) => (Breakers & (16 << deck)) == 0;
        public DoorMode Mode(int id) => bridge ? KestrelDoorModes.Read(Settings, id) : (DoorMode)((Settings >> (id * 2)) & 3);
        public bool IsOpen(int id) => (Motion(id) & 16) != 0;
        private int Motion(int id) => (int)(((id < 12 ? UpperMotion : id < 24 ? LowerMotion : ExtraMotion) >> (id % 12 * 5)) & 31);

        private readonly KestrelBridge bridge;

        public DeckSystems(KestrelBridge bridge)
        {
            this.bridge = bridge;
            Rooms = new string[KestrelDoorModes.Count];
            rules = new HydraulicDoor[KestrelDoorModes.Count];
            centers = new Vector3[KestrelDoorModes.Count];
            for (int id = 0; id < Rooms.Length; id++)
            {
                Rooms[id] = bridge[id].Name;
                centers[id] = bridge[id].Center;
                rules[id] = new HydraulicDoor();
            }
            Reset();
        }

        public DeckSystems(Transform ship, Material lettering, Material indicator)
        {
            var material = GameObject.Find("Alloy").GetComponent<Renderer>().sharedMaterial;
            if (!indicator) indicator = material;
            var open = Resources.Load<AudioClip>("Hydraulics/Open");
            var close = Resources.Load<AudioClip>("Hydraulics/Close");
            for (int deck = 0; deck < 4; deck++)
            {
                panels[deck] = new Vector3(-1.74f, 1.52f - deck * 4, -17.44f);
                DoorView.Panel(ship, material, panels[deck], deck, lettering, indicator);
            }
            for (int id = 0; id < Rooms.Length; id++)
            {
                if (Rooms[id] == null) continue;
                var deck = ship.Find(DeckNames[id / Slots]);
                var room = deck.Find(Rooms[id]);
                // Match the short lintel above the gap between the two full-height walls.
                foreach (Transform part in room)
                {
                    if (!part.TryGetComponent<BoxCollider>(out var wall)) continue;
                    var bounds = wall.bounds;
                    if (Mathf.Abs(Mathf.Abs(bounds.center.x) - 2) > .05f ||
                        Mathf.Abs(bounds.size.y - 1.16f) > .05f) continue;
                    centers[id] = new Vector3(bounds.center.x, deck.position.y + 1.3f, bounds.center.z);
                    widths[id] = bounds.size.z - .10f;
                    rules[id] = new HydraulicDoor();
                    views[id] = new DoorView(room, material, centers[id], widths[id], open, close, indicator);
                    break;
                }
                if (rules[id] == null) throw new System.InvalidOperationException("Missing doorway for " + Rooms[id]);
            }
        }

        public void Reset()
        {
            Settings = UpperMotion = LowerMotion = ExtraMotion = 0;
            received = false;
            foreach (var rule in rules) rule?.Reset();
            Present(false);
        }

        public int PanelAt(Vector3 p)
        {
            if (bridge) return bridge.PanelAt(p);
            for (int i = 0; i < panels.Length; i++)
                if (p.x > -1.95f && Vector3.Distance(p, panels[i]) < 1.52f) return i;
            return -1;
        }

        public int ButtonAt(Vector3 p)
        {
            if (bridge) return bridge.ButtonAt(p);
            int closest = -1;
            float distance = 1.68f;
            for (int i = 0; i < rules.Length; i++)
            {
                if (rules[i] == null) continue;
                var delta = p - centers[i];
                // The center of the opening and both jamb switches are reachable.
                delta.z = Mathf.Max(0, Mathf.Abs(delta.z) - widths[i] * .5f);
                if (delta.magnitude >= distance) continue;
                closest = i;
                distance = delta.magnitude;
            }
            return closest;
        }

        public string Hint(Vector3 p)
        {
            int deck = PanelAt(p);
            if (bridge && KestrelBridge.LiftAt(p) >= 0) return $"E   /   Lift and D0{deck+1} controls";
            if (deck >= 0) return $"E   /   D0{deck+1} deck controls";
            int id = ButtonAt(p);
            if (id < 0) return null;
            if (Mode(id) == DoorMode.HardLock)
                return Rooms[id] + (IsOpen(id) ? "   /   Override" : "   /   Hard lock   /   Use deck console");
            return Rooms[id] + (Mode(id) == DoorMode.Active ? "   /   Auto" : "   /   Soft lock") + "   /   E   Open";
        }

        public void Press(Vector3 p, int id)
        {
            if ((uint)id < rules.Length && ButtonAt(p) == id) rules[id]?.Request(false);
        }

        public bool Command(Vector3 p, int id, DeckCommand command, ulong expected)
        {
            if ((uint)id >= rules.Length || rules[id] == null || Settings != expected ||
                PanelAt(p) != DeckOf(id)) return false;
            int shift = id * 2;
            switch (command)
            {
                case DeckCommand.Active:
                case DeckCommand.Soft:
                case DeckCommand.Hard:
                    rules[id].SetMode((DoorMode)command);
                    Settings = bridge ? KestrelDoorModes.Write(Settings, id, (DoorMode)command) :
                        (Settings & ~(3UL << shift)) | ((ulong)command << shift);
                    return true;
                case DeckCommand.Override: return rules[id].Request(true);
                case DeckCommand.Lights: Settings ^= 1UL << (BreakerShift + DeckOf(id)); return true;
                case DeckCommand.Ventilation: Settings ^= 1UL << (BreakerShift + 4 + DeckOf(id)); return true;
                default: return false;
            }
        }

        public void Step(NetworkManager net, float dt, bool blackout)
        {
            ulong upper = 0, lower = 0, extra = 0;
            for (int id = 0; id < rules.Length; id++)
            {
                var door = rules[id];
                if (door == null) continue;
                bool near = false, blocked = false;
                foreach (var client in net.ConnectedClientsList)
                {
                    if (!client.PlayerObject) continue;
                    var delta = client.PlayerObject.transform.position - centers[id];
                    if (bridge)
                    {
                        bridge[id].Sense(delta, ref near, ref blocked);
                        continue;
                    }
                    if (Mathf.Abs(delta.y) > 1.95f || Mathf.Abs(delta.z) > widths[id] * .5f + .48f) continue;
                    near |= Mathf.Abs(delta.x) < 1.85f;
                    blocked |= Mathf.Abs(delta.x) < .68f;
                }
                door.Step(near, blocked, dt, blackout, Rooms[id] == "AIRLOCK");
                // 5 bits per doorway: target and normalized aperture. Late joiners receive the current travel.
                ulong motion = (ulong)(Mathf.RoundToInt(15 * door.Travel) | (door.Opening ? 16 : 0)) << (id % 12 * 5);
                if (id < 12) upper |= motion;
                else if (id < 24) lower |= motion; else extra |= motion;
            }
            Apply(Settings, upper, lower, extra);
        }

        public void Apply(ulong settings, ulong upper, ulong lower, ulong extra)
        {
            Settings = settings;
            UpperMotion = upper;
            LowerMotion = lower;
            ExtraMotion = extra;
            Present(received);
            received = true;
        }

        private void Present(bool play)
        {
            if (bridge)
            {
                for (int i = 0; i < rules.Length; i++)
                    bridge[i].Present(Mode(i), IsOpen(i), (Motion(i) & 15) / 15f, play);
                return;
            }
            for (int i = 0; i < views.Length; i++)
                views[i]?.Set(Mode(i), IsOpen(i), (Motion(i) & 15) / 15f, play);
        }
    }
}
