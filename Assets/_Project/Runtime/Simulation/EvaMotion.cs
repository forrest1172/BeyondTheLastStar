using BeyondTheLastStar.Core;
using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    public enum EvaPhase : byte { Cabin, Outbound, Latched, Drift, Reel, Inbound }
    public enum EvaAction : byte { Exit, Push, Return }

    // Local position for presentation, inertial velocity for free flight.
    public sealed class EvaMotion
    {
        public static readonly Vector3 Inside = new(8.75f, -6.99f, -9.5f);
        public static readonly Vector3 Anchor = new(10.7f, -6.65f, -9.5f);
        public const float Length = 5.5f;
        public EvaPhase Phase { get; private set; }
        private Vector3 inertial, impulse;
        private GalacticPose previous;
        private float elapsed;

        public static bool Near(Vector3 p) => Vector3.Distance(p, Inside) <= 1.05f;

        public bool Request(EvaAction action, Vector3 point, Vector3 aim)
        {
            switch (action)
            {
                case EvaAction.Exit when Phase == EvaPhase.Cabin && Near(point):
                    Phase = EvaPhase.Outbound;
                    break;
                case EvaAction.Push when Phase == EvaPhase.Latched:
                    if (!float.IsFinite(aim.sqrMagnitude) || Mathf.Abs(aim.sqrMagnitude - 1) > .01f ||
                        aim.x < .1f) return false;
                    impulse = aim.normalized * 2.5f;
                    Phase = EvaPhase.Drift;
                    break;
                case EvaAction.Return when Phase == EvaPhase.Drift || Phase == EvaPhase.Latched:
                    Phase = EvaPhase.Reel;
                    break;
                default: return false;
            }
            elapsed = 0;
            return true;
        }

        public void Step(ref CrewMotor motor, GalacticPose ship, float dt)
        {
            elapsed += dt;
            switch (Phase)
            {
                case EvaPhase.Outbound:
                    motor.Position = Vector3.MoveTowards(motor.Position, elapsed < .55f ? Inside : Anchor, 2.8f * dt);
                    if (motor.Position == Anchor) Phase = EvaPhase.Latched;
                    break;
                case EvaPhase.Drift:
                    // Subtract double-precision ship positions before converting to metres.
                    var worldOffset = previous.Rotation * motor.Position;
                    var shift = GalacticPose.Relative(ship.Position, previous.Position);
                    var inverse = Quaternion.Inverse(ship.Rotation);
                    var surface = (shift + ship.Rotation * motor.Position - worldOffset) / dt;
                    if (impulse != Vector3.zero)
                    {
                        inertial = surface + ship.Rotation * impulse;
                        impulse = Vector3.zero;
                    }
                    var next = inverse * (worldOffset + inertial * dt - shift);
                    var relative = inverse * (inertial - surface);
                    if (next.x < Anchor.x)
                    {
                        next.x = Anchor.x;
                        relative.x = Mathf.Max(0, relative.x);
                    }
                    var line = next - Anchor;
                    if (line.sqrMagnitude > Length * Length)
                    {
                        var normal = line.normalized;
                        next = Anchor + normal * Length;
                        relative -= normal * Mathf.Max(0, Vector3.Dot(relative, normal));
                    }
                    motor.Position = next;
                    motor.Velocity = relative;
                    inertial = surface + ship.Rotation * relative;
                    previous = ship;
                    return;
                case EvaPhase.Reel:
                    motor.Position = Vector3.MoveTowards(motor.Position, Anchor, 3 * dt);
                    if (motor.Position == Anchor) { Phase = EvaPhase.Inbound; elapsed = 0; }
                    break;
                case EvaPhase.Inbound:
                    if (elapsed >= .5f) motor.Position = Vector3.MoveTowards(motor.Position, Inside, 2.8f * dt);
                    if (motor.Position == Inside) Phase = EvaPhase.Cabin;
                    break;
            }
            // The hatch carriage and handhold move rigidly with the hull.
            previous = ship;
            motor.Velocity = Vector3.zero;
        }
    }
}
