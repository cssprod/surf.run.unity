using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using SurfRun.Sim;
using Xunit;

namespace SurfRun.Tests
{
    public class CourseTests
    {
        public static IEnumerable<object[]> LevelIds()
        {
            return JArray.Parse(File.ReadAllText(TestPaths.Fixture("courses.json"))).Select(c => new object[] { (string)c["id"] });
        }

        private static void SameDouble(string expectedHex, double got, string what)
        {
            Assert.True(expectedHex == TestPaths.Hex(got), what + ": expected 0x" + expectedHex + " got 0x" + TestPaths.Hex(got) + " (" + got.ToString("R") + ")");
        }

        [Theory]
        [MemberData(nameof(LevelIds))]
        public void CompiledCourseMatchesTypeScript(string id)
        {
            var fx = JArray.Parse(File.ReadAllText(TestPaths.Fixture("courses.json"))).Single(c => (string)c["id"] == id);
            var set = TestPaths.Set;
            var c = Course.Compile(set.Level(id), set.Tuning);
            Assert.Equal(id, c.Id);
            SameDouble((string)fx["length"], c.Length, "length");
            var segs = (JArray)fx["segs"];
            Assert.Equal(segs.Count, c.Segs.Length);
            for (int i = 0; i < segs.Count; i++)
            {
                var g = (JArray)segs[i];
                var s = c.Segs[i];
                Assert.Equal((string)g[0], s.Id);
                Assert.Equal((int)g[1], s.Biome);
                SameDouble((string)g[2], s.S0, "seg " + i + " s0");
                SameDouble((string)g[3], s.S1, "seg " + i + " s1");
                SameDouble((string)g[4], s.WaveSpeed, "seg " + i + " waveSpeed");
                SameDouble((string)g[5], s.Radius, "seg " + i + " radius");
                SameDouble((string)g[6], s.Close0, "seg " + i + " close0");
                SameDouble((string)g[7], s.Close1, "seg " + i + " close1");
            }
            var items = (JArray)fx["items"];
            Assert.Equal(items.Count, c.Items.Length);
            for (int i = 0; i < items.Count; i++)
            {
                var it = (JArray)items[i];
                Assert.True((string)it[0] == c.Items[i].T, "item " + i + ": expected " + it[0] + " got " + c.Items[i].T);
                SameDouble((string)it[1], c.Items[i].S, "item " + i + " s");
                SameDouble((string)it[2], c.Items[i].Th, "item " + i + " th");
            }
        }

        [Fact]
        public void EndlessSeeds1To20MatchTypeScript()
        {
            var fx = JArray.Parse(File.ReadAllText(TestPaths.Fixture("endless.json")));
            Assert.Equal(20, fx.Count);
            var set = TestPaths.Set;
            var pool = set.EndlessPool();
            foreach (var e in fx)
            {
                long seed = (long)e["seed"];
                var c = Course.BuildEndless(pool, seed, set.Tuning);
                string at = "seed " + seed + ": ";
                Assert.Equal("endless", c.Id);
                SameDouble((string)e["length"], c.Length, at + "length");
                Assert.True((int)e["itemCount"] == c.Items.Length, at + "item count " + e["itemCount"] + " vs " + c.Items.Length);
                double sum = 0;
                foreach (var it in c.Items) sum += it.S;
                SameDouble((string)e["itemSumS"], sum, at + "sum of item s");
                var segs = (JArray)e["segs"];
                Assert.True(segs.Count == c.Segs.Length, at + "segment count " + segs.Count + " vs " + c.Segs.Length);
                for (int i = 0; i < segs.Count; i++)
                {
                    var g = (JArray)segs[i];
                    Assert.True((string)g[0] == c.Segs[i].Id, at + "seg " + i + " id " + g[0] + " vs " + c.Segs[i].Id);
                    Assert.Equal((int)g[1], c.Segs[i].Biome);
                    SameDouble((string)g[2], c.Segs[i].S0, at + "seg " + i + " s0");
                    SameDouble((string)g[3], c.Segs[i].WaveSpeed, at + "seg " + i + " waveSpeed");
                }
                Assert.Equal(pool.Count, c.Biomes.Length);
            }
        }

        [Fact]
        public void Mulberry32MatchesTypeScript()
        {
            var fx = JObject.Parse(File.ReadAllText(TestPaths.Fixture("rng.json")));
            foreach (var p in fx.Properties())
            {
                var g = new Mulberry32(long.Parse(p.Name));
                foreach (var h in (JArray)p.Value) Assert.Equal((string)h, TestPaths.Hex(g.Next()));
            }
        }

        [Fact]
        public void MovingHazardAngles()
        {
            var t = TestPaths.Set.Tuning;
            var ice = new Item("ice", 100, 20);
            // drifts down at iceDriftDeg per second and re-enters at the lip
            Assert.Equal(20.0, Items.Theta(ice, 0, t));
            double a = Items.Theta(ice, 60, t);
            Assert.True(a >= 0 && a < t.LipAngleDeg);
            Assert.Equal(((20 - t.IceDriftDeg * 1.0) % t.LipAngleDeg + t.LipAngleDeg) % t.LipAngleDeg, a);
            var rock = new Item("rock", 10, 33);
            Assert.Equal(33.0, Items.Theta(rock, 1234, t));
            var jet = new Item("jetski", 50, 70);
            for (int tick = 0; tick < 600; tick += 7)
            {
                double th = Items.Theta(jet, tick, t);
                Assert.InRange(th, 0, t.LipAngleDeg - 5);
            }
        }
    }
}
