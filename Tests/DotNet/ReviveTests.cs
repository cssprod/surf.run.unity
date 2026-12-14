using System.Linq;
using SurfRun.Data;
using SurfRun.Sim;
using Xunit;

namespace SurfRun.Tests
{
    public class ReviveTests
    {
        [Fact]
        public void ReviveRockReplayPasses()
        {
            var set = TestPaths.Set;
            var r = set.LoadReplay("revive-rock.json");
            Assert.NotNull(r.Revives);
            Assert.Single(r.Revives);
            var report = ReplayParity.Check(r, set.BuildCourse(r), set.Tricks);
            Assert.True(report.Passed, report.Message);
            Assert.Equal(1, report.End.Revives);
        }

        [Fact]
        public void ReviveOnANonWipedStateReturnsItUnchanged()
        {
            var set = TestPaths.Set;
            var t = set.Tuning;
            var c = Course.Compile(set.Level("sunset-cove"), t);
            var st = Sim.Sim.Create(c, t);
            for (int i = 0; i < 100; i++) st = Sim.Sim.Step(st, new SimInput(0.5, false, 0, 0), t, c, set.Tricks);
            Assert.Equal(Mode.Ride, st.Mode);
            Assert.Same(st, Sim.Sim.Revive(st, t, c));

            // a finished state is not revived either
            var done = st.Clone();
            done.Mode = Mode.Done;
            Assert.Same(done, Sim.Sim.Revive(done, t, c));
        }

        [Fact]
        public void ReviveAfterTheRockFollowsTheSpec()
        {
            var set = TestPaths.Set;
            var r = set.LoadReplay("revive-rock.json");
            var c = set.BuildCourse(r);
            var t = r.Tuning;
            var st = Sim.Sim.Create(c, t);
            foreach (var inp in Replays.DecodeFrames(r.Frames))
            {
                if (st.Mode == Mode.Wiped) break;
                st = Sim.Sim.Step(st, inp, t, c, set.Tricks);
            }
            Assert.Equal(Mode.Wiped, st.Mode);
            // The replay's name and about text say "into the first reef rock", but with
            // no input the surfer is caught by the foam ball first (the same tick and
            // cause as sunset-cove-idle); the TypeScript sim agrees (the replay passes).
            Assert.Equal(WipeCause.Foam, st.Cause);
            Assert.Equal(r.Revives[0], st.Tick);

            var rv = Sim.Sim.Revive(st, t, c);
            Assert.NotSame(st, rv);
            Assert.Equal(Mode.Wiped, st.Mode); // the input state is not mutated
            Assert.Equal(st.Tick, rv.Tick);
            Assert.Equal(Mode.Ride, rv.Mode);
            Assert.Equal(WipeCause.None, rv.Cause);
            Assert.Equal(SimEvent.Revive, rv.Event);
            Assert.Empty(rv.Hits);
            Assert.Equal(c.Segs[st.Seg].WaveSpeed + t.StartLead, rv.V);
            Assert.Equal(0.0, rv.Theta);
            Assert.Equal(SimMath.JsMax(st.Gap, t.ReviveGap), rv.Gap);
            Assert.Equal(t.ReviveGraceSec, rv.GraceT);
            Assert.Equal(st.Revives + 1, rv.Revives);
            Assert.Equal(st.S, rv.S);
            Assert.Equal(st.Points, rv.Points);
            Assert.Equal(st.Coins, rv.Coins);
            Assert.Equal(st.NextItem, rv.NextItem);
            Assert.Equal(0, rv.Combo);
            Assert.Equal(0.0, rv.StunT);
            Assert.Equal(0.0, rv.GustEnd);

            // ReplayRevive applies it only at a listed tick
            Assert.Same(st, Replays.ReplayRevive(new Replay { Tuning = t, Revives = null }, st, c));
            Assert.NotSame(st, Replays.ReplayRevive(r, st, c));
        }

        [Fact]
        public void WipedOrDoneStatesDoNotAdvance()
        {
            var set = TestPaths.Set;
            var t = set.Tuning;
            var c = Course.Compile(set.Level("sunset-cove"), t);
            var st = Sim.Sim.Create(c, t);
            st.Mode = Mode.Wiped;
            st.Event = SimEvent.Wipe;
            st.Hits = new[] { 3 };
            var next = Sim.Sim.Step(st, SimInput.None, t, c);
            Assert.Equal(st.Tick, next.Tick);
            Assert.Equal(SimEvent.None, next.Event);
            Assert.Empty(next.Hits);
            Assert.Same(next, Sim.Sim.Step(next, SimInput.None, t, c));
        }
    }
}
