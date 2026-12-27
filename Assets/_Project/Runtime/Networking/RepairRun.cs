using UnityEngine;
using BeyondTheLastStar.Core.Power;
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
        private readonly bool power;
        private int stage, wait;
        private bool sawEconomy, sawTrip;
        private int driftTicks;
        private float startX;
        private bool moved;
        public bool Grip => driftTicks >= 12;
        public RepairRun(bool power = false) => this.power = power;

        private int approach;
        private bool called;
        private static readonly Vector2[] ToGravity = { new(-14.91f,6), new(-13,6), new(-13,-10), new(3.7f,-10) };
        private static readonly Vector2[] ToPower = { new(-14.91f,6), new(-13,6), new(-13,-10),
            new(-6.5f,-10), new(-6.5f,-7), new(-9.3f,-7) };

        private Vector2 WalkSystems(CrewPlayer player, Vector3 point)
        {
            var lift = player.Vessel.Lift;
            var position = new Vector2(point.x, point.z);
            var path = LiftRun.Route;
            Vector2 goal;
            if (approach < path.Length) goal = path[approach];
            else
            {
                if (!called)
                {
                    called = true;
                    player.LiftRpc(2);
                }
                if (lift.Docked != 2 || !lift.Open) return Vector2.zero;
                var stops = power ? ToPower : ToGravity;
                if (approach - path.Length >= stops.Length)
                {
                    index = Route.Length;
                    return Vector2.zero;
                }
                goal = stops[approach - path.Length];
            }
            var delta = goal - position;
            if (delta.magnitude < .13f) approach++;
            return Vector2.ClampMagnitude(delta * 5, 1);
        }

        private int index, alarmTicks;
        private bool requested, passed;

        public Vector2 Drive(CrewPlayer player, Vector3 position, Vector3 confirmed)
        {
            bool host = player.IsServer;
            if (power)
            {
                var grid = player.Vessel.Grid;
                if (!requested)
                {
                    requested = true;
                    player.PowerRpc(Switch.Economy, grid.State);
                }
                if (index < Route.Length && grid.Tripped && stage == 0 && !host)
                    Debug.LogError("Power access allowed outside Monitoring");
                if (grid.Economy && grid.Draw == 55 && grid.Gravity && !grid.Machinery) sawEconomy = true;
                if (sawEconomy && grid.Tripped && !grid.Lights && !grid.Gravity && !grid.Machinery) sawTrip = true;
                if (!host && sawTrip && !grid.Gravity && player.Vessel.Lift != null && !moved)
                {
                    if (driftTicks == 0) startX = position.x;
                    if (++driftTicks < 12) return Vector2.right;
                    if (driftTicks >= 28 && confirmed.x > startX + .18f)
                    {
                        moved = true;
                        Debug.Log($"CABIN PASS remote pull and grip during trip at {confirmed}");
                    }
                    return Vector2.zero;
                }
                bool motionVerified = host || player.Vessel.Lift == null || moved;
                if (motionVerified && sawTrip && grid.Gravity && grid.Lights && grid.Machinery && !passed)
                {
                    passed = true;
                    Debug.Log($"POWER PASS owner={player.OwnerClientId} restored={grid.Draw}");
                }
                if (host || passed) return Vector2.zero;
                if (index == Route.Length)
                {
                    if (++wait < 50) return Vector2.zero;
                    wait = 0;
                    if (stage == 0 && grid.Draw == 90) player.PowerRpc(Switch.Machinery, grid.State);
                    else if (stage == 1 && grid.Draw == 55) player.PowerRpc(Switch.Economy, grid.State);
                    else if (stage == 2 && sawEconomy) player.PowerRpc(Switch.Machinery, grid.State);
                    else if (stage == 3 && sawTrip) player.PowerRpc(Switch.Restart, grid.State);
                    else return Vector2.zero;
                    stage++;
                    return Vector2.zero;
                }
                if (player.Vessel.Lift != null) return WalkSystems(player, position);
                var goal = index < Route.Length - 2 ? Route[index] :
                    index == Route.Length - 2 ? new Vector2(0, 1.9f) : new Vector2(-5, 1.65f);
                var move = goal - new Vector2(position.x, position.z);
                if (move.magnitude < .12f) index++;
                return Vector2.ClampMagnitude(move * 4, 1);
            }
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
            if (player.Vessel.Lift != null) return WalkSystems(player, position);
            var delta = Route[index] - new Vector2(position.x, position.z);
            if (delta.magnitude < .18f) index++;
            return Vector2.ClampMagnitude(delta * 4, 1);
        }
    }
}
