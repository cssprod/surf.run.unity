using System;
using SurfRun.Sim;
using Course = SurfRun.Sim.V4.Course;
using Tuning = SurfRun.Sim.V4.Tuning;
using Rules = SurfRun.Sim.V4.Rules;

namespace SurfRun.Game
{
    // Cross-section in the plane perpendicular to travel, in world metres.
    public readonly struct WaveSurface
    {
        public readonly double X, Y, NormalX, NormalY, Tilt;

        public WaveSurface(double x, double scale, double k, Tuning t)
        {
            double u = Math.Abs(x), floor = Math.Min(u, t.floorHalf);
            double curvature = k / Rules.tubeRadius(t);
            double angle = curvature * floor;
            double fx = curvature == 0 ? floor : Math.Sin(angle) / curvature;
            double fy = curvature == 0 ? 0 : (1 - SimMath.Cos(angle)) / curvature;
            if (u > floor)
            {
                double wall = (1 - k) / t.wallRadius + curvature;
                double end = angle + wall * (u - floor);
                fx += (Math.Sin(end) - Math.Sin(angle)) / wall;
                fy += (SimMath.Cos(angle) - SimMath.Cos(end)) / wall;
            }
            X = (x < 0 ? -fx : fx) * scale;
            Y = fy * scale;
            Tilt = Rules.tiltAt(x, k, t);
            NormalX = -Math.Sin(Tilt);
            NormalY = SimMath.Cos(Tilt);
        }

        public static WaveSurface Sample(Course course, Tuning t, double distance, double across)
        {
            var segs = course.segs;
            int lo = 0, hi = segs.Length - 1;
            while (lo < hi)
            {
                int mid = lo + (hi - lo + 1) / 2;
                if (segs[mid].s0 <= distance) lo = mid;
                else hi = mid - 1;
            }
            var seg = segs[lo];
            double scale = seg.scale, b = t.viewScaleBlend;
            if (b > 0 && lo > 0 && distance - seg.s0 < b / 2)
            {
                double previous = segs[lo - 1].scale;
                scale = previous + (scale - previous) * Math.Max(0, (distance - (seg.s0 - b / 2)) / b);
            }
            else if (b > 0 && lo < segs.Length - 1 && seg.s1 - distance < b / 2)
                scale += (segs[lo + 1].scale - scale) * Math.Min(1, (distance - (seg.s1 - b / 2)) / b);
            return new WaveSurface(across, scale, Rules.tubeK(distance, seg, t), t);
        }
    }
}
