using System;
using System.Collections.Generic;

namespace SurfRun.Sim.V4
{
    public sealed class Board
    {
        public string id, name, desc;
        public double turn, land, pop, price;
    }

    public static class Loadout
    {
        public const int XpPerLevel = 4000;
        public static double XpForLevel(int level) => (double)XpPerLevel * (level - 1) * (level - 1);
        public static int PlayerLevel(double xp) => 1 + (int)Math.Floor(Math.Sqrt(Math.Max(0, xp) / XpPerLevel));

        // Pinned upgrade curves, checked against every tier in data/upgrades.json.
        public static Tuning Apply(Tuning source, Board board, IReadOnlyDictionary<string, int> upgrades,
                                   int playerLevel, int grabIndex)
        {
            var t = source.Copy();
            t.steerSpeed *= board.turn;
            t.landToleranceDeg *= board.land;
            t.jumpVy *= board.pop;
            t.lipVy *= board.pop;
            t.rampVy *= board.pop;
            t.ventVy *= board.pop;
            int Tier(string key, int max) => upgrades != null && upgrades.TryGetValue(key, out int n)
                ? Math.Min(max, Math.Max(n, 0)) : 0;
            int magnet = Tier("up.magnet", 5), rocket = Tier("up.rocket", 5), hover = Tier("up.hover", 5);
            int wax = Tier("up.wax", 3), start = Tier("up.headstart", 3);
            if (magnet > 0) t.magnetTime = 8 + magnet;
            if (rocket > 0) t.nitroTime = (30 + 3 * rocket) / 10.0;
            if (hover > 0) t.foilTime = 6 + hover;
            if (wax > 0)
            {
                t.startShields = wax == 3 ? 2 : 1;
                t.shieldMax = wax >= 2 ? 2 : 1;
            }
            if (start > 0)
            {
                t.startDist = start * 1000;
                t.headStartTime = 2;
            }
            t.trickLevel = playerLevel;
            t.grabIndex = grabIndex;
            return t;
        }

        public static Tuning Stock(Tuning source, Board longboard)
        {
            if (longboard.id != "longboard") throw new ArgumentException("Stock runs require the Longboard");
            var t = Apply(source, longboard, null, 3, 1);
            t.reviveMax = 0;
            return t;
        }
    }

    public sealed class RunSummary
    {
        public readonly string level, mode, cause;
        public readonly long? seed;
        public readonly bool finished, hitless;
        public readonly int ticks, gemMask, coinsPlaced;
        public readonly double seconds, dist, score, par, coins, gems, bestCombo,
            airs, tricks, spins, spins720, flips, grabs, bestTrick, loops, bestTubeLoops,
            tubes, perfects, nearMisses, smashes, dodges, ducks, stumbles, shieldsUsed,
            ramps, lipLeft, lipRight, airSeconds, wallSeconds, topSpeed, revives;

        public RunSummary(SimState st, Course c, Tuning t, string mode, long? seed = null)
        {
            this.mode = mode;
            this.seed = seed;
            level = c.id;
            finished = st.mode == "done";
            cause = st.cause;
            ticks = st.tick;
            seconds = ticks / t.tickHz;
            dist = Math.Floor(st.s);
            score = Rules.Score(st, t);
            par = c.par;
            coins = st.coins;
            coinsPlaced = c.coinsPlaced;
            gems = st.gems;
            gemMask = st.gemMask;
            bestCombo = st.bestCombo;
            airs = st.nAirs;
            tricks = st.nTricks;
            spins = st.nSpins;
            spins720 = st.n720;
            flips = st.nFlips;
            grabs = st.nGrabs;
            bestTrick = st.bestTrick;
            loops = st.nLoops;
            bestTubeLoops = st.bestTubeLoops;
            tubes = st.nTubes;
            perfects = st.nPerfect;
            nearMisses = st.nNear;
            smashes = st.nSmash;
            dodges = st.nDodge;
            ducks = st.nDuck;
            stumbles = st.nStumble;
            shieldsUsed = st.nShield;
            ramps = st.nRamp;
            lipLeft = st.nLipL;
            lipRight = st.nLipR;
            airSeconds = st.airTicks / t.tickHz;
            wallSeconds = st.wallTicks / t.tickHz;
            topSpeed = st.topSpeed;
            revives = st.revives;
            hitless = st.nStumble == 0 && st.nShield == 0 && st.revives == 0;
        }
    }
}
