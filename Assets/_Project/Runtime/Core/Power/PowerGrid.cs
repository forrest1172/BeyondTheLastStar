using System;

namespace BeyondTheLastStar.Core.Power
{
    public enum Switch : byte { Lights, Machinery, Gravity, Economy, Restart }

    // One bus. The independent emergency circuit always powers the panel and recovery timer.
    public sealed class PowerGrid
    {
        private const byte Lighting = 1, Plant = 2, Field = 4, Reduced = 8, Trip = 16;
        public const float SafetySeconds = 20;
        public byte State { get; private set; } = Lighting | Plant | Field;
        public float Recovery { get; private set; }
        public bool Tripped => (State & Trip) != 0;
        public bool Economy => (State & Reduced) != 0;
        public bool Lights => !Tripped && (State & Lighting) != 0;
        public bool Machinery => !Tripped && (State & Plant) != 0;
        public bool Gravity => !Tripped && (State & Field) != 0;
        public int Supply => Tripped ? 0 : Economy ? 60 : 100;
        public int Demand => 10 + ((State & Lighting) != 0 ? 15 : 0) +
            ((State & Plant) != 0 ? 35 : 0) + ((State & Field) != 0 ? 30 : 0);
        public int Draw => Tripped ? 0 : Demand;

        // Use replicated recovery time so late joiners see the same brief brownout.
        public float LampLevel(int deck)
        {
            if (!Tripped) return Lights ? 1 : 0;
            if (Recovery <= 0 || (State & Lighting) == 0) return 0;
            float elapsed = SafetySeconds - Recovery - .045f * deck;
            if (elapsed < .06f) return .68f;
            if (elapsed < .2f) return .06f;
            if (elapsed < .31f) return .48f;
            if (elapsed < .5f) return .025f;
            return .22f * Math.Clamp(1 - (elapsed - .5f) / .22f, 0, 1);
        }

        public void Restore(byte state, float recovery)
        {
            State = state;
            Recovery = recovery;
        }

        public void Restart() => Restore(Lighting | Plant | Field, 0);

        public bool Request(Switch control, byte expected, bool authorized)
        {
            if (!authorized || expected != State) return false;
            if (control == Switch.Restart) { Restart(); return true; }
            if (Tripped || (byte)control > (byte)Switch.Economy) return false;
            bool hadGravity = Gravity;
            State ^= (byte)(1 << (int)control);
            if (Demand > Supply) State |= Trip;
            if (Gravity) Recovery = 0;
            else if (hadGravity) Recovery = SafetySeconds;
            return true;
        }

        public void Step(float dt)
        {
            if (Gravity) return;
            Recovery = Math.Max(0, Recovery - dt);
            if (Recovery <= 0) Restart();
        }
    }
}
