// December 9 rules. Field names follow the replay and simulation schema.
using System;
using System.Collections.Generic;

namespace SurfRun.Sim.V4
{
    public static partial class Rules
    {
        private sealed class Trick { public string name; public double level, mult, score; }
        private static class TRICKS
        {
            public static readonly Trick spin = new Trick { name = "Spin", level = 1, score = 200 };
            public static readonly Trick flip = new Trick { name = "Backflip", level = 3, score = 300 };
            public static readonly Trick front = new Trick { name = "Front Flip", level = 3, score = 300 };
            public static readonly Trick[] grabs = {
                new Trick { name = "Rail Grab", level = 1, mult = 1 },
                new Trick { name = "Tail Grab", level = 2, mult = 1.3 },
                new Trick { name = "Stalefish", level = 5, mult = 1.6 },
                new Trick { name = "Indy", level = 8, mult = 1.9 },
                new Trick { name = "Method", level = 12, mult = 2.2 },
                new Trick { name = "Rocket Air", level = 16, mult = 2.5 },
                new Trick { name = "Superhero", level = 20, mult = 3 },
            };
        }
        public static double comboMult(double n, Tuning t) {
            return n <= 0 ? 1 : Math.Min(t.comboMax, 1 + t.comboStep * (n - 1));
        }

        /** "Refresh the combo timer" (sim-spec 9.2): only while a combo is running. */
        public static void refreshCombo(SimState st, Tuning t) {
            if (st.combo > 0) st.comboT = t.comboTime;
        }

        /** A combo step: landed trick, tube loop, shark dodge (sim-spec 9.2). */
        public static void comboUp(SimState st, Tuning t) {
            st.combo += 1;
            st.comboT = t.comboTime;
            st.bestCombo = Math.Max(st.bestCombo, st.combo);
        }

        /** Perfect-launch bonus and counters, shared by `launch` and the late perfect of 6.6. */
        private static void perfectBonus(SimState st, Tuning t) {
            st.points += t.perfectBonus * comboMult(st.combo, t);
            refreshCombo(st, t);
            st.nPerfect += 1;
            st.jumpBuf = 0;
            st.ev |= EV.PERFECT;
        }

        /** `launch(kind, vy)` of sim-spec 6.5. `forced` makes a lip, ramp or vent launch perfect (a hop turned launch). */
        public static void launch(SimState st, string kind, double vy, Tuning t, bool forced = false) {
            st.mode = "air";
            st.launch = kind;
            st.launchTick = st.tick;
            st.launchVy = vy;
            st.vh = vy;
            st.spin = 0;
            st.flip = 0;
            st.grabTicks = 0;
            st.duckT = 0;
            st.nAirs += 1;
            st.ev |= EV.LAUNCH;
            if (kind == "hop") {
                st.perfect = false;
                return;
            }
            if (st.jumpBuf > 0 || forced) {
                st.perfect = true;
                st.vh = vy * t.perfectMul;
                perfectBonus(st, t);
            } else {
                st.perfect = false;
            }
        }

        /** 6.6 step 1: a press within perfectLateTicks after a big launch still makes it perfect. */
        public static void latePerfect(SimState st, bool pressed, Tuning t) {
            if (!pressed || st.perfect) return;
            if (st.launch != "lip" && st.launch != "ramp" && st.launch != "vent") return;
            if (st.tick - st.launchTick <= t.perfectLateTicks && st.tick > st.launchTick) {
                st.perfect = true;
                st.vh += (t.perfectMul - 1) * st.launchVy;
                perfectBonus(st, t);
            }
        }

        /** Flip direction `f` (1 backflip, -1 front flip) is unlocked. */
        private static bool flipUsable(double f, Tuning t) => (f > 0 ? TRICKS.flip : TRICKS.front).level <= t.trickLevel;
        private static bool spinUsable(Tuning t) => TRICKS.spin.level <= t.trickLevel;
        private static Trick grabOf(Tuning t) {
            int i = (int)t.grabIndex - 1;
            if (i < 0 || i >= TRICKS.grabs.Length || i + 1 != t.grabIndex) return null;
            var g = TRICKS.grabs[i];
            return g.level <= t.trickLevel ? g : null;
        }

        private static double squareUp(double angle, double step) {
            var target = 360 * Math.Floor(angle / 360 + 0.5);
            if (angle < target) return Math.Min(target, angle + step);
            if (angle > target) return Math.Max(target, angle - step);
            return angle;
        }

        /** `min(|d| % 360, 360 - |d| % 360)` */
        public static double offUpright(double d) {
            var r = Math.Abs(d) % 360;
            return Math.Min(r, 360 - r);
        }

        /**
          * One air tick of tricks (sim-spec 9.1), after the vertical step. `S` is the
          * spin command (-1, 0, 1), `F` the flip command (1 backflip, -1 front flip),
          * `G` the grab.
          */
        public static void airTricks(SimState st, double S, double F, bool G, Tuning t) {
            var dt = 1 / t.tickHz;
            var sd = S > 0 ? 1 : S < 0 ? -1 : 0;
            var fd = F > 0 ? 1 : F < 0 ? -1 : 0;
            if (st.launch == "hop") {
                if (sd != 0) st.spin += sd * t.spinRateDeg * dt;
                return;
            }
            var spinning = false;
            var flipping = false;
            if (fd != 0 && flipUsable(fd, t)) {
                st.flip += fd * t.flipRateDeg * dt;
                flipping = true;
            } else if (sd != 0 && spinUsable(t)) {
                var m = Math.Abs(st.spin);
                var whole = 360 * Math.Floor(m / 360);
                var go = true;
                if (m == whole) {
                    // at rest on a whole turn: the direction is chosen at 0, then the guard
                    if (m == 0) st.spinDir = sd;
                    var tol = t.landToleranceDeg;
                    var need = (360 - tol) / t.spinRateDeg;
                    go = st.h + st.vh * need - 0.5 * t.gravity * need * need >= 0;
                }
                if (go) {
                    m += t.spinRateDeg * dt;
                    if (m >= whole + 360) m = whole + 360;
                    st.spin = st.spinDir * m;
                    spinning = true;
                }
            }
            if (G && grabOf(t) != null) st.grabTicks += 1;
            var sq = Math.Max(t.squareRateDeg, t.spinRateDeg) * dt;
            if (!spinning) st.spin = squareUp(st.spin, sq);
            if (!flipping) st.flip = squareUp(st.flip, sq);
        }

        /**
          * Landing of sim-spec 9.1 (h <= 0). Scores the trick. Returns true for an
          * unfinished flip: the caller applies the soft hit (8.2) afterwards, so
          * a foam wipeout ends the tick with the air state already cleared.
          */
        public static bool land(SimState st, double W, Tuning t) {
            var dt = 1 / t.tickHz;
            st.h = 0;
            st.vh = 0;
            st.mode = "ride";
            var lim = W - t.lipLandMargin;
            st.x = Math.Max(-lim, Math.Min(lim, st.x));
            st.ev |= EV.LAND;
            var unfinished = false;
            if (st.launch == "hop") {
                // A hop emits LAND too. Do not replay the previous trick in FX or telemetry.
                st.lastTrick = 0;
                st.lastLabel = "";
            } else {
                var tol = t.landToleranceDeg;
                if (offUpright(st.flip) > tol) {
                    unfinished = true;
                    st.lastTrick = 0;
                    st.lastLabel = "";
                } else {
                    var turns = Math.Floor((Math.Abs(st.spin) + tol) / 360);
                    var flips = Math.Floor(Math.Abs(st.flip) / 360 + 0.5);
                    var fl = st.flip < 0 ? TRICKS.front : TRICKS.flip;
                    var grab = grabOf(t);
                    var grabbed = grab != null && st.grabTicks >= t.grabMinTicks;
                    var pts = turns * TRICKS.spin.score + flips * fl.score +
                        (grabbed ? st.grabTicks * dt * t.grabScorePerSec * grab.mult : 0);
                    var parts = new List<string>(3);
                    if (turns > 0) parts.Add((st.spin < 0 ? "Frontside " : "Backside ") + turns * 360);
                    if (flips == 1) parts.Add(fl.name);
                    else if (flips > 1) parts.Add(flips + "x " + fl.name);
                    if (grabbed) parts.Add(grab.name);
                    var label = string.Join(" + ", parts);
                    if (pts > 0) {
                        if (Math.Max(offUpright(st.spin), offUpright(st.flip)) <= t.cleanLandDeg) {
                            pts += t.cleanBonus;
                            label = "Clean " + label;
                        }
                        if (label == st.prevLabel) pts *= t.staleMul;
                        comboUp(st, t);
                        pts *= comboMult(st.combo, t);
                        st.points += pts;
                        st.nTricks += 1;
                        st.nSpins += turns;
                        if (turns >= 2) st.n720 += 1;
                        st.nFlips += flips;
                        if (grabbed) st.nGrabs += 1;
                        st.bestTrick = Math.Max(st.bestTrick, pts);
                        st.prevLabel = label;
                    }
                    st.lastTrick = pts;
                    st.lastLabel = label;
                }
            }
            st.spin = 0;
            st.flip = 0;
            st.grabTicks = 0;
            st.launch = "";
            return unfinished;
        }
    }
}
