using Unity.Netcode;
using UnityEngine;

namespace BeyondTheLastStar.Presentation
{
    // Fixed in the crew frame. Only clients create emitters.
    public sealed class ShipAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip deckStep, stairStep, drive, vent;
        [SerializeField] private Renderer beacon;
        [SerializeField] private Material warning, ready;
        [SerializeField] private Simulation.VesselFlight vessel;
        [SerializeField] private AudioClip cabinTone, hullTone, panelClick;
        private AudioSource motor, alarm, cabin, hull, panel;
        private readonly AudioSource[] fans = new AudioSource[4];
        private AudioClip pulse;
        private bool running;
        private readonly System.Random stepVariation = new();

        private static AudioSource Source(Transform parent, Vector3 point, AudioClip clip, float volume, float range)
        {
            var source = new GameObject(clip.name).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.transform.position = point;
            source.playOnAwake = false;
            source.loop = true;
            source.clip = clip;
            source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1;
            source.maxDistance = range;
            source.dopplerLevel = 0;
            source.volume = volume;
            return source;
        }

        private bool kestrel;
        private Light indicator;

        public void BindRegulator(Transform panel)
        {
            kestrel = true;
            beacon = panel.Find("Battery").GetComponent<Renderer>();
            beacon.SetPropertyBlock(null);
            if (Application.isBatchMode) return;
            indicator = new GameObject("Regulator indicator").AddComponent<Light>();
            indicator.transform.SetParent(panel,false);
            indicator.transform.localPosition = new Vector3(.48f,.22f,0);
            indicator.range = 1.8f;
            indicator.color = new Color(1,.35f,.04f);
            indicator.enabled = false;
        }

        private void Start()
        {
            if (Application.isBatchMode) { enabled = false; return; }
            motor = Source(transform, kestrel ? new Vector3(10,-8,-20) : new Vector3(7,-10,-14), drive, kestrel ? .31f : .22f, kestrel ? 13 : 9);
            if (kestrel) motor.minDistance = 5;
            for (int i = 0; i < fans.Length; i++)
                fans[i] = Source(transform, kestrel ? new Vector3(-14, 2 - i * 5, 5) : new Vector3(-1, 2 - i * 4, -6), vent, .16f, 7);
            if (kestrel)
            {
                cabin = Source(transform, transform.position, cabinTone, 0, 1);
                hull = Source(transform, transform.position, hullTone, 0, 1);
                panel = Source(transform, transform.position, panelClick, .16f, 1);
                cabin.spatialBlend = hull.spatialBlend = panel.spatialBlend = 0;
                panel.loop = false;
            }
            const int rate = 24000;
            var data = new float[rate * 2];
            for (int i = 0; i < rate; i++)
            {
                float t = i / (float)rate;
                float u = t % .5f;
                if (u < .23f) data[i] = Mathf.Sin(t * 2 * Mathf.PI * 630) * Mathf.Sin(u * Mathf.PI / .23f);
            }
            pulse = AudioClip.Create("Regulator warning", data.Length, 1, rate, false);
            pulse.SetData(data, 0);
            alarm = Source(transform, beacon.transform.position, pulse, .14f, 31);
        }

        public void Step(ref AudioSource source, Transform player, bool stairs)
        {
            if (!source)
            {
                source = Source(player, player.position + Vector3.down * .85f, deckStep, .27f, 8);
                source.loop = false;
            }
            source.pitch = .90f + .12f * (float)stepVariation.NextDouble();
            source.PlayOneShot(stairs ? stairStep : deckStep);
        }

        public void PanelOpened()
        {
            if (panel) panel.Play();
        }

        private static void Fade(AudioSource source, float volume)
        {
            source.volume = Mathf.MoveTowards(source.volume, volume, Time.unscaledDeltaTime * .065f);
            if (source.volume > 0 && !source.isPlaying) source.Play();
            else if (source.volume == 0 && source.isPlaying) source.Stop();
        }

        private void Ambience(NetworkManager net, bool connected, bool powered)
        {
            var avatar = connected ? net.LocalClient.PlayerObject : null;
            bool inside = avatar && avatar.TryGetComponent<Networking.CrewPlayer>(out var crew)
                && crew.Phase == Simulation.EvaPhase.Cabin;
            float depth = inside ? Mathf.InverseLerp(1.15f, -13.85f, avatar.transform.position.y) : 0;
            float cabinLevel = powered ? .075f : .015f;
            float hullLevel = powered ? .025f + .065f * depth : 0;
            if (vessel.InTransit) hullLevel += .07f;
            Fade(cabin, inside ? cabinLevel * .75f : 0);
            Fade(hull, inside ? hullLevel * .75f : 0);
            if (avatar)
            {
                // Treat the engine pair as one long source. Keep its reach local to Systems.
                var p = avatar.transform.position;
                motor.transform.position = new Vector3(10, -8, Mathf.Clamp(p.z, -41, -20));
                motor.volume = .31f * Mathf.Lerp(1, .12f, Mathf.InverseLerp(2, 5, Mathf.Abs(p.y + 8.85f)));
            }
        }

        private void Update()
        {
            var net = NetworkManager.Singleton;
            bool connected = net && net.IsConnectedClient;
            bool powered = connected && vessel.Grid.Machinery;
            if (kestrel) Ambience(net, connected, powered);
            if (powered != running)
            {
                running = powered;
                if (running) motor.Play();
                else motor.Stop();
            }
            for (int i = 0; i < fans.Length; i++)
            {
                bool on = powered && vessel.Decks.Vent(i);
                if (on != fans[i].isPlaying)
                {
                    if (on) fans[i].Play();
                    else fans[i].Stop();
                }
            }
            bool active = connected && vessel.Fault;
            if (indicator)
            {
                indicator.enabled = active;
                if (active) indicator.intensity = 1.4f + .5f * Mathf.Sin((float)net.ServerTime.Time * 6.28f);
            }
            if (active && !alarm.isPlaying) alarm.Play();
            if (!active && alarm.isPlaying) alarm.Stop();
            beacon.sharedMaterial = active ? warning : ready;
        }

        private void OnDestroy()
        {
            if (pulse) Destroy(pulse);
        }
    }
}
