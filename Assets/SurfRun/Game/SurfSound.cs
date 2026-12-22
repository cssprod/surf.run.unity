using System;

namespace SurfRun.Game
{
    // Generated once at scene startup. None denotes the continuous surf bed.
    public static class SurfSound
    {
        public const int Rate = 22050;
        public static float[] Render(RideCue cue)
        {
            bool loop = cue == RideCue.None;
            double pitch = cue switch {
                RideCue.Pickup => 880, RideCue.Takeoff => 330, RideCue.Clean => 659,
                RideCue.CloseCall => 494, RideCue.Finish => 523, _ => 110
            };
            int length = loop ? Rate*3 : cue == RideCue.Pickup ? Rate/9 : Rate/3;
            var samples = new float[length];
            var noise = new Random(197);
            double filtered = 0;
            for (int i=0; i<length; i++)
            {
                double t = i/(double)Rate, f = i/(double)length;
                filtered += (noise.NextDouble()*2-1-filtered)*.18;
                double envelope = Math.Min(1,i/100.0)*Math.Min(1,(length-1-i)/100.0);
                double value;
                if (loop) value = filtered*(.6+.2*Math.Sin(4*Math.PI*f));
                else
                {
                    double phase = 2*Math.PI*pitch*t;
                    double note = Math.Sin(phase);
                    if (cue == RideCue.Clean || cue == RideCue.Finish)
                        note = .55*note + .45*Math.Sin(phase*1.5);
                    if (cue == RideCue.Takeoff) note = Math.Sin(phase*(1+f*.4));
                    if (pitch == 110) note = .25*note + .7*filtered;
                    value = note*.55*(1-f)*(1-f);
                }
                samples[i] = (float)(envelope*value);
            }
            return samples;
        }
    }
}
