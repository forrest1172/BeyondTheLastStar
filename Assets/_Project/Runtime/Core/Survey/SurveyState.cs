using UnityEngine;

namespace BeyondTheLastStar.Core.Survey
{
    public enum StationCommand : byte { Enter, Exit, Scan, Abort, Cut, Bank }
    public enum Cooling : byte { Normal, Leaking, SealReady, Repaired }
    public enum Ore : byte { Unknown, Iron, Nickel, Cobalt, Copper }

    // The pilot aligns the ship's forward axis, independent of the observer's view.
    public readonly struct SurveyFix
    {
        public readonly float Range, Angle, Speed, Azimuth, Elevation;
        public int Quality => Locked ? Mathf.RoundToInt(100 - Angle * 3 - Speed * 5 - Mathf.Abs(Range - 65) / 3) : 0;
        public bool Locked => Range >= 35 && Range <= 95 && Angle <= 10 && Speed <= 2;
        public string Guidance => Range > 95 ? "APPROACH" : Range < 35 ? "BACK AWAY" :
            Speed > 2 ? "BRAKE" : Angle > 10 ? "ALIGN" : "ON TARGET";

        public SurveyFix(Vector3 local, float speed)
        {
            Range = local.magnitude;
            Speed = speed;
            Angle = Vector3.Angle(Vector3.forward, local);
            Azimuth = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            Elevation = Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
        }
    }

    public sealed class SurveyState
    {
        public const ulong Vacant = ulong.MaxValue;
        public const float Duration = 5;
        public ulong Operator { get; private set; } = Vacant;
        public bool Armed { get; private set; }
        public float Progress { get; private set; }
        public Ore Result { get; private set; }
        public bool Complete => Result != Ore.Unknown;

        public const int Deposit = 12;
        public int Cargo { get; private set; }
        public int Buffer { get; private set; }
        public const int SealCost = 2;
        public Cooling Pump { get; private set; }
        public int Spent => Pump == Cooling.SealReady || Pump == Cooling.Repaired ? SealCost : 0;
        public int Remaining => Deposit - Cargo - Buffer - Spent;
        public float CoolingRate => Pump == Cooling.Leaking || Pump == Cooling.SealReady ? 5 : 10;

        public void StopTools()
        {
            Cutting = false;
            Armed = false;
            cutTime = 0;
        }

        public void CheckPump()
        {
            if (Pump == Cooling.Normal && Cargo >= SealCost) Pump = Cooling.Leaking;
        }

        // A single unique part can occupy one crew slot or the Processing locker.
        public ulong Carrier { get; private set; } = Vacant;
        public Vector3? DropPosition { get; private set; }

        public bool Drop(ulong caller, Vector3 position)
        {
            if (!Carries(caller)) return false;
            Carrier = Vacant;
            DropPosition = position;
            return true;
        }

        public bool Pickup(ulong caller)
        {
            if (!DropPosition.HasValue || caller == Vacant) return false;
            Carrier = caller;
            DropPosition = null;
            return true;
        }

        public bool Stored => !DropPosition.HasValue && Pump == Cooling.SealReady && Carrier == Vacant;
        public bool Carries(ulong id) => id != Vacant && Carrier == id;

        public bool Transfer(ulong from, ulong to)
        {
            if (Pump != Cooling.SealReady || DropPosition.HasValue || Carrier != from || from == to) return false;
            Carrier = to;
            return true;
        }

        public bool Fabricate(ulong caller)
        {
            if (caller == Vacant || Pump != Cooling.Leaking || Cargo < SealCost) return false;
            Carrier = caller;
            Cargo -= SealCost;
            Pump = Cooling.SealReady;
            return true;
        }

        public bool Install(ulong caller)
        {
            if (!Carries(caller)) return false;
            Carrier = Vacant;
            Pump = Cooling.Repaired;
            return true;
        }

        public float Heat { get; private set; }
        public bool Cutting { get; private set; }
        public bool Tripped { get; private set; }
        private float cutTime;

        public void Restore(ulong occupant, bool armed, float progress, Ore result,
            int cargo = 0, int buffer = 0, float heat = 0, bool cutting = false, bool tripped = false, Cooling pump = Cooling.Normal,
            ulong carrier = Vacant, Vector3? drop = null)
        {
            Operator = occupant;
            Armed = armed;
            Progress = progress;
            Result = result;
            Cargo = cargo;
            Buffer = buffer;
            Heat = heat;
            Cutting = cutting;
            Tripped = tripped;
            Pump = pump;
            Carrier = pump == Cooling.SealReady ? carrier : Vacant;
            DropPosition = pump == Cooling.SealReady && carrier == Vacant ? drop : null;
            cutTime = 0;
        }

        public bool Request(ulong caller, StationCommand command, bool nearby, bool pilot)
        {
            if (caller == Vacant || pilot) return false;
            if (command == StationCommand.Enter)
            {
                if (!nearby || Operator != Vacant) return false;
                Operator = caller;
                return true;
            }
            if (Operator != caller) return false;
            if (command == StationCommand.Exit)
            {
                Operator = Vacant;
                Cutting = false;
                cutTime = 0;
                Armed = false;
                if (!Complete) Progress = 0;
                return true;
            }
            if (!nearby) return false;
            if (Complete)
            {
                if (command == StationCommand.Cut && !Tripped && !Cutting && Remaining > 0)
                {
                    Cutting = true;
                    return true;
                }
                if (command != StationCommand.Bank || (!Cutting && Buffer == 0)) return false;
                Cutting = false;
                cutTime = 0;
                Cargo += Buffer;
                Buffer = 0;
                return true;
            }
            if (command == StationCommand.Scan) Armed = true;
            else if (command == StationCommand.Abort)
            {
                Armed = false;
                Progress = 0;
            }
            else return false;
            return true;
        }

        private void StepCutter(bool locked, float seconds)
        {
            if (!Cutting || !locked)
            {
                Heat = Mathf.Max(0, Heat - CoolingRate * seconds);
                if (Heat <= 25) Tripped = false;
                return;
            }

            // Work in whole units. A thermal trip releases unsecured ore back to A-01.
            cutTime += seconds;
            while (cutTime >= 1 && Cutting)
            {
                cutTime -= 1;
                Heat = Mathf.Min(100, Heat + 22);
                if (Heat >= 100)
                {
                    Tripped = true;
                    Buffer = 0;
                }
                else Buffer++;
                if (Tripped || Remaining == 0)
                {
                    Cutting = false;
                    cutTime = 0;
                }
            }
        }

        public void Step(SurveyFix fix, float seconds, int seed)
        {
            if (Complete)
            {
                StepCutter(fix.Locked, seconds);
                return;
            }
            if (!Armed || !fix.Locked) return;
            Progress = Mathf.Min(1, Progress + seconds / Duration);
            if (Progress < 1) return;
            Result = Mineral(seed);
            Armed = false;
        }

        public static Ore Mineral(int seed)
        {
            // Survey A-01, deposit stream v1. No mutable global random state.
            uint sample = unchecked(((uint)seed ^ 0xA010001u) * 2654435761u);
            return (Ore)(1 + (sample >> 30));
        }
    }
}
