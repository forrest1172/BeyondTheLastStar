using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    // Position and velocity are expressed in the current simulation frame.
    public struct CrewMotor
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public const float Radius = 0.45f;
        public const float HalfSegment = 0.55f;
        public const float Skin = 0.01f;

        // Cabin handholds are approximated by solid surfaces within reach of the capsule.
        // A released grip preserves drift. EVA and the training chamber have separate rules.
        public void CabinGrip(Vector2 move, Quaternion aim, bool push, bool brake, float dt)
        {
            if (!push && !brake && move.sqrMagnitude < .0001f) return;
            var axis = Vector3.up * HalfSegment;
            if (!Physics.CheckCapsule(Position - axis, Position + axis, Radius + .85f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;

            if (brake) Velocity = Vector3.MoveTowards(Velocity, Vector3.zero, 12 * dt);
            else if (push) Velocity = Vector3.ClampMagnitude(Velocity + aim * Vector3.forward * 3, 5);
            else Velocity = Vector3.MoveTowards(Velocity, aim * new Vector3(move.x, 0, move.y) * 2.5f, 9 * dt);
        }

        public void Step(Vector2 input, bool sprint, bool jump, Quaternion heading, Vector3 acceleration, float dt,
            Vector3 launchVelocity = default)
        {
            var up = heading * Vector3.up;
            var axis = up * HalfSegment;
            if (acceleration.sqrMagnitude > 0)
            {
                var direction = heading * new Vector3(input.x, 0, input.y);
                float speed = sprint ? 7 : 4;
                bool grounded = Physics.SphereCast(Position - axis, Radius, -up, out var ground,
                    0.08f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && Vector3.Dot(ground.normal, up) > 0.7f && Vector3.Dot(Velocity, ground.normal) <= 0.01f;
                if (grounded)
                {
                    if (!jump)
                        direction = Vector3.ProjectOnPlane(direction, ground.normal).normalized * input.magnitude;
                    Velocity = direction * speed + up * (jump ? 6 : -2);
                    if (jump) Velocity += launchVelocity;
                }
                else if (input.sqrMagnitude > 0)
                {
                    var planar = Vector3.ProjectOnPlane(Velocity, up);
                    Velocity += Vector3.ClampMagnitude(direction * speed - planar, 18 * dt);
                }
                Velocity += acceleration * dt;
            }

            var delta = Velocity * dt;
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
                Velocity = Vector3.ProjectOnPlane(Velocity, hit.normal);
            }
        }
    }
}
