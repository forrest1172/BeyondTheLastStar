using BeyondTheLastStar.Core.Survey;
using BeyondTheLastStar.Core.Power;
using BeyondTheLastStar.Simulation;
using UnityEngine;

namespace BeyondTheLastStar.Networking
{
    // Continue the survey test on foot once the first haul is banked.
    internal sealed class SealRun
    {
        private static readonly Vector2[] Route =
        {
            new(0, 8), new(0,-19), new(5.35f,-19), new(5.35f,-21.5f),
            new(-5.35f,-21.5f), new(-5.35f,-24.5f), new(5.35f,-24.5f),
            new(5.35f,-19), new(0,-19), new(0,-9.5f), new(-4.6f,-9.5f),
            new(0,-9.5f), new(0,-19), new(5.35f,-19), new(5.35f,-21.5f),
            new(-5.35f,-21.5f), new(-5.35f,-19), new(0,-19), new(0,-12.5f), new(4.2f,-12.5f)
        };

        private int index, ticks;
        private const int Processing = 13;
        private bool sawSeal, passed, deposited, recovered;

        private int stop;
        private bool ordered;
        private static readonly Vector2[] BridgeExit = { new(0,52), new(-.62f,25) };

        private static readonly Vector2[] Workshop =
        {
            new(-14.91f,6), new(-17.4f,6), new(-17.4f,14), new(10,14), new(10,18), new(12.6f,18)
        };
        private int waypoint;

        private Vector2 Kestrel(CrewPlayer player, bool solo, Vector3 point, Vector3 confirmed)
        {
            var survey = player.Vessel.Survey;
            var lift = player.Vessel.Lift;
            var p = new Vector2(point.x, point.z);
            bool printer = solo || !player.IsServer;
            if (ticks % 400 == 0) Debug.Log($"Kestrel seal {index} stop={stop} at {point} {lift.Status} {survey.Pump}");

            if (stop == 0 && index < BridgeExit.Length + LiftRun.Route.Length)
            {
                var goal = index < BridgeExit.Length ? BridgeExit[index] : LiftRun.Route[index-BridgeExit.Length];
                var move = goal - p;
                if (move.magnitude < .14f) index++;
                return Vector2.ClampMagnitude(move * 4, 1);
            }
            if (stop == 0 || stop == 2)
            {
                int destination = stop == 0 ? 1 : 2;
                if (!lift.Inside(point)) return Vector2.zero;
                if (!ordered && (solo || player.IsServer))
                {
                    if (!solo && stop == 0)
                        foreach (var client in player.NetworkManager.ConnectedClientsList)
                            if (!client.PlayerObject || !lift.Inside(client.PlayerObject.transform.position))
                                return Vector2.zero;
                    player.LiftRpc(destination);
                    ordered = true;
                }
                if (!lift.Open || lift.Docked != destination) return Vector2.zero;
                stop++;
                ordered = false;
                index = 0;
            }
            if (index == 0)
            {
                if (point.z > 6.12f) return Vector2.down;
                index++;
            }
            if (stop == 3)
            {
                var delta = new Vector2(-13.4f,3) - p;
                if (delta.magnitude > .13f) return Vector2.ClampMagnitude(delta * 4,1);
                if (ticks % 10 == 0) player.ServiceRpc();
                return Vector2.zero;
            }
            if (index == 1)
            {
                var delta = Workshop[waypoint] - p;
                if (delta.magnitude > .13f) return Vector2.ClampMagnitude(delta * 4,1);
                if (waypoint < Workshop.Length - 1) { waypoint++; return Vector2.zero; }
                if (Vector3.Distance(point,confirmed) > .25f || ticks % 10 != 0) return Vector2.zero;
                if (survey.Pump == Cooling.Leaking && printer) player.CraftRpc(Design.Seal);
                else if (survey.Stored && printer)
                {
                    deposited = true;
                    player.LockerRpc(Design.Seal,true);
                }
                else if (survey.Seal.Dropped && (solo || !printer))
                {
                    recovered = true;
                    player.PickupRpc(player.PickupIndex());
                }
                else if (survey.Carries(player.OwnerClientId))
                {
                    if (recovered) index++;
                    else if (!deposited) player.LockerRpc(Design.Seal,false);
                    else { player.SelectRpc(survey.Seal.Slot); player.DropRpc(Design.Seal); }
                }
                return Vector2.zero;
            }
            var offset = (waypoint >= 0 ? Workshop[waypoint] : new Vector2(-14.91f,9.44f)) - p;
            if (offset.magnitude < .13f && --waypoint < -1) stop = 2;
            return Vector2.ClampMagnitude(offset * 4,1);
        }

        public Vector2 Drive(CrewPlayer player, bool solo, Vector3 position, Vector3 confirmed)
        {
            var survey = player.Vessel.Survey;
            ticks++;
            if (ticks == 1) player.CraftRpc(Design.Seal);
            if (survey.Pump == Cooling.SealReady && survey.Cargo == 0 && survey.Remaining == 10)
                sawSeal = true;
            if (survey.Pump == Cooling.Repaired)
            {
                if (!passed && sawSeal && survey.Cargo == 0 && survey.Remaining == 10 && survey.CoolingRate == 10)
                {
                    passed = true;
                    Debug.Log($"SEAL PASS owner={player.OwnerClientId} cargo={survey.Cargo} remaining={survey.Remaining}");
                }
                return Vector2.zero;
            }
            if (player.Vessel.Pilot == player.OwnerClientId) return Vector2.zero;
            if (player.Surveying)
            {
                if (ticks == 1) player.StationRpc(StationCommand.Exit);
                return Vector2.zero;
            }
            if (player.Vessel.Lift != null) return Kestrel(player, solo, position, confirmed);
            if (ticks % 400 == 0) Debug.Log($"Seal route {index} at {position} pump={survey.Pump}");
            // On D03 the remote operator sets soft lock. Both peers wait for the replicated mode.
            if (index == 9 && player.Vessel.Decks.Mode(Processing) != DoorMode.SoftLock)
            {
                if (!solo && player.IsServer) return Vector2.zero;
                var toPanel = new Vector2(-.94f,-17.44f) - new Vector2(position.x, position.z);
                if (toPanel.magnitude > .15f) return Vector2.ClampMagnitude(toPanel * 4, 1);
                if (ticks % 10 == 0 && Vector3.Distance(position, confirmed) < .3f)
                    player.DeckRpc(Processing, DeckCommand.Soft, player.Vessel.Decks.Settings);
                return Vector2.zero;
            }
            if ((index == 10 || index == 11) && player.Vessel.Decks.ButtonAt(position) == Processing &&
                !player.Vessel.Decks.IsOpen(Processing) && ticks % 8 == 0)
                player.ButtonRpc(Processing);
            var delta = Route[index] - new Vector2(position.x, position.z);
            if (delta.magnitude > .15f) return Vector2.ClampMagnitude(delta * 4, 1);
            if (index == 10)
            {
                if (Vector3.Distance(position, confirmed) >= .3f || ticks % 10 != 0) return Vector2.zero;
                if (survey.Seal.Dropped)
                {
                    recovered = true;
                    if (solo || player.IsServer) player.PickupRpc(player.PickupIndex());
                }
                else if (!solo && player.IsServer)
                {
                    if (survey.Carries(player.OwnerClientId)) index++;
                }
                else if (survey.Pump == Cooling.Leaking)
                {
                    player.CraftRpc(Design.Seal);
                    player.CraftRpc(Design.Seal);
                }
                else if (survey.Stored)
                {
                    deposited = true;
                    player.LockerRpc(Design.Seal, true);
                    player.LockerRpc(Design.Seal, true);
                }
                else if (survey.Carries(player.OwnerClientId))
                {
                    if (!deposited) player.LockerRpc(Design.Seal, false);
                    else if (solo && recovered) index++;
                    else { player.SelectRpc(survey.Seal.Slot); player.DropRpc(Design.Seal); }
                }
                return Vector2.zero;
            }
            if (index == Route.Length - 1)
            {
                if (Vector3.Distance(position, confirmed) < .3f && ticks % 15 == 0)
                {
                    player.ServiceRpc();
                    player.ServiceRpc();
                }
            }
            else index++;
            return Vector2.zero;
        }
    }
}
