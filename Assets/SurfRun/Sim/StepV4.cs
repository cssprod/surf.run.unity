// December 9 rules. Field names follow the replay and simulation schema.
using System;
using System.Collections.Generic;

namespace SurfRun.Sim.V4
{
    public static partial class Rules
    {
        public static SimState Create(Course c, Tuning t) {
            var seg = 0;
            double s = 0;
            if (t.startDist > 0 && c.segs.Length > 0) {
                seg = c.segs.Length - 1;
                for (var i = 0; i < c.segs.Length; i++) {
                    if (c.segs[i].s0 >= t.startDist) { seg = i; break; }
                }
                s = c.segs[seg].s0;
            }
            var nextItem = 0;
            while (nextItem < c.items.Length && c.items[nextItem].s < s) nextItem += 1;
            var v = c.segs.Length > 0 ? cruiseAt(s, c.segs[seg], c, t) : 0;
            return new SimState {
                mode = "ride", s = s, v = v, topSpeed = v, seg = seg, nextItem = nextItem,
                speedLevel = Math.Floor(s / t.speedStepDist), spinDir = 1, shield = t.startShields,
                nitroT = t.headStartTime, tubeWarned = -1, leapItem = -1
            };
        }

        // Advance in place. Preserve the two previous button states for edge detection.
        public static SimState Step(SimState st, Input input, Tuning t, Course c) {
            st.ev = 0;
            st.hits.Clear();
            if (st.mode == "done") return st;
            if (st.mode == "wiped")
                return input.revive && st.revives < t.reviveMax ? revive(st, t, c) : st;
            bool wasJump = st.jumpHeld, wasCrouch = st.crouch;
            st.tick++;
            var dt = 1 / t.tickHz;
            var W = halfWidth(t);
            var a = t.floorHalf;
            var segs = c.segs;

            // 6.1 Segment, tube blend, timers
            while (st.s >= segs[st.seg].s1 && st.seg + 1 < segs.Length) st.seg += 1;
            var sg = segs[st.seg];
            var k = tubeK(st.s, sg, t);
            var inTube = inTubeAt(st.s, sg);
            var noLaunch = noLaunchAt(st.s, sg, k, t);
            st.tubeK = k;
            st.inTube = inTube;
            st.foilT = Math.Max(0, st.foilT - dt);
            st.magnetT = Math.Max(0, st.magnetT - dt);
            st.invulnT = Math.Max(0, st.invulnT - dt);
            st.foamT = Math.Max(0, st.foamT - dt);
            st.duckT = Math.Max(0, st.duckT - dt);
            st.duckCd = Math.Max(0, st.duckCd - dt);
            if (st.nitroT > 0) {
                st.nitroT = Math.Max(0, st.nitroT - dt);
                if (st.nitroT == 0) st.invulnT = Math.Max(st.invulnT, t.nitroGrace);
            }
            var push = st.s < st.pushEnd && k == 0 ? st.pushV : 0;

            // 6.2 Input edges
            var steer = Math.Max(-1, Math.Min(1, input.steer));
            var pressed = input.jump && !wasJump;
            st.jumpBuf = pressed ? t.jumpBufferTicks : Math.Max(0, st.jumpBuf - 1);
            st.jumpHeld = input.jump;
            if (input.crouch && !wasCrouch && st.mode == "ride" && st.duckCd == 0) st.duckT = t.duckTime;
            if (!input.crouch && wasCrouch) {
                st.duckT = 0;
                st.duckCd = t.duckRearm;
            }
            // charge: counts while crouch is held riding; kept on the release tick only (a jump on that tick uses it)
            if (input.crouch && st.mode == "ride") st.charge = Math.Min(t.chargeTicksFull, st.charge + 1);
            else if (input.crouch || !wasCrouch) st.charge = 0;
            st.crouch = input.crouch;

            // 6.3 Forward speed
            var steps = Math.Floor(st.s / t.speedStepDist);
            var cruise = cruiseAt(st.s, sg, c, t);
            if (steps > st.speedLevel) {
                st.speedLevel = steps;
                st.ev |= EV.SPEEDUP;
            }
            var target = cruise * (st.nitroT > 0 ? t.nitroMul : 1);
            st.v += (target - st.v) * Math.Min(1, t.speedRelax * dt);
            st.topSpeed = Math.Max(st.topSpeed, st.v);

            // 6.4 Sideways move
            var riding = st.mode == "ride";
            var dx = lateralStep(st, steer, st.crouch, !riding, k, riding ? push : 0, t);
            if (riding && wallFrac(st.x, t) > 0) st.wallTicks += 1;

            // 6.5 Bounds
            if (st.mode == "ride") {
                if (inTube) {
                    st.tubeTravel += dx;
                    if (st.x > W) st.x -= 2 * W;
                    else if (st.x <= -W) st.x += 2 * W;
                    var n = Math.Floor(Math.Abs(st.tubeTravel) / (2 * W));
                    while (st.tubeLoops < n) {
                        st.tubeLoops += 1;
                        st.nLoops += 1;
                        comboUp(st, t);
                        st.points += t.tubeLoopScore * comboMult(st.combo, t);
                        st.ev |= EV.LOOP;
                        if (st.tubeLoops >= sg.tubeLoops && !st.tubeOpen) {
                            st.tubeOpen = true;
                            st.ev |= EV.TUBE_OPEN;
                        }
                    }
                    st.bestTubeLoops = Math.Max(st.bestTubeLoops, st.tubeLoops);
                } else if (Math.Abs(st.x) >= W) {
                    var side = st.x < 0 ? -1 : 1;
                    st.x = side * W;
                    if (!noLaunch && st.vx * side >= t.lipMinSpeed) {
                        st.vx = -side * t.lipKick;
                        launch(st, "lip", t.lipVy, t);
                        if (side > 0) st.nLipR += 1; else st.nLipL += 1;
                    } else {
                        st.vx = 0;
                    }
                }
            } else {
                if (st.launch == "hop" && st.tick - st.launchTick <= t.perfectEarlyTicks && Math.Abs(st.x) >= W && !noLaunch) {
                    var side = st.x < 0 ? -1 : 1;
                    if (st.vx * side >= t.lipMinSpeed) {
                        st.x = side * W;
                        st.vx = -side * t.lipKick;
                        launch(st, "lip", t.lipVy, t, true);
                        if (side > 0) st.nLipR += 1; else st.nLipL += 1;
                    }
                }
                st.x = Math.Max(-W, Math.Min(W, st.x));
            }

            // 6.6 Vertical
            if (st.mode == "ride" && st.jumpBuf > 0 && !inTube && !st.crouch) {
                st.jumpBuf = 0;
                var vy = t.jumpVy * (1 + (t.chargeJumpMul - 1) * st.charge / t.chargeTicksFull);
                st.charge = 0;
                launch(st, "hop", vy, t);
            }
            if (st.mode == "air") {
                latePerfect(st, pressed, t);
                verticalStep(st, t);
                st.airTicks += 1;
                airTricks(st, input.spin, input.flip, input.grab, t);
                if (st.h <= 0) {
                    var unfinished = land(st, W, t);
                    if (unfinished && softHit(st, t)) return st;
                }
            }

            // 6.7 Advance
            var sBefore = st.s;
            st.s += st.v * dt;
            if (st.mode == "ride" && !inTube && st.combo > 0) {
                st.comboT -= dt;
                if (st.comboT <= 0) {
                    st.combo = 0;
                    st.comboT = 0;
                    st.ev |= EV.COMBO_BREAK;
                }
            }

            // 6.8 Arm a leaping shark
            if (st.leapItem == -1) {
                var reach = a + t.sharkLeapReach;
                for (var i = st.nextItem; i < c.items.Length && c.items[i].s - st.s <= st.v * t.sharkLeapLead; i++) {
                    var it = c.items[i];
                    if (it.t == "jetski" && it.leap && !it.sub) {
                        st.leapItem = i;
                        st.leapTick = st.tick;
                        st.leapAimed = Math.Abs(st.x) <= reach;
                        st.leapX1 = Math.Max(-reach, Math.Min(reach, st.x));
                        st.ev |= EV.LEAP;
                        break;
                    }
                }
            }

            // 6.9 Items
            var ctx = new TouchCtx { W = W, scale = sg.scale, inTube = inTube, noLaunch = noLaunch };
            while (st.nextItem < c.items.Length && c.items[st.nextItem].s <= st.s) {
                var idx = st.nextItem;
                if (touch(st, c.items[idx], idx, ctx, t)) st.hits.Add(idx);
                st.nextItem += 1;
                if (st.mode == "wiped") return st;
            }

            // 6.10 Tube events
            var horizon = st.v * t.tubeWarn;
            for (var j = st.seg; j < segs.Length && segs[j].s0 <= st.s + horizon; j++) {
                var g = segs[j];
                if (g.close0 >= 0 && g.close0 > st.s) {
                    if (g.close0 - st.s <= horizon && st.tubeWarned != j) {
                        st.tubeWarned = j;
                        st.ev |= EV.TUBE_WARN;
                    }
                    break;
                }
            }
            if (sg.close0 >= 0) {
                if (sBefore < sg.close0 && st.s >= sg.close0) {
                    st.tubeTravel = 0;
                    st.tubeLoops = 0;
                    st.tubeOpen = sg.tubeLoops == 0;
                    st.nTubes += 1;
                    st.ev |= EV.TUBE_IN;
                }
                if (inTube && st.nitroT > 0 && !st.tubeOpen) {
                    st.tubeOpen = true;
                    st.ev |= EV.TUBE_OPEN;
                }
                if (sBefore < sg.close1 && st.s >= sg.close1) {
                    st.ev |= EV.TUBE_OUT;
                    if (!st.tubeOpen && closeOut(st, t)) return st;
                    st.tubeOpen = true;
                    st.invulnT = Math.Max(st.invulnT, t.tubeExitGrace);
                }
            }

            // 6.11 Finish
            if (st.s >= c.length && (st.mode == "ride" || st.mode == "air")) {
                st.mode = "done";
                st.points += t.finishBonus;
                st.ev |= EV.FINISH;
            }
            return st;
        }

        /** Sim-spec 8.3: the recorded revive of a wiped state. */
        private static SimState revive(SimState st, Tuning t, Course c) {
            var a = t.floorHalf;
            st.tick += 1;
            st.mode = "ride";
            st.cause = "";
            st.h = 0;
            st.vh = 0;
            st.vx = 0;
            st.x = Math.Max(-a, Math.Min(a, st.x));
            st.v = cruiseAt(st.s, c.segs[st.seg], c, t) * t.reviveSpeedMul;
            st.invulnT = t.reviveGrace;
            st.foamT = 0;
            st.duckT = 0;
            st.combo = 0;
            st.comboT = 0;
            st.tubeOpen = true;
            st.leapItem = -1;
            st.revives += 1;
            st.ev = EV.REVIVE;
            return st;
        }

        public static double Score(SimState st, Tuning t) => Math.Floor(st.s) + t.coinScore * st.coins + Math.Floor(st.points);
    }
}
