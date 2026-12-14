// The fixed-tick simulation (sim-spec.md sections 4 to 6b). A line-by-line
// port of createState / step / land / touch / revive in sim/src/index.ts.
// Keep every formula's operation order exactly as written there: doubles
// only, no fused or reordered maths, SimMath.Cos for the one library call.
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SurfRun.Sim
{
    public static class Sim
    {
        public static SimState Create(Course c, Tuning t)
        {
            double wave = c.Segs.Length > 0 ? c.Segs[0].WaveSpeed : t.WaveSpeed;
            return new SimState
            {
                Tick = 0, Mode = Mode.Ride, Cause = WipeCause.None, Event = SimEvent.None, Hits = SimState.NoHits,
                S = 0, V = wave + t.StartLead, Theta = 0, Gap = t.StartGap, Seg = 0, NextItem = 0,
                LastLabel = "",
            };
        }

        public static long Score(SimState st)
        {
            return (long)(System.Math.Floor(st.S) + System.Math.Floor(st.Points));
        }

        public static double ComboMult(int combo, Tuning t)
        {
            return combo <= 0 ? 1 : SimMath.JsMin(t.ComboMax, 1 + t.ComboStep * (combo - 1));
        }

        private static double OffUpright(double deg)
        {
            double m = System.Math.Abs(deg) % 360;
            return SimMath.JsMin(m, 360 - m);
        }

        private static void Wipe(SimState st, WipeCause cause)
        {
            st.Mode = Mode.Wiped;
            st.Cause = cause;
            st.Event = SimEvent.Wipe;
        }

        private static void Launch(SimState st, double vy, double landTheta)
        {
            st.Mode = Mode.Air;
            st.Event = SimEvent.Launch;
            st.AirH = 0;
            st.AirVy = vy;
            st.LandTheta = landTheta;
            st.Spin = 0; st.Flip = 0; st.Grab = 0; st.GrabTicks = 0;
        }

        private static string Num(double x)
        {
            return x.ToString("R", CultureInfo.InvariantCulture);
        }

        private static void Land(SimState st, Tuning t, TrickData tricks)
        {
            double dt = 1.0 / t.TickHz;
            double off = SimMath.JsMax(OffUpright(st.Spin), OffUpright(st.Flip));
            st.AirH = 0;
            st.AirVy = 0;
            if (off > t.LandToleranceDeg)
            {
                Wipe(st, WipeCause.Landing);
                return;
            }
            double turns = SimMath.JsRound(System.Math.Abs(st.Spin) / 360);
            double flips = SimMath.JsRound(System.Math.Abs(st.Flip) / 360);
            GrabDef grab = st.GrabTicks >= t.GrabMinTicks ? tricks.GrabAt(st.Grab) : null;
            double pts = turns * tricks.Spin.Score + flips * tricks.Flip.Score;
            if (grab != null) pts += st.GrabTicks * dt * t.GrabScorePerSec * grab.Mult;
            var names = new List<string>();
            if (turns > 0) names.Add(Num(turns * 360) + " " + tricks.Spin.Name);
            if (flips > 0) names.Add(flips > 1 ? Num(flips) + "x " + tricks.Flip.Name : tricks.Flip.Name);
            if (grab != null) names.Add(grab.Name);
            if (pts > 0)
            {
                if (off <= t.PerfectLandDeg)
                {
                    pts += t.LandBonus;
                    names.Insert(0, "Clean");
                }
                st.Combo += 1;
                st.ComboT = t.ComboTime;
                st.BestCombo = System.Math.Max(st.BestCombo, st.Combo);
                pts *= ComboMult(st.Combo, t);
                st.Points += pts;
            }
            st.LastTrick = pts;
            st.LastLabel = string.Join(" + ", names);
            st.V += t.LandBoost;
            st.Theta = st.LandTheta;
            st.Spin = 0;
            st.Flip = 0;
            st.Grab = 0;
            st.GrabTicks = 0;
            st.Mode = Mode.Ride;
            st.Event = SimEvent.Land;
        }

        private static bool Near(SimState st, Item it, double half)
        {
            return st.Mode == Mode.Ride && System.Math.Abs(st.Theta - it.Th) <= half;
        }

        private static bool Pick(SimState st, Item it, Tuning t)
        {
            return st.MagnetT > 0 || (it.Air ? st.Mode == Mode.Air : Near(st, it, t.PickupHalfWidthDeg));
        }

        /// <summary>touch: apply one item the surfer has just passed. Returns true if it was touched.</summary>
        private static bool Touch(SimState st, Item it, Tuning t)
        {
            switch (it.Kind)
            {
                case ItemKind.Dollar:
                    if (!Pick(st, it, t)) return false;
                    st.Coins += 1;
                    return true;
                case ItemKind.Pearl:
                    if (!Pick(st, it, t)) return false;
                    st.Coins += t.PearlValue;
                    return true;
                case ItemKind.Wax:
                    if (!Pick(st, it, t)) return false;
                    if (st.Combo > 0) st.ComboT = SimMath.JsMin(t.ComboTimeMax, st.ComboT + t.WaxTime);
                    return true;
                case ItemKind.Foil:
                    if (!Pick(st, it, t)) return false;
                    st.FoilT = t.FoilTime;
                    return true;
                case ItemKind.Magnet:
                    if (!Pick(st, it, t)) return false;
                    st.MagnetT = t.MagnetTime;
                    return true;
                case ItemKind.Nitro:
                    if (!Pick(st, it, t)) return false;
                    st.NitroT = t.NitroTime;
                    return true;
                case ItemKind.Rock:
                case ItemKind.Coral:
                    if (st.FoilT > 0 || st.GraceT > 0 || !Near(st, it, t.RockHalfWidthDeg)) return false;
                    Wipe(st, it.Kind == ItemKind.Rock ? WipeCause.Rock : WipeCause.Coral);
                    return true;
                case ItemKind.Kelp:
                    if (st.FoilT > 0 || !Near(st, it, t.KelpHalfWidthDeg)) return false;
                    st.V -= t.KelpSlow;
                    return true;
                case ItemKind.Ice:
                case ItemKind.Jetski:
                case ItemKind.Surfer:
                {
                    double half = it.Kind == ItemKind.Ice ? t.IceHalfWidthDeg : t.CrashHalfWidthDeg;
                    if (st.Mode != Mode.Ride || st.GraceT > 0 || System.Math.Abs(st.Theta - Items.Theta(it, st.Tick, t)) > half) return false;
                    Wipe(st, it.Kind == ItemKind.Ice ? WipeCause.Ice : WipeCause.Crash);
                    return true;
                }
                case ItemKind.Gust:
                    st.GustPush = it.Push ?? t.GustPushDeg;
                    st.GustEnd = it.S + (it.Len ?? t.GustLen);
                    return true;
                case ItemKind.Berg:
                    st.GustPush = it.Push ?? t.BergPushDeg;
                    st.GustEnd = it.S + (it.Len ?? t.BergLen);
                    return true;
                case ItemKind.Bolt:
                    if (st.Mode == Mode.Ride && st.Theta >= t.BoltMinThetaDeg) st.NitroT = SimMath.JsMax(st.NitroT, t.BoltTime);
                    return true;
                case ItemKind.Vent:
                    if (!Near(st, it, t.VentHalfWidthDeg)) return false;
                    Launch(st, t.VentVy, st.Theta);
                    return true;
                case ItemKind.Jelly:
                    if (st.Mode != Mode.Air) return false;
                    st.StunT = t.StunTime;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Advance one fixed tick with the built-in tricks table. Returns a new state.</summary>
        public static SimState Step(SimState prev, SimInput rawInput, Tuning t, Course c)
        {
            return Step(prev, rawInput, t, c, TrickData.Default);
        }

        /// <summary>Advance one fixed tick. Pure: returns a new state (prev itself when wiped/done and already quiet).</summary>
        public static SimState Step(SimState prev, SimInput rawInput, Tuning t, Course c, TrickData tricks)
        {
            if ((prev.Mode == Mode.Wiped || prev.Mode == Mode.Done) && prev.Event == SimEvent.None && prev.Hits.Length == 0)
            {
                return prev;
            }
            return StepInto(prev, rawInput, t, c, tricks, new SimState());
        }

        /// <summary>
        /// Step writing the result into dest (which must not be prev) and returning it,
        /// so a game loop can alternate two buffers without garbage.
        /// </summary>
        public static SimState StepInto(SimState prev, SimInput rawInput, Tuning t, Course c, TrickData tricks, SimState dest)
        {
            var st = dest;
            st.CopyFrom(prev);
            st.Event = SimEvent.None;
            st.Hits = SimState.NoHits;
            if (prev.Mode == Mode.Wiped || prev.Mode == Mode.Done) return st;
            st.Tick = prev.Tick + 1;
            double dt = 1.0 / t.TickHz;
            double lip = t.LipAngleDeg;

            // 0. Current segment, wave speed (faster inside a close-out), timers, stun.
            while (st.Seg < c.Segs.Length - 1 && st.S >= c.Segs[st.Seg].S1) st.Seg += 1;
            Seg seg = c.Segs[st.Seg];
            bool closing = st.S >= seg.Close0 && st.S < seg.Close1;
            double wave = seg.WaveSpeed * (closing ? t.CloseOutSpeedMul : 1);
            SimInput input = st.StunT > 0 ? SimInput.None : rawInput;
            st.StunT = SimMath.JsMax(0, st.StunT - dt);
            st.FoilT = SimMath.JsMax(0, st.FoilT - dt);
            st.MagnetT = SimMath.JsMax(0, st.MagnetT - dt);
            st.NitroT = SimMath.JsMax(0, st.NitroT - dt);
            st.GraceT = SimMath.JsMax(0, st.GraceT - dt);
            double carve = SimMath.Clamp(input.Carve, -1, 1);

            if (st.Mode == Mode.Ride)
            {
                // 1. Carve against the wave's push toward the trough.
                double turn = t.TurnRateDeg / (1 + t.TurnSpeedFalloff * st.V);
                double th0 = st.Theta;
                double gust = st.S < st.GustEnd ? st.GustPush : 0;
                double th = SimMath.Clamp(th0 + (carve * turn - t.WavePushDeg + gust) * dt, 0, lip);
                st.Theta = th;
                // 2. Gravity along the wall: climbing costs speed, dropping pays more back.
                double dh = seg.Radius * (SimMath.Cos(th0 * SimMath.Deg) - SimMath.Cos(th * SimMath.Deg));
                st.V -= (dh > 0 ? t.ClimbCost : t.DropGain) * dh;
                // 3. Speed settles toward a cruise speed that is higher on a high line.
                double cruise = wave + t.CruiseOffset + t.HighLineBonus * (th / lip) + t.FlatBonus * (1 - th / lip);
                st.V += (cruise - st.V) * t.SpeedRelax * dt;
                // 4. Stall, nitro, speed limits.
                double floor = wave + t.StallFloorOffset;
                if (input.Stall && st.V > floor) st.V = SimMath.JsMax(floor, st.V - t.StallRate * dt);
                if (st.NitroT > 0) st.V = SimMath.JsMax(st.V, wave + t.NitroBoost);
                st.V = SimMath.Clamp(st.V, wave + t.MinSpeedOffset, wave + t.MaxSpeedOffset);
                // 5. Trick chain timer.
                if (st.Combo > 0)
                {
                    st.ComboT -= dt;
                    if (st.ComboT <= 0)
                    {
                        st.Combo = 0;
                        st.ComboT = 0;
                    }
                }
                // 6. Lip launch (the lip is shut inside a close-out).
                if (!closing && th >= lip && carve > 0 && st.V >= wave + t.LaunchMinOffset)
                {
                    Launch(st, t.LaunchVy + t.LaunchVyPerSpeed * (st.V - (wave + t.LaunchMinOffset)), t.LandThetaDeg);
                }
            }
            else
            {
                // Air: ballistic arc off the face; spin, backflip, grab; land or wipe out.
                st.AirVy -= t.AirGravity * dt;
                st.AirH += st.AirVy * dt;
                st.Spin += SimMath.Clamp(input.Spin, -1, 1) * t.SpinRateDeg * dt;
                if (carve < 0 && tricks.Flip.Level <= t.TrickLevel) st.Flip += -carve * t.FlipRateDeg * dt;
                if (input.Grab > 0)
                {
                    GrabDef g = tricks.GrabAt(input.Grab);
                    if ((g != null ? g.Level : 99) <= t.TrickLevel)
                    {
                        if (st.Grab == 0) st.Grab = input.Grab;
                        if (input.Grab == st.Grab) st.GrabTicks += 1;
                    }
                }
                if (st.AirH <= 0)
                {
                    Land(st, t, tricks);
                    if (st.Mode == Mode.Wiped) return st;
                }
            }

            // 7. Advance along the wave; the foam ball follows at wave speed.
            st.S += st.V * dt;
            st.Gap = SimMath.JsMin(t.MaxGap, st.Gap + (st.V - wave) * dt);
            if (st.Gap < t.BarrelBonusGap) st.Points += t.BarrelBonusPerSec * dt;

            // 8. Items passed this tick, in order.
            List<int> hits = null;
            while (st.NextItem < c.Items.Length && c.Items[st.NextItem].S <= st.S)
            {
                int i = st.NextItem++;
                if (Touch(st, c.Items[i], t))
                {
                    if (hits == null) hits = new List<int>(2);
                    hits.Add(i);
                }
                if (st.Mode == Mode.Wiped) break;
            }
            if (hits != null) st.Hits = hits.ToArray();
            if (st.Mode == Mode.Wiped) return st;

            // 9. Caught by the foam ball, or reached the end of the level.
            if (st.Gap <= 0)
            {
                st.Gap = 0;
                if (st.GraceT <= 0) Wipe(st, WipeCause.Foam);
            }
            else if (st.S >= c.Length)
            {
                st.Mode = Mode.Done;
                st.Event = SimEvent.Finish;
            }
            return st;
        }

        /// <summary>
        /// Continue a run after a wipeout (the rewarded "continue"). Not a tick: the
        /// tick count does not change. Returns prev itself when not wiped out.
        /// </summary>
        public static SimState Revive(SimState prev, Tuning t, Course c)
        {
            if (prev.Mode != Mode.Wiped) return prev;
            Seg seg = c.Segs[prev.Seg];
            var st = prev.Clone();
            st.Mode = Mode.Ride;
            st.Cause = WipeCause.None;
            st.Event = SimEvent.Revive;
            st.Hits = SimState.NoHits;
            st.V = seg.WaveSpeed + t.StartLead;
            st.Theta = 0;
            st.Gap = SimMath.JsMax(prev.Gap, t.ReviveGap);
            st.AirH = 0; st.AirVy = 0; st.Spin = 0; st.Flip = 0; st.Grab = 0; st.GrabTicks = 0;
            st.Combo = 0; st.ComboT = 0; st.StunT = 0; st.GustPush = 0; st.GustEnd = 0;
            st.GraceT = t.ReviveGraceSec;
            st.Revives = prev.Revives + 1;
            return st;
        }
    }
}
