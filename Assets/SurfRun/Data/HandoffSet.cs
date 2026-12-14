// The handoff package (Assets/SurfRun/Handoff) loaded into sim objects. Text
// is read through a delegate so the same code works from a directory (editor,
// headless tests) or from TextAssets / StreamingAssets on a device.
using System;
using System.Collections.Generic;
using System.IO;
using SurfRun.Sim;

namespace SurfRun.Data
{
    public sealed class HandoffSet
    {
        private readonly Func<string, string> _read;

        public readonly Tuning Tuning;
        public readonly List<Board> Boards;
        public readonly TrickData Tricks;
        public readonly CampaignData Campaign;

        /// <summary>Every level named in campaign.json (campaign, bonus, endlessPool), by id.</summary>
        public readonly Dictionary<string, LevelData> Levels = new Dictionary<string, LevelData>();

        /// <summary>
        /// readText gets a path relative to the package root with forward slashes,
        /// e.g. "data/tuning.json" or "replays/index.json".
        /// </summary>
        public HandoffSet(Func<string, string> readText)
        {
            _read = readText;
            Tuning = SimJson.LoadTuning(_read("data/tuning.json"));
            Boards = SimJson.LoadBoards(_read("data/boards.json"));
            Tricks = SimJson.LoadTricks(_read("data/tricks.json"));
            Campaign = SimJson.LoadCampaign(_read("levels/campaign.json"));
            var ids = new List<string>();
            ids.AddRange(Campaign.Campaign);
            ids.AddRange(Campaign.Bonus);
            ids.AddRange(Campaign.EndlessPool);
            foreach (var id in ids)
            {
                if (Levels.ContainsKey(id)) continue;
                var level = SimJson.LoadLevel(_read("levels/" + id + ".json"));
                if (level.Id != id) throw new FormatException("levels/" + id + ".json has id '" + level.Id + "'");
                Levels[id] = level;
            }
        }

        public static HandoffSet FromDirectory(string dir)
        {
            return new HandoffSet(rel => File.ReadAllText(Path.Combine(dir, rel.Replace('/', Path.DirectorySeparatorChar))));
        }

        public string ReadText(string relativePath)
        {
            return _read(relativePath);
        }

        public List<ReplayIndexEntry> LoadReplayIndex()
        {
            return SimJson.LoadReplayIndex(_read("replays/index.json"));
        }

        public Replay LoadReplay(string file)
        {
            return SimJson.LoadReplay(_read("replays/" + file));
        }

        /// <summary>The Endless pool, in campaign.json endlessPool order (the course's biome list).</summary>
        public List<LevelData> EndlessPool()
        {
            var list = new List<LevelData>();
            foreach (var id in Campaign.EndlessPool) list.Add(Level(id));
            return list;
        }

        public LevelData Level(string id)
        {
            LevelData d;
            if (!Levels.TryGetValue(id, out d)) throw new KeyNotFoundException("no level '" + id + "' in the handoff package");
            return d;
        }

        /// <summary>A level id, or "endless" with a seed, compiled with the given tuning.</summary>
        public Course BuildCourse(string level, long? seed, Tuning t)
        {
            if (level == "endless")
            {
                if (!seed.HasValue) throw new ArgumentException("an endless course needs a seed");
                return Course.BuildEndless(EndlessPool(), seed.Value, t);
            }
            return Course.Compile(Level(level), t);
        }

        /// <summary>The course a replay ran on, built with the replay's own tuning.</summary>
        public Course BuildCourse(Replay r)
        {
            return BuildCourse(r.Level, r.Seed, r.Tuning);
        }
    }
}
