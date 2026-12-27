using BeyondTheLastStar.Core.Power;
using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    public sealed class KestrelBridge : MonoBehaviour
    {
        [SerializeField] private Transform left, right;
        [SerializeField] private Renderer corridorButton, bridgeButton;
        [SerializeField] private Material alloy, lettering;
        [SerializeField] private Transform lighting;
        private static readonly Vector3 CorridorPanel = new(-2.1f, 1.52f, 26);
        private static readonly Vector3 BridgePanel = new(2.7f, 1.52f, 30.18f);
        private Vector3 leftOpen, rightOpen;
        private Light[] lamps;
        private float[] levels;
        private VesselFlight vessel;
        private AudioSource source;
        private AudioClip open, close;
        private bool opening;
        private DoorMode mode = (DoorMode)255;
        public Vector3 Center { get; private set; }

        public static Vector3 Spawn(int slot) =>
            new(slot % 2 == 0 ? -.62f : .62f, 1.16f, 25f - 1.4f * (slot / 2));

        public void Initialize(VesselFlight ship)
        {
            vessel = ship;
            leftOpen = left.position;
            rightOpen = right.position;
            Center = (left.GetComponent<Renderer>().bounds.center + right.GetComponent<Renderer>().bounds.center) * .5f;
            DoorView.Panel(transform, alloy, CorridorPanel, 0, lettering, alloy);
            DoorView.Panel(transform, alloy, BridgePanel, 0, lettering, alloy).rotation = Quaternion.Euler(0,-90,0);
            lamps = lighting.GetComponentsInChildren<Light>();
            levels = System.Array.ConvertAll(lamps, lamp => lamp.intensity);
            if (Application.isBatchMode) return;
            var audio = new GameObject("Bridge hydraulics");
            audio.transform.SetParent(transform, false);
            audio.transform.position = Center;
            source = audio.AddComponent<AudioSource>();
            source.spatialBlend = 1;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.maxDistance = 8;
            open = Resources.Load<AudioClip>("Hydraulics/Open");
            close = Resources.Load<AudioClip>("Hydraulics/Close");
        }

        public bool AtPanel(Vector3 p) =>
            (p.x > CorridorPanel.x && Vector3.Distance(p, CorridorPanel) < 1.52f) ||
            (p.z > BridgePanel.z && Vector3.Distance(p, BridgePanel) < 1.52f);

        public bool AtButton(Vector3 p) => Vector3.Distance(p,
            (p.z < Center.z ? corridorButton : bridgeButton).bounds.center) < 1.65f;

        public void Present(DoorMode next, bool target, float travel, bool play)
        {
            var offset = Vector3.right * (1.32f * (1 - Mathf.SmoothStep(0, 1, travel)));
            left.position = leftOpen + offset;
            right.position = rightOpen - offset;
            if (mode != next)
            {
                mode = next;
                var color = mode == DoorMode.Active ? Color.cyan :
                    mode == DoorMode.SoftLock ? new Color(1,.55f,.05f) : Color.red;
                DoorView.Tint(corridorButton, color);
                DoorView.Tint(bridgeButton, color);
            }
            if (play && target != opening && source)
            {
                source.clip = target ? open : close;
                source.Play();
            }
            opening = target;
        }

        private void LateUpdate()
        {
            if (!vessel || Application.isBatchMode) return;
            float level = vessel.Decks.Lights(0) ? vessel.Grid.LampLevel(0) : 0;
            for (int i = 0; i < lamps.Length; i++) lamps[i].intensity = levels[i] * level;
        }
    }
}
