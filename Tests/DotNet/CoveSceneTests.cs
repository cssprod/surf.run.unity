using System.IO;
using SurfRun.Game;
using SurfRun.Sim.V4;
using Xunit;

namespace SurfRun.Tests
{
    public class CoveSceneTests
    {
        [Fact]
        public void PlayableAssetIsPinnedAndEveryPropHasAStyle()
        {
            var folder = Path.Combine(TestPaths.Root, "Assets/SurfRun/View");
            var text = File.ReadAllText(Path.Combine(folder,"Resources/Cove/sunset-cove.json"));
            Assert.Equal(File.ReadAllText(Path.Combine(TestPaths.Root,"Docs/ReferenceV3/levels/sunset-cove.json")), text);
            var ride = new CampaignRide(text, new Tuning());
            string visuals = File.ReadAllText(Path.Combine(folder,"CoveVisuals.cs"));
            for (int i = 0; i < ride.ItemCount; i++)
            {
                var item = ride.ItemAt(i);
                if (item.t != "prompt") Assert.Contains("[\"" + item.t + "\"]", visuals);
                var surface = ride.Surface(item.s,ride.ItemAcross(i));
                Assert.True(double.IsFinite(surface.X) && double.IsFinite(surface.Y));
                Assert.InRange(ride.ItemAcross(i), -ride.HalfWidth, ride.HalfWidth);
            }
        }

        [Fact]
        public void ArmedSharkUsesSimulationLandingTarget()
        {
            var ride = new CampaignRide(File.ReadAllText(Path.Combine(TestPaths.Root,
                "Assets/SurfRun/View/Resources/Cove/sunset-cove.json")), new Tuning());
            int i = 0;
            while (i < ride.ItemCount && !ride.ItemAt(i).leap) i++;
            Assert.True(i < ride.ItemCount);
            ride.Run.State.leapItem = i;
            ride.Run.State.leapX1 = 2.25;
            Assert.Equal(2.25, ride.ItemAcross(i));
        }
    }
}
