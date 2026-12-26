using BeyondTheLastStar.Simulation;
using UnityEngine;

namespace BeyondTheLastStar.Networking
{
    // Only constructed by the two-player smoke test. Commands take the normal input/RPC path.
    internal sealed class VesselTraversal
    {
        private static readonly Vector2[] Route =
        {
            new(0, 9), Vector2.zero, new(-5, 0), new(4, 0), Vector2.zero, new(0, -10), Vector2.zero
        };
        private int waypoint, observed;
        private bool jumped, airborne;
        private Pose start;
        private double started;

        public Vector2 Drive(Vector3 position, out bool jump)
        {
            jump = false;
            var here = new Vector2(position.x, position.z);
            if (waypoint < Route.Length && Vector2.Distance(here, Route[waypoint]) < 0.24f) waypoint++;
            if (waypoint == Route.Length) return Vector2.zero;
            if (!jumped && position.z > 5.6f)
            {
                jumped = true;
                jump = true;
            }
            return (Route[waypoint] - here).normalized;
        }

        public void Observe(ulong owner, Vector3 position, double time)
        {
            if (observed == Route.Length) return;
            if (started == 0)
            {
                started = time;
                start = VesselFlight.Sample(time);
            }
            airborne |= position.y > 1.5f;
            if (Vector2.Distance(new Vector2(position.x, position.z), Route[observed]) > 0.65f) return;
            observed++;
            if (observed != Route.Length) return;
            var end = VesselFlight.Sample(time);
            var distance = Vector3.Distance(start.position, end.position);
            var angle = Quaternion.Angle(start.rotation, end.rotation);
            if (!airborne || position.y > 1.1f || distance < 1 || angle < 1)
            {
                Debug.LogError($"Vessel test failed for {owner}: jump={airborne}, distance={distance}, angle={angle}");
                return;
            }
            Debug.Log($"VESSEL PASS owner={owner} waypoints={observed} travel={distance:F1}m rotation={angle:F1}deg");
        }
    }
}
