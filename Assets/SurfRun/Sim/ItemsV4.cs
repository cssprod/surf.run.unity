// December 9 rules. Field names follow the replay and simulation schema.
using System;
using System.Collections.Generic;

namespace SurfRun.Sim.V4
{
    public static partial class Rules
    {
        public static double itemX(CItem it, double tick, Tuning t) {
            var time = tick / t.tickHz;
            if (it.t == "ice") {
                var W = halfWidth(t);
                var side = it.x < 0 ? -1 : 1;
                var d = ((Math.Abs(it.x) - t.iceDrift * time) % W + W) % W;
                return side * d;
            }
            if (it.t == "jetski") {
                var lim = t.floorHalf + t.sharkReach;
                var ph = time / t.sharkPeriod + it.s * t.moverPhasePerM;
                return Math.Max(-lim, Math.Min(lim, it.x + t.sharkAmp * tri(ph)));
            }
            if (it.t == "surfer") {
                var lim = halfWidth(t) - 1;
                var ph = time / t.surferPeriod + it.s * t.moverPhasePerM;
                return Math.Max(-lim, Math.Min(lim, it.x + t.surferAmp * tri(ph)));
            }
            return it.x;
        }

        /** Triangle wave in [-1, 1]: `4 * |ph - floor(ph + 0.5)| - 1`. */
        private static double tri(double ph) {
            return 4 * Math.Abs(ph - Math.Floor(ph + 0.5)) - 1;
        }

        private static bool immune(SimState st) => st.invulnT > 0 || st.nitroT > 0;

        /** Hard hit (sim-spec 8.1). Returns true when the rider is wiped (the tick ends). */
        public static bool hardHit(SimState st, string cause, Tuning t) {
            if (immune(st)) return false;
            if (st.shield > 0) {
                popShield(st, t);
                return false;
            }
            st.mode = "wiped";
            st.cause = cause;
            st.ev |= EV.WIPE;
            return true;
        }

        private static void popShield(SimState st, Tuning t) {
            st.shield -= 1;
            st.invulnT = t.hitGrace;
            st.combo = 0;
            st.comboT = 0;
            st.nShield += 1;
            st.ev |= EV.SHIELD;
        }

        /** Close-out at a tube exit (sim-spec 8.1): only a shield helps (invulnT does not). Returns true when wiped. */
        public static bool closeOut(SimState st, Tuning t) {
            if (st.shield > 0) {
                popShield(st, t);
                return false;
            }
            st.mode = "wiped";
            st.cause = "closeout";
            st.ev |= EV.WIPE;
            return true;
        }

        /** Soft hit (sim-spec 8.2): a stumble, or a wipeout by the foam during the chase. Returns true when wiped. */
        public static bool softHit(SimState st, Tuning t) {
            if (immune(st)) return false;
            if (st.foamT > 0) return hardHit(st, "foam", t);
            st.combo = 0;
            st.comboT = 0;
            st.v *= t.stumbleSpeedMul;
            st.foamT = t.foamChase;
            st.invulnT = t.stumbleGrace;
            st.nStumble += 1;
            st.ev |= EV.STUMBLE;
            return false;
        }

        /** Values of the tick that touch needs (computed once in step 6.1). */
        private struct TouchCtx { public double W, scale; public bool inTube, noLaunch; }
        private static double Height(string kind, Tuning t) => kind switch {
            "rock" => t.rockHeight, "coral" => t.coralHeight, "ice" => t.iceHeight,
            "surfer" => t.surferHeight, "kelp" => t.kelpHeight, "jetski" => t.finHeight,
            _ => throw new ArgumentException(kind)
        };

        private static bool touch(SimState st, CItem it, int idx, TouchCtx ctx, Tuning t) {
            if (it.sub) return false;
            var W = ctx.W;
            var ix = itemX(it, st.tick, t);
            var d = Math.Abs(st.x - ix);
            if (ctx.inTube && d > W) d = 2 * W - d;
            var sc = ctx.scale;
            var riding = st.mode == "ride";
            var ducking = riding && st.crouch && st.duckT > 0;
            var top = st.h + (ducking ? t.crouchHeight : t.standHeight);

            switch (it.t) {
                case "dollar": case "pearl": case "wax": case "foil": case "magnet": case "nitro": {
                    var picked = (st.magnetT > 0 && d <= t.magnetRadius) ||
                        (it.air ? d <= t.airPickHalfWidth / sc && st.h >= t.airPickMinH : d <= t.pickHalfWidth / sc && st.h <= t.pickMaxH);
                    if (!picked) return false;
                    st.ev |= EV.PICKUP;
                    if (it.t == "dollar") st.coins += 1;
                    else if (it.t == "pearl") {
                        st.gems += 1;
                        if (it.gem >= 0) st.gemMask = st.gemMask | (1 << it.gem);
                        st.points += t.gemScore;
                    } else if (it.t == "wax") {
                        if (st.shield < t.shieldMax) st.shield += 1;
                        else st.points += t.waxFullScore;
                    } else if (it.t == "foil") st.foilT = t.foilTime;
                    else if (it.t == "magnet") st.magnetT = t.magnetTime;
                    else {
                        st.nitroT = t.nitroTime;
                        st.ev |= EV.BOOST;
                    }
                    return true;
                }
                case "rock": case "coral": case "kelp": case "ice": case "surfer": case "jetski": {
                    if (it.t == "jetski" && it.leap) return leapingShark(st, idx, top, ducking, ctx, t);
                    var onWater = st.foilT == 0 && st.h < Height(it.t, t);
                    if (!onWater) return false;
                    if (d <= t.hitHalfWidth / sc) {
                        if (st.nitroT > 0) {
                            if (it.t == "jetski" || it.t == "surfer") return false;
                            st.points += t.smashScore * comboMult(st.combo, t);
                            refreshCombo(st, t);
                            st.nSmash += 1;
                            st.ev |= EV.SMASH;
                            return true;
                        }
                        if (immune(st)) return false;
                        if (it.t == "kelp") softHit(st, t);
                        else hardHit(st, it.t == "jetski" ? "shark" : it.t == "surfer" ? "crash" : it.t, t);
                        return true;
                    }
                    if (it.t != "kelp" && d <= t.nearMissWidth / sc && !immune(st)) {
                        st.points += t.nearMissScore * comboMult(st.combo, t);
                        refreshCombo(st, t);
                        st.nNear += 1;
                        st.ev |= EV.NEAR;
                        return true;
                    }
                    return false;
                }
                case "jelly": {
                    if (d <= t.hitHalfWidth / sc && top > t.jellyLow && st.h < t.jellyHigh && !immune(st)) {
                        softHit(st, t);
                        return true;
                    }
                    return false;
                }
                case "gust": case "berg":
                    st.pushV = it.push;
                    st.pushEnd = it.s + it.len;
                    st.ev |= EV.PUSH;
                    return true;
                case "bolt":
                    if (riding && wallFrac(st.x, t) >= t.boltMinWall) {
                        st.nitroT = Math.Max(st.nitroT, t.boltTime);
                        st.points += t.boltScore * comboMult(st.combo, t);
                        refreshCombo(st, t);
                        st.ev |= EV.BOOST;
                    }
                    return true;
                case "ramp": case "vent": {
                    var half = it.t == "ramp" ? t.rampHalfWidth : t.ventHalfWidth;
                    var vy = it.t == "ramp" ? t.rampVy : t.ventVy;
                    if (ctx.noLaunch || d > half / sc) return false;
                    if (riding) launch(st, it.t, vy, t);
                    else if (st.mode == "air" && st.launch == "hop" && st.tick - st.launchTick <= t.perfectEarlyTicks) launch(st, it.t, vy, t, true);
                    else return false;
                    if (it.t == "ramp") st.nRamp += 1;
                    return true;
                }
                default:
                    return false; // prompt and unknown ids: no rule
            }
        }

        /** Sim-spec 7.1: a leaping shark lands on leapX1 if it was armed for this item. */
        private static bool leapingShark(SimState st, int idx, double top, bool ducking, TouchCtx ctx, Tuning t) {
            if (st.leapItem != idx) return false;
            st.leapItem = -1;
            var inWidth = Math.Abs(st.x - st.leapX1) <= t.sharkHalfWidth / ctx.scale;
            var inZone = inWidth && top > t.sharkBelly && st.h < t.sharkTop;
            if (inZone && !immune(st)) {
                hardHit(st, "shark", t);
                return true;
            }
            if (st.leapAimed && !immune(st)) {
                st.points += t.sharkDodgeScore * comboMult(st.combo + 1, t);
                comboUp(st, t);
                st.nDodge += 1;
                st.ev |= EV.DODGE;
                if (inWidth && ducking) st.nDuck += 1;
                return true;
            }
            return false;
        }
    }
}
