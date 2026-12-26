using UnityEngine;

namespace BeyondTheLastStar.Networking
{
    // The remote navigator walks through the bridge entrance. A third peer joins after publication.
    internal sealed class NavigationRun
    {
        private int step, wait;
        private bool passed;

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
