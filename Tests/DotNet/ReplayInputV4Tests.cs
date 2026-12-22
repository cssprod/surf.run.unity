using System;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using SurfRun.Sim.V4;
using SurfRun.Data;
using Xunit;

namespace SurfRun.Tests
{
    public class ReplayInputV4Tests
    {
        [Fact]
        public void EveryRecordingReencodesExactly()
        {
            string dir = Path.Combine(TestPaths.Root, "Docs", "ReferenceV3", "replays");
            var index = JArray.Parse(File.ReadAllText(Path.Combine(dir, "index.json")));
            Assert.Equal(36, index.Count);
            int ticks = 0;
            foreach (var row in index)
            {
                var doc = JObject.Parse(File.ReadAllText(Path.Combine(dir, (string)row["file"])));
                var encoded = new List<InputRun>();
                foreach (var run in ReplayInputJson.Read(doc))
                    for (int i = 0; i < run.Count; i++)
                    {
                        InputRun.Append(encoded, run.Value);
                        ticks++;
                    }
                var frames = (JArray)doc["frames"];
                Assert.Equal(frames.Count, encoded.Count);
                for (int i = 0; i < encoded.Count; i++)
                {
                    Assert.Equal((int)frames[i][0], encoded[i].Value.Steer20);
                    Assert.Equal((int)frames[i][1], encoded[i].Value.Flags);
                    Assert.Equal((int)frames[i][2], encoded[i].Count);
                }
            }
            Assert.Equal(106130, ticks);
        }

        [Fact]
        public void DirectionsAndEdgesFollowWebControls()
        {
            var a = InputRun.Decode(-20, 159, 2).Value;
            Assert.True(a.jump && a.crouch && a.grab && a.revive);
            Assert.Equal(1, a.spin);
            Assert.Equal(-1, a.flip);
            Assert.Equal(-1, a.steer);
            Assert.Equal(0, new Input(-0.025).steer);
            Assert.Equal(0.05, new Input(0.025).steer);
            Assert.Equal(0, new Input(double.PositiveInfinity).steer);
            Assert.Equal(0, new Input(double.NaN, spin: double.NaN).Flags);
            Assert.Equal(96, new Input(2, spin: -0.1, flip: 10).Flags);
            Assert.Equal(20, new Input(2).Steer20);
        }

        [Theory]
        [InlineData(3, "0,0,1")]
        [InlineData(4, "0,0")]
        [InlineData(4, "0,0,0")]
        [InlineData(4, "0,0,-1")]
        [InlineData(4, "0,0,2147483647")]
        [InlineData(4, "0,256,1")]
        [InlineData(4, "0,48,1")]
        [InlineData(4, "0,192,1")]
        [InlineData(4, "21,0,1")]
        [InlineData(4, "0.5,0,1")]
        [InlineData(4, "0,0,1", 2)]
        public void RejectMalformedStream(int version, string frame, int ticks = 1)
        {
            var doc = JObject.Parse("{version:" + version + ",frames:[[" + frame + "]],expect:{ticks:" + ticks + "}}");
            Assert.Throws<FormatException>(() => ReplayInputJson.Read(doc));
        }
    }
}
