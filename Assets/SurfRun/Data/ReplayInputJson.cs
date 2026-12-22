using System;
using Newtonsoft.Json.Linq;
using SurfRun.Sim.V4;

namespace SurfRun.Data
{
    public static class ReplayInputJson
    {
        private static int Integer(JToken token)
        {
            if (token?.Type != JTokenType.Integer || !int.TryParse(token.ToString(), out int value))
                throw new FormatException("Expected a 32-bit replay integer");
            return value;
        }

        // Validate the entire stream before exposing any ticks to the simulation.
        // Keep runs compressed to avoid allocating an input array per tick.
        public static InputRun[] Read(JObject replay)
        {
            if (Integer(replay["version"]) != 4) throw new FormatException("Expected replay version 4");
            if (!(replay["frames"] is JArray frames) || !(replay["expect"] is JObject end))
                throw new FormatException("Missing replay frames or result");
            int left = Integer(end["ticks"]);
            var runs = new InputRun[frames.Count];
            for (int i = 0; i < frames.Count; i++)
            {
                if (!(frames[i] is JArray f) || f.Count != 3)
                    throw new FormatException("Invalid replay frame " + i);
                var run = InputRun.Decode(Integer(f[0]), Integer(f[1]), Integer(f[2]));
                if (run.Count > left) throw new FormatException("Too many replay ticks");
                left -= run.Count;
                runs[i] = run;
            }
            if (left != 0) throw new FormatException("Truncated replay");
            return runs;
        }
    }
}
