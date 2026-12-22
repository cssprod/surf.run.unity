using SurfRun.Data;
using SurfRun.Sim.V4;

namespace SurfRun.Game
{
    // The scene supplies level text and a resolved board/loadout. No file I/O during play.
    public sealed class CampaignRide
    {
        private readonly Course course;
        private readonly Tuning tuning;
        public int ItemCount => course.items.Length;
        public CItem ItemAt(int index) => course.items[index];
        public double HalfWidth => Rules.halfWidth(tuning);
        public double ItemAcross(int index) => Run.State.leapItem == index ? Run.State.leapX1 : Rules.itemX(course.items[index], Run.State.tick, tuning);
        public CarveControls Controls { get; } = new CarveControls();
        public RideClock Clock { get; private set; }
        public Run Run { get; private set; }

        public CampaignRide(string levelJson, Tuning loadout, double par = 0)
        {
            tuning = loadout.Copy();
            course = CampaignJson.Compile(levelJson, tuning, par);
            Restart();
        }

        public void Restart()
        {
            Controls.Reset();
            Run = new Run(course, tuning);
            Clock = new RideClock(Run, Controls.Sample);
        }

        public void Pause(bool value)
        {
            if (Clock.Paused == value) return;
            Controls.Reset();
            Clock.SetPaused(value);
        }

        public WaveSurface Surface(double distance, double across) =>
            WaveSurface.Sample(course, tuning, distance, across);

        // Interpolate through the shared seam in a closed barrel, never across its floor.
        public void Position(out double distance, out double across, out double height)
        {
            var a = Clock.Previous;
            var b = Clock.Current;
            double blend = Clock.Alpha;
            distance = a.Distance + blend * (b.Distance - a.Distance);
            height = a.Height + blend * (b.Height - a.Height);
            double dx = b.Across - a.Across;
            double w = Rules.halfWidth(tuning);
            if (Run.State.inTube && System.Math.Abs(dx) > w) dx -= System.Math.Sign(dx) * 2 * w;
            across = Rules.wrapX(a.Across + dx * blend, w);
            if (!Run.State.inTube) across = a.Across + dx * blend;
        }
    }
}
