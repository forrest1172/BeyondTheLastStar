using System;
using System.Collections.Generic;
using BeyondTheLastStar.Simulation;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BeyondTheLastStar.Networking
{
    public sealed class CrewPlayer : NetworkBehaviour
    {
        private struct Command
        {
            public int Sequence;
            public Vector2 Move;
            public float Yaw;
            public bool Sprint, Jump;
        }

        private readonly Queue<Command> commands = new();
        private CrewMotor motor;
        private Quaternion basis;
        private Vector3 spawn, target;
        private Quaternion targetRotation;
        private int sequence, lastReceived, acknowledged, tick, testStep;
        private bool jump, testing, sawJump, passed;
        private float yaw, pitch;
        private Camera view;
        private Pose lobbyView;
        private float lobbyFov;
        private static int captureFrame;
        private InputActionMap controls;
        private InputAction move, look, sprint, leap;

        public override void OnNetworkSpawn()
        {
            motor.Position = target = spawn = transform.position;
            basis = targetRotation = transform.rotation;
            testing = Array.IndexOf(Environment.GetCommandLineArgs(), "-testMovement") >= 0;
            if (!IsOwner || Application.isBatchMode) return;
            controls = InputSystem.actions.FindActionMap("Player", true).Clone();
            controls.Enable();
            move = controls["Move"];
            look = controls["Look"];
            sprint = controls["Sprint"];
            leap = controls["Jump"];
            GetComponent<Renderer>().enabled = false;
            view = Camera.main;
            lobbyView = new Pose(view.transform.position, view.transform.rotation);
            lobbyFov = view.fieldOfView;
            view.orthographic = false;
            view.nearClipPlane = 0.05f;
            view.fieldOfView = 78;
            Capture(true);
        }

        public override void OnNetworkDespawn()
        {
            controls?.Disable();
            if (!view) return;
            view.transform.SetPositionAndRotation(lobbyView.position, lobbyView.rotation);
            view.fieldOfView = lobbyFov;
            Capture(false);
        }

        public static void Capture(bool active)
        {
            captureFrame = Time.frameCount;
            Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !active;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (!IsOwner && !IsServer)
            {
                float blend = 1 - Mathf.Exp(-16 * Time.deltaTime);
                transform.SetPositionAndRotation(Vector3.Lerp(transform.position, target, blend),
                    Quaternion.Slerp(transform.rotation, targetRotation, blend));
            }
            if (!view) return;
            if (Keyboard.current?.escapeKey.isPressed == true) Capture(false);
            if (Cursor.lockState != CursorLockMode.Locked || Time.frameCount <= captureFrame + 1) return;
            var delta = look.ReadValue<Vector2>() * 0.1f;
            yaw = Mathf.Repeat(yaw + delta.x, 360);
            pitch = Mathf.Clamp(pitch - delta.y, -85, 85);
            jump |= leap.WasPressedThisFrame();
        }

        private void LateUpdate()
        {
            if (view && IsSpawned)
                view.transform.SetPositionAndRotation(motor.Position + basis * new Vector3(0, 0.65f, 0),
                    basis * Quaternion.Euler(pitch, yaw, 0));
        }

        private Command ReadCommand()
        {
            var input = new Command { Sequence = ++sequence, Yaw = yaw };
            if (testing && NetworkManager.SpawnManager.SpawnedObjectsList.Count >= 2)
            {
                testStep++;
                if (testStep <= 60) input.Move = Vector2.up;
                input.Sprint = testStep > 25;
                input.Jump = testStep == 15;
            }
            else if (view && Cursor.lockState == CursorLockMode.Locked)
            {
                input.Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
                input.Sprint = sprint.IsPressed();
                input.Jump = jump;
            }
            jump = false;
            return input;
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || (!IsServer && !IsOwner)) return;
            if (IsOwner)
            {
                var input = ReadCommand();
                if (!IsServer)
                {
                    if (commands.Count >= 128) commands.Dequeue();
                    commands.Enqueue(input);
                    InputRpc(input.Sequence, input.Move, input.Yaw, input.Sprint, input.Jump);
                }
                Simulate(input);
            }
            else
            {
                // Consume at most one input per server step, even under a burst of RPCs.
                var input = commands.Count > 0 ? commands.Dequeue() : new Command { Yaw = yaw };
                if (input.Sequence != 0) acknowledged = input.Sequence;
                Simulate(input);
            }

            if (!IsServer) return;
            SnapshotRpc(++tick, acknowledged, motor.Position, motor.VerticalSpeed, yaw);
            CheckMovement(motor.Position);
        }

        private void Simulate(Command input)
        {
            if (!IsOwner) yaw = input.Yaw;
            var heading = basis * Quaternion.Euler(0, input.Yaw, 0);
            motor.Step(input.Move, input.Sprint, input.Jump, heading, basis * Vector3.up, Time.fixedDeltaTime);
            transform.SetPositionAndRotation(motor.Position, heading);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void InputRpc(int id, Vector2 axis, float angle, bool running, bool jumping)
        {
            if (id <= lastReceived || !float.IsFinite(angle) || !float.IsFinite(axis.x)
                || !float.IsFinite(axis.y) || axis.sqrMagnitude > 1.001f) return;
            lastReceived = id;
            if (commands.Count >= 10) commands.Dequeue();
            commands.Enqueue(new Command { Sequence = id, Move = axis, Yaw = Mathf.Repeat(angle, 360),
                Sprint = running, Jump = jumping });
        }

        [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Server)]
        private void SnapshotRpc(int step, int ack, Vector3 position, float vertical, float angle)
        {
            if (step <= tick) return;
            tick = step;
            target = position;
            targetRotation = basis * Quaternion.Euler(0, angle, 0);
            CheckMovement(position);
            if (!IsOwner) return;
            motor.Position = position;
            motor.VerticalSpeed = vertical;
            transform.position = position;
            while (commands.Count > 0 && commands.Peek().Sequence <= ack) commands.Dequeue();
            foreach (var input in commands) Simulate(input);
        }

        private void CheckMovement(Vector3 position)
        {
            if (!testing || passed) return;
            Vector3 offset = Quaternion.Inverse(basis) * (position - spawn);
            sawJump |= offset.y > 0.6f;
            if (!sawJump || offset.z < 6 || Mathf.Abs(offset.y) > 0.1f) return;
            passed = true;
            Debug.Log($"MOVE PASS owner={OwnerClientId} offset={offset}");
        }
    }
}
