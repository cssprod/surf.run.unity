using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using SurfRun.Data;
using SurfRun.Sim;
using Xunit;

namespace SurfRun.Tests
{
    public class DataTests
    {
        [Fact]
        public void TuningFileHasExactlyTheKnownKeys()
        {
            var unknown = new List<string>();
            var t = SimJson.LoadTuning(File.ReadAllText(Path.Combine(TestPaths.Handoff, "data", "tuning.json")), null, unknown);
            Assert.Empty(unknown);
            Assert.Equal(72, Tuning.Keys.Length);
            Assert.Equal(60.0, t.TickHz);
            Assert.Equal(14.0, t.ReviveGap);
            Assert.Equal(2.0, t.ReviveGraceSec);
            Assert.Equal(1.0, t.RevivesPerRun);
            Assert.Equal(99.0, t.TrickLevel);
            // every key in file order
            var keys = Regex.Matches(File.ReadAllText(Path.Combine(TestPaths.Handoff, "data", "tuning.json")), "\"(\\w+)\"\\s*:")
                .Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
            Assert.Equal(keys, Tuning.Keys);
        }

        [Fact]
        public void MissingTuningKeyIsAnErrorUnlessAFallbackIsGiven()
        {
            Assert.Throws<System.FormatException>(() => SimJson.LoadTuning("{\"tickHz\": 60}"));
            var t = SimJson.LoadTuning("{\"tickHz\": 30}", TestPaths.Set.Tuning);
            Assert.Equal(30.0, t.TickHz);
            Assert.Equal(TestPaths.Set.Tuning.LipAngleDeg, t.LipAngleDeg);
        }

        [Fact]
        public void BuiltInTricksEqualTheFile()
        {
            var f = TestPaths.Set.Tricks;
            var d = TrickData.Default;
            Assert.Equal(f.XpPerLevel, d.XpPerLevel);
            foreach (var pair in new[] { (f.Spin, d.Spin), (f.Flip, d.Flip) })
            {
                Assert.Equal(pair.Item1.Name, pair.Item2.Name);
                Assert.Equal(pair.Item1.Score, pair.Item2.Score);
                Assert.Equal(pair.Item1.Level, pair.Item2.Level);
            }
            Assert.Equal(f.Grabs.Length, d.Grabs.Length);
            for (int i = 0; i < f.Grabs.Length; i++)
            {
                Assert.Equal(f.Grabs[i].Name, d.Grabs[i].Name);
                Assert.Equal(f.Grabs[i].Mult, d.Grabs[i].Mult);
                Assert.Equal(f.Grabs[i].Level, d.Grabs[i].Level);
            }
            Assert.Null(d.GrabAt(0));
            Assert.Null(d.GrabAt(4));
        }

        [Fact]
        public void BoardsAndProgress()
        {
            var set = TestPaths.Set;
            Assert.Equal(new[] { "longboard", "shortboard", "fish" }, set.Boards.Select(b => b.Id).ToArray());
            Assert.Equal(0.0, set.Boards[0].Price);
            var fish = Boards.Apply(set.Tuning, set.Boards[2]);
            Assert.Equal(set.Tuning.FlatBonus + 1.5, fish.FlatBonus);
            var shortb = Boards.Apply(set.Tuning, set.Boards[1]);
            Assert.Equal(set.Tuning.TurnRateDeg * 1.25, shortb.TurnRateDeg);
            Assert.Equal(set.Tuning.LandToleranceDeg * 0.85, shortb.LandToleranceDeg);
            Assert.Equal(170.0, set.Tuning.TurnRateDeg); // Apply does not mutate its input

            // board replays carry the applied tuning
            var r = set.LoadReplay("board-shortboard.json");
            Assert.True(r.Tuning.SameAs(shortb));

            Assert.Equal(1, Progress.PlayerLevel(0));
            Assert.Equal(1, Progress.PlayerLevel(-50));
            Assert.Equal(1, Progress.PlayerLevel(1499));
            Assert.Equal(2, Progress.PlayerLevel(1500));
            Assert.Equal(3, Progress.PlayerLevel(6000));
            Assert.Equal(0.0, Progress.XpForLevel(1));
            Assert.Equal(1500.0, Progress.XpForLevel(2));
            Assert.Equal(6000.0, Progress.XpForLevel(3));
            for (int l = 1; l < 40; l++) Assert.Equal(l, Progress.PlayerLevel(Progress.XpForLevel(l)));
        }

        [Fact]
        public void CampaignAndLevels()
        {
            var set = TestPaths.Set;
            Assert.Equal(5, set.Campaign.Campaign.Count);
            Assert.Equal(new[] { "lava-tubes" }, set.Campaign.Bonus.ToArray());
            Assert.Equal(6, set.Campaign.EndlessPool.Count);
            Assert.True(set.Level("bioluminescent-night").Dark);
            Assert.False(set.Level("sunset-cove").Dark);
            // optional fields: absent weight / radius / waveSpeed stay null, air defaults to false
            var any = set.Levels.Values.SelectMany(l => l.Chunks).ToList();
            Assert.Contains(any, c => c.Radius.HasValue);
            Assert.Contains(any, c => !c.Radius.HasValue);
            Assert.Contains(any, c => c.Weight.HasValue);
            Assert.Contains(any, c => c.CloseOut != null);
            var items = any.SelectMany(c => c.Items).ToList();
            Assert.Contains(items, i => i.Air);
            Assert.Contains(items, i => i.Push.HasValue);
            Assert.Contains(items, i => i.Len.HasValue);
            Assert.DoesNotContain(items, i => i.Kind == ItemKind.Unknown);
        }

        [Fact]
        public void LevelDefaultsForOptionalFields()
        {
            var d = SimJson.LoadLevel("{\"id\":\"x\",\"name\":\"X\",\"sky\":\"#000\",\"water\":\"#111\",\"chunks\":[" +
                "{\"id\":\"a\",\"length\":50}," +
                "{\"id\":\"b\",\"length\":30,\"waveSpeed\":14,\"radius\":5,\"closeOut\":[10,20],\"items\":[{\"t\":\"gust\",\"s\":5,\"th\":0},{\"t\":\"dollar\",\"s\":5,\"th\":10,\"air\":true}]}]}");
            var t = TestPaths.Set.Tuning;
            var c = Course.Compile(d, t);
            Assert.Equal(80.0, c.Length);
            Assert.Equal(t.WaveSpeed, c.Segs[0].WaveSpeed);
            Assert.Equal(t.BarrelRadius, c.Segs[0].Radius);
            Assert.Equal(-1.0, c.Segs[0].Close0);
            Assert.Equal(-1.0, c.Segs[0].Close1);
            Assert.Equal(60.0, c.Segs[1].Close0);
            Assert.Equal(70.0, c.Segs[1].Close1);
            Assert.Equal(new[] { "gust", "dollar" }, c.Items.Select(i => i.T).ToArray()); // stable for equal s
            Assert.Null(c.Items[0].Push);
            Assert.True(c.Items[1].Air);
            Assert.Equal(55.0, c.Items[0].S);
        }

        [Fact]
        public void EveryNumberInTheHandoffParsesExactly()
        {
            // The loader's exact decimal conversion must agree with CoreCLR's
            // correctly rounded double.Parse on every number in the package.
            var rx = new Regex(@"-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?");
            int n = 0;
            foreach (var path in Directory.GetFiles(TestPaths.Handoff, "*.json", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(path);
                foreach (Match m in rx.Matches(text))
                {
                    // skip digits inside strings such as "#4f8fc0" or ids
                    int i = m.Index;
                    if (i > 0 && (char.IsLetterOrDigit(text[i - 1]) || text[i - 1] == '#' || text[i - 1] == '-' || text[i - 1] == '_')) continue;
                    double a = JsonNumbers.Parse(m.Value);
                    double b = double.Parse(m.Value, NumberStyles.Float, CultureInfo.InvariantCulture);
                    Assert.True(TestPaths.Hex(a) == TestPaths.Hex(b), m.Value + " in " + path);
                    n++;
                }
            }
            Assert.True(n > 10000, "only " + n + " numbers checked");
            // and through the JSON reader
            var tok = SimJson.ParseToken("[960.073698276808, 0.1, 1e-7, 5e-324, 1.7976931348623157e308, 3, 123456789012345678]");
            Assert.Equal(960.073698276808, JsonNumbers.ToDouble(tok[0]));
            Assert.Equal(0.1, JsonNumbers.ToDouble(tok[1]));
            Assert.Equal(1e-7, JsonNumbers.ToDouble(tok[2]));
            Assert.Equal(5e-324, JsonNumbers.ToDouble(tok[3]));
            Assert.Equal(1.7976931348623157e308, JsonNumbers.ToDouble(tok[4]));
            var small = SimJson.ParseToken("[1.2345678901234567e-25, 8.47842766036889956997e-32]");
            Assert.Equal(1.2345678901234567e-25, JsonNumbers.ToDouble(small[0]));
            Assert.Equal(8.47842766036889956997e-32, JsonNumbers.ToDouble(small[1]));
            Assert.Equal(5e-324, JsonNumbers.Parse("5e-324"));
            Assert.Equal(3.0, JsonNumbers.ToDouble(tok[5]));
            Assert.Equal(123456789012345678.0, JsonNumbers.ToDouble(tok[6]));
        }

        [Fact]
        public void NumbersParseAsJavaScriptJsonParse()
        {
            // Fixture from gen/fixtures.ts: number texts as JavaScript writes them
            // (dense near 1e-18..1e-10, where decimal cannot hold 17 digits) with the
            // bits node's JSON.parse reads. Both the string parser and the JSON reader
            // must give those bits.
            var rows = Newtonsoft.Json.Linq.JArray.Parse(File.ReadAllText(TestPaths.Fixture("json-numbers.json")));
            Assert.True(rows.Count > 5000);
            var texts = rows.Select(r => (string)r[0]).ToList();
            var want = rows.Select(r => (string)r[1]).ToList();
            var bad = new List<string>();
            for (int i = 0; i < texts.Count; i++)
            {
                string got = TestPaths.Hex(JsonNumbers.Parse(texts[i]));
                if (got != want[i]) bad.Add("Parse(" + texts[i] + ") = " + got + ", JSON.parse = " + want[i]);
            }
            var tok = SimJson.ParseToken("[" + string.Join(",", texts) + "]");
            Assert.Equal(texts.Count, tok.Count());
            for (int i = 0; i < texts.Count; i++)
            {
                string got = TestPaths.Hex(JsonNumbers.ToDouble(tok[i]));
                if (got != want[i]) bad.Add("ParseToken(" + texts[i] + ") = " + got + ", JSON.parse = " + want[i]);
            }
            // inside objects, with strings and comments that look like numbers
            var obj = SimJson.ParseToken("{\"a\": \"1.5e-3\", /* 2.5 */ \"9.226736038052481e-14\": [9.226736038052481e-14, -0.0, 7], // 3.5\n \"b\": 3.540837636003661E-14}");
            Assert.Equal("3d39f890621fb44e", TestPaths.Hex(JsonNumbers.ToDouble(obj["9.226736038052481e-14"][0])));
            Assert.Equal("8000000000000000", TestPaths.Hex(JsonNumbers.ToDouble(obj["9.226736038052481e-14"][1])));
            Assert.Equal(TestPaths.Hex(3.540837636003661E-14), TestPaths.Hex(JsonNumbers.ToDouble(obj["b"])));
            Assert.True(bad.Count == 0, bad.Count + " wrong; first: " + string.Join("; ", bad.Take(3)));
        }

        [Fact]
        public void FormatRoundTrips()
        {
            foreach (var x in new[] { 0.1, 1.0 / 3, 960.073698276808, 1e-7, 12.0, -0.0, 2.5e21, 0.04 })
            {
                var s = JsonNumbers.Format(x);
                Assert.True(ReplayParity.SameBits(x, double.Parse(s, CultureInfo.InvariantCulture)), s);
            }
            Assert.Equal("12", JsonNumbers.Format(12.0));
            Assert.Equal("0", JsonNumbers.Format(-0.0));
        }
    }
}
