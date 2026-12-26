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
        private bool started;
        public bool AtHelm => waypoint == Route.Length;
        private int flightStep;
        private bool attempted, nearSeat;
        private Pose takeover;
        private bool occupied, moving, walked, stopped, complete;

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

        public Vector2 FlightTest(VesselFlight ship, ulong owner, Vector3 position, Vector3 confirmed,
            out bool? request, out Vector3 thrust, out Vector3 turn, out bool brake)
        {
            request = null;
            thrust = turn = Vector3.zero;
            brake = false;
            if (!nearSeat)
            {
                var here = new Vector2(position.x, position.z);
                var destination = new Vector2(-1.25f, 9);
                if (position.z < 6) destination.x = 0;
                if (position.z < 6 || Vector2.Distance(destination, here) > .15f)
                    return (destination - here).normalized;
                if (!VesselFlight.Near(confirmed)) return Vector2.zero;
                nearSeat = true;
                Debug.Log($"Pilot test {owner} reached helm at {confirmed}");
            }
            if (owner == 0)
            {
                if (!attempted && ship.Pilot == 1)
                {
                    request = true; // server must reject the occupied seat
                    attempted = true;
                }
                if (!attempted) return Vector2.zero;
                if (position.x < -.4f) return Vector2.right;
                return position.z > -8 ? Vector2.down : Vector2.zero;
            }
            if (!attempted)
            {
                request = true;
                attempted = true;
            }
            if (ship.Pilot != owner) return Vector2.zero;
            flightStep++;
            if (flightStep <= 145)
            {
                thrust = new Vector3(0.4f, 0.25f, 0.85f);
                turn = new Vector3(-0.18f, 0.35f, 0.24f);
            }
            else brake = true;
            if (flightStep == 230) request = false;
            return Vector2.zero;
        }

        public void Observe(ulong owner, Vector3 position, VesselFlight ship)
        {
            if (observed == Route.Length)
            {
                if (complete) return;
                if (ship.Pilot == 1)
                {
                    if (!occupied) takeover = ship.Ship;
                    occupied = true;
                    moving |= Vector3.Distance(takeover.position, ship.Ship.position) > 2 &&
                        Quaternion.Angle(takeover.rotation, ship.Ship.rotation) > 10;
                    walked |= owner == 0 ? position.z < -5 : Vector3.Distance(position, VesselFlight.Chair) < .1f;
                    stopped |= moving && ship.Braking && ship.Velocity.magnitude < .05f;
                }
                if (stopped && walked && ship.Pilot == VesselFlight.Empty && !ship.Automatic &&
                    (owner != 1 || Vector3.Distance(position, VesselFlight.Aisle) < .2f))
                {
                    complete = true;
                    Debug.Log($"FLIGHT PASS owner={owner} pilot=1 brake=hold");
                }
                return;
            }
            if (!started)
            {
                started = true;
                start = ship.Ship;
            }
            airborne |= position.y > 1.5f;
            if (Vector2.Distance(new Vector2(position.x, position.z), Route[observed]) > 0.65f) return;
            observed++;
            if (observed != Route.Length) return;
            var end = ship.Ship;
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
