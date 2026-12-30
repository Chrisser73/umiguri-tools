using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace UmiguriTools
{
    /// <summary>
    /// Converts SUS (rev2) to UMIGURI Chart v9. Header and notes follow what Margrete 1.9.3 writes for the same file.
    /// Where Margrete silently drops notes, this converter refuses the chart instead, so nothing gets lost unnoticed.
    /// </summary>
    public class SusConverter
    {
        /// <summary>The chart cannot be converted without losing something.</summary>
        public class Refused : Exception
        {
            public readonly Msg Reason;
            public Refused(string key, params object[] args) : base(key) { Reason = new Msg(key, args); }
        }

        class Note
        {
            public int Tick, Lane, Width, Type, Til;
            public char Channel;
        }

        class Block                       // a note line, its child lines and an optional AIR on top
        {
            public Note Start, End;
            public string Head;
            public List<string> Children = new List<string>();
            public bool HasAir;
            public List<KeyValuePair<Note, string>> Air = new List<KeyValuePair<Note, string>>();
        }

        const string Digits62 = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
        const int Beat = 480;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        readonly Dictionary<string, string> header = new Dictionary<string, string>();
        readonly Dictionary<string, double> bpms = new Dictionary<string, double>();
        readonly SortedDictionary<int, double> lengths = new SortedDictionary<int, double> { { 0, 4 } };
        readonly List<string[]> data = new List<string[]>();          // bar, channel, values, timeline
        readonly List<string[]> timelines = new List<string[]>();     // id, definition
        readonly Dictionary<char, List<Note>> notes = new Dictionary<char, List<Note>>();
        readonly List<int> barStart = new List<int>();
        int ticksPerBeat = Beat, mainTimeline;
        bool click = true;

        /// <param name="difficulty">Difficulty to write, already mapped to UMIGURI numbers.</param>
        public static string Convert(string sus, int difficulty)
        {
            var c = new SusConverter();
            c.Read(sus.TrimStart('\uFEFF'));
            return c.Write(difficulty);
        }

        // ---- reading ---------------------------------------------------------------------------

        void Read(string text)
        {
            int baseBar = 0, til = 0;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                Match m = Regex.Match(line, @"^#(\d{3})([0-9A-Za-z]{2,3})\s*:\s*(.*)$");
                if (m.Success)
                {
                    int bar = int.Parse(m.Groups[1].Value) + baseBar;
                    string channel = m.Groups[2].Value.ToLowerInvariant(), value = m.Groups[3].Value.Trim().Trim('"');
                    if (channel == "02") lengths[bar] = Number(value, line);
                    else data.Add(new[] { bar.ToString(), channel, Regex.Replace(value, @"\s", ""), til.ToString() });
                    continue;
                }
                m = Regex.Match(line, @"^#([A-Za-z0-9]+)[ \t:]\s*(.*)$");
                if (!m.Success) continue;
                string key = m.Groups[1].Value.ToUpperInvariant(), val = m.Groups[2].Value.Trim().Trim('"').Trim();
                if (key == "REQUEST") Request(val);
                else if (key == "MEASUREBS") baseBar = (int)Number(val, line);
                else if (key == "HISPEED") til = TimelineId(val);
                else if (key == "MEASUREHS") mainTimeline = TimelineId(val);
                else if (key.Length == 5 && key.StartsWith("BPM")) bpms[key.Substring(3)] = Number(val, line);
                else if (key.Length == 5 && key.StartsWith("TIL")) timelines.Add(new[] { key.Substring(3), val });
                else header[key] = val;
            }

            int last = data.Select(d => int.Parse(d[0])).Concat(lengths.Keys).DefaultIfEmpty(0).Max();
            for (int bar = 0, tick = 0; bar <= last + 1; bar++) { barStart.Add(tick); tick += BarTicks(bar); }

            foreach (string[] d in data)
            {
                char kind = d[1][0];
                if (kind < '1' || kind > '5') continue;
                bool longNote = kind >= '2' && kind <= '4';
                if (d[1].Length != (longNote ? 3 : 2)) throw new Refused("c.syntax", "#" + int.Parse(d[0]).ToString("000") + d[1]);
                List<Note> list;
                if (!notes.TryGetValue(kind, out list)) notes[kind] = list = new List<Note>();
                Pairs(d, (tick, type, width) =>
                {
                    int w = Base36(width), t = Base36(type);
                    if (w < 1 || w > 16) throw new Refused("c.note", Where(tick), type.ToString() + width);
                    list.Add(new Note { Tick = tick, Lane = Base36(d[1][1]), Width = w, Type = t, Channel = longNote ? d[1][2] : ' ', Til = int.Parse(d[3]) });
                });
            }
        }

        void Pairs(string[] d, Action<int, char, char> each)
        {
            int bar = int.Parse(d[0]), n = d[2].Length / 2;
            if (d[2].Length % 2 != 0) throw new Refused("c.syntax", "#" + bar.ToString("000") + d[1]);
            for (int i = 0; i < n; i++)
                if (d[2][2 * i] != '0') each(barStart[bar] + (int)((long)BarTicks(bar) * i / n), d[2][2 * i], d[2][2 * i + 1]);
        }

        void Request(string val)
        {
            Match m = Regex.Match(val, @"^(\S+)\s+(.+)$");
            if (!m.Success) return;
            if (m.Groups[1].Value == "ticks_per_beat") ticksPerBeat = Math.Max(1, (int)Number(m.Groups[2].Value, val));
            if (m.Groups[1].Value == "metronome") click = !m.Groups[2].Value.StartsWith("disabled");
        }

        static double Number(string s, string line)
        {
            double v;
            if (!double.TryParse(s, NumberStyles.Float, Inv, out v)) throw new Refused("c.syntax", line);
            return v;
        }

        static int Base36(char c)
        {
            int v = Digits62.IndexOf(char.ToUpperInvariant(c));
            return v < 0 ? 0 : v;
        }

        static int TimelineId(string s)
        {
            int v;
            return int.TryParse(s, out v) ? v : s.Aggregate(0, (a, c) => a * 36 + Base36(c));
        }

        int BarTicks(int bar)
        {
            return (int)Math.Round(lengths.Last(l => l.Key <= bar).Value * Beat);
        }

        int BarOf(int tick)
        {
            int lo = 0, hi = barStart.Count - 1;
            while (lo < hi) { int mid = (lo + hi + 1) / 2; if (barStart[mid] <= tick) lo = mid; else hi = mid - 1; }
            return lo;
        }

        string Where(int tick) { int b = BarOf(tick); return b + "'" + (tick - barStart[b]); }

        // ---- notes -----------------------------------------------------------------------------

        List<Note> Of(char kind) { List<Note> l; return notes.TryGetValue(kind, out l) ? l : new List<Note>(); }

        static string Place(Note n) { return Digits62[n.Lane + 16].ToString() + Digits62[n.Width]; }

        static bool Overlap(Note a, Note b) { return a.Tick == b.Tick && a.Lane < b.Lane + b.Width && b.Lane < a.Lane + a.Width; }

        static bool SamePlace(Note a, Note b) { return a.Tick == b.Tick && a.Lane == b.Lane && a.Width == b.Width; }

        List<Block> Blocks()
        {
            var blocks = new List<Block>();
            string[] taps = { null, "t{0}", "x{0}U", "f{0}A", "d{0}", "x{0}C", "x{0}D" };
            foreach (var g in Of('1').GroupBy(n => n.Tick))
            {
                var here = g.OrderBy(n => n.Lane).ToList();
                for (int i = 1; i < here.Count; i++)
                    if (Overlap(here[i - 1], here[i])) throw new Refused("c.overlap", Where(g.Key));
                foreach (Note n in here)
                {
                    if (n.Type >= taps.Length) throw new Refused("c.note", Where(n.Tick), "1:" + n.Type);
                    blocks.Add(new Block { Start = n, End = n, Head = string.Format(taps[n.Type], Place(n)) });
                }
            }
            foreach (var chain in Chains('2'))
            {
                if (chain.Any(n => n.Type > 3)) throw new Refused("c.note", Where(chain[0].Tick), "2");
                var b = new Block { Start = chain[0], End = chain.Last(), Head = "h" + Place(chain[0]) };
                b.Children.Add(Offset(chain.Last(), chain[0]) + "s");
                // A HOLD keeps its place, whatever the end marker says.
                b.End = new Note { Tick = chain.Last().Tick, Lane = chain[0].Lane, Width = chain[0].Width };
                blocks.Add(b);
            }
            foreach (var chain in Chains('3'))
            {
                var b = new Block { Start = chain[0], End = chain.Last(), Head = "s" + Place(chain[0]) + "0" };
                SlideChildren(chain, b.Children);
                blocks.Add(b);
            }
            Airs(blocks);
            return blocks;
        }

        static string Offset(Note n, Note start) { return "#" + (n.Tick - start.Tick) + ">"; }

        /// <summary>Start (1) to end (2) per channel. Everything outside such a pair would be lost.</summary>
        List<List<Note>> Chains(char kind)
        {
            var result = new List<List<Note>>();
            foreach (var g in Of(kind).GroupBy(n => n.Channel))
            {
                List<Note> open = null;
                foreach (Note n in g.OrderBy(n => n.Tick).ThenBy(n => n.Type == 2 ? 0 : n.Type == 1 ? 1 : 2))
                {
                    if (n.Type < 1 || n.Type > 5) throw new Refused("c.note", Where(n.Tick), kind + ":" + n.Type);
                    if ((n.Type == 1) != (open == null)) throw new Refused("c.open", Where(n.Tick));
                    if (n.Type == 1) { open = new List<Note> { n }; continue; }
                    if (n.Tick == open.Last().Tick) throw new Refused("c.overlap", Where(n.Tick));
                    open.Add(n);
                    if (n.Type == 2) { result.Add(open); open = null; }
                }
                if (open != null) throw new Refused("c.open", Where(open[0].Tick));
            }
            return result;
        }

        static void SlideChildren(List<Note> chain, List<string> lines)
        {
            Note from = chain[0];
            var control = new List<Note>();
            foreach (Note n in chain.Skip(1))
            {
                if (n.Type == 4) { control.Add(n); continue; }
                if (control.Count > 0) Curve(chain[0], new[] { from }.Concat(control).Concat(new[] { n }).ToList(), lines);
                control.Clear();
                lines.Add(Offset(n, chain[0]) + (n.Type == 5 ? "c" : "s") + Place(n));
                from = n;
            }
        }

        /// <summary>UGC has no Bezier curves. One control point is written per lane or width step.</summary>
        static void Curve(Note start, List<Note> p, List<string> lines)
        {
            const int steps = 4000;
            int lane = p[0].Lane, width = p[0].Width, tick = p[0].Tick;
            for (int i = 1; i < steps; i++)
            {
                double u = (double)i / steps;
                double[] t = p.Select(n => (double)n.Tick).ToArray(), x = p.Select(n => (double)n.Lane).ToArray(), w = p.Select(n => (double)n.Width).ToArray();
                for (int k = p.Count - 1; k > 0; k--)
                    for (int j = 0; j < k; j++) { t[j] += (t[j + 1] - t[j]) * u; x[j] += (x[j + 1] - x[j]) * u; w[j] += (w[j + 1] - w[j]) * u; }
                var n1 = new Note { Tick = (int)t[0], Lane = Step(x[0], lane), Width = Step(w[0], width) };
                if ((n1.Lane == lane && n1.Width == width) || n1.Tick <= tick || n1.Tick >= p.Last().Tick) continue;
                lane = n1.Lane; width = n1.Width; tick = n1.Tick;
                lines.Add(Offset(n1, start) + "c" + Place(n1));
            }
        }

        // The next step counts once it is almost reached, in both directions.
        static int Step(double v, int now) { return v > now ? (int)Math.Floor(v + 0.06) : (int)Math.Ceiling(v - 0.06); }

        void Airs(List<Block> blocks)
        {
            var parents = blocks.ToLookup(b => b.End.Tick);
            var airs = Of('5');
            var used = new HashSet<Note>();

            foreach (var chain in Chains('4'))
            {
                Note s = chain[0];
                Note air = airs.FirstOrDefault(a => SamePlace(a, s) && !used.Contains(a));
                Block parent = Parent(parents, s);
                if (air == null || parent == null) throw new Refused("c.airhold", Where(s.Tick));
                if (chain.Any(n => n.Type > 3)) throw new Refused("c.note", Where(s.Tick), "4");
                used.Add(air);                // the game shows it as plain UP on an AIR-HOLD anyway
                parent.HasAir = true;
                parent.Air.Add(new KeyValuePair<Note, string>(s, "H" + Place(s) + "N"));
                foreach (Note n in chain.Skip(1)) parent.Air.Add(new KeyValuePair<Note, string>(null, Offset(n, s) + "s"));
            }

            string[] dir = { null, "UC", "DC", "UL", "UR", "DL", "DR" };
            foreach (Note a in airs.Where(a => !used.Contains(a)))
            {
                Block parent = Parent(parents, a);
                if (parent == null)
                {
                    // Without any ground note the game ignores it as well.
                    if (parents[a.Tick].Any(b => Overlap(b.End, a))) throw new Refused("c.air", Where(a.Tick));
                    continue;
                }
                if (a.Type >= dir.Length) throw new Refused("c.note", Where(a.Tick), "5:" + a.Type);
                parent.HasAir = true;
                parent.Air.Add(new KeyValuePair<Note, string>(a, "a" + Place(a) + dir[a.Type] + "N"));
            }
        }

        static Block Parent(ILookup<int, Block> parents, Note a)
        {
            return parents[a.Tick].Where(b => !b.HasAir && SamePlace(b.End, a)).OrderBy(b => b.Children.Count > 0 ? 0 : 1).FirstOrDefault();
        }

        // ---- writing ---------------------------------------------------------------------------

        string H(string key) { string v; return header.TryGetValue(key, out v) ? v.Replace('\t', ' ') : ""; }

        static string F(double v) { return v.ToString("0.00000", Inv); }

        string Write(int difficulty)
        {
            var sb = new StringBuilder();
            Action<string[]> add = p => sb.Append(string.Join("\t", p)).Append("\r\n");
            Action<string, string> at = (k, v) => add(new[] { "@" + k, v });

            string level = H("PLAYLEVEL"), attribute = "";
            if (difficulty == Difficulty.WorldsEnd)
            {
                // SUS: 4:<attribute><stars>. UGC keeps the attribute apart and the stars as level.
                Match m = Regex.Match(H("DIFFICULTY"), @"^\d+\s*:\s*([^\s☆★\d])?\s*([☆★]*)\s*(\d*)");
                attribute = m.Groups[1].Value;
                if (m.Groups[3].Value.Length > 0) level = m.Groups[3].Value;
                else if (m.Groups[2].Value.Length > 0) level = m.Groups[2].Value.Length.ToString();
            }
            string offset = H("WAVEOFFSET"), background = H("BACKGROUND");

            sb.Append("' Converted from SUS by Umiguri Tools\r\n");
            at("VER", "9"); at("EXVER", "1"); at("TITLE", H("TITLE")); at("SORT", ""); at("ARTIST", H("ARTIST")); at("DESIGN", H("DESIGNER"));
            at("DIFF", difficulty.ToString()); at("LEVEL", level);
            if (attribute.Length > 0) at("WEATTR", attribute);
            at("CONST", F(0)); at("SONGID", H("SONGID")); at("BGM", H("WAVE")); at("BGMOFS", F(offset.Length == 0 ? 0 : Number(offset, "#WAVEOFFSET " + offset)));
            add(new[] { "@BGMPRV", F(0), F(0) });
            at("JACKET", H("JACKET")); at("BGIMG", background.Length > 0 ? background : H("MOVIE"));
            add(new[] { "@BGMODE", "PASSIVE", "FALSE" });
            at("FLDCOL", "-1"); at("FLDIMG", "");
            foreach (string f in new[] { "DIFFTTL FALSE", "SOFFSET TRUE", "CLICK " + (click ? "TRUE" : "FALSE"), "EXLONG FALSE", "BGMWCMP FALSE", "HIPRECISION TRUE", "EXFIELD FALSE" })
                add(new[] { "@FLAG", f.Split(' ')[0], f.Split(' ')[1] });
            add(new[] { "@ATINFO", "AUTHORS", "" }); add(new[] { "@ATINFO", "SITES", "" });
            at("DLURL", ""); at("COPYRIGHT", ""); add(new[] { "@LICENSE", "", "" });
            at("TICKS", Beat.ToString());

            foreach (var l in lengths)
            {
                int den = 4;
                while (den < 128 && l.Value * den / 4 != Math.Floor(l.Value * den / 4)) den *= 2;
                double num = l.Value * den / 4;
                if (num < 1 || num != Math.Floor(num)) throw new Refused("c.meter", l.Key, l.Value);
                add(new[] { "@BEAT", l.Key.ToString(), num.ToString(Inv), den.ToString() });
            }

            var tempo = new List<KeyValuePair<int, double>>();
            foreach (string[] d in data.Where(x => x[1] == "08"))
            {
                int bar = int.Parse(d[0]), n = d[2].Length / 2;
                for (int i = 0; i < n; i++)
                {
                    string id = d[2].Substring(2 * i, 2).ToUpperInvariant();
                    double bpm;
                    if (id == "00") continue;
                    if (!bpms.TryGetValue(id, out bpm)) throw new Refused("c.syntax", "#BPM" + id);
                    tempo.Add(new KeyValuePair<int, double>(barStart[bar] + (int)((long)BarTicks(bar) * i / n), bpm));
                }
            }
            tempo = tempo.OrderBy(t => t.Key).ToList();
            if (tempo.Count == 0 || tempo[0].Key > 0) tempo.Insert(0, new KeyValuePair<int, double>(0, tempo.Count == 0 ? 120 : tempo[0].Value));
            foreach (var t in tempo) add(new[] { "@BPM", Where(t.Key), F(t.Value) });

            var speeds = from t in timelines
                         from Match m in Regex.Matches(t[1], @"(\d+)\s*'\s*(\d+)\s*:\s*(-?\d+(?:\.\d+)?)")
                         let tick = (long)int.Parse(m.Groups[2].Value) * Beat / ticksPerBeat
                         orderby int.Parse(m.Groups[1].Value), tick, TimelineId(t[0])
                         select new[] { "@TIL", TimelineId(t[0]).ToString(), m.Groups[1].Value + "'" + tick, F(double.Parse(m.Groups[3].Value, Inv)) };
            foreach (string[] s in speeds) add(s);
            at("MAINTIL", mainTimeline.ToString());
            sb.Append("@ENDHEAD\r\n\r\n");

            int til = 0;
            Action<Note, string> line = (n, text) =>
            {
                if (n.Til != til) { til = n.Til; at("USETIL", til.ToString()); }
                sb.Append('#').Append(Where(n.Tick)).Append(':').Append(text).Append("\r\n");
            };
            foreach (Block b in Blocks().OrderBy(b => b.Start.Tick).ThenBy(b => b.Start.Lane))
            {
                line(b.Start, b.Head);
                foreach (string c in b.Children) sb.Append(c).Append("\r\n");
                foreach (var a in b.Air)
                    if (a.Key != null) line(a.Key, a.Value); else sb.Append(a.Value).Append("\r\n");
            }
            return sb.ToString();
        }
    }
}
