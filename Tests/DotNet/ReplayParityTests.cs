using System.Collections.Generic;
using System.Linq;
using SurfRun.Data;
using SurfRun.Sim;
using Xunit;

namespace SurfRun.Tests
{
    public class ReplayParityTests
    {
        public static IEnumerable<object[]> Files()
        {
            return TestPaths.Set.LoadReplayIndex().Select(e => new object[] { e.File });
        }

        [Fact]
        public void IndexListsEveryReplayFile()
        {
            var index = TestPaths.Set.LoadReplayIndex();
            Assert.Equal(31, index.Count);
            var files = System.IO.Directory.GetFiles(System.IO.Path.Combine(TestPaths.Handoff, "replays"), "*.json")
                .Select(System.IO.Path.GetFileName).Where(f => f != "index.json").OrderBy(f => f).ToList();
            Assert.Equal(files, index.Select(e => e.File).OrderBy(f => f).ToList());
        }

        [Theory]
        [MemberData(nameof(Files))]
        public void ReplayMatchesExactly(string file)
        {
            var set = TestPaths.Set;
            var entry = set.LoadReplayIndex().Single(e => e.File == file);
            var r = set.LoadReplay(file);

            // index.json and the replay file agree
            Assert.Equal(entry.Level, r.Level);
            Assert.Equal(entry.Seed, r.Seed);
            Assert.Equal(entry.Ticks, r.Expect.Ticks);
            Assert.True(ReplayParity.SameBits(entry.S, r.Expect.S));
            Assert.Equal(entry.Score, r.Expect.Score);
            Assert.Equal(entry.Coins, r.Expect.Coins);
            Assert.Equal(entry.Mode, r.Expect.Mode);
            Assert.Equal(entry.Cause, r.Expect.Cause);
            Assert.NotNull(r.Checkpoints);

            var report = ReplayParity.Check(r, set.BuildCourse(r), set.Tricks);
            Assert.True(report.Passed, file + ": " + report.Message);
            Assert.True(report.ExactS, file + ": final s not bit-identical: " + ReplayParity.D(report.End.S) + " vs " + ReplayParity.D(r.Expect.S));
            Assert.True(report.CheckpointsCompared > 0 || r.Expect.Ticks < 300);

            // The plain runner and the web's exact replayMatches agree with the checker.
            var end = Replays.RunReplay(r, set.BuildCourse(r), set.Tricks);
            Assert.True(Replays.ReplayMatches(r, end));
            Assert.True(Replays.ReplayPasses(r, end));
        }

        [Theory]
        [MemberData(nameof(Files))]
        public void RecorderReproducesTheFrames(string file)
        {
            // Re-record the decoded inputs: same run-length frames, same revives, same expect.
            var set = TestPaths.Set;
            var r = set.LoadReplay(file);
            var course = set.BuildCourse(r);
            var rec = new Recorder();
            var st = Sim.Sim.Create(course, r.Tuning);
            foreach (var inp in Replays.DecodeFrames(r.Frames))
            {
                if (st.Mode == Mode.Wiped && r.Revives != null && r.Revives.Contains(st.Tick))
                {
                    rec.Revive(st.Tick);
                    st = Sim.Sim.Revive(st, r.Tuning, course);
                }
                var q = SimInput.Quantize(inp);
                Assert.Equal(inp.Carve, q.Carve);
                rec.Push(q);
                st = Sim.Sim.Step(st, q, r.Tuning, course, set.Tricks);
            }
            var again = rec.Finish(course, r.Tuning, st, r.Seed);
            Assert.Equal(r.Frames, again.Frames);
            Assert.Equal(r.Revives, again.Revives);
            Assert.True(Replays.ReplayMatches(r, st));
            Assert.True(again.Tuning.SameAs(r.Tuning));

            // and the written JSON loads back to the same replay
            var back = SimJson.LoadReplay(SimJson.ReplayToJson(again));
            Assert.Equal(again.Frames, back.Frames);
            Assert.True(back.Tuning.SameAs(r.Tuning));
            Assert.True(ReplayParity.SameBits(back.Expect.S, r.Expect.S));
        }
    }
}
