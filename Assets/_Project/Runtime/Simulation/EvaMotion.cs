using BeyondTheLastStar.Core;
using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    public enum EvaPhase : byte { Cabin, Outbound, Latched, Drift, Reel, Inbound, Rewind, Docking, Venting, Rising, Pressurizing, Disembarking }
    public enum EvaAction : byte { Exit, Push, Return, Rewind }

    // Local position for presentation, inertial velocity for free flight.
    public sealed class EvaMotion
    {
        public readonly Vector3 Inside, Anchor, Service, Normal;
        private readonly Vector3 chamber;
        private readonly bool roof;

        public EvaMotion(bool roof = false)
        {
            this.roof = roof;
            Normal = roof ? Vector3.up : Vector3.right;
            Inside = roof ? new Vector3(6.3f, 1.14f, 20.85f) : new Vector3(8.75f, -6.99f, -9.5f);
            Anchor = roof ? new Vector3(6.3f, 7.65f, 17.19f) : new Vector3(10.7f, -6.65f, -9.5f);
            chamber = new Vector3(Anchor.x, Inside.y, Anchor.z);
            Service = Anchor + Vector3.forward * 4.2f;
        }

        public static bool Cycling(EvaPhase phase) => phase is EvaPhase.Outbound or EvaPhase.Inbound
            or EvaPhase.Venting or EvaPhase.Rising or EvaPhase.Pressurizing or EvaPhase.Disembarking;

        public const float LaunchSpeed = 2.5f;
        public const float Length = 5.5f;
        public EvaPhase Phase { get; private set; }
        private Vector3 inertial, impulse;
        private GalacticPose previous;
        private float elapsed;
        private bool approaching;

        public bool Near(Vector3 p) => Vector3.Distance(p, Inside) <= 1.05f;

        public bool CanPush(Vector3 aim) => float.IsFinite(aim.sqrMagnitude) &&
            Mathf.Abs(aim.sqrMagnitude - 1) <= .01f && Vector3.Dot(aim, Normal) >= -.2f;

        public bool AtService(Vector3 position) => Vector3.Distance(position, Service) < .15f;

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
                    aim += Normal * Mathf.Max(0, .12f - Vector3.Dot(aim, Normal));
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

        private void Transition(EvaPhase next)
        {
            Phase = next;
            elapsed = 0;
        }

        private void Move(ref CrewMotor motor, Vector3 goal, EvaPhase next, float dt, float delay)
        {
            if (elapsed < delay) return;
            motor.Position = Vector3.MoveTowards(motor.Position, goal, 2.8f * dt);
            if (motor.Position == goal) Transition(next);
        }

        public void Step(ref CrewMotor motor, GalacticPose ship, float dt)
        {
            elapsed += dt;
            switch (Phase)
            {
                case EvaPhase.Outbound when roof:
                    if (elapsed < .55f) motor.Position = Vector3.MoveTowards(motor.Position, Inside, 2.8f * dt);
                    else Move(ref motor, chamber, EvaPhase.Venting, dt, 0);
                    break;
                case EvaPhase.Venting:
                    if (elapsed >= 1.5f) Transition(EvaPhase.Rising);
                    break;
                case EvaPhase.Rising:
                    Move(ref motor, Anchor, EvaPhase.Latched, dt, .55f);
                    break;
                case EvaPhase.Inbound when roof:
                    Move(ref motor, chamber, EvaPhase.Pressurizing, dt, .55f);
                    break;
                case EvaPhase.Pressurizing:
                    if (elapsed >= 1.5f) Transition(EvaPhase.Disembarking);
                    break;
                case EvaPhase.Disembarking:
                    Move(ref motor, Inside, EvaPhase.Cabin, dt, .55f);
                    break;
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
                    float clearance = Vector3.Dot(next - Anchor, Normal);
                    float inward = Vector3.Dot(relative, Normal);
                    bool contact = clearance <= 0 && inward < 0;
                    if (clearance < 0)
                    {
                        next -= Normal * clearance;
                        relative -= Normal * Mathf.Min(0, inward);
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
