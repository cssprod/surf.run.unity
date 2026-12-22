using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using SurfRun.Data;
using SurfRun.Game;
using SurfRun.Sim.V4;
using Xunit;
using Xunit.Abstractions;

namespace SurfRun.Tests
{
    public class CampaignRouteTests
    {
        readonly ITestOutputHelper log;
        public CampaignRouteTests(ITestOutputHelper log) { this.log = log; }

        [Fact]
        public void AllBreaksMatchAndRecordedRoutesFinish()
        {
            var route = new CampaignRoute();
            string root = Path.Combine(TestPaths.Root,"Docs/ReferenceV3");
            string view = Path.Combine(TestPaths.Root,"Assets/SurfRun/View");
            string styles = File.ReadAllText(Path.Combine(view,"CoveVisuals.cs"));
            var ids = JObject.Parse(File.ReadAllText(Path.Combine(root,"levels/campaign.json")));
            var par = JObject.Parse(File.ReadAllText(Path.Combine(root,"levels/par.json")));
            foreach (var token in ids["campaign"].Concat(ids["bonus"]))
            {
                var stage = route.Current;
                Assert.Equal((string)token,stage.Id);
                Assert.Equal((int)par[stage.Id],stage.Par);
                Assert.Equal(stage.Id == "lava-tubes",route.Bonus);
                string file = stage.Id + ".json";
                string level = File.ReadAllText(Path.Combine(view,"Resources/Cove",file));
                Assert.Equal(File.ReadAllText(Path.Combine(root,"levels",file)),level);
                var data = JObject.Parse(level);
                Assert.Equal((string)data["sky"],stage.Sky);
                Assert.Equal((string)data["water"],stage.Water);
                foreach (string run in new[] {"clean","tricks"})
                {
                    var doc = (JObject)SimJson.ParseToken(File.ReadAllText(Path.Combine(root,"replays",stage.Id+"-"+run+".json")));
                    var ride = new CampaignRide(level,doc["tuning"].ToObject<Tuning>(),stage.Par);
                    for (int i=0; i<ride.ItemCount; i++)
                    {
                        string id = ride.ItemAt(i).t;
                        if (id != "prompt") Assert.Contains("[\"" + id + "\"]",styles);
                    }
                    int last = -100, contacts = 0;
                    foreach (var span in ReplayInputJson.Read(doc))
                    for (int j=0; j<span.Count; j++)
                    {
                        ride.Run.Advance(span.Value);
                        var st = ride.Run.State;
                        if ((st.ev & EV.PICKUP) != 0) last = st.tick;
                        if ((st.ev & (EV.STUMBLE|EV.SHIELD|EV.WIPE)) != 0 && st.tick-last <= 30)
                        {
                            contacts++;
                            log.WriteLine($"{stage.Id} {run} contact tick {st.tick}, pickup {last}");
                        }
                    }
                    Assert.Equal("done",ride.Run.State.mode);
                    Assert.Equal((double)doc["expect"]["score"],ride.Run.Summary("level").score);
                    log.WriteLine($"{stage.Id} {run}: {contacts} flagged contacts");
                    Assert.Equal(0,contacts);
                }
                route.Resolve("wiped");
                Assert.Equal(stage.Id,route.Current.Id);
                route.Resolve("done");
            }
            Assert.Equal(0,route.Index);
        }
    }
}
