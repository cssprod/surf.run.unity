using System;
using SurfRun.Sim.V4;
using Xunit;

namespace SurfRun.Tests
{
    public class RunV4Tests
    {
        private static LevelData Break(params Item[] items) => new LevelData
        {
            id = "test", format = 2,
            chunks = new[] { new Chunk { id = "start", length = 20, items = items } }
        };

        [Fact]
        public void WipeWaitIsFreeAndReviveConsumesOneTick()
        {
            var t = new Tuning { reviveMax = 1 };
            var ride = new Run(CourseBuilder.Compile(Break(new Item { t = "rock" }), t), t);
            Assert.True(ride.Advance(default));
            Assert.Equal("wiped", ride.State.mode);
            Assert.False(ride.Advance(new Input(1)));
            Assert.Equal(1, ride.State.tick);
            Assert.Empty(ride.State.hits);
            Assert.Equal(0, ride.State.ev);
            Assert.True(ride.Advance(new Input(0, revive: true)));
            Assert.Equal(2, ride.State.tick);
            Assert.Equal(2, ride.Frames.Count);
            Assert.Equal(EV.REVIVE, ride.State.ev);
            Assert.False(ride.Summary("level").hitless);
        }

        [Fact]
        public void FinishedRunIgnoresInputAndRetainsSummary()
        {
            var t = new Tuning();
            var ride = new Run(CourseBuilder.Compile(Break(new Item { t = "dollar" }), t), t);
            t.tickHz = 0;
            for (int i = 0; i < 300 && ride.Advance(default); i++) { }
            var result = ride.Summary("level");
            Assert.True(result.finished);
            Assert.Equal(1, result.coins);
            Assert.Equal(result.ticks / 60.0, result.seconds);
            Assert.False(ride.Advance(new Input(-1)));
            Assert.Equal(result.ticks, Assert.Single(ride.Frames).Count);
            Assert.Equal(result.score, ride.Summary("level").score);
        }

        [Fact]
        public void RejectDuplicatePearlsAndShortTubeApproaches()
        {
            var t = new Tuning();
            var pearl = new Item { t = "pearl", gem = 0 };
            Assert.Throws<FormatException>(() => CourseBuilder.Compile(Break(pearl, pearl), t));
            var level = Break();
            level.chunks[0].closeOut = new double[] { 1, 10 };
            Assert.Throws<FormatException>(() => CourseBuilder.Compile(level, t));
        }

        [Fact]
        public void ReversalChangesAccelerationOnTheFirstTick()
        {
            var t = new Tuning();
            var ride = new Run(CourseBuilder.Compile(Break(), t), t);
            for (int i = 0; i < 5; i++) ride.Advance(new Input(1));
            double vx = ride.State.vx;
            ride.Advance(new Input(-1));
            Assert.True(ride.State.vx < vx);
            for (int i = 0; i < 4; i++) ride.Advance(new Input(-1));
            Assert.True(ride.State.vx < 0);
        }
    }
}
