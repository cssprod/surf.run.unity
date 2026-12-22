using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using SurfRun.Game;
using SurfRun.Data;
using SurfRun.Sim.V4;
using Xunit;

namespace SurfRun.Tests
{
    public class RideClockTests
    {
        static string Read(string path) => File.ReadAllText(Path.Combine(TestPaths.Root, "Docs", "ReferenceV3", path + ".json"));

        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(120)]
        [InlineData(0)]
        public void CampaignAtDifferentFrameRates(int fps)
        {
            int ticks = 0, cleanLandings = 0, pickups = 0, wipes = 0;
            foreach (var row in JArray.Parse(Read("replays/index")))
            {
                string file = (string)row["file"];
                string id = (string)row["level"];
                if (id == "endless" || id.StartsWith("probe-")) continue;
                var doc = (JObject)SimJson.ParseToken(Read("replays/" + Path.GetFileNameWithoutExtension(file)));
                var t = doc["tuning"].ToObject<Tuning>();
                var course = CampaignJson.Compile(Read("levels/" + id), t);
                Assert.Equal((string)doc["course"]["hash"], course.hash);
                var samples = new List<Input>();
                foreach (var span in ReplayInputJson.Read(doc))
                    for (int i = 0; i < span.Count; i++) samples.Add(span.Value);
                var ride = new Run(course, t);
                var clock = new RideClock(ride, i => samples[i]);
                var feedback = new RideFeedback();
                clock.Stepped += feedback.Step;
                int calls = 0;
                clock.Stepped += s =>
                {
                    Assert.Equal(++calls, s.tick);
                    if (feedback.Cue == RideCue.Clean)
                    {
                        cleanLandings++;
                        Assert.Contains("Clean ", feedback.Caption);
                    }
                    if (feedback.Cue == RideCue.Pickup) pickups++;
                    if (feedback.Cue == RideCue.Wipe) wipes++;
                    if (s.mode == "air") Assert.Equal(0,feedback.Spray);
                    Assert.InRange(feedback.Bank,-1,1);
                    if (s.tick % 300 != 0) return;
                    var cp = doc["checkpoints"][s.tick / 300 - 1];
                    Assert.Equal((double)cp["x"], s.x);
                    Assert.Equal((double)cp["s"], s.s);
                };
                int[] intervals = { 4, 19, 8, 39, 11, 17 };
                for (int f = 0; f < samples.Count * 3 && calls < samples.Count; f++)
                    clock.Update(fps == 0 ? intervals[f % intervals.Length] / 1000.0 : 1.0 / fps);
                Assert.Equal(samples.Count, calls);
                Assert.Equal((double)row["score"], ride.Summary("level").score);
                Assert.Equal((double)row["s"], clock.Current.Distance);
                Assert.Equal((string)row["mode"], ride.State.mode);
                ticks += calls;
            }
            Assert.Equal(69492, ticks);
            Assert.True(cleanLandings > 0 && pickups > 0 && wipes > 0);
        }

        [Fact]
        public void PauseDropsPartialTimeAndHitchesAreBounded()
        {
            var t = new Tuning();
            var ride = new Run(CampaignJson.Compile(Read("levels/sunset-cove"), t), t);
            var clock = new RideClock(ride, _ => default);
            Assert.Equal(0, clock.Update(0.012));
            clock.SetPaused(true);
            Assert.Equal(0, clock.Update(30));
            clock.SetPaused(false);
            Assert.Equal(0, clock.Update(0.005));
            Assert.Equal(8, clock.Update(12));
            Assert.Equal(8, ride.State.tick);
            Assert.True(clock.Previous.Distance < clock.Current.Distance);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Update(double.NaN));
        }

        [Fact]
        public void IgnoreUiAndSecondFingerAndReverseImmediately()
        {
            var c = new CarveControls();
            Assert.False(c.Begin(1, 80, true));
            Assert.True(c.Begin(2, 80, false));
            Assert.False(c.Begin(3, 80, false));
            c.Move(2, 81, 320);
            Assert.Equal(0, c.Sample(0).steer);
            c.Move(2, 160, 320);
            c.Move(3, 0, 320);
            Assert.Equal(1, c.Sample(1).steer);
            c.Move(2, 145, 320);
            Assert.True(c.Sample(2).steer < 0);
            c.End(2);
            Assert.Equal(0, c.Sample(3).steer);
        }

        [Fact]
        public void SlowReversalAccumulatesPastTheDeadZone()
        {
            var c = new CarveControls();
            c.Begin(1, 15, false);
            c.Move(1, 95, 320);
            c.Move(1, 94, 320);
            Assert.Equal(1, c.Sample(0).steer);
            for (int x = 93; x >= 88; x--) c.Move(1, x, 320);
            Assert.True(c.Sample(1).steer < 0);
        }

        [Fact]
        public void TapSurvivesBetweenTicksExactlyOnce()
        {
            var c = new CarveControls();
            c.Buttons(true, false, 0, 0, false);
            c.Buttons(false, true, 0, 0, false);
            var first = c.Sample(0);
            Assert.True(first.jump);
            Assert.False(first.crouch);
            Assert.False(c.Sample(1).jump);
            c.QueueRevive();
            c.Reset();
            Assert.Equal(0, c.Sample(2).Flags);
        }

        [Fact]
        public void SunsetCovePauseClearsTouchAndRestartResetsRun()
        {
            var ride = new CampaignRide(Read("levels/sunset-cove"), new Tuning());
            ride.Controls.Begin(1, 0, false);
            ride.Controls.Move(1, 50, 320);
            ride.Clock.Update(0.025);
            ride.Position(out double s, out double x, out double h);
            Assert.InRange(s, 0.01, ride.Run.State.s);
            Assert.True(x > 0);
            Assert.Equal(0, h);
            Assert.Equal(0, ride.Surface(s, x).Y);
            ride.Controls.Buttons(true, false, 0, 0, false);
            ride.Pause(true);
            ride.Clock.Update(10);
            ride.Pause(false);
            ride.Clock.Update(1.0 / 60);
            Assert.Equal(2, ride.Run.State.tick);
            Assert.Equal(0, ride.Run.Frames[1].Value.Steer20);
            Assert.Equal(0, ride.Run.Frames[1].Value.Flags);
            ride.Restart();
            Assert.Equal(0, ride.Run.State.tick);
            Assert.Empty(ride.Run.Frames);
        }

        [Fact]
        public void SurfaceMirrorsAndClosesAtTubeSeam()
        {
            var t = new Tuning();
            double w = Rules.halfWidth(t);
            foreach (double k in new[] { 0.0, 0.2, 0.8, 1.0 })
            for (int i = 0; i <= 40; i++)
            {
                double x = w * i / 40;
                var a = new WaveSurface(x, 1.25, k, t);
                var b = new WaveSurface(-x, 1.25, k, t);
                Assert.Equal(-a.X, b.X, 10);
                Assert.Equal(a.Y, b.Y, 10);
                Assert.Equal(1, a.NormalX * a.NormalX + a.NormalY * a.NormalY, 10);
                var next = new WaveSurface(x + 1e-5, 1.25, k, t);
                Assert.InRange(Math.Abs((next.X-a.X)*a.NormalX + (next.Y-a.Y)*a.NormalY), 0, 1e-9);
            }
            var seam = new WaveSurface(w, 1, 1, t);
            Assert.Equal(0, seam.X, 10);
            Assert.Equal(2 * Rules.tubeRadius(t), seam.Y, 10);
        }
    }
}
