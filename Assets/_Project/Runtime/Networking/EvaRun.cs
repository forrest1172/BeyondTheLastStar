using BeyondTheLastStar.Simulation;
using UnityEngine;

namespace BeyondTheLastStar.Networking
{
    // Headless clients use the same input and owner RPCs as human players.
    internal sealed class EvaRun
    {
        private static readonly Vector2[] Route =
        {
            new(0,-19), new(5.35f,-19), new(5.35f,-21.5f), new(-5.35f,-21.5f),
            new(-5.35f,-24.5f), new(5.35f,-24.5f), new(5.35f,-19),
            new(0,-19), new(0,-9.5f), new(8.7f,-9.5f)
        };
        private int index, ticks, outside, atRail;
        private bool observed, passed, sent;
        private float maximum;

        public Vector2 Drive(CrewPlayer player, Vector3 point, Vector3 confirmed, out bool claim)
        {
            claim = false;
            var ship = player.Vessel;
            var owner = player.OwnerClientId;
            ticks++;
            if (owner == 1)
            {
                if (ticks == 1) player.EvaRpc(EvaAction.Exit, Vector3.zero);
                if (index < Route.Length)
                {
                    if (player.Phase != EvaPhase.Cabin) Debug.LogError("EVA unauthorized exit");
                    var delta = Route[index] - new Vector2(point.x, point.z);
                    if (delta.magnitude < .18f) index++;
                    return Vector2.ClampMagnitude(delta * 4, 1);
                }
                if (!sent && EvaMotion.Near(confirmed))
                {
                    sent = true;
                    player.EvaRpc(EvaAction.Exit, Vector3.zero);
                }
                if (player.Phase == EvaPhase.Latched)
                {
                    if (++atRail == 1) player.EvaRpc(EvaAction.Push, Vector3.left);
                    if (atRail == 20) player.EvaRpc(EvaAction.Push, new Vector3(1,.15f,.25f).normalized);
                }
                if (player.Phase == EvaPhase.Drift)
                {
                    if (atRail < 20) Debug.LogError("EVA inward launch");
                    if (++outside == 1) player.EvaRpc(EvaAction.Push, Vector3.right);
                    if (outside == 40 && Vector3.Distance(point, EvaMotion.Anchor) > 2.8f)
                        Debug.LogError("EVA repeated impulse");
                    if (outside == 450) player.EvaRpc(EvaAction.Return, Vector3.zero);
                }
            }
            foreach (var obj in player.NetworkManager.SpawnManager.SpawnedObjectsList)
            {
                if (!obj.IsPlayerObject || obj.OwnerClientId != 1) continue;
                var crew = obj.GetComponent<CrewPlayer>();
                float range = Vector3.Distance(crew.transform.position, EvaMotion.Anchor);
                if (crew.Phase == EvaPhase.Drift && range > 4 && range < 5.55f &&
                    crew.transform.position.x > 13 && ship.Pilot == 0 && ship.Velocity.magnitude > 2)
                {
                    if (!observed) Debug.Log($"EVA OUTSIDE observer={owner} range={range}");
                    observed = true;
                }
                if (observed && crew.Phase == EvaPhase.Drift) maximum = Mathf.Max(maximum, range);
                if (observed && !passed && maximum <= 5.56f && crew.Phase == EvaPhase.Cabin &&
                    EvaMotion.Near(crew.transform.position))
                {
                    passed = true;
                    Debug.Log($"EVA PASS observer={owner} peak={maximum}");
                }
            }
            if (owner != 0 || ship.Pilot == owner) return Vector2.zero;
            var offset = VesselFlight.Aisle - point;
            claim = offset.magnitude < .3f;
            return Vector2.ClampMagnitude(new Vector2(offset.x, offset.z) * 4, 1);
        }
    }
}
