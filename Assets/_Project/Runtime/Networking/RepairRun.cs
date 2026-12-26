using UnityEngine;
using BeyondTheLastStar.Simulation;

namespace BeyondTheLastStar.Networking
{
    // Loopback check. Host stays on Command and tries an invalid reset.
    internal sealed class RepairRun
    {
        private static readonly Vector2[] Route =
        {
            new(0,-19), new(5.35f,-19), new(5.35f,-21.5f), new(-5.35f,-21.5f),
            new(-5.35f,-24.5f), new(5.35f,-24.5f), new(5.35f,-21.5f),
            new(-5.35f,-21.5f), new(-5.35f,-19), new(0,-19), new(0,-3.5f), new(4,-3.5f)
        };
        private int index, alarmTicks;
        private bool requested, passed;

        public Vector2 Drive(CrewPlayer player, Vector3 position)
        {
            bool host = player.IsServer;
            if (player.Vessel.Fault)
            {
                alarmTicks++;
                if (!requested && (host || (index == Route.Length && alarmTicks > 60)))
                {
                    requested = true;
                    player.RepairRpc();
                }
            }
            else if (requested && !passed && alarmTicks > 30)
            {
                passed = true;
                Debug.Log($"DRILL PASS owner={player.OwnerClientId} at={position}");
            }
            if (host || index == Route.Length) return Vector2.zero;
            var delta = Route[index] - new Vector2(position.x, position.z);
            if (delta.magnitude < .18f) index++;
            return Vector2.ClampMagnitude(delta * 4, 1);
        }
    }
}
