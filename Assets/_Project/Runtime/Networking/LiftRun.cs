using UnityEngine;

namespace BeyondTheLastStar.Networking
{
    // Standalone -testLift clients board from spawn through the Forum.
    internal sealed class LiftRun
    {
        internal static readonly Vector2[] Route =
        {
            new(-.62f, 4), new(-3.5f,3), new(-4,0), new(-13,0), new(-13,6),
            new(-14.91f,6), new(-14.91f,9.44f)
        };
        private int index, ticks;
        private bool requested, travelled, passed;

        public Vector2 Drive(CrewPlayer player, Vector3 point)
        {
            var lift = player.Vessel.Lift;
            var position = new Vector2(point.x,point.z);
            if (++ticks % 500 == 0 && !passed)
                Debug.Log($"Lift route {index} at {point} {lift.Status}");
            if (index < Route.Length)
            {
                var delta = Route[index] - position;
                if (delta.magnitude < .13f) index++;
                return Vector2.ClampMagnitude(delta * 5,1);
            }
            if (!requested && !player.IsServer)
            {
                player.LiftRpc(3);
                requested = true;
            }
            if (lift.Docked < 0)
            {
                travelled = true;
                if (Mathf.Abs(point.y - lift.Height - 1.13f) > .12f)
                    Debug.LogError($"Lift rider lost floor {point} car={lift.Height}");
            }
            if (!travelled || lift.Docked != 3 || !lift.Open) return Vector2.zero;
            if (point.z > 6.15f) return Vector2.down;
            if (!passed && Mathf.Abs(point.y + 13.87f) < .1f)
            {
                passed = true;
                Debug.Log($"LIFT PASS owner={player.OwnerClientId} at {point}");
            }
            return Vector2.zero;
        }
    }
}
