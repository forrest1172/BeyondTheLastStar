using System;
using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    // One flush turntable on the training deck. Physics and rendering sample the same path.
    [DefaultExecutionOrder(100)]
    public sealed class MovingDeck : MonoBehaviour
    {
        public const float Radius = 2.35f;
        private const float Spin = 30f;
        private const float Travel = 1.15f;
        public double DisplayTime { get; set; }

        public readonly struct Frame
        {
            public readonly Vector3 Centre;
            public readonly Quaternion Rotation;
            private readonly Vector3 translation;

            public Frame(double time)
            {
                Centre = new Vector3(-9, 0, 13 + Travel * (float)Math.Sin(time));
                Rotation = Quaternion.AngleAxis((float)(time * Spin % 360), Vector3.up);
                translation = Vector3.forward * (Travel * (float)Math.Cos(time));
            }

            public Vector3 Local(Vector3 point) => Quaternion.Inverse(Rotation) * (point - Centre);
            public Vector3 World(Vector3 point) => Centre + Rotation * point;
            public Vector3 PointVelocity(Vector3 point) =>
                translation + Vector3.Cross(Vector3.up * (Spin * Mathf.Deg2Rad), point - Centre);

            public bool Supports(Vector3 point, Vector3 velocity)
            {
                var delta = point - Centre;
                return delta.x * delta.x + delta.z * delta.z <= Radius * Radius
                    && Mathf.Abs(delta.y - 1) < 0.04f && Mathf.Abs(velocity.y) < 0.05f;
            }
        }

        private void LateUpdate()
        {
            var frame = new Frame(DisplayTime);
            transform.SetPositionAndRotation(frame.Centre, frame.Rotation);
        }

        // World velocity stays in the snapshot. Subtract support motion only for the
        // grounded motor step, then restore the point velocity at the new contact.
        public static void Step(ref CrewMotor motor, ref float carriedYaw, double time, float dt,
            Vector2 move, bool sprint, bool jump, Quaternion basis, float yaw, Vector3 acceleration)
        {
            var start = new Frame(time);
            bool riding = start.Supports(motor.Position, motor.Velocity);
            var end = new Frame(time + dt);
            var launch = Vector3.zero;
            if (riding)
            {
                var motion = start.PointVelocity(motor.Position);
                motor.Velocity -= motion;
                if (jump)
                    launch = motion;
                else
                {
                    motor.Position = end.World(start.Local(motor.Position));
                    carriedYaw = Mathf.Repeat(carriedYaw + Spin * dt, 360);
                }
            }

            var heading = basis * Quaternion.Euler(0, yaw + carriedYaw, 0);
            motor.Step(move, sprint, jump, heading, acceleration, dt, launch);
            if (riding && !jump)
                motor.Velocity += end.PointVelocity(motor.Position);
        }
    }
}
