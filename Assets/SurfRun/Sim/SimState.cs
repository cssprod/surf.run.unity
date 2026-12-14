// Run state, input and the data tables the sim reads (sim-spec.md sections 2, 4, 7, 8).
using System;
using System.Collections.Generic;

namespace SurfRun.Sim
{
    /// <summary>JSON names: ride, air, wiped, done.</summary>
    public enum Mode { Ride, Air, Wiped, Done }

    /// <summary>JSON names: "" (None), foam, landing, rock, coral, ice, crash.</summary>
    public enum WipeCause { None, Foam, Landing, Rock, Coral, Ice, Crash }

    /// <summary>JSON names: "" (None), launch, land, wipe, finish, revive.</summary>
    public enum SimEvent { None, Launch, Land, Wipe, Finish, Revive }

    /// <summary>One tick of player input. Always Quantize before stepping.</summary>
    public struct SimInput
    {
        /// <summary>ride: -1 (drop to trough) .. 1 (carve up the wall); air: below 0 = backflip.</summary>
        public double Carve;
        public bool Stall;

        /// <summary>air: -1 / 0 / 1.</summary>
        public int Spin;

        /// <summary>air: 0 = none, 1..3 = grab from tricks.json.</summary>
        public int Grab;

        public SimInput(double carve, bool stall, int spin, int grab)
        {
            Carve = carve;
            Stall = stall;
            Spin = spin;
            Grab = grab;
        }

        public static readonly SimInput None = new SimInput(0, false, 0, 0);

        /// <summary>quantize: snap input to the values a replay can store.</summary>
        public static SimInput Quantize(SimInput i)
        {
            return Quantize(i.Carve, i.Stall, i.Spin, i.Grab);
        }

        /// <summary>quantize from raw (analog) values.</summary>
        public static SimInput Quantize(double carve, bool stall, double spin, double grab)
        {
            double c = SimMath.JsRound(SimMath.JsMax(-1, SimMath.JsMin(1, carve)) * 100) / 100;
            return new SimInput(
                c == 0 ? 0 : c,   // -0 becomes 0
                stall,
                spin > 0 ? 1 : spin < 0 ? -1 : 0,
                grab >= 1 && grab <= 3 ? (int)Math.Floor(grab) : 0);
        }

        public override string ToString()
        {
            return "carve=" + Carve.ToString("R", System.Globalization.CultureInfo.InvariantCulture) +
                   " stall=" + Stall + " spin=" + Spin + " grab=" + Grab;
        }
    }

    public sealed class SimState
    {
        public int Tick;
        public Mode Mode;
        public WipeCause Cause;

        /// <summary>What happened on this tick, for view and audio.</summary>
        public SimEvent Event;

        /// <summary>Indices into course.Items touched on this tick. Never mutate; replace.</summary>
        public int[] Hits = NoHits;

        /// <summary>Distance along the wave, metres.</summary>
        public double S;

        /// <summary>Forward speed, m/s.</summary>
        public double V;

        /// <summary>Angle around the barrel cross-section, degrees (0 = trough).</summary>
        public double Theta;

        /// <summary>Distance ahead of the foam ball, metres; 0 = wipeout.</summary>
        public double Gap;

        public int Seg;
        public int NextItem;

        /// <summary>air: height off the wave face (m) and its rate (m/s).</summary>
        public double AirH;
        public double AirVy;

        /// <summary>air: rotation since launch, degrees.</summary>
        public double Spin;
        public double Flip;

        /// <summary>air: grab chosen for this jump (0 = none) and ticks held.</summary>
        public int Grab;
        public int GrabTicks;

        /// <summary>Trick and barrel-bonus points (distance is added by Score()).</summary>
        public double Points;

        /// <summary>Coins this run (a double: pearlValue is a tuning number).</summary>
        public double Coins;

        public int Combo;
        public double ComboT;
        public int BestCombo;

        public double LastTrick;
        public string LastLabel = "";

        public double StunT;
        public double FoilT;
        public double MagnetT;
        public double NitroT;

        public double GustPush;
        public double GustEnd;

        public double LandTheta;

        public double GraceT;
        public int Revives;

        public static readonly int[] NoHits = new int[0];

        public SimState Clone()
        {
            return (SimState)MemberwiseClone();
        }

        /// <summary>Copies every field of src into this (for two-buffer game loops).</summary>
        public void CopyFrom(SimState src)
        {
            Tick = src.Tick; Mode = src.Mode; Cause = src.Cause; Event = src.Event; Hits = src.Hits;
            S = src.S; V = src.V; Theta = src.Theta; Gap = src.Gap; Seg = src.Seg; NextItem = src.NextItem;
            AirH = src.AirH; AirVy = src.AirVy; Spin = src.Spin; Flip = src.Flip; Grab = src.Grab; GrabTicks = src.GrabTicks;
            Points = src.Points; Coins = src.Coins; Combo = src.Combo; ComboT = src.ComboT; BestCombo = src.BestCombo;
            LastTrick = src.LastTrick; LastLabel = src.LastLabel;
            StunT = src.StunT; FoilT = src.FoilT; MagnetT = src.MagnetT; NitroT = src.NitroT;
            GustPush = src.GustPush; GustEnd = src.GustEnd; LandTheta = src.LandTheta;
            GraceT = src.GraceT; Revives = src.Revives;
        }
    }

    // --- tricks (tricks.json) ---------------------------------------------------------

    public sealed class TrickDef
    {
        public string Name;
        public double Score;
        public double Level;
    }

    public sealed class GrabDef
    {
        public string Name;
        public double Mult;
        public double Level;
    }

    public sealed class TrickData
    {
        public double XpPerLevel;
        public TrickDef Spin;
        public TrickDef Flip;

        /// <summary>Grabs 1..3 are Grabs[0..2].</summary>
        public GrabDef[] Grabs = new GrabDef[0];

        /// <summary>
        /// Built-in copy of Handoff/data/tricks.json, used by the 4-argument Sim.Step
        /// (the web sim imports tricks.json as a module constant the same way). A
        /// test asserts it equals the file; load the file and pass it explicitly
        /// whenever the data may differ.
        /// </summary>
        public static readonly TrickData Default = new TrickData
        {
            XpPerLevel = 1500,
            Spin = new TrickDef { Name = "Spin", Score = 100, Level = 1 },
            Flip = new TrickDef { Name = "Backflip", Score = 150, Level = 3 },
            Grabs = new[]
            {
                new GrabDef { Name = "Rail Grab", Mult = 1, Level = 1 },
                new GrabDef { Name = "Tail Grab", Mult = 1.3, Level = 2 },
                new GrabDef { Name = "Stalefish", Mult = 1.6, Level = 5 },
            },
        };

        /// <summary>Grab for a 1-based index, or null (JavaScript's grabs[i - 1] being undefined).</summary>
        public GrabDef GrabAt(int oneBased)
        {
            int i = oneBased - 1;
            return i >= 0 && i < Grabs.Length ? Grabs[i] : null;
        }
    }

    // --- boards (boards.json) -------------------------------------------------------

    public sealed class Board
    {
        public string Id;
        public string Name;
        public double Price;
        public string Desc;
        public double Turn;
        public double Land;
        public double Flat;
    }

    public static class Boards
    {
        /// <summary>applyBoard: board stats are multipliers applied to the tuning for the run.</summary>
        public static Tuning Apply(Tuning t, Board b)
        {
            var r = t.Clone();
            r.TurnRateDeg = t.TurnRateDeg * b.Turn;
            r.LandToleranceDeg = t.LandToleranceDeg * b.Land;
            r.FlatBonus = t.FlatBonus + b.Flat;
            return r;
        }
    }

    public static class Progress
    {
        /// <summary>playerLevel: level n needs xpPerLevel * (n-1)^2 lifetime score.</summary>
        public static int PlayerLevel(double xp, TrickData tricks = null)
        {
            var tr = tricks ?? TrickData.Default;
            return (int)(1 + Math.Floor(Math.Sqrt(SimMath.JsMax(0, xp) / tr.XpPerLevel)));
        }

        public static double XpForLevel(int level, TrickData tricks = null)
        {
            var tr = tricks ?? TrickData.Default;
            return tr.XpPerLevel * (level - 1) * (level - 1);
        }
    }
}
