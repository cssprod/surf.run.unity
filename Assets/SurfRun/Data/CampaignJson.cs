using System;
using SurfRun.Sim.V4;

namespace SurfRun.Data
{
    // Accept text assets on Android and Web without relying on filesystem paths.
    public static class CampaignJson
    {
        public static Course Compile(string json, Tuning tuning, double par = 0)
        {
            var level = SimJson.ParseToken(json).ToObject<LevelData>();
            if (level == null || level.format != 2 || string.IsNullOrWhiteSpace(level.id)
                || level.chunks == null || level.chunks.Length == 0)
                throw new FormatException("Expected a format 2 campaign level");
            foreach (var chunk in level.chunks)
                if (chunk == null || chunk.items == null || string.IsNullOrWhiteSpace(chunk.id))
                    throw new FormatException("Invalid chunk in " + level.id);
            return CourseBuilder.Compile(level, tuning, par);
        }
    }
}
