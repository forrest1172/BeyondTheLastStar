using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    // Position and velocity are expressed in the current simulation frame.
    public struct CrewMotor
    {
        public Vector3 Position;
        public float VerticalSpeed;
        private const float Radius = 0.45f;
        private const float Skin = 0.01f;

        public void Step(Vector2 input, bool sprint, bool jump, Quaternion heading, Vector3 up, float dt)
        {
            var axis = up * 0.55f;
            bool grounded = Physics.SphereCast(Position - axis, Radius, -up, out var ground,
                0.08f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && Vector3.Dot(ground.normal, up) > 0.7f && VerticalSpeed <= 0;
            if (grounded) VerticalSpeed = jump ? 6f : -2f;
            VerticalSpeed -= 18f * dt;

            var direction = heading * new Vector3(input.x, 0, input.y);
            if (grounded && !jump)
                direction = Vector3.ProjectOnPlane(direction, ground.normal).normalized * input.magnitude;
            var delta = (direction * (sprint ? 7 : 4) + up * VerticalSpeed) * dt;
            for (int i = 0; i < 3 && delta.sqrMagnitude > 0.0000001f; i++)
            {
                var route = delta.normalized;
                if (!Physics.CapsuleCast(Position - axis, Position + axis, Radius, route,
                    out var hit, delta.magnitude + Skin, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    Position += delta;
                    break;
                }

                var moved = route * Mathf.Max(hit.distance - Skin, 0);
                Position += moved;
                delta = Vector3.ProjectOnPlane(delta - moved, hit.normal);
                float slope = Vector3.Dot(hit.normal, up);
                if ((slope > 0.7f && VerticalSpeed < 0) || (slope < -0.7f && VerticalSpeed > 0))
                    VerticalSpeed = 0;
            }
        }
    }
}
