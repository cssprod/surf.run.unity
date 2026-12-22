using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using SurfRun.Sim.V4;

namespace SurfRun.Data
{
    // For trusted, pinned recordings only. Keep probe levels out of player builds.
    public static class ReplayParityV4
    {
        public static SimState Verify(string root, string file)
        {
            JObject Read(string path) => (JObject)SimJson.ParseToken(File.ReadAllText(Path.Combine(root, path)));
            LevelData Level(string id) => Read("levels/" + (id.StartsWith("probe-", StringComparison.Ordinal) ? "probes/" : "") + id + ".json").ToObject<LevelData>();
            var doc = Read("replays/" + file);
            var runs = ReplayInputJson.Read(doc);
            var t = doc["tuning"].ToObject<Tuning>();
            string id = (string)doc["level"];
            Course course;
            if (id == "endless")
            {
                var campaign = Read("levels/campaign.json");
                var pool = campaign["endlessPool"].Values<string>().Select(Level).ToArray();
                course = CourseBuilder.Endless(pool, (long)doc["seed"], t,
                    (int)campaign["endlessCampaign"], (double)doc["course"]["total"]);
            }
            else course = CourseBuilder.Compile(Level(id), t);
            if (course.hash != (string)doc["course"]["hash"])
                throw new InvalidDataException(file + " course hash " + course.hash + " expected " + doc["course"]["hash"]);

            var ride = new Run(course, t);
            var st = ride.State;
            var checks = (JArray)doc["checkpoints"];
            int seen = 0;
            void Number(JToken row, string name, double actual)
            {
                double expected = JsonNumbers.ToDouble(row[name]);
                if (BitConverter.DoubleToInt64Bits(actual) != BitConverter.DoubleToInt64Bits(expected))
                    throw new InvalidDataException($"{file} tick {st.tick} {name} expected {expected:R}, got {actual:R}");
            }
            void Text(JToken row, string name, string value)
            {
                if ((string)row[name] != value)
                    throw new InvalidDataException($"{file} tick {st.tick} {name} expected {row[name]}, got {value}");
            }
            foreach (var run in runs)
            {
                for (int i = 0; i < run.Count; i++)
                {
                    if (!ride.Advance(run.Value)) throw new InvalidDataException(file + " idle input after " + st.tick);
                    if (st.tick % 300 != 0) continue;
                    var cp = checks[seen++];
                    Number(cp, "tick", st.tick);
                    Number(cp, "s", st.s);
                    Number(cp, "v", st.v);
                    Number(cp, "x", st.x);
                    Number(cp, "vx", st.vx);
                    Number(cp, "h", st.h);
                    Number(cp, "points", st.points);
                    Number(cp, "coins", st.coins);
                    Text(cp, "mode", st.mode);
                }
            }
            if (seen != checks.Count) throw new InvalidDataException(file + " checkpoint count");
            var end = doc["expect"];
            Number(end, "ticks", st.tick);
            Number(end, "s", st.s);
            Number(end, "score", ride.Summary((string)doc["mode"], (long?)doc["seed"]).score);
            Number(end, "coins", st.coins);
            Number(end, "gems", st.gems);
            Text(end, "mode", st.mode);
            Text(end, "cause", st.cause);
            return st;
        }
    }
}
