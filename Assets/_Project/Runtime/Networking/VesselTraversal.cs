using BeyondTheLastStar.Simulation;
using BeyondTheLastStar.Core;
using Unity.Mathematics;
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
        private GalacticPose start;
        private bool started;
        public bool AtHelm => waypoint == Route.Length;
        private int flightStep;
        private bool attempted, nearSeat;
        private GalacticPose takeover;
        private int initialShifts;
        private Vector3 cabinReference;
        private bool cabinStable;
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
            else if (flightStep > 660) brake = true;
            if (flightStep == 745) request = false;
            return Vector2.zero;
        }

        public void Observe(ulong owner, Vector3 position, VesselFlight ship)
        {
            if (observed == Route.Length)
            {
                if (complete) return;
                if (ship.Pilot == 1)
                {
                    if (!occupied)
                    {
                        takeover = ship.Ship;
                        initialShifts = ship.Exterior.Shifts;
                    }
                    occupied = true;
                    moving |= math.distance(takeover.Position, ship.Ship.Position) > 120 &&
                        Quaternion.Angle(takeover.Rotation, ship.Ship.Rotation) > 10;
                    walked |= owner == 0 ? position.z < -5 : Vector3.Distance(position, VesselFlight.Chair) < .1f;
                    if (walked && math.distance(takeover.Position, ship.Ship.Position) > 45)
                    {
                        if (!cabinStable)
                        {
                            cabinReference = position;
                            cabinStable = true;
                        }
                        if (Vector3.Distance(cabinReference, position) > .005f)
                            throw new System.InvalidOperationException("Cabin position shifted during coast");
                    }
                    stopped |= moving && ship.Braking && ship.Velocity.magnitude < .05f;
                }
                if (stopped && walked && ship.Pilot == VesselFlight.Empty && !ship.Automatic &&
                    (owner != 1 || Vector3.Distance(position, VesselFlight.Aisle) < .2f))
                {
                    double range = math.distance(ship.Ship.Position, VesselFlight.StartPoint);
                    if (range < 80 || !cabinStable || ship.Exterior.Shifts - initialShifts < 3 ||
                        ship.Exterior.MaxShiftError > .001f) return;
                    complete = true;
                    var system = ship.SystemData;
                    var sample = system.Position(6, 120.25);
                    Debug.Log(System.FormattableString.Invariant($"SYSTEM PASS owner={owner} seed={system.Seed} moon={sample.x:F3},{sample.y:F3},{sample.z:F3}"));
                    Debug.Log($"ORIGIN PASS owner={owner} range={range:F3} shifts={ship.Exterior.Shifts} error={ship.Exterior.MaxShiftError:F6}");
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
            var distance = math.distance(start.Position, end.Position);
            var angle = Quaternion.Angle(start.Rotation, end.Rotation);
            if (!airborne || position.y > 1.1f || distance < 1 || angle < 1)
            {
                Debug.LogError($"Vessel test failed for {owner}: jump={airborne}, distance={distance}, angle={angle}");
                return;
            }
            Debug.Log($"VESSEL PASS owner={owner} waypoints={observed} travel={distance:F1}m rotation={angle:F1}deg");
        }
    }
}
