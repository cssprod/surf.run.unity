using System;
using SurfRun.Sim.V4;

namespace SurfRun.Game
{
    public readonly struct RidePose
    {
        public readonly double Distance, Across, Height, Spin, Flip;
        public RidePose(SimState state)
        {
            Distance = state.s;
            Across = state.x;
            Height = state.h;
            Spin = state.spin;
            Flip = state.flip;
        }
    }

    // The caller supplies unscaled frame time and one sample per simulation tick.
    // Event handlers consume state synchronously before the next tick mutates it.
    public sealed class RideClock
    {
        public const int Hz = 60;
        public const int MaxCatchUp = 8;
        private readonly Run run;
        private readonly Func<int, Input> sample;
        private double remainder;
        public bool Paused { get; private set; }
        public double Alpha => remainder;
        public RidePose Previous { get; private set; }
        public RidePose Current { get; private set; }
        public event Action<SimState> Stepped;

        public RideClock(Run run, Func<int, Input> sample)
        {
            this.run = run ?? throw new ArgumentNullException(nameof(run));
            this.sample = sample ?? throw new ArgumentNullException(nameof(sample));
            Previous = Current = new RidePose(run.State);
        }

        public void SetPaused(bool value)
        {
            if (Paused == value) return;
            Paused = value;
            remainder = 0;
            Previous = Current;
        }

        public int Update(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (Paused || run.State.mode == "done") return 0;

            // Limit catch-up after a hitch. Discard excess wall time, never skip inputs.
            remainder += Math.Min(seconds * Hz, MaxCatchUp);
            int count = 0;
            while (remainder >= 1 - 1e-12 && !Paused)
            {
                remainder = Math.Max(0, remainder - 1);
                if (!run.Advance(sample(run.State.tick)))
                {
                    remainder = 0;
                    Previous = Current;
                    break;
                }
                Previous = Current;
                Current = new RidePose(run.State);
                count++;
                Stepped?.Invoke(run.State);
                if (run.State.mode == "done" || run.State.mode == "wiped")
                {
                    Previous = Current;
                    remainder = 0;
                    break;
                }
            }
            return count;
        }
    }
}
