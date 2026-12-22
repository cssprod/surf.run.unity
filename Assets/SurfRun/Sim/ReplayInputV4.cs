using System;
using System.Collections.Generic;

namespace SurfRun.Sim.V4
{
    // The seven controls cross the simulation boundary once per fixed tick.
    public readonly struct Input
    {
        public readonly double steer;
        public readonly int spin, flip;
        public readonly bool jump, crouch, revive, grab;

        public Input(double steer, bool jump = false, bool crouch = false, bool revive = false,
                     double spin = 0, double flip = 0, bool grab = false)
        {
            double c = double.IsNaN(steer) || double.IsInfinity(steer) ? 0 : Math.Max(-1, Math.Min(1, steer));
            this.steer = (int)Math.Floor(c * 20 + 0.5) / 20.0;
            this.spin = spin > 0 ? 1 : spin < 0 ? -1 : 0;
            this.flip = flip > 0 ? 1 : flip < 0 ? -1 : 0;
            this.jump = jump;
            this.crouch = crouch;
            this.revive = revive;
            this.grab = grab;
        }

        public int Flags => (jump ? 1 : 0) | (crouch ? 2 : 0) | (revive ? 4 : 0) | (grab ? 8 : 0)
            | (spin > 0 ? 16 : spin < 0 ? 32 : 0) | (flip > 0 ? 64 : flip < 0 ? 128 : 0);
        public int Steer20 => (int)Math.Floor(steer * 20 + 0.5);
    }

    public readonly struct InputRun
    {
        public readonly Input Value;
        public readonly int Count;

        public InputRun(Input value, int count)
        {
            if (count <= 0) throw new FormatException("Invalid frame duration");
            Value = value;
            Count = count;
        }

        public static InputRun Decode(int steer20, int flags, int count)
        {
            if (steer20 < -20 || steer20 > 20 || (flags & ~255) != 0 ||
                (flags & 48) == 48 || (flags & 192) == 192)
                throw new FormatException("Invalid steering or contradictory replay flags");
            return new InputRun(new Input(steer20 / 20.0, (flags & 1) != 0, (flags & 2) != 0,
                (flags & 4) != 0, (flags & 16) != 0 ? 1 : (flags & 32) != 0 ? -1 : 0,
                (flags & 64) != 0 ? 1 : (flags & 128) != 0 ? -1 : 0, (flags & 8) != 0), count);
        }

        public static void Append(List<InputRun> runs, Input value)
        {
            int i = runs.Count - 1;
            if (i >= 0 && runs[i].Value.steer == value.steer && runs[i].Value.Flags == value.Flags)
                runs[i] = new InputRun(value, checked(runs[i].Count + 1));
            else runs.Add(new InputRun(value, 1));
        }
    }
}
