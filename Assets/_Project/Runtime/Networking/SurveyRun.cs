using BeyondTheLastStar.Core.Survey;
using BeyondTheLastStar.Simulation;
using UnityEngine;

namespace BeyondTheLastStar.Networking
{
    // Headless test driver. Goes through the same seat and control RPCs as a human.
    internal sealed class SurveyRun
    {
        public readonly bool Solo;
        private bool braking, released, lost, resumed, finished;
        private int delay;
        private float pausedAt = -1;

        public SurveyRun(bool solo) => Solo = solo;

        public Vector2 Drive(VesselFlight ship, ulong owner, Vector3 position, Vector3 confirmed,
            out bool? helm, out StationCommand? console, out Vector3 thrust, out Vector3 turn, out bool brake)
        {
            helm = null;
            console = null;
            thrust = turn = Vector3.zero;
            brake = false;
            var survey = ship.Survey;
            var fix = ship.Fix;
            if (survey.Armed && survey.Progress > 0 && !fix.Locked)
            {
                if (pausedAt < 0) pausedAt = survey.Progress;
                if (Mathf.Abs(pausedAt - survey.Progress) < .015f) lost = true;
            }
            if (lost && fix.Locked && survey.Progress > pausedAt + .05f) resumed = true;
            if (survey.Complete)
            {
                if (survey.Operator == owner && survey.Cargo == 0)
                {
                    if (!survey.Cutting) console = StationCommand.Cut;
                    else if (survey.Buffer >= 2) console = StationCommand.Bank;
                }
                if (!finished && (Solo || resumed) && survey.Cargo == 2 && survey.Remaining == 10 &&
                    survey.Buffer == 0 && !survey.Cutting)
                {
                    finished = true;
                    Debug.Log($"SURVEY PASS owner={owner} ore={survey.Result} solo={Solo} recovered={resumed} cargo={survey.Cargo} remaining={survey.Remaining}");
                }
                return Vector2.zero;
            }

            bool operatorRole = owner != 0 || released;
            if (operatorRole && survey.Operator == owner)
            {
                if (!survey.Armed && delay++ % 25 == 0) console = StationCommand.Scan;
                return Vector2.zero;
            }
            if (ship.Pilot != owner)
            {
                var goal = operatorRole ? ship.SurveyExit : ship.HelmExit;
                if (ship.Lift != null && position.z < 51.8f) return Vector2.up;
                if (position.z < 6) goal.x = 0;
                var offset = new Vector2(goal.x - position.x, goal.z - position.z);
                if (offset.magnitude > .16f) return offset.normalized;
                if (Vector3.Distance(confirmed, goal) < .35f && delay++ % 20 == 0)
                {
                    if (operatorRole) console = StationCommand.Enter;
                    else helm = true;
                }
                return Vector2.zero;
            }

            if (fix.Range < 78) braking = true;
            if (!braking)
            {
                var direction = Quaternion.Euler(-fix.Elevation, fix.Azimuth, 0) * Vector3.forward;
                thrust = Vector3.ClampMagnitude(10 * direction - Quaternion.Inverse(ship.Ship.Rotation) * ship.Velocity, 1);
            }
            brake = braking;
            turn = Vector3.ClampMagnitude(new Vector3(-fix.Elevation, fix.Azimuth, 0) * .08f, 1);
            if (Solo && fix.Locked && ship.Velocity.magnitude < .1f)
            {
                helm = false;
                released = true;
            }
            if (!Solo && survey.Progress > .2f && !lost) turn = Vector3.up;
            return Vector2.zero;
        }
    }
}
