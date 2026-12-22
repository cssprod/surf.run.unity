using System;
using SurfRun.Sim.V4;

namespace SurfRun.Game
{
    // Presentation only. Consume every fixed tick, including catch-up ticks.
    public enum RideCue { None, Pickup, Takeoff, Landing, Clean, CloseCall, Stumble, Wipe, Finish }

    public sealed class RideFeedback
    {
        public double Bank { get; private set; }
        public double Tuck { get; private set; }
        public double Impact { get; private set; }
        public double Speed { get; private set; }
        public double Spray { get; private set; }
        public string Caption { get; private set; } = "";
        public RideCue Cue { get; private set; }
        public bool Pulse { get; private set; }
        int until, nextPulse;

        public void Step(SimState state)
        {
            int events = state.ev;
            bool air = state.mode == "air";
            bool landing = (events & EV.LAND) != 0;
            bool clean = landing && state.lastTrick > 0 &&
                state.lastLabel.StartsWith("Clean ", StringComparison.Ordinal);
            Impact = landing ? 1 : Impact * .84;
            double bankTarget = air ? 0 : Math.Max(-1, Math.Min(1, state.vx / 15));
            Bank += (bankTarget - Bank) * .27;
            double tuckTarget = air ? (state.grabTicks > 0 ? 1 : .35) :
                Math.Max(Impact, state.crouch ? .95 : Math.Abs(Bank) * .4);
            Tuck += (tuckTarget - Tuck) * .35;
            Speed = Math.Max(0, Math.Min(1, (state.v - 30) / 50));
            Spray = state.mode == "ride" ? Math.Max(Impact, Math.Abs(Bank)) : 0;

            Cue = (events & EV.WIPE) != 0 ? RideCue.Wipe :
                (events & EV.FINISH) != 0 ? RideCue.Finish :
                (events & EV.STUMBLE) != 0 ? RideCue.Stumble :
                clean ? RideCue.Clean :
                (events & EV.NEAR) != 0 ? RideCue.CloseCall :
                landing ? RideCue.Landing :
                (events & EV.LAUNCH) != 0 ? RideCue.Takeoff :
                (events & EV.PICKUP) != 0 ? RideCue.Pickup : RideCue.None;
            Pulse = state.tick >= nextPulse && (Cue == RideCue.Clean || Cue == RideCue.Wipe);
            if (Pulse) nextPulse = state.tick + 45;

            if (state.tick >= until) Caption = "";
            if ((events & EV.LOOP) != 0)
            {
                Caption = state.tubeOpen ? "Barrel open!" : "Full loop!";
                until = state.tick + 60;
            }
            else if (Cue == RideCue.CloseCall || Cue == RideCue.Clean || (Cue == RideCue.Landing && state.lastTrick > 0))
            {
                Caption = Cue == RideCue.CloseCall ? "Close call" :
                    state.lastLabel + "  +" + Math.Floor(state.lastTrick);
                if (state.combo > 1) Caption += "   Combo " + state.combo;
                until = state.tick + 60;
            }
        }
    }
}
