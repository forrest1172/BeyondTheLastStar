namespace BeyondTheLastStar.Core.Power
{
    public enum DoorMode : byte { Active, SoftLock, HardLock }

    public sealed class HydraulicDoor
    {
        public DoorMode Mode { get; private set; }
        public bool Opening { get; private set; }
        public float Travel { get; private set; }
        private float hold;

        public void SetMode(DoorMode mode)
        {
            Mode = mode;
            hold = 0;
        }

        public bool Request(bool fromConsole)
        {
            if (Mode == DoorMode.HardLock && !fromConsole) return false;
            hold = fromConsole ? 6 : 3;
            return true;
        }

        public void Step(bool nearby, bool obstructed, float dt, bool blackout = false, bool airlock = false)
        {
            if (nearby && Mode == DoorMode.Active)
                hold = System.Math.Max(hold, .8f);
            // A lock must never open a shut door just because someone leans on it.
            if (obstructed && Travel > 0) hold = System.Math.Max(hold, .5f);
            Opening = hold > 0 || (blackout && !airlock);
            hold = System.Math.Max(0, hold - dt);
            Travel = System.Math.Clamp(Travel + dt * (Opening ? 2.5f : -1.5f), 0, 1);
        }

        public void Reset()
        {
            SetMode(DoorMode.Active);
            Opening = false;
            Travel = 0;
        }
    }
}
