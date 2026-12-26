using System;
using Unity.Netcode;
using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    // Only exterior geometry lives below this transform. Aboard, the ship is the physics frame.
    public sealed class VesselFlight : MonoBehaviour
    {
        public const ulong Empty = ulong.MaxValue;
        public static readonly Vector3 Chair = new(-2.65f, 1.08f, 9.12f);
        public static readonly Vector3 Aisle = new(-1.36f, 1.01f, 9);
        public ulong Pilot { get; private set; } = Empty;
        public bool Automatic { get; private set; } = true;
        public Pose Ship { get; private set; } = Pose.identity;
        public Vector3 Velocity { get; private set; }
        public bool Braking { get; private set; }
        private const float Limit = 62;
        private Vector3 thrust, turn;
        private double lastInput;
        private Pose displayed = Pose.identity;
        private int latest;

        public void ResetFlight()
        {
            Pilot = Empty;
            Ship = displayed = Pose.identity;
            Automatic = true;
            Braking = false;
            Velocity = thrust = turn = Vector3.zero;
            latest = 0;
        }

        public static bool Near(Vector3 position) => Vector3.Distance(position, Chair) < 1.85f;

        public bool Claim(ulong owner, Vector3 position)
        {
            if (Pilot != Empty || !Near(position)) return false;
            Pilot = owner;
            Automatic = false;
            Braking = false;
            lastInput = Time.fixedTimeAsDouble;
            return true;
        }

        public void Release(ulong owner)
        {
            if (Pilot != owner) return;
            Pilot = Empty;
            thrust = turn = Vector3.zero;
            Braking = true;
        }

        public void Steer(ulong owner, Vector3 translation, Vector3 rotation, bool brake)
        {
            if (Pilot != owner || Pilot == Empty || !float.IsFinite(translation.sqrMagnitude)
                || !float.IsFinite(rotation.sqrMagnitude)) return;
            lastInput = Time.fixedTimeAsDouble;
            thrust = Vector3.ClampMagnitude(translation, 1);
            turn = Vector3.ClampMagnitude(rotation, 1);
            Braking = brake;
        }

        private void FixedUpdate()
        {
            var manager = NetworkManager.Singleton;
            if (!manager || !manager.IsServer || !manager.IsListening) return;
            if (Automatic)
            {
                double t = manager.ServerTime.Time;
                Ship = Sample(t);
                Velocity = (Sample(t + 0.02).position - Ship.position) / 0.02f;
                return;
            }
            if (Time.fixedTimeAsDouble - lastInput > 0.25)
            {
                turn = thrust = Vector3.zero;
                Braking = true;
            }
            float dt = Time.fixedDeltaTime;
            var rotation = (Ship.rotation * Quaternion.Euler(turn * (65 * dt))).normalized;
            Velocity = Braking ? Vector3.MoveTowards(Velocity, Vector3.zero, 14 * dt)
                : Vector3.ClampMagnitude(Velocity + rotation * thrust * (8 * dt), 12);
            var position = Ship.position + Velocity * dt;
            // Stay inside the finite practice scenery until astronomical navigation is available.
            if (position.sqrMagnitude > Limit * Limit)
            {
                position = position.normalized * Limit;
                if (Vector3.Dot(position, Velocity) > 0) Velocity = Vector3.ProjectOnPlane(Velocity, position);
            }
            Ship = new Pose(position, rotation);
        }

        public void Receive(int tick, ulong pilot, bool automatic, Vector3 position, Quaternion rotation,
            Vector3 velocity, bool braking)
        {
            if (tick <= latest) return;
            latest = tick;
            Pilot = pilot;
            Automatic = automatic;
            Ship = new Pose(position, rotation);
            Velocity = velocity;
            Braking = braking;
        }

        public static Pose Sample(double seconds)
        {
            float phase = (float)(seconds % 96 * (Math.PI / 48));
            var position = new Vector3(36 * Mathf.Sin(phase), 7 * Mathf.Sin(2 * phase),
                25 * Mathf.Sin(3 * phase));
            var attitude = Quaternion.Euler(7 * Mathf.Sin(3 * phase), 22 * Mathf.Sin(phase),
                12 * Mathf.Sin(2 * phase));
            return new Pose(position, attitude);
        }

        private void LateUpdate()
        {
            var manager = NetworkManager.Singleton;
            if (!manager || !manager.IsListening) ResetFlight();
            float blend = 1 - Mathf.Exp(-22 * Time.deltaTime);
            displayed.position = Vector3.Lerp(displayed.position, Ship.position, blend);
            displayed.rotation = Quaternion.Slerp(displayed.rotation, Ship.rotation, blend);
            var inverse = Quaternion.Inverse(displayed.rotation);
            transform.SetPositionAndRotation(inverse * -displayed.position, inverse);
        }

        public string Readout(Vector3 position, bool inReach)
        {
            string compartment = position.z > 5 ? "COCKPIT" : position.z < -5 ? "CARGO BAY" :
                position.x < -1.8f ? "ENGINEERING" : position.x > 1.8f ? "AIRLOCK   /   SEALED" : "CENTRAL CORRIDOR";
            if (Pilot == NetworkManager.Singleton.LocalClientId)
            {
                string mode = Ship.position.magnitude > Limit - 1 ? "RANGE LIMIT" : Braking ? "BRAKE" : "MANUAL";
                return $"{mode}   {Velocity.magnitude:F1} m/s   /   F  Leave helm   /   X  Brake\nWASD  Thrust    Space/Ctrl  Rise/Fall    Mouse  Steer    Q/E  Roll";
            }
            string state = Automatic ? "AUTO" : Pilot == Empty ? "HOLD" : $"PILOT {Pilot}";
            if (inReach) return Pilot == Empty ? "F    /    Take helm" : "Helm occupied    /    " + state;
            if (position.z > 5 && Pilot == Empty) return "COCKPIT    /    Approach left seat and press F";
            return $"KESTREL 07    /    {compartment}    /    {state}    {Velocity.magnitude:F1} m/s";
        }
    }
}
