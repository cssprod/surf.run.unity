// JSON to sim objects for every file in the handoff package: tuning, boards,
// tricks, level files, campaign.json, replays and replays/index.json. Keeps
// the sim assembly free of any JSON library. Enum strings are mapped
// explicitly (lowercase names as on the web); optional fields left out of a
// file take the defaults named in sim-spec.md; whole-number floats may appear
// as JSON integers.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SurfRun.Sim;

namespace SurfRun.Data
{
    public sealed class CampaignData
    {
        public List<string> Campaign = new List<string>();
        public List<string> Bonus = new List<string>();
        public List<string> EndlessPool = new List<string>();
    }

    /// <summary>One row of replays/index.json.</summary>
    public sealed class ReplayIndexEntry
    {
        public string File;
        public string Level;
        public long? Seed;
        public string About;
        public int Ticks;
        public double S;
        public long Score;
        public double Coins;
        public Mode Mode;
        public WipeCause Cause;

        public override string ToString()
        {
            return File;
        }
    }

    public static class SimJson
    {
        // --- parsing core -----------------------------------------------------------

        /// <summary>
        /// Parses JSON. Every float token gets the correctly rounded double of its
        /// own text (JsonNumbers.Parse, exact, as JavaScript's JSON.parse), not the
        /// runtime's double.Parse, so loading does not depend on Mono vs CoreCLR.
        /// </summary>
        public static JToken ParseToken(string json)
        {
            JToken root = Read(json, FloatParseHandling.Double);
            var floats = Floats(root);
            var texts = FloatTexts(json);
            if (floats.Count != texts.Count) throw new FormatException("float token mismatch: " + floats.Count + " parsed, " + texts.Count + " found in the text");
            for (int i = 0; i < floats.Count; i++)
            {
                if (texts[i] == null) continue; // NaN / Infinity literal: keep the reader's value
                floats[i].Value = JsonNumbers.Parse(texts[i]);
            }
            return root;
        }

        /// <summary>
        /// The text of every number literal Newtonsoft reads as a float (one with a
        /// '.', 'e' or 'E'), in document order, skipping strings and comments; null
        /// for the NaN / Infinity literals it also reads as floats.
        /// </summary>
        private static List<string> FloatTexts(string json)
        {
            var list = new List<string>();
            int i = 0, n = json.Length;
            while (i < n)
            {
                char c = json[i];
                if (c == '"' || c == '\'')
                {
                    for (i++; i < n && json[i] != c; i++)
                    {
                        if (json[i] == '\\') i++;
                    }
                    i++;
                }
                else if (c == '/' && i + 1 < n && json[i + 1] == '/')
                {
                    while (i < n && json[i] != '\n' && json[i] != '\r') i++;
                }
                else if (c == '/' && i + 1 < n && json[i + 1] == '*')
                {
                    int end = json.IndexOf("*/", i + 2, StringComparison.Ordinal);
                    i = end < 0 ? n : end + 2;
                }
                else if (c == '-' || c == '+' || c == '.' || (c >= '0' && c <= '9') || char.IsLetter(c) || c == '_' || c == '$')
                {
                    int start = i;
                    if (c == '-' || c == '+') i++;
                    bool word = i < n && (char.IsLetter(json[i]) || json[i] == '_' || json[i] == '$');
                    bool hex = !word && i + 1 < n && json[i] == '0' && (json[i + 1] == 'x' || json[i + 1] == 'X');
                    while (i < n && (char.IsLetterOrDigit(json[i]) || json[i] == '_' || json[i] == '$' || json[i] == '.'
                        || ((json[i] == '-' || json[i] == '+') && !word && !hex && (json[i - 1] == 'e' || json[i - 1] == 'E'))))
                        i++;
                    string t = json.Substring(start, i - start);
                    if (word)
                    {
                        string w = t.TrimStart('-', '+');
                        if (w == "NaN" || w == "Infinity") list.Add(null);
                    }
                    else if (!hex && t.IndexOfAny(FloatMarks) >= 0)
                    {
                        list.Add(t);
                    }
                }
                else
                {
                    i++;
                }
            }
            return list;
        }

        private static readonly char[] FloatMarks = { '.', 'e', 'E' };

        private static JToken Read(string json, FloatParseHandling floats)
        {
            using (var reader = new JsonTextReader(new StringReader(json)))
            {
                reader.FloatParseHandling = floats;
                reader.DateParseHandling = DateParseHandling.None;
                var token = JToken.ReadFrom(reader);
                while (reader.Read())
                {
                    if (reader.TokenType != JsonToken.Comment) throw new FormatException("trailing content after JSON value");
                }
                return token;
            }
        }

        /// <summary>Float tokens in document order.</summary>
        private static List<JValue> Floats(JToken root)
        {
            var list = new List<JValue>();
            var stack = new Stack<JToken>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var t = stack.Pop();
                if (t.Type == JTokenType.Float)
                {
                    list.Add((JValue)t);
                    continue;
                }
                var p = t as JProperty;
                if (p != null)
                {
                    stack.Push(p.Value);
                    continue;
                }
                var c = t as JContainer;
                if (c == null) continue;
                var kids = new List<JToken>(c.Children());
                for (int i = kids.Count - 1; i >= 0; i--) stack.Push(kids[i]);
            }
            return list;
        }

        private static JObject Obj(JToken t, string what)
        {
            var o = t as JObject;
            if (o == null) throw new FormatException("expected an object for " + what + (t != null ? " at " + t.Path : ""));
            return o;
        }

        private static JArray Arr(JToken t, string what)
        {
            var a = t as JArray;
            if (a == null) throw new FormatException("expected an array for " + what + (t != null ? " at " + t.Path : ""));
            return a;
        }

        private static bool Has(JObject o, string key)
        {
            JToken t;
            return o.TryGetValue(key, out t) && t.Type != JTokenType.Null && t.Type != JTokenType.Undefined;
        }

        private static double Num(JObject o, string key)
        {
            if (!Has(o, key)) throw new FormatException("missing number '" + key + "' at " + o.Path);
            return JsonNumbers.ToDouble(o[key]);
        }

        private static double? OptNum(JObject o, string key)
        {
            return Has(o, key) ? JsonNumbers.ToDouble(o[key]) : (double?)null;
        }

        private static int Int(JToken t)
        {
            double d = JsonNumbers.ToDouble(t);
            if (d != Math.Floor(d) || d < int.MinValue || d > int.MaxValue) throw new FormatException("expected an integer at " + t.Path);
            return (int)d;
        }

        private static int Int(JObject o, string key)
        {
            if (!Has(o, key)) throw new FormatException("missing integer '" + key + "' at " + o.Path);
            return Int(o[key]);
        }

        private static long? OptLong(JObject o, string key)
        {
            if (!Has(o, key)) return null;
            double d = JsonNumbers.ToDouble(o[key]);
            if (d != Math.Floor(d)) throw new FormatException("expected an integer at " + o[key].Path);
            return (long)d;
        }

        private static string Str(JObject o, string key, string fallback = null)
        {
            if (!Has(o, key))
            {
                if (fallback != null) return fallback;
                throw new FormatException("missing string '" + key + "' at " + o.Path);
            }
            return (string)o[key];
        }

        /// <summary>JavaScript truthiness for an optional flag (absent, null, false, 0, "" are false).</summary>
        private static bool Flag(JObject o, string key)
        {
            if (!Has(o, key)) return false;
            var t = o[key];
            switch (t.Type)
            {
                case JTokenType.Boolean: return (bool)t;
                case JTokenType.Integer:
                case JTokenType.Float: return JsonNumbers.ToDouble(t) != 0;
                case JTokenType.String: return ((string)t).Length > 0;
                default: return true;
            }
        }

        // --- enums ------------------------------------------------------------------

        public static Mode ParseMode(string s)
        {
            switch (s)
            {
                case "ride": return Mode.Ride;
                case "air": return Mode.Air;
                case "wiped": return Mode.Wiped;
                case "done": return Mode.Done;
                default: throw new FormatException("unknown mode '" + s + "'");
            }
        }

        public static string ModeName(Mode m)
        {
            switch (m)
            {
                case Mode.Ride: return "ride";
                case Mode.Air: return "air";
                case Mode.Wiped: return "wiped";
                case Mode.Done: return "done";
                default: throw new ArgumentOutOfRangeException("m");
            }
        }

        public static WipeCause ParseCause(string s)
        {
            switch (s ?? "")
            {
                case "": return WipeCause.None;
                case "foam": return WipeCause.Foam;
                case "landing": return WipeCause.Landing;
                case "rock": return WipeCause.Rock;
                case "coral": return WipeCause.Coral;
                case "ice": return WipeCause.Ice;
                case "crash": return WipeCause.Crash;
                default: throw new FormatException("unknown wipeout cause '" + s + "'");
            }
        }

        public static string CauseName(WipeCause c)
        {
            switch (c)
            {
                case WipeCause.None: return "";
                case WipeCause.Foam: return "foam";
                case WipeCause.Landing: return "landing";
                case WipeCause.Rock: return "rock";
                case WipeCause.Coral: return "coral";
                case WipeCause.Ice: return "ice";
                case WipeCause.Crash: return "crash";
                default: throw new ArgumentOutOfRangeException("c");
            }
        }

        public static SimEvent ParseEvent(string s)
        {
            switch (s ?? "")
            {
                case "": return SimEvent.None;
                case "launch": return SimEvent.Launch;
                case "land": return SimEvent.Land;
                case "wipe": return SimEvent.Wipe;
                case "finish": return SimEvent.Finish;
                case "revive": return SimEvent.Revive;
                default: throw new FormatException("unknown event '" + s + "'");
            }
        }

        public static string EventName(SimEvent e)
        {
            switch (e)
            {
                case SimEvent.None: return "";
                case SimEvent.Launch: return "launch";
                case SimEvent.Land: return "land";
                case SimEvent.Wipe: return "wipe";
                case SimEvent.Finish: return "finish";
                case SimEvent.Revive: return "revive";
                default: throw new ArgumentOutOfRangeException("e");
            }
        }

        // --- tuning -----------------------------------------------------------------

        /// <summary>
        /// Reads a tuning object. Every key of Tuning.Keys must be present unless a
        /// fallback is given (missing keys then come from it). Unknown keys are
        /// collected in unknownKeys (when given) and otherwise ignored.
        /// </summary>
        public static Tuning ReadTuning(JToken token, Tuning fallback = null, List<string> unknownKeys = null)
        {
            var o = Obj(token, "tuning");
            var t = fallback != null ? fallback.Clone() : new Tuning();
            var seen = new HashSet<string>();
            foreach (var p in o.Properties())
            {
                if (t.TrySet(p.Name, JsonNumbers.ToDouble(p.Value))) seen.Add(p.Name);
                else if (unknownKeys != null) unknownKeys.Add(p.Name);
            }
            if (fallback == null)
            {
                foreach (var k in Tuning.Keys)
                {
                    if (!seen.Contains(k)) throw new FormatException("tuning is missing '" + k + "' at " + o.Path);
                }
            }
            return t;
        }

        public static Tuning LoadTuning(string json, Tuning fallback = null, List<string> unknownKeys = null)
        {
            return ReadTuning(ParseToken(json), fallback, unknownKeys);
        }

        public static JObject TuningToJson(Tuning t)
        {
            var o = new JObject();
            foreach (var k in Tuning.Keys) o[k] = new JRaw(JsonNumbers.Format(t.Get(k)));
            return o;
        }

        // --- boards, tricks ---------------------------------------------------------

        public static List<Board> LoadBoards(string json)
        {
            var list = new List<Board>();
            foreach (var t in Arr(ParseToken(json), "boards"))
            {
                var o = Obj(t, "board");
                list.Add(new Board
                {
                    Id = Str(o, "id"),
                    Name = Str(o, "name", ""),
                    Price = OptNum(o, "price") ?? 0,
                    Desc = Str(o, "desc", ""),
                    Turn = Num(o, "turn"),
                    Land = Num(o, "land"),
                    Flat = Num(o, "flat"),
                });
            }
            return list;
        }

        private static TrickDef ReadTrick(JObject o)
        {
            return new TrickDef { Name = Str(o, "name"), Score = Num(o, "score"), Level = Num(o, "level") };
        }

        public static TrickData LoadTricks(string json)
        {
            var o = Obj(ParseToken(json), "tricks");
            var grabs = new List<GrabDef>();
            foreach (var g in Arr(o["grabs"], "grabs"))
            {
                var go = Obj(g, "grab");
                grabs.Add(new GrabDef { Name = Str(go, "name"), Mult = Num(go, "mult"), Level = Num(go, "level") });
            }
            return new TrickData
            {
                XpPerLevel = Num(o, "xpPerLevel"),
                Spin = ReadTrick(Obj(o["spin"], "spin")),
                Flip = ReadTrick(Obj(o["flip"], "flip")),
                Grabs = grabs.ToArray(),
            };
        }

        // --- levels -----------------------------------------------------------------

        public static Item ReadItem(JToken token)
        {
            var o = Obj(token, "item");
            return new Item
            {
                T = Str(o, "t"),
                S = Num(o, "s"),
                Th = Num(o, "th"),
                Air = Flag(o, "air"),
                Text = Has(o, "text") ? (string)o["text"] : null,
                Push = OptNum(o, "push"),
                Len = OptNum(o, "len"),
            };
        }

        public static Chunk ReadChunk(JToken token)
        {
            var o = Obj(token, "chunk");
            var c = new Chunk
            {
                Id = Str(o, "id", ""),
                Length = Num(o, "length"),
                WaveSpeed = OptNum(o, "waveSpeed"),
                Radius = OptNum(o, "radius"),
                Weight = OptNum(o, "weight"),
            };
            if (Has(o, "closeOut"))
            {
                var a = Arr(o["closeOut"], "closeOut");
                var co = new double[a.Count];
                for (int i = 0; i < a.Count; i++) co[i] = JsonNumbers.ToDouble(a[i]);
                c.CloseOut = co; // the compiler uses it only when it has exactly two entries
            }
            if (Has(o, "items"))
            {
                foreach (var it in Arr(o["items"], "items")) c.Items.Add(ReadItem(it));
            }
            return c;
        }

        public static LevelData LoadLevel(string json)
        {
            var o = Obj(ParseToken(json), "level");
            var d = new LevelData
            {
                Id = Str(o, "id"),
                Name = Str(o, "name", ""),
                Sky = Str(o, "sky", ""),
                Water = Str(o, "water", ""),
                Dark = Flag(o, "dark"),
            };
            if (Has(o, "chunks"))
            {
                foreach (var c in Arr(o["chunks"], "chunks")) d.Chunks.Add(ReadChunk(c));
            }
            return d;
        }

        private static List<string> Strings(JObject o, string key)
        {
            var list = new List<string>();
            if (!Has(o, key)) return list;
            foreach (var t in Arr(o[key], key)) list.Add((string)t);
            return list;
        }

        public static CampaignData LoadCampaign(string json)
        {
            var o = Obj(ParseToken(json), "campaign");
            return new CampaignData
            {
                Campaign = Strings(o, "campaign"),
                Bonus = Strings(o, "bonus"),
                EndlessPool = Strings(o, "endlessPool"),
            };
        }

        // --- replays ----------------------------------------------------------------

        public static Replay LoadReplay(string json)
        {
            var o = Obj(ParseToken(json), "replay");
            var r = new Replay
            {
                Version = Has(o, "version") ? Int(o, "version") : 2,
                Level = Str(o, "level"),
                Seed = OptLong(o, "seed"),
                Tuning = ReadTuning(o["tuning"]),
                Name = Has(o, "name") ? (string)o["name"] : null,
                About = Has(o, "about") ? (string)o["about"] : null,
            };
            if (r.Version != 2) throw new FormatException("unsupported replay version " + r.Version);
            foreach (var f in Arr(o["frames"], "frames"))
            {
                var a = Arr(f, "frame");
                if (a.Count != 4) throw new FormatException("a frame has 4 numbers at " + a.Path);
                r.Frames.Add(new Frame(Int(a[0]), Int(a[1]), Int(a[2]), Int(a[3])));
            }
            if (Has(o, "revives"))
            {
                r.Revives = new List<int>();
                foreach (var t in Arr(o["revives"], "revives")) r.Revives.Add(Int(t));
            }
            if (Has(o, "checkpoints"))
            {
                r.Checkpoints = new List<Checkpoint>();
                foreach (var t in Arr(o["checkpoints"], "checkpoints"))
                {
                    var c = Obj(t, "checkpoint");
                    r.Checkpoints.Add(new Checkpoint
                    {
                        Tick = Int(c, "tick"),
                        S = Num(c, "s"),
                        V = Num(c, "v"),
                        Theta = Num(c, "theta"),
                        Gap = Num(c, "gap"),
                        Points = Num(c, "points"),
                        Coins = Num(c, "coins"),
                        Mode = ParseMode(Str(c, "mode")),
                    });
                }
            }
            var e = Obj(o["expect"], "expect");
            r.Expect = new ReplayExpect
            {
                Ticks = Int(e, "ticks"),
                S = Num(e, "s"),
                Score = (long)Num(e, "score"),
                Coins = Num(e, "coins"),
                Mode = ParseMode(Str(e, "mode")),
                Cause = ParseCause(Str(e, "cause", "")),
            };
            return r;
        }

        /// <summary>Writes a replay in the web format (readable by the web build's replay import).</summary>
        public static string ReplayToJson(Replay r)
        {
            var o = new JObject();
            o["version"] = r.Version;
            o["level"] = r.Level;
            if (r.Seed.HasValue) o["seed"] = r.Seed.Value;
            o["tuning"] = TuningToJson(r.Tuning);
            var frames = new JArray();
            foreach (var f in r.Frames) frames.Add(new JArray(f.Carve100, f.Spin, f.Flags, f.Count));
            o["frames"] = frames;
            if (r.Revives != null && r.Revives.Count > 0) o["revives"] = new JArray(r.Revives);
            if (r.Name != null) o["name"] = r.Name;
            if (r.About != null) o["about"] = r.About;
            if (r.Checkpoints != null)
            {
                var cps = new JArray();
                foreach (var c in r.Checkpoints)
                {
                    cps.Add(new JObject
                    {
                        { "tick", c.Tick },
                        { "s", new JRaw(JsonNumbers.Format(c.S)) },
                        { "v", new JRaw(JsonNumbers.Format(c.V)) },
                        { "theta", new JRaw(JsonNumbers.Format(c.Theta)) },
                        { "gap", new JRaw(JsonNumbers.Format(c.Gap)) },
                        { "points", new JRaw(JsonNumbers.Format(c.Points)) },
                        { "coins", new JRaw(JsonNumbers.Format(c.Coins)) },
                        { "mode", ModeName(c.Mode) },
                    });
                }
                o["checkpoints"] = cps;
            }
            o["expect"] = new JObject
            {
                { "ticks", r.Expect.Ticks },
                { "s", new JRaw(JsonNumbers.Format(r.Expect.S)) },
                { "score", r.Expect.Score },
                { "coins", new JRaw(JsonNumbers.Format(r.Expect.Coins)) },
                { "mode", ModeName(r.Expect.Mode) },
                { "cause", CauseName(r.Expect.Cause) },
            };
            return o.ToString(Formatting.None);
        }

        public static List<ReplayIndexEntry> LoadReplayIndex(string json)
        {
            var list = new List<ReplayIndexEntry>();
            foreach (var t in Arr(ParseToken(json), "replay index"))
            {
                var o = Obj(t, "replay index entry");
                list.Add(new ReplayIndexEntry
                {
                    File = Str(o, "file"),
                    Level = Str(o, "level"),
                    Seed = OptLong(o, "seed"),
                    About = Str(o, "about", ""),
                    Ticks = Int(o, "ticks"),
                    S = Num(o, "s"),
                    Score = (long)Num(o, "score"),
                    Coins = Num(o, "coins"),
                    Mode = ParseMode(Str(o, "mode")),
                    Cause = ParseCause(Str(o, "cause", "")),
                });
            }
            return list;
        }
    }
}
