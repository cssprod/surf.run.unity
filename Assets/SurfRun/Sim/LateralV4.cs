// December 9 rules. Field names follow the replay and simulation schema.
using System;
using System.Collections.Generic;

namespace SurfRun.Sim.V4
{
    public static partial class Rules
    {
        public const double PI = 3.141592653589793;


        /** W: half-width of the rideable strip in reference metres, `a + R * lipAngleDeg * PI / 180` (17.0192). */
        public static double halfWidth(Tuning t) {
            return t.floorHalf + t.wallRadius * t.lipAngleDeg * PI / 180;
        }

        /** Rt: tube radius `W / PI` (5.4174), the strip rolled shut. */
        public static double tubeRadius(Tuning t) {
            return halfWidth(t) / PI;
        }

        /** Tube blend k for `s` (world metres) in segment `seg` (sim-spec 3.2). 0 open, 1 inside the span. */
        public static double tubeK(double s, Seg seg, Tuning t) {
            if (seg.close0 < 0) return 0;
            var L = t.tubeLead;
            if (s < seg.close0 - L || s >= seg.close1 + L) return 0;
            if (s < seg.close0) return (s - (seg.close0 - L)) / L;
            if (s < seg.close1) return 1;
            return 1 - (s - seg.close1) / L;
        }

        /** `close0 <= s < close1` of the segment"s span. */
        public static bool inTubeAt(double s, Seg seg) {
            return seg.close0 >= 0 && s >= seg.close0 && s < seg.close1;
        }

        /** No lip, ramp or vent launch here: inside a span, while it forms, or just behind its exit (sim-spec 3.2). */
        public static bool noLaunchAt(double s, Seg seg, double k, Tuning t) {
            return inTubeAt(s, seg) || (k > 0 && s < seg.close0) || (s >= seg.close1 && k > t.tubeLaunchMaxK);
        }

        /** Surface tilt in radians at `x` (reference metres) for tube blend `k`. Equals crossSection"s tilt. */
        public static double tiltAt(double x, double k, Tuning t) {
            var a = t.floorHalf;
            var Rt = halfWidth(t) / PI;
            var u = Math.Abs(x);
            var open = u <= a ? 0 : (x < 0 ? -1 : 1) * (u - a) / t.wallRadius;
            var tube = x / Rt;
            return (1 - k) * open + k * tube;
        }

        /** Slide profile `(4 / PI) * t - (4 / (PI * PI)) * t * |t|`: 0 flat, 1 vertical, 0 upside down; odd. */
        public static double slideP(double tilt) {
            return (4 / PI) * tilt - (4 / (PI * PI)) * tilt * Math.Abs(tilt);
        }

        /** Slide strength `wallSlide * (1 - k * (1 - tubeSlideMul))`: half as strong inside a tube. */
        public static double slideStrength(double k, Tuning t) {
            return t.wallSlide * (1 - k * (1 - t.tubeSlideMul));
        }

        /** Wall fraction `max(0, (|x| - a) / (W - a))`: 0 on the floor, 1 at the lip. */
        public static double wallFrac(double x, Tuning t) {
            var a = t.floorHalf;
            return Math.Max(0, (Math.Abs(x) - a) / (halfWidth(t) - a));
        }

        /**
          * One tick of sideways motion (sim-spec 6.4). Updates `o.vx` and `o.x` in
          * place and returns dx. Does not wrap or clamp (that is 6.5, in step, and in
          * loopX). `steer` is the quantized input, `push` the active push in m/s (0
          * in the air and wherever k > 0).
          */
        public static double lateralStep(SimState o, double steer, bool crouch, bool air, double k, double push, Tuning t) {
            var dt = 1 / t.tickHz;
            double target;
            double rate;
            if (air) {
                target = steer * t.airSteerSpeed;
                rate = t.airSteerRate;
            } else {
                var vmax = t.steerSpeed * (crouch ? t.crouchSpeedMul : 1);
                rate = t.steerRate * (crouch ? t.crouchRateMul : 1);
                target = steer * vmax - slideStrength(k, t) * slideP(tiltAt(o.x, k, t)) + push;
            }
            o.vx += (target - o.vx) * Math.Min(1, rate * dt);
            var dx = o.vx * dt;
            o.x += dx;
            return dx;
        }

        /**
          * One tick of the vertical rule in the air (sim-spec 6.6 step 2, without the
          * airTicks counter): `vh -= gravity * dt; h += vh * dt`. For scripted
          * launches in the tools and bots; step uses it too.
          */
        public static void verticalStep(SimState o, Tuning t) {
            var dt = 1 / t.tickHz;
            o.vh -= t.gravity * dt;
            o.h += o.vh * dt;
        }

        /** Ticks in the air of a launch at `vy` from h = 0: the first tick that ends with h <= 0. */
        public static double airTicks(double vy, Tuning t) {
            var o = new SimState { vh = vy };
            var n = 0;
            do {
                verticalStep(o, t);
                n += 1;
            } while (o.h > 0 && n < 100000);
            return n;
        }

        /**
          * The steer that holds a line at `x` (riding, standing): cancels the slide,
          * `slide * slideP(tilt) / steerSpeed`, rounded up to the next 0.05, with the
          * sign of x, at most 1. Used by the input layer"s hold-line assist and the bots.
          */
        public static double holdSteer(double x, double k, Tuning t) {
            var m = Math.Abs(slideStrength(k, t) * slideP(tiltAt(x, k, t)) / t.steerSpeed);
            var up = Math.Min(1, -Math.Floor(-m * 20) / 20);
            return up == 0 ? 0 : (x < 0 ? -up : up);
        }

        /**
          * Metres travelled back from the lip `ticks` air ticks after a lip launch with
          * no steering (vx starts at lipKick away from the lip). 0.59 m at 0.2 s,
          * 0.80 at 0.4 s, 0.88 at 0.6 s, 0.91 at landing.
          */
        public static double lipArcX(double ticks, Tuning t) {
            var o = new SimState { vx = t.lipKick };
            for (var i = 0; i < ticks; i++) lateralStep(o, 0, false, true, 0, 0, t);
            return o.x;
        }

        /** Wrap x into (-W, W] as in sim-spec 6.5 (one wrap per tick is enough at any legal speed). */
        public static double wrapX(double x, double W) {
            if (x > W) return x - 2 * W;
            if (x <= -W) return x + 2 * W;
            return x;
        }

        /**
          * x after `ticks` of full steer `dir` (+1 or -1) riding inside a tube (k = 1,
          * no push), starting at rest at `x0`, wrapped to (-W, W] every tick.
          */
        public static double loopX(double x0, double dir, bool crouch, double ticks, Tuning t) {
            var W = halfWidth(t);
            var o = new SimState { x = x0 };
            for (var i = 0; i < ticks; i++) {
                lateralStep(o, dir, crouch, false, 1, 0, t);
                o.x = wrapX(o.x, W);
            }
            return o.x;
        }

        /**
          * Ticks for one full loop (|travel| >= 2W) inside a tube at a constant
          * `steer`, from rest at `x0`. Returns -1 if no loop within `maxTicks` (a steer
          * too weak to go over the top). For the tube-length lint and the bots.
          */
        public static double loopTicks(double x0, double steer, bool crouch, Tuning t, int maxTicks = 6000) {
            var W = halfWidth(t);
            var o = new SimState { x = x0 };
            double travel = 0;
            for (var i = 1; i <= maxTicks; i++) {
                travel += lateralStep(o, steer, crouch, false, 1, 0, t);
                o.x = wrapX(o.x, W);
                if (Math.Abs(travel) >= 2 * W) return i;
            }
            return -1;
        }

        /**
          * Cruise speed at `s` in segment `seg` (sim-spec 6.3, without nitro):
          * `min(speedCap, seg.speed + floor(s / speedStepDist) * course.speedStep)`,
          * with the Endless overdrive past `course.capDist`.
          */
        public static double cruiseAt(double s, Seg seg, Course c, Tuning t) {
            var steps = Math.Floor(s / t.speedStepDist);
            var baseSpeed = seg.speed + steps * c.speedStep;
            var cruise = Math.Min(t.speedCap, baseSpeed);
            if (c.endless && baseSpeed >= t.speedCap && s > c.capDist) {
                cruise = Math.Min(t.speedMax, t.speedCap + Math.Floor((s - c.capDist) / t.overdriveDist) * t.overdriveStep);
            }
            return cruise;
        }
    }
}
