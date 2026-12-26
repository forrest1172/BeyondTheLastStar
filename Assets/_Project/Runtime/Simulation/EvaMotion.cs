using BeyondTheLastStar.Core;
using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    public enum EvaPhase : byte { Cabin, Outbound, Latched, Drift, Reel, Inbound, Rewind, Docking }
    public enum EvaAction : byte { Exit, Push, Return, Rewind }

    // Local position for presentation, inertial velocity for free flight.
    public sealed class EvaMotion
    {
        public static readonly Vector3 Inside = new(8.75f, -6.99f, -9.5f);
        public static readonly Vector3 Anchor = new(10.7f, -6.65f, -9.5f);
        public static readonly Vector3 Service = Anchor + Vector3.forward * 4.2f;
        public const float LaunchSpeed = 2.5f;
        public const float Length = 5.5f;
        public EvaPhase Phase { get; private set; }
        private Vector3 inertial, impulse;
        private GalacticPose previous;
        private float elapsed;
        private bool approaching;

        public static bool Near(Vector3 p) => Vector3.Distance(p, Inside) <= 1.05f;

        public static bool CanPush(Vector3 aim) => float.IsFinite(aim.sqrMagnitude) &&
            Mathf.Abs(aim.sqrMagnitude - 1) <= .01f && aim.x >= -.2f;

        public static bool AtService(Vector3 position) => Vector3.Distance(position, Service) < .15f;

        public bool Request(EvaAction action, Vector3 point, Vector3 aim)
        {
            switch (action)
            {
                case EvaAction.Exit when Phase == EvaPhase.Cabin && Near(point):
                    Phase = EvaPhase.Outbound;
                    break;
                case EvaAction.Push when Phase == EvaPhase.Latched:
                    if (!CanPush(aim)) return false;
                    // Provide knuckle clearance when aiming parallel to the plating.
                    aim.x = Mathf.Max(.12f, aim.x);
                    approaching = !AtService(point);
                    impulse = aim.normalized * LaunchSpeed;
                    Phase = EvaPhase.Drift;
                    break;
                case EvaAction.Rewind when Phase == EvaPhase.Drift || Phase == EvaPhase.Latched:
                    Phase = EvaPhase.Rewind;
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
                    bool contact = next.x <= Anchor.x && relative.x < 0;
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
                        // A loaded safety line dissipates swing. Slack flight is inertial.
                        relative = Vector3.MoveTowards(relative, Vector3.zero, 2.2f * dt);
                    }
                    motor.Position = next;
                    if (approaching && elapsed > .2f && Vector3.Distance(next, Service) <= 1.35f &&
                        Vector3.Dot(relative, Service - next) > 0)
                    {
                        Phase = EvaPhase.Docking;
                        break;
                    }
                    if (contact)
                    {
                        Phase = EvaPhase.Latched;
                        break;
                    }
                    motor.Velocity = relative;
                    inertial = surface + ship.Rotation * relative;
                    previous = ship;
                    return;
                case EvaPhase.Docking:
                    motor.Position = Vector3.MoveTowards(motor.Position, Service, 3 * dt);
                    if (motor.Position == Service) Phase = EvaPhase.Latched;
                    break;
                case EvaPhase.Rewind:
                    motor.Position = Vector3.MoveTowards(motor.Position, Anchor, 3 * dt);
                    if (motor.Position == Anchor) Phase = EvaPhase.Latched;
                    break;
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
