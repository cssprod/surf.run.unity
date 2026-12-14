// Shared replay parity check used by the headless .NET tests and the Unity
// Edit Mode tests (sim-spec.md section 10; unity-android.md section 3): run a
// replay, compare every 300-tick checkpoint bit for bit, then the final
// result (ticks, coins, mode, cause, score exactly; s within 1e-6).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SurfRun.Sim;

namespace SurfRun.Data
{
    public sealed class ParityReport
    {
        public string Replay;

        /// <summary>The spec's pass rule held and every checkpoint matched bit for bit.</summary>
        public bool Passed;

        /// <summary>Final s is bit-identical too (stronger than the spec's 1e-6).</summary>
        public bool ExactS;

        public int CheckpointsCompared;

        /// <summary>First checkpoint that diverged ("tick 900: v expected ... got ..."), or null.</summary>
        public string FirstDivergence;

        /// <summary>Human-readable summary of every failure, empty when passed.</summary>
        public string Message = "";

        public SimState End;

        public override string ToString()
        {
            return (Replay ?? "replay") + ": " + (Passed ? "pass" : "FAIL " + Message);
        }
    }

    public static class ReplayParity
    {
        public static ParityReport Check(HandoffSet set, string file)
        {
            var r = set.LoadReplay(file);
            var report = Check(r, set.BuildCourse(r), set.Tricks);
            report.Replay = file;
            return report;
        }

        public static ParityReport Check(Replay r, Course course, TrickData tricks)
        {
            var report = new ParityReport { Replay = r.Name };
            var problems = new StringBuilder();

            long frameTicks = 0;
            foreach (var f in r.Frames) frameTicks += f.Count;
            if (frameTicks != r.Expect.Ticks)
                problems.AppendFormat(CultureInfo.InvariantCulture, "frame counts add up to {0}, expect.ticks is {1}; ", frameTicks, r.Expect.Ticks);

            var marks = new Dictionary<int, Checkpoint>();
            if (r.Checkpoints != null)
            {
                foreach (var c in r.Checkpoints) marks[c.Tick] = c;
            }
            var seen = new HashSet<int>();

            var st = Sim.Sim.Create(course, r.Tuning);
            foreach (var inp in Replays.DecodeFrames(r.Frames))
            {
                st = Sim.Sim.Step(Replays.ReplayRevive(r, st, course), inp, r.Tuning, course, tricks);
                Checkpoint m;
                if (marks.TryGetValue(st.Tick, out m))
                {
                    if (seen.Add(st.Tick)) report.CheckpointsCompared++;
                    if (report.FirstDivergence == null) report.FirstDivergence = CompareCheckpoint(m, st);
                }
            }
            report.End = st;
            if (report.CheckpointsCompared != marks.Count)
                problems.AppendFormat(CultureInfo.InvariantCulture, "reached {0} of {1} checkpoints; ", report.CheckpointsCompared, marks.Count);
            if (report.FirstDivergence != null) problems.Append("first divergence: ").Append(report.FirstDivergence).Append("; ");

            var e = r.Expect;
            if (st.Tick != e.Ticks) problems.AppendFormat(CultureInfo.InvariantCulture, "ticks expected {0} got {1}; ", e.Ticks, st.Tick);
            if (st.Coins != e.Coins) problems.Append("coins expected ").Append(D(e.Coins)).Append(" got ").Append(D(st.Coins)).Append("; ");
            if (st.Mode != e.Mode) problems.Append("mode expected ").Append(SimJson.ModeName(e.Mode)).Append(" got ").Append(SimJson.ModeName(st.Mode)).Append("; ");
            if (st.Cause != e.Cause) problems.Append("cause expected '").Append(SimJson.CauseName(e.Cause)).Append("' got '").Append(SimJson.CauseName(st.Cause)).Append("'; ");
            long score = Sim.Sim.Score(st);
            if (score != e.Score) problems.AppendFormat(CultureInfo.InvariantCulture, "score expected {0} got {1}; ", e.Score, score);
            if (!(Math.Abs(st.S - e.S) <= Replays.STolerance)) problems.Append("s expected ").Append(D(e.S)).Append(" got ").Append(D(st.S)).Append("; ");

            report.ExactS = SameBits(st.S, e.S);
            report.Message = problems.ToString().TrimEnd(' ', ';');
            report.Passed = report.Message.Length == 0;
            return report;
        }

        /// <summary>Bit-exact comparison, except that +0 and -0 are equal (JSON cannot write -0).</summary>
        public static bool SameBits(double a, double b)
        {
            if (a == 0 && b == 0) return true;
            return BitConverter.DoubleToInt64Bits(a) == BitConverter.DoubleToInt64Bits(b);
        }

        /// <summary>Null when the state matches the checkpoint, else "tick N: field expected X got Y".</summary>
        public static string CompareCheckpoint(Checkpoint m, SimState st)
        {
            string at = "tick " + m.Tick.ToString(CultureInfo.InvariantCulture) + ": ";
            if (st.Tick != m.Tick) return at + "tick got " + st.Tick.ToString(CultureInfo.InvariantCulture);
            if (!SameBits(st.S, m.S)) return at + Field("s", m.S, st.S);
            if (!SameBits(st.V, m.V)) return at + Field("v", m.V, st.V);
            if (!SameBits(st.Theta, m.Theta)) return at + Field("theta", m.Theta, st.Theta);
            if (!SameBits(st.Gap, m.Gap)) return at + Field("gap", m.Gap, st.Gap);
            if (!SameBits(st.Points, m.Points)) return at + Field("points", m.Points, st.Points);
            if (!SameBits(st.Coins, m.Coins)) return at + Field("coins", m.Coins, st.Coins);
            if (st.Mode != m.Mode) return at + "mode expected " + SimJson.ModeName(m.Mode) + " got " + SimJson.ModeName(st.Mode);
            return null;
        }

        private static string Field(string name, double expected, double got)
        {
            return name + " expected " + D(expected) + " got " + D(got);
        }

        /// <summary>A double with its IEEE bits, for divergence messages.</summary>
        public static string D(double x)
        {
            return x.ToString("R", CultureInfo.InvariantCulture) + " (0x" +
                   BitConverter.DoubleToInt64Bits(x).ToString("x16", CultureInfo.InvariantCulture) + ")";
        }
    }
}
