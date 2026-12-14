using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SurfRun.Data;
using SurfRun.Sim;
using Xunit;

namespace SurfRun.Tests
{
    /// <summary>
    /// Debug tool, not a check: with SURF_DUMP_REPLAY=&lt;file in Handoff/replays&gt; (and
    /// optionally SURF_DUMP_OUT=&lt;path&gt;) writes one line per tick in the same format
    /// as gen/dump-ticks.ts, so the two sims can be diffed. Does nothing otherwise.
    /// </summary>
    public class TickDump
    {
        private static string Hex(double x)
        {
            if (x == 0) x = 0;
            return TestPaths.Hex(x);
        }

        public static string Line(SimState st)
        {
            return string.Join(" ", new object[]
            {
                st.Tick, SimJson.ModeName(st.Mode), st.Cause == WipeCause.None ? "-" : SimJson.CauseName(st.Cause),
                st.Event == SimEvent.None ? "-" : SimJson.EventName(st.Event), st.Seg, st.NextItem,
                st.Hits.Length == 0 ? "-" : string.Join(",", st.Hits),
                Hex(st.S), Hex(st.V), Hex(st.Theta), Hex(st.Gap), Hex(st.AirH), Hex(st.AirVy), Hex(st.Spin), Hex(st.Flip),
                st.Grab, st.GrabTicks, Hex(st.Points), Hex(st.Coins), st.Combo, Hex(st.ComboT), st.BestCombo, Hex(st.LastTrick),
                Hex(st.StunT), Hex(st.FoilT), Hex(st.MagnetT), Hex(st.NitroT), Hex(st.GustPush), Hex(st.GustEnd), Hex(st.LandTheta),
                Hex(st.GraceT), st.Revives, JsonString(st.LastLabel),
            });
        }

        /// <summary>JSON.stringify of a plain label (letters, digits, spaces, '+').</summary>
        private static string JsonString(string s)
        {
            return Newtonsoft.Json.JsonConvert.ToString(s ?? "");
        }

        public static List<string> Dump(Replay r, Course course, TrickData tricks)
        {
            var lines = new List<string>();
            var st = Sim.Sim.Create(course, r.Tuning);
            lines.Add(Line(st));
            foreach (var inp in Replays.DecodeFrames(r.Frames))
            {
                st = Sim.Sim.Step(Replays.ReplayRevive(r, st, course), inp, r.Tuning, course, tricks);
                lines.Add(Line(st));
            }
            return lines;
        }

        [Fact]
        public void TickDumpWhenRequested()
        {
            string file = Environment.GetEnvironmentVariable("SURF_DUMP_REPLAY");
            if (string.IsNullOrEmpty(file)) return;
            var set = TestPaths.Set;
            var r = set.LoadReplay(file);
            var lines = Dump(r, set.BuildCourse(r), set.Tricks);
            string outPath = Environment.GetEnvironmentVariable("SURF_DUMP_OUT");
            if (string.IsNullOrEmpty(outPath)) outPath = Path.Combine(Path.GetTempPath(), "surfrun-cs-" + file + ".txt");
            File.WriteAllText(outPath, string.Join("\n", lines) + "\n");
        }

        public static IEnumerable<object[]> Files()
        {
            return TestPaths.Set.LoadReplayIndex().Select(e => new object[] { e.File });
        }

        /// <summary>
        /// Every field of the state on every tick (not only the 300-tick checkpoints)
        /// equals the TypeScript sim: SHA-256 of the full dump vs Fixtures/tick-hashes.json.
        /// </summary>
        [Theory]
        [MemberData(nameof(Files))]
        public void EveryTickMatchesTypeScript(string file)
        {
            var fx = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(TestPaths.Fixture("tick-hashes.json")));
            var set = TestPaths.Set;
            var r = set.LoadReplay(file);
            var lines = Dump(r, set.BuildCourse(r), set.Tricks);
            Assert.Equal((int)fx[file]["ticks"], lines.Count - 1);
            var text = string.Join("\n", lines) + "\n";
            string hash;
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                hash = string.Concat(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text)).Select(b => b.ToString("x2")));
            }
            Assert.True((string)fx[file]["sha256"] == hash,
                file + ": per-tick state differs from the TypeScript sim; diff the dumps (see gen/dump-ticks.ts)");
        }
    }
}
