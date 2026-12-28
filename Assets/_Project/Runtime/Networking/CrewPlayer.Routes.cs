using System.Collections.Generic;
using BeyondTheLastStar.Vents;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BeyondTheLastStar.Networking
{
    public sealed partial class CrewPlayer
    {
        private VentNetwork vents;
        private VentNetwork.Travel travel;
        private readonly NetworkVariable<int> duct = new();
        private int displayed;
        private int Port() => vents && duct.Value == 0 ? vents.Nearest(motor.Position, 1.65f) : -1;

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void DuctRpc()
        {
            if (!vents) return;
            if (travel != null)
            {
                if (!travel.AtStart && !travel.Arrived) return;
                int port = travel.AtStart ? travel.start : travel.end;
                var exit = vents.Standing(port);
                var height = Vector3.up * .55f;
                if (Physics.CheckCapsule(exit-height,exit+height,.43f,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)) return;
                motor.Position = exit;
                motor.Velocity = Vector3.zero;
                transform.position = exit;
                travel = null;
                duct.Value = 0;
                PresentDuct();
                return;
            }
            if (!CanUseDeck || InCar) return;
            int start = Port();
            if (start < 0) return;
            int end = -1, best = int.MaxValue;
            for (int i = 0; i < vents.covers.Length; i++)
            {
                if (start == i) continue;
                var route = vents.Route(start,i);
                if (route.Length < 2 || route.Length >= best) continue;
                var exit = vents.Standing(i);
                if (Physics.CheckCapsule(exit-Vector3.up*.55f,exit+Vector3.up*.55f,.43f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                end = i;
                best = route.Length;
            }
            if (end < 0) return;
            travel = new VentNetwork.Travel(vents,start,end);
            duct.Value = (start+1)*256 + end + 1;
            PresentDuct();
            Crawl(0);
        }

        private void Crawl(float input)
        {
            if (travel == null) return;
            travel.Advance(input * 3 * Time.fixedDeltaTime);
            motor.Position = travel.position;
            motor.Velocity = Vector3.zero;
            transform.position = motor.Position;
        }

        private void PresentDuct()
        {
            if (!vents || displayed == duct.Value) return;
            int old = displayed;
            displayed = duct.Value;
            if (old > 0)
            {
                CloseUnused(old / 256 - 1);
                CloseUnused(old % 256 - 1);
            }
            if (displayed == 0) return;
            vents.SetOpen(displayed / 256 - 1,true);
            vents.SetOpen(displayed % 256 - 1,true);
        }

        private void CloseUnused(int port)
        {
            foreach (var obj in NetworkManager.SpawnManager.SpawnedObjectsList)
                if (obj.IsPlayerObject && obj.TryGetComponent<CrewPlayer>(out var other) && other != this &&
                    (other.duct.Value / 256 == port + 1 || other.duct.Value % 256 == port + 1)) return;
            vents.SetOpen(port,false);
        }

        private readonly NetworkVariable<byte> droneStatus = new();
        private readonly NetworkVariable<Vector3> dronePoint = new(new Vector3(1,1.13f,23));
        private GameObject drone;
        private InputAction order;
        private float planAt;
        private Vector3 waypoint;
        private void SetupDrone()
        {
            if (!Captain || Application.isBatchMode) return;
            drone = Instantiate(refit.Drone, dronePoint.Value - Vector3.up*1.13f, Quaternion.identity);
            if (!IsOwner) return;
            order = new InputAction("Order Pip",binding:"<Keyboard>/p");
            order.Enable();
        }

        private void CleanupFieldKit()
        {
            if (displayed > 0 && vents)
            {
                CloseUnused(displayed / 256 - 1);
                CloseUnused(displayed % 256 - 1);
            }
            if (reportClip) Destroy(reportClip);
            if (drone) Destroy(drone);
            order?.Dispose();
        }

        private void PresentDrone()
        {
            if (!drone) return;
            if (order != null && Cursor.lockState == CursorLockMode.Locked && order.WasPressedThisFrame())
                OrderRpc();
            var goal = dronePoint.Value - Vector3.up*1.13f;
            drone.transform.position = Vector3.MoveTowards(drone.transform.position, goal, Time.deltaTime*5);
            var face = Vector3.ProjectOnPlane(transform.position - drone.transform.position,Vector3.up);
            if (face.sqrMagnitude > .01f) drone.transform.rotation = Quaternion.LookRotation(face);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void OrderRpc()
        {
            if (Captain && refit) droneStatus.Value = (byte)(1-droneStatus.Value);
        }

        private static bool Clear(Vector3 a, Vector3 b)
        {
            var d = b-a;
            return !Physics.SphereCast(a,.32f,d.normalized,out _,d.magnitude,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && Physics.Raycast(b,Vector3.down,1.65f,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
        }

        private void StepDrone()
        {
            if (droneStatus.Value == 0 || !CanUseDeck || InCar || Mathf.Abs(motor.Position.y-1.13f) > .55f) return;
            var here = dronePoint.Value;
            var goal = motor.Position;
            goal.y = here.y;
            if (Vector3.Distance(goal,here) < 1.6f) return;
            if (Time.time >= planAt)
            {
                planAt = Time.time + .4f;
                waypoint = Clear(here,goal) ? goal : Detour(here,goal);
            }
            var step = Vector3.MoveTowards(here,waypoint,2.5f*Time.fixedDeltaTime);
            if (Clear(here,step)) dronePoint.Value = step;
        }

        // Bounded local search for a clear first step around desks and partitions.
        private static Vector3 Detour(Vector3 start, Vector3 goal)
        {
            var queue = new Queue<(Vector3 point, Vector3 first)>();
            var visited = new HashSet<Vector3> { start };
            queue.Enqueue((start,start));
            Vector3 best = start;
            while (queue.Count > 0 && visited.Count < 96)
            {
                var cell = queue.Dequeue();
                foreach (var offset in Directions)
                {
                    var next = cell.point + offset;
                    if (visited.Contains(next) || !Clear(cell.point,next)) continue;
                    visited.Add(next);
                    var first = cell.point == start ? next : cell.first;
                    if (Clear(next,goal)) return first;
                    if ((next-goal).sqrMagnitude < (best-goal).sqrMagnitude) best = first;
                    queue.Enqueue((next,first));
                }
            }
            return best;
        }
        private static readonly Vector3[] Directions = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
    }
}
