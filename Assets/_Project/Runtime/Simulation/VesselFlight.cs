using System;
using Unity.Netcode;
using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    // Only exterior geometry lives below this transform. Aboard, the ship is the physics frame.
    public sealed class VesselFlight : MonoBehaviour
    {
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
            var pose = Sample(manager && manager.IsListening ? manager.ServerTime.Time : 0);
            var inverse = Quaternion.Inverse(pose.rotation);
            transform.SetPositionAndRotation(inverse * -pose.position, inverse);
        }

        public string Readout(Vector3 position)
        {
            string compartment = position.z > 5 ? "COCKPIT" : position.z < -5 ? "CARGO BAY" :
                position.x < -1.8f ? "ENGINEERING" : position.x > 1.8f ? "AIRLOCK   /   SEALED" : "CENTRAL CORRIDOR";
            return "K E S T R E L     0 7     /     " + compartment + "     /     AUTO";
        }
    }
}
