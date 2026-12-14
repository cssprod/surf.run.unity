// Input recording (sim-spec.md section 10). Port of sim/src/replay.ts: a
// replay is the full recipe for a run (tuning, level id, every tick's input)
// plus the result the sim must reproduce.
using System;
using System.Collections.Generic;

namespace SurfRun.Sim
{
    /// <summary>[carve x100, spin, flags (bit 0 = stall, bits 1-2 = grab), tick count].</summary>
    public struct Frame
    {
        public int Carve100;
        public int Spin;
        public int Flags;
        public int Count;

        public Frame(int carve100, int spin, int flags, int count)
        {
            Carve100 = carve100;
            Spin = spin;
            Flags = flags;
            Count = count;
        }
    }

    /// <summary>State sampled after every 300th tick (golden replays only).</summary>
    public sealed class Checkpoint
    {
        public int Tick;
        public double S;
        public double V;
        public double Theta;
        public double Gap;
        public double Points;
        public double Coins;
        public Mode Mode;
    }

    public sealed class ReplayExpect
    {
        public int Ticks;
        public double S;
        public long Score;
        public double Coins;
        public Mode Mode;
        public WipeCause Cause;
    }

    public sealed class Replay
    {
        public int Version = 2;
        public string Level;

        /// <summary>Endless mode course seed; null for level replays.</summary>
        public long? Seed;

        /// <summary>The complete tuning the run used (board and player level applied).</summary>
        public Tuning Tuning;

        public List<Frame> Frames = new List<Frame>();

        /// <summary>Ticks at which the wiped-out run was continued, in order; null when none.</summary>
        public List<int> Revives;

        /// <summary>Golden replays only.</summary>
        public string Name;
        public string About;
        public List<Checkpoint> Checkpoints;

        public ReplayExpect Expect;

        public bool IsEndless
        {
            get { return Level == "endless"; }
        }
    }

    public sealed class Recorder
    {
        public readonly List<Frame> Frames = new List<Frame>();
        public readonly List<int> Revives = new List<int>();

        /// <summary>Note a continue at this tick (call it when Sim.Revive is applied).</summary>
        public void Revive(int tick)
        {
            Revives.Add(tick);
        }

        /// <summary>Record one tick of (already quantized) input.</summary>
        public void Push(SimInput i)
        {
            int c = (int)SimMath.JsRound(i.Carve * 100);
            int f = (i.Stall ? 1 : 0) | (i.Grab << 1);
            int n = Frames.Count;
            if (n > 0)
            {
                Frame last = Frames[n - 1];
                if (last.Carve100 == c && last.Spin == i.Spin && last.Flags == f)
                {
                    last.Count += 1;
                    Frames[n - 1] = last;
                    return;
                }
            }
            Frames.Add(new Frame(c, i.Spin, f, 1));
        }

        public Replay Finish(Course course, Tuning tuning, SimState end, long? seed = null)
        {
            return new Replay
            {
                Version = 2,
                Level = course.Id,
                Seed = seed,
                Tuning = tuning.Clone(),
                Frames = new List<Frame>(Frames),
                Revives = Revives.Count > 0 ? new List<int>(Revives) : null,
                Expect = new ReplayExpect
                {
                    Ticks = end.Tick, S = end.S, Score = Sim.Score(end), Coins = end.Coins, Mode = end.Mode, Cause = end.Cause,
                },
            };
        }
    }

    public static class Replays
    {
        /// <summary>Default tolerance on s for the spec's pass rule (sim-spec.md section 10).</summary>
        public const double STolerance = 1e-6;

        public static List<SimInput> DecodeFrames(IList<Frame> frames)
        {
            var output = new List<SimInput>();
            foreach (var fr in frames)
            {
                var inp = new SimInput(fr.Carve100 / 100.0, (fr.Flags & 1) != 0, fr.Spin, fr.Flags >> 1);
                for (int k = 0; k < fr.Count; k++) output.Add(inp);
            }
            return output;
        }

        /// <summary>Apply the replay's continue, if it has one at this state's tick. Call before every step.</summary>
        public static SimState ReplayRevive(Replay r, SimState st, Course course)
        {
            return st.Mode == Mode.Wiped && r.Revives != null && r.Revives.Contains(st.Tick)
                ? Sim.Revive(st, r.Tuning, course)
                : st;
        }

        public static SimState RunReplay(Replay r, Course course, TrickData tricks = null)
        {
            var tr = tricks ?? TrickData.Default;
            var st = Sim.Create(course, r.Tuning);
            foreach (var inp in DecodeFrames(r.Frames)) st = Sim.Step(ReplayRevive(r, st, course), inp, r.Tuning, course, tr);
            return st;
        }

        /// <summary>replayMatches as on the web: every field including s exactly equal.</summary>
        public static bool ReplayMatches(Replay r, SimState end)
        {
            var e = r.Expect;
            return end.Tick == e.Ticks && end.S == e.S && Sim.Score(end) == e.Score &&
                   end.Coins == e.Coins && end.Mode == e.Mode && end.Cause == e.Cause;
        }

        /// <summary>The spec's pass rule: ticks, coins, mode, cause, score exact; s within sTolerance.</summary>
        public static bool ReplayPasses(Replay r, SimState end, double sTolerance = STolerance)
        {
            var e = r.Expect;
            return end.Tick == e.Ticks && Math.Abs(end.S - e.S) <= sTolerance && Sim.Score(end) == e.Score &&
                   end.Coins == e.Coins && end.Mode == e.Mode && end.Cause == e.Cause;
        }
    }
}
