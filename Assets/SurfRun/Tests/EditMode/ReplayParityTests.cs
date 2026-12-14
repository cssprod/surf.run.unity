// Unity Test Runner (Edit Mode) version of the replay parity test. A thin
// wrapper: the comparison itself is SurfRun.Data.ReplayParity, shared with the
// headless suite in Tests/DotNet (which also has the cos table, course,
// Endless and per-tick tests). Reads the handoff package from
// Assets/SurfRun/Handoff.
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SurfRun.Data;
using UnityEngine;

namespace SurfRun.Tests.EditMode
{
    public class ReplayParityTests
    {
        private static HandoffSet _set;

        private static string HandoffDir
        {
            get { return Path.Combine(Application.dataPath, "SurfRun", "Handoff"); }
        }

        private static HandoffSet Set
        {
            get { return _set ?? (_set = HandoffSet.FromDirectory(HandoffDir)); }
        }

        public static IEnumerable<TestCaseData> Replays()
        {
            foreach (var e in Set.LoadReplayIndex())
            {
                yield return new TestCaseData(e.File).SetName("Replay_" + Path.GetFileNameWithoutExtension(e.File).Replace('-', '_'));
            }
        }

        [Test]
        public void IndexListsEveryReplay()
        {
            var index = Set.LoadReplayIndex();
            var files = Directory.GetFiles(Path.Combine(HandoffDir, "replays"), "*.json");
            Assert.AreEqual(files.Length - 1, index.Count, "replays/index.json must list every replay file");
        }

        [TestCaseSource(nameof(Replays))]
        public void ReplayMatchesTheWebBuild(string file)
        {
            var report = ReplayParity.Check(Set, file);
            Assert.IsTrue(report.Passed, report.ToString());
            Assert.IsTrue(report.ExactS, file + ": final s is within tolerance but not bit-identical: " +
                                         ReplayParity.D(report.End.S));
        }

        [Test]
        public void CosMatchesV8Table()
        {
            // The table lives with the headless tests, outside Assets; skip if the
            // project was checked out without it.
            string path = Path.Combine(Application.dataPath, "..", "Tests", "DotNet", "Fixtures", "cos-table.json");
            if (!File.Exists(path)) Assert.Ignore("Tests/DotNet/Fixtures/cos-table.json not found");
            var table = Newtonsoft.Json.Linq.JArray.Parse(File.ReadAllText(path));
            int bad = 0;
            foreach (var row in table)
            {
                double x = System.BitConverter.Int64BitsToDouble(unchecked((long)System.Convert.ToUInt64((string)row[0], 16)));
                double expected = System.BitConverter.Int64BitsToDouble(unchecked((long)System.Convert.ToUInt64((string)row[1], 16)));
                double got = SurfRun.Sim.SimMath.Cos(x);
                bool ok = double.IsNaN(expected)
                    ? double.IsNaN(got)
                    : System.BitConverter.DoubleToInt64Bits(got) == System.BitConverter.DoubleToInt64Bits(expected);
                if (!ok) bad++;
            }
            Assert.AreEqual(0, bad, bad + " of " + table.Count + " cos values differ from V8");
        }
    }
}
