using System;
using SurfRun.Game;
using SurfRun.Sim.V4;
using Xunit;

namespace SurfRun.Tests
{
    public class RideFeedbackTests
    {
        [Fact]
        public void LandingSurvivesCatchUpAndCaptionExpires()
        {
            var state = new SimState { tick = 10, mode = "ride", ev = EV.LAND | EV.PICKUP,
                lastLabel = "Clean Backflip", lastTrick = 400, combo = 2 };
            var fx = new RideFeedback();
            fx.Step(state);
            Assert.Equal(RideCue.Clean,fx.Cue);
            Assert.True(fx.Pulse);
            Assert.Equal(1,fx.Spray);
            state.ev = 0;
            for (int i = 11; i <= 69; i++)
            {
                state.tick = i;
                fx.Step(state);
                Assert.Contains("Clean Backflip",fx.Caption);
                Assert.Contains("Combo 2",fx.Caption);
                Assert.False(fx.Pulse);
                Assert.Equal(RideCue.None,fx.Cue);
            }
            state.tick++;
            fx.Step(state);
            Assert.Empty(fx.Caption);
            Assert.True(fx.Impact < .001);
        }

        [Fact]
        public void WipeOverridesPickupAndLimitsVibration()
        {
            var fx = new RideFeedback();
            var st = new SimState { ev = EV.WIPE | EV.PICKUP, tick = 1, mode = "wiped" };
            fx.Step(st);
            Assert.Equal(RideCue.Wipe,fx.Cue);
            Assert.True(fx.Pulse);
            st.tick = 45;
            fx.Step(st);
            Assert.False(fx.Pulse);
            st.tick = 46;
            fx.Step(st);
            Assert.True(fx.Pulse);
        }

        [Fact]
        public void BankTransfersAndSprayStopsDuringAir()
        {
            var fx = new RideFeedback();
            var st = new SimState { mode = "ride", vx = 18, v = 100 };
            for (int i = 0; i < 30; i++) fx.Step(st);
            Assert.InRange(fx.Bank,.99,1);
            Assert.Equal(1,fx.Speed);
            st.vx = -18;
            for (int i = 0; i < 30; i++) fx.Step(st);
            Assert.InRange(fx.Bank,-1,-.99);
            st.mode = "air";
            st.grabTicks = 1;
            for (int i = 0; i < 20; i++) fx.Step(st);
            Assert.Equal(0,fx.Spray);
            Assert.True(fx.Tuck > .99);
        }

        [Fact]
        public void LoopCompletionConfirmsOpenBarrel()
        {
            var fx = new RideFeedback();
            fx.Step(new SimState { tick = 90, ev = EV.LOOP | EV.TUBE_OPEN, tubeOpen = true });
            Assert.Equal("Barrel open!",fx.Caption);
        }

        [Fact]
        public void EveryClipHasHeadroomAndSilentEndpoints()
        {
            foreach (RideCue cue in Enum.GetValues(typeof(RideCue)))
            {
                var samples = SurfSound.Render(cue);
                Assert.Equal(0f,samples[0]);
                Assert.Equal(0f,samples[samples.Length-1]);
                double energy = 0;
                foreach (float sample in samples)
                {
                    Assert.True(float.IsFinite(sample) && Math.Abs(sample) < 1);
                    energy += sample*sample;
                }
                Assert.True(energy/samples.Length > .0001);
            }
        }
    }
}
