using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace UmiguriTools
{
    /// <summary>Folder layout of one UMIGURI installation.</summary>
    public class GamePaths
    {
        public readonly string Root, Data, Music, Broken, Backup;

        public GamePaths(string root)
        {
            Root = root;
            Data = Path.Combine(root, "data");
            Music = Path.Combine(Data, "music");
            // Next to music, not inside it: the game would show a folder inside music as a genre.
            Broken = Path.Combine(Data, "_broken-songs");
            Backup = Path.Combine(Data, "_umiguri-tools-backup");
        }
    }

    public class CopyPlan { public string From, To; }
    public class HeaderPlan { public Chart Chart; public string Field, Value; }      // Field: m.audio, m.cover, m.id

    public class DuplicateRef { public Song Other; public Msg Reason; }

    public enum SongStatus { Ok, Fixed, Map, Repair, MapRepair, Broken, Check, Incomplete }

    public class Song
    {
        public string Dir, Base, Genre, Name, Title, Artist;
        public int Depth;                 // 2 is correct: music\genre\song
        public bool InBroken;
        public bool ContainsOtherSongs;
        public List<Chart> Direct = new List<Chart>();
        public List<Chart> ToCopy = new List<Chart>();
        public Dictionary<Chart, string> CopyTarget = new Dictionary<Chart, string>();
        public List<CopyPlan> FileCopies = new List<CopyPlan>();
        public List<HeaderPlan> HeaderFixes = new List<HeaderPlan>();
        public List<string> Missing = new List<string>();        // m.audio, m.cover, m.id, m.level, m.diff
        public List<string> Files = new List<string>();
        public List<string> AudioFiles = new List<string>();     // names of usable audio right in the song folder
        public Dictionary<Chart, string> WantedAudio = new Dictionary<Chart, string>();
        public List<string> WantedCovers = new List<string>();
        public string MoveTo;             // set when the folder sits at the wrong depth
        public bool AudioMissing;
        public bool MapBlocked;
        public List<Msg> Problems = new List<Msg>();
        public List<Msg> Notes = new List<Msg>();
        public List<DuplicateRef> Duplicates = new List<DuplicateRef>();

        public IEnumerable<Chart> AllCharts { get { return Direct.Concat(ToCopy); } }
        public bool CanMap { get { return !MapBlocked && AllCharts.Any(c => c.NeedsMap && !c.Uncertain); } }
        public bool CanMapUncertain { get { return !MapBlocked && AllCharts.Any(c => c.NeedsMap && c.Uncertain); } }
        public bool CanRepair { get { return ToCopy.Count + FileCopies.Count + HeaderFixes.Count > 0 || MoveTo != null; } }
        /// <summary>The audio file all charts play, null when they differ or the file is missing.</summary>
        public string CurrentAudio
        {
            get
            {
                var used = Direct.Select(c => AudioFiles.FirstOrDefault(f => string.Equals(f, c.Wave, StringComparison.OrdinalIgnoreCase))).Distinct().ToList();
                return used.Count == 1 ? used[0] : null;
            }
        }
        public bool HasSus { get { return Direct.Any(c => !c.IsUgc); } }
        public bool HasUgc { get { return Direct.Any(c => c.IsUgc); } }
        /// <summary>With a difficulty used twice it is unclear which number the UGC should get.</summary>
        public bool CanConvert { get { return HasSus && !MapBlocked && Direct.All(c => c.IsUgc || c.Effective != null); } }
        /// <summary>The folder can be moved without taking other songs or the whole library along.</summary>
        public bool Movable { get { return Depth > 0 && !ContainsOtherSongs; } }

        public SongStatus Status
        {
            get
            {
                if (AudioMissing) return SongStatus.Broken;
                if (InBroken) return CanRepair ? SongStatus.Repair : SongStatus.Fixed;
                if (CanMap && CanRepair) return SongStatus.MapRepair;
                if (CanMap) return SongStatus.Map;
                if (CanRepair) return SongStatus.Repair;
                if (CanMapUncertain || Problems.Count > 0) return SongStatus.Check;
                if (Missing.Count > 0) return SongStatus.Incomplete;
                return SongStatus.Ok;
            }
        }
    }

    public class ScanResult
    {
        public List<Song> Songs = new List<Song>();
        public List<string> Errors = new List<string>();
    }

    public class Scanner
    {
        public static readonly string[] AudioExt = { ".wav", ".ogg", ".mp3", ".mp4", ".m4a", ".aac", ".flac", ".webm" };
        public static readonly string[] ImageExt = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".dds", ".webp" };
        public const string NoGenre = "Unsorted";

        class Node
        {
            public string Dir;
            public List<string> Files = new List<string>();
            public List<Chart> Charts = new List<Chart>();
            public List<Node> Children = new List<Node>();
            public IEnumerable<Node> Tree() { return new[] { this }.Concat(Children.SelectMany(c => c.Tree())); }
        }

        readonly GamePaths paths;
        readonly Action<double, string> progress;   // share done from 0 to 1, current folder
        double done;
        readonly ScanResult result = new ScanResult();

        public Scanner(GamePaths paths, Action<double, string> progress)
        {
            this.paths = paths;
            this.progress = progress ?? ((share, dir) => { });
        }

        public ScanResult Scan()
        {
            var bases = new[] { paths.Music, paths.Broken }.Where(Directory.Exists).ToList();
            foreach (string b in bases) Collect(Load(b, 1.0 / bases.Count), b, 0);
            FindDuplicates(result.Songs);
            foreach (Song s in result.Songs) TakeFromTwins(s);
            result.Songs = result.Songs.OrderBy(s => s.Genre).ThenBy(s => s.Name).ToList();
            return result;
        }

        /// <summary>Scans one song folder again, used between repair and map.</summary>
        public Song Rescan(string dir, string baseDir)
        {
            Collect(Load(dir, 1), baseDir, DepthOf(dir, baseDir));
            return result.Songs.FirstOrDefault(s => string.Equals(s.Dir, dir, StringComparison.OrdinalIgnoreCase));
        }

        static int DepthOf(string dir, string baseDir)
        {
            return Rel(dir, baseDir).Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries).Length;
        }

        public static string Rel(string path, string baseDir)
        {
            return path.Length <= baseDir.Length ? "" : path.Substring(baseDir.Length).TrimStart('\\');
        }

        /// <summary>Each folder hands its share of the progress on to its subfolders.</summary>
        Node Load(string dir, double share)
        {
            progress(done, dir);
            var n = new Node { Dir = dir };
            try
            {
                n.Files = Directory.GetFiles(dir).ToList();
                foreach (string f in n.Files.Where(Chart.IsChartFile))
                {
                    try { n.Charts.Add(Chart.Load(f)); }
                    catch (Exception ex) { result.Errors.Add(f + ": " + ex.Message); }
                }
                var subs = Directory.GetDirectories(dir).Where(d => (File.GetAttributes(d) & FileAttributes.ReparsePoint) == 0).ToList();
                foreach (string d in subs) n.Children.Add(Load(d, share / subs.Count));
                if (subs.Count == 0) done += share;
            }
            catch (Exception ex) { result.Errors.Add(dir + ": " + ex.Message); }
            return n;
        }

        void Collect(Node n, string baseDir, int depth)
        {
            var direct = n.Charts.Where(c => !c.Disabled).ToList();
            var below = n.Children.SelectMany(c => c.Tree()).SelectMany(x => x.Charts).ToList();

            if (direct.Count > 0)
            {
                // Files loose in music itself say nothing about the genres below them.
                var own = depth == 0 ? new List<Chart>() : below.Where(b => direct.Any(d => d.SameSong(b))).ToList();
                bool others = depth == 0 || below.Any(b => !own.Contains(b));
                Add(n, baseDir, depth, direct, own.Concat(n.Charts.Where(c => c.Disabled)).ToList(), others);
                foreach (Node child in n.Children) CollectOthers(child, baseDir, depth + 1, own);
                return;
            }
            // No chart here, but every chart below is the same song: a song split over subfolders.
            if (depth >= 2 && below.Any(b => !b.Disabled) && below.All(b => below[0].SameSong(b)))
            {
                Add(n, baseDir, depth, direct, below, false);
                return;
            }
            foreach (Node child in n.Children) Collect(child, baseDir, depth + 1);
        }

        void CollectOthers(Node n, string baseDir, int depth, List<Chart> taken)
        {
            foreach (Node x in n.Tree()) x.Charts.RemoveAll(taken.Contains);
            Collect(n, baseDir, depth);
        }

        void Add(Node n, string baseDir, int depth, List<Chart> direct, List<Chart> nested, bool others)
        {
            Chart first = direct.Concat(nested).First();
            string rel = Rel(n.Dir, baseDir);
            var s = new Song
            {
                Dir = n.Dir, Base = baseDir, Depth = depth, ContainsOtherSongs = others,
                InBroken = baseDir == paths.Broken,
                Name = depth == 0 ? L.T("loose") : Path.GetFileName(n.Dir),
                Genre = depth >= 2 ? rel.Split('\\')[0] : "",
                Title = first.Title, Artist = first.Artist, Direct = direct
            };
            var files = n.Tree().SelectMany(x => x.Files).ToList();
            if (depth == 0) files = n.Files;
            PlanCharts(s, nested);
            s.Files = files;
            s.AudioFiles = files.Where(f => Same(Path.GetDirectoryName(f), s.Dir) && IsAudio(f)).Select(f => Path.GetFileName(f)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
            PlanFiles(s, files);
            PlanCover(s, files);
            PlanIds(s);
            if (s.AllCharts.Any(c => c.Level.Length == 0)) s.Missing.Add("m.level");
            if (s.Direct.Any(c => c.Diff == null)) s.Missing.Add("m.diff");
            PlanPlacement(s);
            result.Songs.Add(s);
        }

        // ---- difficulties and misplaced charts -------------------------------------------------

        static void PlanCharts(Song s, List<Chart> nested)
        {
            // Copies that already sit in the song folder are of no interest.
            var known = new HashSet<string>(s.Direct.Select(c => c.BodyHash));
            nested = nested.Where(c => known.Add(c.BodyHash)).ToList();
            var all = s.Direct.Concat(nested).ToList();

            AssignDifficulties(s, all);

            foreach (var g in nested.GroupBy(c => c.Effective))
            {
                string where = string.Join(", ", g.Select(c => Rel(c.Path, s.Dir)));
                if (g.Key == null)
                    s.Problems.Add(new Msg("p.nodiff", where));
                else if (s.Direct.Any(d => d.Effective == g.Key))
                    s.Notes.Add(new Msg("n.other", Difficulty.Name(g.Key), where));
                else if (g.Count() > 1)
                    s.Problems.Add(new Msg("p.many", Difficulty.Name(g.Key), where));
                else
                    s.ToCopy.Add(g.First());
            }

            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Chart c in s.ToCopy)
            {
                string name = c.Disabled ? c.FileName.Substring(0, c.FileName.Length - 4) : c.FileName;
                string to = Path.Combine(s.Dir, name);
                for (int i = 2; File.Exists(to) || used.Contains(to); i++)
                    to = Path.Combine(s.Dir, Path.GetFileNameWithoutExtension(name) + " (" + i + ")" + Path.GetExtension(name));
                used.Add(to);
                s.CopyTarget[c] = to;
            }

            foreach (var g in s.Direct.Where(c => c.Effective != null).GroupBy(c => c.SongId + "\n" + c.Effective).Where(g => g.Count() > 1))
            {
                s.MapBlocked = true;
                s.Problems.Add(new Msg("p.taken", Difficulty.Name(g.First().Effective), string.Join(", ", g.Select(c => c.FileName))));
            }
            foreach (Chart c in s.Direct.Where(c => c.Effective == null))
                s.Problems.Add(new Msg("p.nodiff", c.FileName));
            if (s.CanMapUncertain)
                s.Problems.Add(new Msg("p.we"));
            if (s.Direct.Select(c => c.SongId).Distinct().Count() > 1 && s.Direct.All(c => c.Effective != Difficulty.WorldsEnd))
                s.Problems.Add(new Msg("p.ids", string.Join(", ", s.Direct.Select(c => c.SongId.Length == 0 ? "-" : c.SongId).Distinct())));
        }

        static void AssignDifficulties(Song s, List<Chart> all)
        {
            var sus = all.Where(c => !c.IsUgc).ToList();
            var tokens = sus.Select(c => c.NameToken).Where(t => t != null).Distinct().ToList();
            string genre = Chart.Norm(s.Genre);
            bool sekai = sus.Any(c => c.SekaiMarker) || genre.Contains("sekai") || genre.Contains("pjsk")
                || tokens.Count(t => t == "easy" || t == "normal" || t == "hard") >= 2;

            // File names decide only when they tell the charts apart. A single name may just be the song title.
            var directSus = s.Direct.Where(c => !c.IsUgc).ToList();
            bool useNames = sekai && tokens.Count >= 2 && sus.All(c => c.NameToken != null)
                && directSus.Select(c => c.NameToken).Distinct().Count() == directSus.Count;

            foreach (Chart c in sus)
            {
                if (c.HasWorldsEndAttribute) continue;
                if (useNames) { c.Effective = Difficulty.FromSekaiName(c.NameToken); continue; }
                if (c.Diff == null && sekai) { c.Effective = Difficulty.FromSekaiName(c.NameToken); continue; }
                if (c.Diff != Difficulty.WorldsEnd) continue;

                c.Effective = Difficulty.Ultima;
                // A real WORLD'S END needs its own song id, so sharing one with a normal chart proves a wrong number.
                bool sharesId = c.SongId.Length > 0 && all.Any(o => o != c && o.SongId == c.SongId && o.Diff != null && o.Diff != Difficulty.WorldsEnd);
                c.Uncertain = !(sekai || sharesId);
            }
        }

        // ---- audio and cover -------------------------------------------------------------------

        static bool IsAudio(string f) { return Usable(f, AudioExt); }
        static bool IsImage(string f) { return Usable(f, ImageExt); }

        static bool Usable(string f, string[] ext)
        {
            return ext.Contains(Path.GetExtension(f).ToLowerInvariant()) && File.Exists(f) && new FileInfo(f).Length > 0;
        }

        static string Resolve(string dir, string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            try { string p = Path.GetFullPath(Path.Combine(dir, name)); return File.Exists(p) ? p : null; }
            catch (Exception) { return null; }     // illegal characters in the header
        }

        static string SafeName(string name)
        {
            return name.Substring(name.LastIndexOfAny(new[] { '\\', '/' }) + 1);
        }

        static void PlanFiles(Song s, List<string> files)
        {
            var audio = files.Where(IsAudio).ToList();
            var found = new Dictionary<Chart, string>();
            var open = new List<Chart>();

            foreach (Chart c in s.AllCharts)
            {
                if (c.IsUgc && c.Wave.Length == 0) continue;     // silent on purpose, like the bundled examples
                string p = Resolve(c.Dir, c.Wave);
                if (p != null && IsAudio(p)) found[c] = p;
                else open.Add(c);
            }
            if (open.Count > 0) s.Missing.Add("m.audio");
            foreach (Chart c in open)
            {
                string want = SafeName(c.Wave);
                string stem = want.Contains(".") ? want.Substring(0, want.LastIndexOf('.')) : want;
                string p = audio.FirstOrDefault(a => Same(Path.GetFileName(a), want))
                    ?? (stem.Length > 0 ? audio.FirstOrDefault(a => Same(Path.GetFileNameWithoutExtension(a), stem)) : null)
                    ?? found.Where(f => s.Direct.Contains(f.Key) || s.ToCopy.Contains(f.Key)).Select(f => f.Value).FirstOrDefault()
                    ?? (audio.Select(a => Path.GetFileName(a).ToLowerInvariant()).Distinct().Count() == 1 ? audio[0] : null);
                if (p != null) found[c] = p;
                else
                {
                    s.AudioMissing = true;
                    s.WantedAudio[c] = c.Wave;
                    s.Problems.Add(new Msg("p.audio", c.FileName, c.Wave.Length == 0 ? "-" : c.Wave));
                }
            }
            if (s.AudioMissing && audio.Count > 1) s.Problems.Add(new Msg("p.otheraudio", audio.Count));
            foreach (var f in found)
            {
                bool copied = s.ToCopy.Contains(f.Key);
                if (!copied && !open.Contains(f.Key)) continue;  // already correct
                string name = Path.GetFileName(f.Value);
                PlanFileCopy(s, f.Value);
                if (!Same(name, f.Key.Wave)) s.HeaderFixes.Add(new HeaderPlan { Chart = f.Key, Field = "m.audio", Value = name });
            }

        }

        static void PlanCover(Song s, List<string> files)
        {
            var images = files.Where(IsImage).ToList();
            var here = s.AllCharts.ToDictionary(c => c, c => { string p = Resolve(c.Dir, c.Jacket); return p != null && IsImage(p) ? p : null; });
            if (here.Any(h => h.Value == null)) s.Missing.Add("m.cover");
            foreach (Chart c in s.AllCharts)
            {
                bool copied = s.ToCopy.Contains(c);
                if (here[c] != null && !copied) continue;
                string want = SafeName(c.Jacket), stem = want.Contains(".") ? want.Substring(0, want.LastIndexOf('.')) : want;
                string p = here[c]
                    ?? images.FirstOrDefault(i => Same(Path.GetFileName(i), want))
                    ?? (stem.Length > 0 ? images.FirstOrDefault(i => Same(Path.GetFileNameWithoutExtension(i), stem)) : null)
                    ?? here.Values.FirstOrDefault(v => v != null)
                    ?? (images.Select(i => Path.GetFileName(i).ToLowerInvariant()).Distinct().Count() == 1 ? images[0] : null);
                if (p == null)
                {
                    if (want.Length > 0 && !s.WantedCovers.Contains(c.Jacket)) s.WantedCovers.Add(c.Jacket);
                    continue;
                }
                PlanFileCopy(s, p);
                if (!Same(Path.GetFileName(p), c.Jacket)) s.HeaderFixes.Add(new HeaderPlan { Chart = c, Field = "m.cover", Value = Path.GetFileName(p) });
            }
            foreach (string w in s.WantedCovers) s.Notes.Add(new Msg("n.cover", w));
        }

        /// <summary>The game groups difficulties by song id, so every chart needs one.</summary>
        static void PlanIds(Song s)
        {
            var empty = s.AllCharts.Where(c => c.SongId.Length == 0).ToList();
            if (empty.Count == 0) return;
            s.Missing.Add("m.id");
            Chart known = s.AllCharts.FirstOrDefault(c => c.SongId.Length > 0 && c.Effective != Difficulty.WorldsEnd);
            string id = known != null ? known.SongId : "umt-" + Hash(s.Title + "\n" + s.Artist + "\n" + s.Name);
            foreach (Chart c in empty)     // WORLD'S END must not share the id
                s.HeaderFixes.Add(new HeaderPlan { Chart = c, Field = "m.id", Value = c.Effective == Difficulty.WorldsEnd ? id + "-we" : id });
        }

        static string Hash(string text)
        {
            using (var sha = System.Security.Cryptography.SHA1.Create())
                return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text))).Replace("-", "").Substring(0, 12).ToLowerInvariant();
        }

        /// <summary>A second copy of the same song may still have the file. Only an exact file name counts.</summary>
        static void TakeFromTwins(Song s)
        {
            var files = s.Duplicates.Where(d => d.Reason.Key == "dup.same" || d.Reason.Key == "dup.song").SelectMany(d => d.Other.Files).ToList();
            if (files.Count == 0) return;
            foreach (var w in s.WantedAudio.ToList())
            {
                string p = files.FirstOrDefault(f => Same(Path.GetFileName(f), w.Value) && IsAudio(f));
                if (p == null) continue;
                PlanFileCopy(s, p);
                s.WantedAudio.Remove(w.Key);
                s.Problems.RemoveAll(m => m.Key == "p.audio" && (string)m.Args[0] == w.Key.FileName);
            }
            s.AudioMissing = s.WantedAudio.Count > 0;
            if (!s.AudioMissing) s.Problems.RemoveAll(m => m.Key == "p.otheraudio");
            foreach (string w in s.WantedCovers.ToList())
            {
                string p = files.FirstOrDefault(f => Same(Path.GetFileName(f), w) && IsImage(f));
                if (p == null) continue;
                PlanFileCopy(s, p);
                s.WantedCovers.Remove(w);
                s.Notes.RemoveAll(m => m.Key == "n.cover" && (string)m.Args[0] == w);
            }
        }

        static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

        static void PlanFileCopy(Song s, string from)
        {
            string to = Path.Combine(s.Dir, Path.GetFileName(from));
            // An empty file of that name is what made it unusable, so it may be replaced.
            if (File.Exists(to) && new FileInfo(to).Length > 0) return;
            if (!s.FileCopies.Any(f => Same(f.To, to))) s.FileCopies.Add(new CopyPlan { From = from, To = to });
        }

        void PlanPlacement(Song s)
        {
            if (s.InBroken || s.Depth == 2) return;
            if (!s.Movable)
            {
                s.Problems.Add(new Msg(s.Depth < 2 ? "p.loose" : "p.deep"));
                return;
            }
            s.MoveTo = FreeDir(Path.Combine(s.Base, s.Depth == 1 ? NoGenre : s.Genre, s.Name));
        }

        public static string FreeDir(string dir)
        {
            string r = dir;
            for (int i = 2; Directory.Exists(r) || File.Exists(r); i++) r = dir + " (" + i + ")";
            return r;
        }

        // ---- duplicates ------------------------------------------------------------------------

        static void FindDuplicates(List<Song> songs)
        {
            Link(songs, s => s.Direct.Concat(s.ToCopy).Select(c => c.BodyHash), "dup.same");
            Link(songs, s => Ids(s).Where(i => Chart.Norm(s.Title).Length > 0).Select(i => i + "\n" + Chart.Norm(s.Title)), "dup.song");
            Link(songs, s => Chart.Norm(s.Title).Length == 0 ? new string[0] : new[] { Chart.Norm(s.Title) + "\n" + Chart.Norm(s.Artist) }, "dup.title");
            Link(songs, Ids, "dup.id");
        }

        static IEnumerable<string> Ids(Song s)
        {
            return s.AllCharts.Select(c => c.SongId).Where(i => i.Length > 0);
        }

        static void Link(List<Song> songs, Func<Song, IEnumerable<string>> keys, string reason)
        {
            var map = new Dictionary<string, List<Song>>();
            foreach (Song s in songs)
                foreach (string k in keys(s).Distinct())
                {
                    List<Song> l;
                    if (!map.TryGetValue(k, out l)) map[k] = l = new List<Song>();
                    l.Add(s);
                }
            foreach (var l in map.Values)
                foreach (Song a in l)
                    foreach (Song b in l)
                        if (a != b && !a.Duplicates.Any(d => d.Other == b)) a.Duplicates.Add(new DuplicateRef { Other = b, Reason = new Msg(reason) });
        }
    }
}
