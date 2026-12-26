using Unity.Mathematics;
using UnityEngine;

namespace BeyondTheLastStar.Core
{
    public readonly struct GalacticPose
    {
        public readonly double3 Position;
        public readonly Quaternion Rotation;

        public GalacticPose(double3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
        }

        // Subtract before narrowing. An absolute position must never enter a Transform.
        public static Vector3 Relative(double3 point, double3 origin) => (Vector3)(float3)(point - origin);

        public GalacticPose Advance(Vector3 metresPerSecond, double seconds, Quaternion rotation) =>
            new(Position + new double3(metresPerSecond.x, metresPerSecond.y, metresPerSecond.z) * seconds, rotation);

        public GalacticPose Blend(GalacticPose target, float fraction) =>
            new(math.lerp(Position, target.Position, fraction), Quaternion.Slerp(Rotation, target.Rotation, fraction));
    }
}
