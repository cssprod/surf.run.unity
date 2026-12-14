// Level data and the compiled course (sim-spec.md section 3, section 9).
// Port of the level types, addChunk, compileLevel and buildEndless in
// sim/src/index.ts of the web build.
using System;
using System.Collections.Generic;
using System.Linq;

namespace SurfRun.Sim
{
    /// <summary>Item types with a rule (plus Prompt, which has none). Unknown types touch nothing.</summary>
    public enum ItemKind
    {
        Unknown,
        Dollar, Pearl, Wax,
        Rock, Coral, Kelp, Jelly,
        Ice, Jetski, Surfer,
        Foil, Magnet, Nitro,
        Gust, Berg, Bolt, Vent,
        Prompt,
    }

    public static class ItemKinds
    {
        /// <summary>Maps the lowercase level-file name to the kind.</summary>
        public static ItemKind Parse(string t)
        {
            switch (t)
            {
                case "dollar": return ItemKind.Dollar;
                case "pearl": return ItemKind.Pearl;
                case "wax": return ItemKind.Wax;
                case "rock": return ItemKind.Rock;
                case "coral": return ItemKind.Coral;
                case "kelp": return ItemKind.Kelp;
                case "jelly": return ItemKind.Jelly;
                case "ice": return ItemKind.Ice;
                case "jetski": return ItemKind.Jetski;
                case "surfer": return ItemKind.Surfer;
                case "foil": return ItemKind.Foil;
                case "magnet": return ItemKind.Magnet;
                case "nitro": return ItemKind.Nitro;
                case "gust": return ItemKind.Gust;
                case "berg": return ItemKind.Berg;
                case "bolt": return ItemKind.Bolt;
                case "vent": return ItemKind.Vent;
                case "prompt": return ItemKind.Prompt;
                default: return ItemKind.Unknown;
            }
        }
    }

    public sealed class Item
    {
        private string _t = "";

        /// <summary>Type name as in the level file ("dollar", "rock", ...).</summary>
        public string T
        {
            get { return _t; }
            set { _t = value ?? ""; Kind = ItemKinds.Parse(_t); }
        }

        /// <summary>Parsed from T.</summary>
        public ItemKind Kind { get; private set; }

        /// <summary>Metres from the start of the chunk (absolute once compiled).</summary>
        public double S;

        /// <summary>Degrees around the barrel.</summary>
        public double Th;

        /// <summary>Only reachable in the air.</summary>
        public bool Air;

        public string Text;

        /// <summary>gust, berg: degrees per second, positive = up the wall; null = tuning default.</summary>
        public double? Push;

        /// <summary>gust, berg: metres the push lasts; null = tuning default.</summary>
        public double? Len;

        public Item() { }

        public Item(string t, double s, double th)
        {
            T = t;
            S = s;
            Th = th;
        }

        public Item Clone()
        {
            return (Item)MemberwiseClone();
        }
    }

    public sealed class Chunk
    {
        public string Id = "";
        public double Length;
        public double? WaveSpeed;
        public double? Radius;

        /// <summary>[from, to] metres inside the chunk where the wave closes out; null when absent.</summary>
        public double[] CloseOut;

        /// <summary>Endless pick weight (null = 1; 0 = never).</summary>
        public double? Weight;

        public List<Item> Items = new List<Item>();

        public Chunk Clone()
        {
            var c = (Chunk)MemberwiseClone();
            c.Items = new List<Item>(Items);
            return c;
        }
    }

    public sealed class LevelData
    {
        public string Id = "";
        public string Name = "";
        public string Sky = "";
        public string Water = "";

        /// <summary>View only: short sight distance.</summary>
        public bool Dark;

        public List<Chunk> Chunks = new List<Chunk>();
    }

    public sealed class Biome
    {
        public string Name;
        public string Sky;
        public string Water;
        public bool Dark;

        public static Biome Of(LevelData d)
        {
            return new Biome { Name = d.Name, Sky = d.Sky, Water = d.Water, Dark = d.Dark };
        }
    }

    public sealed class Seg
    {
        public string Id;
        public int Biome;
        public double S0;
        public double S1;
        public double WaveSpeed;
        public double Radius;
        public double Close0;
        public double Close1;
    }

    /// <summary>A level flattened for the sim: absolute positions, items sorted by s.</summary>
    public sealed class Course
    {
        public string Id;
        public double Length;
        public Seg[] Segs;
        public Item[] Items;
        public Biome[] Biomes;

        private static double AddChunk(Chunk c, int biome, double s, double speedAdd, List<Seg> segs, List<Item> items, Tuning t)
        {
            double[] co = c.CloseOut != null && c.CloseOut.Length == 2 ? c.CloseOut : null;
            segs.Add(new Seg
            {
                Id = c.Id,
                Biome = biome,
                S0 = s,
                S1 = s + c.Length,
                WaveSpeed = (c.WaveSpeed ?? t.WaveSpeed) + speedAdd,
                Radius = c.Radius ?? t.BarrelRadius,
                Close0 = co != null ? s + co[0] : -1,
                Close1 = co != null ? s + co[1] : -1,
            });
            if (c.Items != null)
            {
                foreach (var it in c.Items)
                {
                    var copy = it.Clone();
                    copy.S = s + it.S;
                    items.Add(copy);
                }
            }
            return s + c.Length;
        }

        /// <summary>Stable sort by s (ties keep their order), as JavaScript's Array.prototype.sort.</summary>
        private static Item[] SortByS(List<Item> items)
        {
            return items.OrderBy(i => i.S).ToArray();
        }

        /// <summary>compileLevel: one segment per chunk, absolute item positions, items sorted by s.</summary>
        public static Course Compile(LevelData d, Tuning t)
        {
            var segs = new List<Seg>();
            var items = new List<Item>();
            double s = 0;
            foreach (var c in d.Chunks) s = AddChunk(c, 0, s, 0, segs, items, t);
            return new Course
            {
                Id = d.Id,
                Length = s,
                Segs = segs.ToArray(),
                Items = SortByS(items),
                Biomes = new[] { Biome.Of(d) },
            };
        }

        /// <summary>Default course length of an Endless run, metres (buildEndless's `total`).</summary>
        public const double EndlessTotal = 30000;

        /// <summary>
        /// buildEndless: chunks drawn at random (by weight) from one biome's pool,
        /// switching biome every endlessBiomeLength metres through a short
        /// transition chunk; the wave speeds up with every biome. Same seed, same course.
        /// </summary>
        public static Course BuildEndless(IList<LevelData> levels, long seed, Tuning t, double total = EndlessTotal)
        {
            var rand = new Mulberry32(seed);
            var segs = new List<Seg>();
            var items = new List<Item>();
            double s = 0;
            int prev = -1;
            for (int n = 0; s < total; n++)
            {
                int b = (int)Math.Floor(rand.Next() * levels.Count);
                if (b == prev) b = (b + 1) % levels.Count;
                prev = b;
                var pool = new List<Chunk>();
                foreach (var c in levels[b].Chunks)
                {
                    if ((c.Weight ?? 1) > 0) pool.Add(c);
                }
                double sum = 0;
                foreach (var c in pool) sum = sum + (c.Weight ?? 1);
                double speedAdd = n * t.EndlessSpeedRamp;
                double baseSpeed = pool.Count > 0 ? (pool[0].WaveSpeed ?? t.WaveSpeed) : t.WaveSpeed;
                var transition = new Chunk { Id = "transition-" + n, Length = 80, WaveSpeed = baseSpeed };
                foreach (var x in new double[] { 20, 30, 40, 50, 60 }) transition.Items.Add(new Item("dollar", x, 40));
                s = AddChunk(transition, b, s, speedAdd, segs, items, t);
                double end = s + t.EndlessBiomeLength;
                while (s < end && pool.Count > 0)
                {
                    double r = rand.Next() * sum;
                    Chunk pick = pool[0];
                    foreach (var p in pool)
                    {
                        r -= p.Weight ?? 1;
                        if (r <= 0)
                        {
                            pick = p;
                            break;
                        }
                    }
                    var copy = pick.Clone();
                    copy.Items = pick.Items == null ? new List<Item>() : pick.Items.Where(it => it.T != "prompt").ToList();
                    s = AddChunk(copy, b, s, speedAdd, segs, items, t);
                }
            }
            var biomes = new Biome[levels.Count];
            for (int i = 0; i < levels.Count; i++) biomes[i] = Biome.Of(levels[i]);
            return new Course
            {
                Id = "endless",
                Length = s,
                Segs = segs.ToArray(),
                Items = SortByS(items),
                Biomes = biomes,
            };
        }
    }

    /// <summary>Moving hazards (sim-spec.md section 6).</summary>
    public static class Items
    {
        /// <summary>itemTheta: where a moving hazard is on the wall at a given tick (degrees).</summary>
        public static double Theta(Item it, int tick, Tuning t)
        {
            double time = tick / t.TickHz;
            double lip = t.LipAngleDeg;
            if (it.Kind == ItemKind.Ice) return (((it.Th - t.IceDriftDeg * time) % lip) + lip) % lip;
            if (it.Kind == ItemKind.Jetski || it.Kind == ItemKind.Surfer)
            {
                bool jet = it.Kind == ItemKind.Jetski;
                double ph = time / (jet ? t.JetskiPeriod : t.SurferPeriod) + it.S * 0.013;
                double tri = 4 * Math.Abs(ph - Math.Floor(ph + 0.5)) - 1;
                return SimMath.Clamp(it.Th + (jet ? t.JetskiAmpDeg : t.SurferAmpDeg) * tri, 0, lip - 5);
            }
            return it.Th;
        }
    }

    /// <summary>mulberry32, the only source of randomness in the sim. Emulates JavaScript's uint32 maths exactly.</summary>
    public sealed class Mulberry32
    {
        private uint _a;

        public Mulberry32(uint seed)
        {
            _a = seed;
        }

        /// <summary>JavaScript `seed &gt;&gt;&gt; 0` for an integer seed (negative seeds wrap).</summary>
        public Mulberry32(long seed)
        {
            _a = unchecked((uint)seed);
        }

        public double Next()
        {
            unchecked
            {
                _a = _a + 0x6D2B79F5u;
                uint x = _a;
                x = (x ^ (x >> 15)) * (x | 1u);   // Math.imul
                x ^= x + (x ^ (x >> 7)) * (x | 61u);
                return (x ^ (x >> 14)) / 4294967296.0;
            }
        }
    }
}
