using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace SurfRun.Sim.V4
{
    // Format 2 authored coordinates. Compilation below converts to world metres once.
    public sealed class LevelData
    {
        public int format;
        public string id, name, sky, water;
        public bool dark;
        public Chunk[] chunks;
    }

    public sealed class Chunk
    {
        public string id;
        public double length, weight = 1;
        public double? waveSpeed, radius;
        public double[] closeOut;
        public int tubeLoops;
        public Item[] items;
        public bool HasTube => closeOut != null && closeOut.Length == 2;
    }

    public sealed class Item
    {
        public string t, text = "";
        public double s, x, h;
        public double? len, push;
        public int? gem;
        public bool leap, air;
    }

    public static class CourseBuilder
    {
        private static readonly HashSet<string> Submerged = new HashSet<string>
            { "rock", "coral", "kelp", "ice", "surfer", "jetski", "jelly" };

        private static long Milli(double x) => (long)Math.Floor(x * 1000 + 0.5);

        public static string Hash(Course course)
        {
            var data = new StringBuilder();
            foreach (var g in course.segs)
                data.AppendFormat(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5};",
                    g.id, Milli(g.s0), Milli(g.s1), Milli(g.close0), Milli(g.close1), g.tubeLoops);
            foreach (var i in course.items)
                data.AppendFormat(CultureInfo.InvariantCulture, "{0}|{1}|{2};", i.t, Milli(i.s), Milli(i.x));
            uint h = 2166136261;
            foreach (byte b in Encoding.UTF8.GetBytes(data.ToString())) h = unchecked((h ^ b) * 16777619);
            return h.ToString("x8", CultureInfo.InvariantCulture);
        }

        private sealed class Layout
        {
            public readonly Course course;
            private readonly Tuning t;
            private readonly List<Seg> segments = new List<Seg>();
            private readonly List<CItem> items = new List<CItem>();
            private readonly HashSet<int> pearls = new HashSet<int>();

            public Layout(Course course, Tuning t) { this.course = course; this.t = t; }

            public void Add(Chunk c, int biome, double ls, double speed, bool mirror, int loops)
            {
                if (!(c.length > 0 && ls > 0)) throw new FormatException("Invalid length in " + c.id);
                double start = course.length, radius = c.radius ?? t.refRadius;
                var seg = new Seg { id = c.id, s0 = start, s1 = start + c.length * ls, biome = biome,
                    ls = ls, speed = speed, radius = radius, scale = radius / t.refRadius, close0 = -1, close1 = -1 };
                if (c.HasTube)
                {
                    double a = c.closeOut[0], b = c.closeOut[1];
                    if (b <= a || a * ls < t.tubeLead || (c.length - b) * ls < t.tubeLead)
                        throw new FormatException("Insufficient tube clearance in " + c.id);
                    seg.close0 = start + a * ls;
                    seg.close1 = start + b * ls;
                    seg.tubeLoops = loops;
                }
                segments.Add(seg);
                course.length = seg.s1;
                int sign = mirror ? -1 : 1;
                foreach (var i in c.items)
                {
                    if (course.endless && i.t == "prompt") continue;
                    double s = start + i.s * ls;
                    int gem = -1;
                    if (i.t == "pearl" && !course.endless && i.gem.HasValue)
                    {
                        gem = i.gem.Value;
                        if (gem < 0 || gem >= 30 || !pearls.Add(gem)) throw new FormatException("Invalid pearl in " + c.id);
                    }
                    double push = i.push ?? (i.t == "gust" ? t.gustPush : i.t == "berg" ? t.bergPush : 0);
                    double len = i.len ?? (i.t == "gust" ? t.gustLen : i.t == "berg" ? t.bergLen : 0);
                    items.Add(new CItem { t = i.t, s = s, x = sign * i.x * Rules.halfWidth(t),
                        h = i.h, air = i.air, text = i.text, leap = i.leap, gem = gem, push = sign * push, len = len * ls,
                        sub = c.HasTube && Submerged.Contains(i.t) && s >= seg.close0 && s <= seg.close1 });
                    if (i.t == "dollar") course.coinsPlaced++;
                    if (i.t == "pearl") course.gems++;
                }
            }

            public Course Finish()
            {
                course.segs = segments.ToArray();
                course.items = items.OrderBy(i => i.s).ToArray(); // Preserve simultaneous item order.
                course.hash = Hash(course);
                return course;
            }
        }

        public static Course Compile(LevelData level, Tuning t, double par = 0)
        {
            if (level.format != 2 || level.chunks.Length == 0) throw new FormatException("Expected format 2 course");
            var layout = new Layout(new Course { id = level.id, speedStep = t.levelSpeedStep, par = par }, t);
            foreach (var c in level.chunks)
                layout.Add(c, 0, t.lengthScale, (c.waveSpeed ?? t.waveSpeed) * t.speedScale, false, c.tubeLoops);
            return layout.Finish();
        }

        private static Chunk Transition(int n, int side, Tuning t)
        {
            var items = new List<Item>();
            foreach (int s in new[] {20, 30, 40, 50, 60, 66, 69, 72, 75})
                items.Add(new Item { t = s == 66 ? "ramp" : "dollar", s = s, x = 0.2 * side, air = s > 66 });
            return new Chunk { id = "transition-" + n, length = t.endlessTransitionLen, items = items.ToArray() };
        }

        private static Chunk Tube(int n, int side, double ls, double speed, Tuning t)
        {
            double w = Rules.halfWidth(t);
            var items = new List<Item>();
            for (double s = 30; s < 100; s += 3.5)
            {
                double ticks = Math.Floor((s - 30) * ls / speed * t.tickHz + 0.5);
                double x = Rules.loopX(0.2 * side * w, side, false, ticks, t) / w;
                items.Add(new Item { t = "dollar", s = s, x = Milli(x) / 1000.0 });
            }
            return new Chunk { id = "tube-" + n, length = 130, closeOut = new double[] {30, 100}, items = items.ToArray() };
        }

        public static Course Endless(LevelData[] levels, long seed, Tuning t, int campaign, double total)
        {
            if (levels.Length == 0 || !(total > 0) || double.IsInfinity(total)) throw new ArgumentException("Invalid Endless pool or length");
            campaign = Math.Max(1, Math.Min(campaign, levels.Length));
            double speed = t.endlessWaveSpeed * t.speedScale;
            var probe = new Seg { speed = speed };
            var course = new Course { id = "endless", endless = true, speedStep = t.endlessSpeedStep,
                capDist = t.speedStepDist * Math.Ceiling((t.speedCap - speed) / t.endlessSpeedStep) };
            var layout = new Layout(course, t);
            var rng = new Mulberry32(seed);
            double authored = 0, lastTube = -10000;
            int previous = -1, tubes = 0;
            double Scale(Chunk c)
            {
                double ratio = Math.Max(1, Rules.cruiseAt(course.length, probe, course, t) / ((c.waveSpeed ?? t.waveSpeed) * t.speedScale));
                return t.lengthScale * (1 + t.endlessStretch * (ratio - 1));
            }
            void Add(Chunk c, int b, bool mirror, int loops)
            {
                layout.Add(c, b, Scale(c), speed, mirror, loops);
                authored += c.length;
            }
            for (int n = 0; course.length < total; n++)
            {
                int m = n < t.endlessBonusFromBiome ? campaign : levels.Length;
                int b = (int)Math.Floor(rng.Next() * m);
                if (n == 0) b = 0;
                else if (b == previous) b = (b + 1) % m;
                previous = b;
                var pool = levels[b].chunks.Where(c => c.weight > 0).ToArray();
                if (pool.Length == 0) throw new FormatException("Empty chunk pool");
                double sum = pool.Sum(c => c.weight);
                int side = n % 2 == 0 ? 1 : -1;
                Add(Transition(n, side, t), b, false, 0);
                double end = authored + t.endlessBiomeLength;
                while (authored < end)
                {
                    double r = rng.Next() * sum;
                    int pick = 0;
                    for (int i = 0; i < pool.Length; i++)
                    {
                        r -= pool[i].weight;
                        if (r <= 0) { pick = i; break; }
                    }
                    var chunk = pool[pick];
                    if (chunk.HasTube && authored - lastTube < t.endlessTubeMinGap)
                    {
                        for (int j = 1; j < pool.Length; j++)
                        {
                            var other = pool[(pick + j) % pool.Length];
                            if (!other.HasTube) { chunk = other; break; }
                        }
                    }
                    else if (!chunk.HasTube && authored - lastTube > t.endlessTubeMaxGap)
                    {
                        chunk = Array.Find(pool, c => c.HasTube);
                        if (chunk == null)
                        {
                            double ls = Scale(new Chunk());
                            chunk = Tube(tubes++, side, ls, Rules.cruiseAt(course.length + 30 * ls, probe, course, t), t);
                        }
                    }
                    if (chunk.HasTube) lastTube = authored + chunk.closeOut[1];
                    Add(chunk, b, rng.Next() < 0.5, n >= t.endlessLoopFromBiome ? 1 : 0);
                }
            }
            return layout.Finish();
        }
    }
}
