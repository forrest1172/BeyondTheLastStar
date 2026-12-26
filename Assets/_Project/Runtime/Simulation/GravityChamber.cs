using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    // The rear bay of NetworkTest is aligned with the simulation frame.
    public sealed class GravityChamber : MonoBehaviour
    {
        public enum Field : byte { Floor, RightWall, Drift, Ceiling, LeftWall }
        public Field Mode { get; private set; }
        private double nextChange;

        public static bool Contains(Vector3 position) => position.z <= -4f;

        public void ResetField()
        {
            Mode = Field.Floor;
            nextChange = 0;
        }

        // Called by the server only, using the authoritative capsule centre.
        public void Request(Vector3 position, bool reset)
        {
            if (!Contains(position) || Time.fixedTimeAsDouble < nextChange) return;
            Mode = reset || Mode == Field.LeftWall ? Field.Floor : Mode + 1;
            nextChange = Time.fixedTimeAsDouble + 0.3;
        }

        public static Quaternion Orientation(Field field)
        {
            float roll = field switch
            {
                Field.RightWall or Field.Drift => 90,
                Field.Ceiling => 180,
                Field.LeftWall => -90,
                _ => 0
            };
            return Quaternion.AngleAxis(roll, Vector3.forward);
        }

        // Keep a rotated capsule clear of the four flat surfaces of the bay.
        public static Vector3 Fit(Vector3 position, Vector3 up)
        {
            var extent = new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), 0) * CrewMotor.HalfSegment;
            float margin = CrewMotor.Radius + CrewMotor.Skin;
            position.x = Mathf.Clamp(position.x, -11.8f + margin + extent.x, 11.8f - margin - extent.x);
            position.y = Mathf.Clamp(position.y, margin + extent.y, 8 - margin - extent.y);
            return position;
        }
    }
}
