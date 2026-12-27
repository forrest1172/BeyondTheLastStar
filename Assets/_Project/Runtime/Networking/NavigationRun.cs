using UnityEngine;

namespace BeyondTheLastStar.Networking
{
    // The remote navigator walks through the bridge entrance. A third peer joins after publication.
    internal sealed class NavigationRun
    {
        private int step, wait;
        private bool passed;

        private bool outbound, arrived, moonVisited, returning, walked;

        public Vector2 RoundTrip(CrewPlayer player, Vector3 position, out bool claim)
        {
            claim = false;
            var ship = player.Vessel;
            var owner = player.OwnerClientId;
            if (passed) return Vector2.zero;
            if (++wait % 300 == 0) Debug.Log($"Trip {owner} at {position} pilot={ship.Pilot} target={ship.Destination} local={ship.LocalBody} eta={ship.Arrival}");
            if (ship.InTransit)
            {
                if (ship.Destination == 3)
                {
                    if (!outbound)
                    {
                        var system = ship.SystemData;
                        var last = system.Position(system.Count - 1, 120.25);
                        Debug.Log(System.FormattableString.Invariant($"CATALOG owner={owner} {system.SpectralClass} {system.Temperature}K {system.Event} bodies={system.Count} last={last.x:F3},{last.y:F3},{last.z:F3}"));
                        Debug.Log($"TRANSIT OUT owner={owner}");
                    }
                    outbound = true;
                    if (owner == 1 && !walked)
                    {
                        if (position.x < -3) return Vector2.right;
                        walked = true;
                    }
                }
                else if (ship.Destination == 2) returning = true;
            }
            else if (outbound && ship.SystemData.Seed == 81421 &&
                System.Math.Abs(ship.ReadCourse(ship.LocalBody).Km * 1000 / ship.SystemData[ship.LocalBody].Radius - 3.6) < .01)
            {
                if (ship.LocalBody == 3)
                {
                    if (!arrived && ship.FieldIdentified && ship.FieldCourse.Km < .151 && !ship.Rock.gameObject.activeSelf)
                    {
                        arrived = true;
                        Debug.Log($"FIELD owner={owner} {ship.FieldReading()}");
                    }
                    if (!arrived && owner == 1) return Vector2.zero;
                }
                else if (ship.LocalBody == 7)
                {
                    if (!moonVisited && arrived && !ship.AtField && !ship.Rock.gameObject.activeSelf)
                    {
                        moonVisited = true;
                        Debug.Log($"MOON PASS owner={owner} at {ship.SystemData[7].Name}");
                    }
                    if (!moonVisited && owner == 1) return Vector2.zero;
                }
                else if (moonVisited && arrived && returning && ship.FieldIdentified && ship.Rock.gameObject.activeSelf &&
                    ship.Fix.Range > 117 && ship.Fix.Range < 121 && ship.Destination == 2 && (owner != 1 || walked))
                {
                    passed = true;
                    Debug.Log($"TRANSIT PASS owner={owner} seed=81421 trip=2-3-7-2");
                }
            }
            if (owner == 0)
            {
                if (ship.Pilot == owner)
                {
                    if (!ship.InTransit && ship.Destination != ship.LocalBody && wait % 15 == 0)
                        player.TravelRpc(ship.Destination);
                    return Vector2.zero;
                }
                if (position.z < 51.9f) return Vector2.up;
                var offset = ship.HelmExit - position;
                claim = offset.magnitude < .3f;
                return Vector2.ClampMagnitude(new Vector2(offset.x, offset.z) * 4, 1);
            }
            if (owner != 1 || returning) return Vector2.zero;
            if (step == 0 && position.z < 40.9f) return Vector2.up;
            step = 1;
            var delta = new Vector2(-4.5f - position.x, 41 - position.z);
            if (delta.magnitude > .15f) return Vector2.ClampMagnitude(delta * 4, 1);
            if (wait % 15 == 0 && !ship.InTransit && ship.Destination == ship.LocalBody)
                player.PlotRpc(moonVisited ? 2 : arrived ? 7 : 3, ship.Destination);
            return Vector2.zero;
        }

        public Vector2 Drive(CrewPlayer player, Vector3 position)
        {
            var vessel = player.Vessel;
            if (vessel.Destination == 3 && vessel.SystemData.Seed == 81421 && vessel.ReadCourse(3).Km > 0)
            {
                if (!passed) Debug.Log($"NAV PASS owner={player.OwnerClientId} seed=81421 target=3");
                passed = true;
                return Vector2.zero;
            }
            if (player.OwnerClientId != 1) return Vector2.zero;
            if (step == 0)
            {
                player.PlotRpc(4,2);
                step++;
            }
            if (vessel.Destination != 2)
            {
                Debug.LogError("NAV unauthorized target");
                return Vector2.zero;
            }
            var goal = step == 1 ? new Vector2(0,6.45f) : new Vector2(-2.9f,6.45f);
            var delta = goal - new Vector2(position.x,position.z);
            if (delta.magnitude > .12f) return Vector2.ClampMagnitude(delta * 4,1);
            if (step == 1) step++;
            else if (++wait % 20 == 0)
            {
                player.PlotRpc(0,2);
                player.PlotRpc(1,4);
                player.PlotRpc(3,2);
            }
            return Vector2.zero;
        }
    }
}
