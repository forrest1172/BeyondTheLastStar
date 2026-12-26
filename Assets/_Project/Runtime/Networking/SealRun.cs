using BeyondTheLastStar.Core.Survey;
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
        private bool sawSeal, passed, deposited, recovered;

        public Vector2 Drive(CrewPlayer player, bool solo, Vector3 position, Vector3 confirmed)
        {
            var survey = player.Vessel.Survey;
            ticks++;
            if (ticks == 1) player.ServiceRpc();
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
            if (ticks % 400 == 0) Debug.Log($"Seal route {index} at {position} pump={survey.Pump}");
            var delta = Route[index] - new Vector2(position.x, position.z);
            if (delta.magnitude > .15f) return Vector2.ClampMagnitude(delta * 4, 1);
            if (index == 10)
            {
                if (Vector3.Distance(position, confirmed) >= .3f || ticks % 10 != 0) return Vector2.zero;
                if (!solo && player.IsServer)
                {
                    if (survey.Carries(player.OwnerClientId)) index++;
                }
                else if (survey.Pump == Cooling.Leaking)
                {
                    player.ServiceRpc();
                    player.ServiceRpc();
                }
                else if (survey.Stored)
                {
                    deposited = true;
                    player.LockerRpc(true);
                    player.LockerRpc(true);
                }
                else if (survey.Carries(player.OwnerClientId))
                {
                    if (!deposited) player.LockerRpc(false);
                    else if (solo) index++;
                    else
                    {
                        recovered = true;
                        player.GiveRpc(0);
                    }
                }
                else if (recovered && survey.Carries(0)) { recovered = false; Debug.Log("Seal handed to host"); }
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
