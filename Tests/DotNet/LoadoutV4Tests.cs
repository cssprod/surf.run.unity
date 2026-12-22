using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using SurfRun.Data;
using SurfRun.Sim.V4;
using Xunit;

namespace SurfRun.Tests
{
    public class LoadoutV4Tests
    {
        private static JToken Read(string path) => SimJson.ParseToken(File.ReadAllText(
            Path.Combine(TestPaths.Root, "Docs", "ReferenceV3", path + ".json")));

        private static Board BoardById(string id) =>
            Read("data/boards").ToObject<Board[]>().Single(b => b.id == id);

        private static void Match(Tuning actual, JToken expected)
        {
            var fields = typeof(Tuning).GetFields();
            Assert.Equal(fields.Length, expected.Count());
            foreach (var field in fields)
                Assert.Equal(JsonNumbers.ToDouble(expected[field.Name]), (double)field.GetValue(actual));
        }

        [Theory]
        [InlineData("longboard", "sunset-cove-clean")]
        [InlineData("shortboard", "board-shortboard")]
        [InlineData("trickster", "board-trickster")]
        [InlineData("fish", "board-fish")]
        [InlineData("longboard", "probe-head-start")]
        public void RebuildRecordedTuning(string id, string replay)
        {
            var source = new Tuning();
            var board = BoardById(id);
            var result = replay == "sunset-cove-clean" ? Loadout.Stock(source, board) :
                replay == "probe-head-start" ? Loadout.Apply(source, board,
                    new Dictionary<string, int> { ["up.headstart"] = 1 }, 1, 1) :
                Loadout.Apply(source, board, null, 3, 1);
            Match(result, Read("replays/" + replay)["tuning"]);
            Match(source, Read("data/tuning"));
        }

        [Fact]
        public void EveryUpgradeTierAndCapMatchesReference()
        {
            foreach (var up in Read("data/upgrades"))
            foreach (var key in ((JObject)up["keys"]).Properties())
            for (int level = 1; level <= key.Value.Count() + 1; level++)
            {
                var choice = new Dictionary<string, int> { [(string)up["id"]] = level };
                var t = Loadout.Apply(new Tuning(), BoardById("longboard"), choice, 1, 1);
                var value = key.Value[System.Math.Min(level, key.Value.Count()) - 1];
                Assert.Equal(JsonNumbers.ToDouble(value), (double)typeof(Tuning).GetField(key.Name).GetValue(t));
            }
        }

        [Fact]
        public void XpThresholdsAreInclusive()
        {
            Assert.Equal(1, Loadout.PlayerLevel(-1));
            Assert.Equal(Loadout.XpPerLevel, (int)Read("data/tricks")["xpPerLevel"]);
            for (int i = 2; i <= 50; i++)
            {
                Assert.Equal(i, Loadout.PlayerLevel(Loadout.XpForLevel(i)));
                Assert.Equal(i - 1, Loadout.PlayerLevel(Loadout.XpForLevel(i) - 1));
            }
        }
    }
}
