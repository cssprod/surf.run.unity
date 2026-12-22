using System;
using SurfRun.Sim.V4;

namespace SurfRun.Game
{
    // Pointer coordinates and viewport width must use the same units.
    public sealed class CarveControls
    {
        private int? finger;
        private double previous, drag, steer, reverse;
        private bool jumpHeld, jumpPending, crouch, grab, revive;
        private double spin, flip;
        public double Sensitivity { get; set; } = 1;
        public double DeadZone { get; set; } = 0.008;

        public bool Begin(int id, double x, bool overUi)
        {
            if (overUi || finger.HasValue) return false;
            finger = id;
            previous = x;
            steer = drag = reverse = 0;
            return true;
        }

        public void Move(int id, double x, double width)
        {
            if (finger != id) return;
            if (!(width > 0)) throw new ArgumentOutOfRangeException(nameof(width));
            double dx = (x - previous) / width;
            previous = x;
            double threshold = Math.Max(0, DeadZone);
            // An intentional reversal starts a fresh stroke, without crossing the old anchor.
            if (dx * drag < 0)
            {
                reverse += dx;
                if (Math.Abs(reverse) <= threshold) return;
                drag = 0;
                dx = reverse;
            }
            else if (dx == 0) return;
            reverse = 0;
            drag = Math.Max(-0.25, Math.Min(0.25, drag + dx));
            steer = Math.Sign(drag) * Math.Max(0, Math.Abs(drag) - threshold)
                * 8 * Math.Max(0, Sensitivity);
        }

        public void End(int id)
        {
            if (finger != id) return;
            finger = null;
            steer = drag = reverse = 0;
        }

        public void Buttons(bool jump, bool stall, double spinDirection, double flipDirection, bool holdGrab)
        {
            jumpPending |= jump && !jumpHeld;
            jumpHeld = jump;
            crouch = stall;
            spin = spinDirection;
            flip = flipDirection;
            grab = holdGrab;
        }

        public void QueueRevive() => revive = true;

        public Input Sample(int tick)
        {
            bool jump = jumpPending || jumpHeld;
            var result = new Input(steer, jump, crouch && !jump, revive, spin, flip, grab);
            jumpPending = revive = false;
            return result;
        }

        public void Reset()
        {
            finger = null;
            previous = steer = drag = reverse = spin = flip = 0;
            jumpHeld = jumpPending = crouch = grab = revive = false;
        }
    }
}
