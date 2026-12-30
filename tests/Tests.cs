using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace UmiguriTools
{
    static class Tests
    {
        static string root;
        static GamePaths P;
        static int failed, passed;

        static void Check(bool ok, string what)
        {
            if (ok) passed++; else { failed++; Console.WriteLine("FAIL  " + what); }
        }

        static void New()
        {
            root = Path.Combine(Path.GetTempPath(), "umiguri-tools-test", Guid.NewGuid().ToString("N"));
            P = new GamePaths(root);
            Directory.CreateDirectory(P.Music);
            File.WriteAllText(Path.Combine(root, "UMIGURI.exe"), "");
        }

        static string F(string rel, string content)
        {
            string p = Path.Combine(P.Music, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            File.WriteAllText(p, content, new UTF8Encoding(false));
            return p;
        }

        static string Sus(string title, string id, object diff, string wave, bool marker = true, string notes = "")
        {
            return (marker ? "This chart is created for Project Sekai, patched with PjskSUSPatcher.\n" : "")
                + "#TITLE \"" + title + "\"\n#ARTIST \"ナユタン星人\"\n"
                + (diff == null ? "" : "#DIFFICULTY " + diff + "\n") + "#PLAYLEVEL 9\n#SONGID \"" + id + "\"\n#WAVE \"" + wave + "\"\n#BPM01: 152\n"
                + "#0041" + title.Length + ":1" + notes + "\n";
        }

        static readonly string[] Names = { "easy", "normal", "hard", "expert", "master" };

        static void SekaiSong(string dir, string title, string id, params int[] diffs)
        {
            for (int i = 0; i < 5; i++) F(dir + "\\" + title + " " + Names[i] + ".sus", Sus(title, id, diffs[i], "a.mp3", true, Names[i]));
            F(dir + "\\a.mp3", "audio");
        }

        static List<Song> Scan() { return new Scanner(P, null).Scan().Songs; }
        static Song One(string name) { return Scan().Single(s => s.Name == name); }
        static string Diffs(Song s) { return string.Join("", s.Direct.OrderBy(c => c.Diff).Select(c => c.Diff.ToString())); }

        static Dictionary<string, string> Snapshot()
        {
            return Directory.GetFiles(P.Music, "*", SearchOption.AllDirectories).ToDictionary(f => f, f => Convert.ToBase64String(File.ReadAllBytes(f)));
        }

        static bool SameAs(Dictionary<string, string> a)
        {
            var b = Snapshot();
            return a.Count == b.Count && a.All(k => b.ContainsKey(k.Key) && b[k.Key] == k.Value);
        }

        static void Mapping()
        {
            New();
            SekaiSong(@"PJ\エイリアン", "エイリアン", "246", 0, 1, 2, 3, 4);
            var before = Snapshot();
            Song s = One("エイリアン");
            Check(s.Status == SongStatus.Map, "master=4 is mappable, was " + s.Status);
            new Worker(P).Map(s);
            s = One("エイリアン");
            Check(Diffs(s) == "01235" && s.Status == SongStatus.Ok, "mapped to 01235, was " + Diffs(s) + " " + s.Status);
            string master = s.Direct.Single(c => c.Diff == 5).Path;
            Check(File.ReadAllText(master) == Encoding.UTF8.GetString(Convert.FromBase64String(before[master])).Replace("#DIFFICULTY 4", "#DIFFICULTY 5"), "only the difficulty changed");
            Check(Journal.UndoLast(P).Count == 0 && SameAs(before), "undo restores every byte");

            New();
            SekaiSong(@"PJ\Shifted", "Shifted", "1", 0, 0, 1, 2, 3);
            new Worker(P).Map(One("Shifted"));
            Check(Diffs(One("Shifted")) == "01235", "wrong numbers are corrected from the file names");

            New();
            F(@"Chuni\We\we.sus", Sus("We", "w", "4:蔵☆5", "a.mp3", false)); F(@"Chuni\We\a.mp3", "x");
            F(@"Chuni\Maybe\m.sus", Sus("Maybe", "m", 4, "a.mp3", false)); F(@"Chuni\Maybe\a.mp3", "x");
            F(@"Chuni\Normal\expert.sus", Sus("Nrm", "n", 2, "a.mp3", false)); F(@"Chuni\Normal\master.sus", Sus("Nrm", "n", 3, "a.mp3", false, "2")); F(@"Chuni\Normal\a.mp3", "x");
            Check(One("We").Status == SongStatus.Ok, "real WORLD'S END is left alone");
            Check(One("Maybe").Status == SongStatus.Check && !One("Maybe").CanMap, "lone 4 is uncertain");
            Check(One("Normal").Status == SongStatus.Ok, "native expert/master names are left alone");

            New();
            SekaiSong(@"PJ\App", "App", "7", 0, 1, 2, 3, 4);
            F(@"PJ\App\App append.sus", Sus("App", "7", 5, "a.mp3", true, "append"));
            Check(One("App").MapBlocked && !One("App").CanMap, "master and append collide, nothing is mapped");

            New();
            string p = F(@"PJ\Sjis\x master.sus", "");
            File.WriteAllBytes(p, Encoding.GetEncoding(932).GetBytes(Sus("曲名テスト", "5", 4, "音.mp3").Replace("\n", "\r\n")));
            F(@"PJ\Sjis\音.mp3", "x");
            Song j = One("Sjis");
            Check(j.Title == "曲名テスト" && j.Status == SongStatus.Map, "Shift-JIS and CRLF file is read, was " + j.Status);
            new Worker(P).Map(j);
            Check(Encoding.GetEncoding(932).GetString(File.ReadAllBytes(p)).Contains("#DIFFICULTY 5\r\n#PLAYLEVEL"), "Shift-JIS file keeps its encoding");
        }

        static void Repairing()
        {
            New();
            F(@"PJ\Bla\Bla master.sus", Sus("Bla", "9", 4, "a.mp3", true, "m"));
            F(@"PJ\Bla\sub\Bla easy.sus", Sus("Bla", "9", 0, "a.mp3", true, "e"));
            F(@"PJ\Bla\x\y\Bla hard.sus", Sus("Bla", "9", 2, "a.mp3", true, "h"));
            F(@"PJ\Bla\x\a.mp3", "audio");
            var before = Snapshot();
            Song s = One("Bla");
            Check(s.Status == SongStatus.MapRepair && s.ToCopy.Count == 2, "charts in subfolders are found, was " + s.Status + " " + s.ToCopy.Count);
            new Worker(P).Repair(s);
            Check(Diffs(One("Bla")) == "024" && !One("Bla").CanRepair && One("Bla").CanMap, "repair alone copies and does not map");
            Journal.UndoLast(P);
            Check(SameAs(before), "undo removes copies");
            var w = new Worker(P); w.MapAndRepair(One("Bla"));
            s = One("Bla");
            Check(w.Report.Errors.Count == 0 && Diffs(s) == "025" && s.Status == SongStatus.Ok, "combined run, was " + Diffs(s) + " " + s.Status + string.Join(";", w.Report.Errors));
            Check(File.Exists(Path.Combine(s.Dir, "a.mp3")) && File.Exists(Path.Combine(s.Dir, @"sub\Bla easy.sus")), "audio is copied up, sources stay");
            Check(s.ToCopy.Count == 0 && s.Notes.Count == 0, "second scan does not offer the copies again");
            Journal.UndoLast(P);
            Check(SameAs(before), "undo of the combined run");

            New();
            F(@"PJ\Split\easy\a.sus", Sus("Split", "3", 0, "a.mp3", true, "1")); F(@"PJ\Split\easy\a.mp3", "x");
            F(@"PJ\Split\hard\a.sus", Sus("Split", "3", 2, "a.mp3", true, "2")); F(@"PJ\Split\hard\a.mp3", "x");
            s = One("Split");
            Check(s.ToCopy.Count == 2 && s.CopyTarget.Values.Distinct().Count() == 2, "same file names in two subfolders do not overwrite each other");
            new Worker(P).MapAndRepair(s);
            Check(Diffs(One("Split")) == "02", "split song is merged, was " + Diffs(One("Split")));

            New();
            SekaiSong("Flat", "Flat", "1", 0, 1, 2, 3, 4);
            SekaiSong(@"PJ\Pack\Deep1", "Deep1", "2", 0, 1, 2, 3, 4);
            SekaiSong(@"PJ\Pack\Deep2", "Deep2", "3", 0, 1, 2, 3, 4);
            before = Snapshot();
            w = new Worker(P); foreach (Song x in Scan()) w.MapAndRepair(x);
            var after = Scan();
            Check(w.Report.Errors.Count == 0 && after.Count == 3 && after.All(x => x.Depth == 2 && x.Status == SongStatus.Ok), "wrong depth is corrected: " + string.Join(", ", after.Select(x => Scanner.Rel(x.Dir, P.Music) + " " + x.Status)));
            Journal.UndoLast(P);
            Check(SameAs(before), "undo moves folders back");

            New();
            F(@"PJ\Ext\Ext master.sus", Sus("Ext", "3", 5, "song.wav")); F(@"PJ\Ext\song.ogg", "x"); F(@"PJ\Ext\other.mp3", "x");
            s = One("Ext");
            Check(s.AudioFixes.Count == 1 && !s.AudioMissing, "same name with another extension is used");
            new Worker(P).Repair(s);
            Check(One("Ext").Direct[0].Wave == "song.ogg" && One("Ext").Status == SongStatus.Ok, "audio entry is rewritten");
        }

        static void Broken()
        {
            New();
            F(@"PJ\NoAudio\n master.sus", Sus("NoAudio", "3", 4, "a.mp3"));
            F(@"PJ\Empty\n master.sus", Sus("Empty", "4", 5, "a.mp3")); F(@"PJ\Empty\a.mp3", "");
            F(@"EXAMPLE\Silent\mas.ugc", "@VER\t4\n@TITLE\tSilent\n@DIFF\t3\n@SONGID\ts\n@BGM\t\n@JACKET\t\n");
            var before = Snapshot();
            Check(One("NoAudio").Status == SongStatus.Broken && One("Empty").Status == SongStatus.Broken, "missing and empty audio is broken");
            Check(One("Silent").Status == SongStatus.Ok, "silent ugc example is not broken");
            var w = new Worker(P); foreach (Song x in Scan().Where(x => x.AudioMissing)) w.MoveToBroken(x);
            string moved = Path.Combine(P.Data, @"_broken-songs\PJ\NoAudio");
            Check(Directory.Exists(moved) && !Directory.Exists(Path.Combine(P.Music, @"PJ\NoAudio")), "broken song is moved next to music");
            Check(One("NoAudio").InBroken && One("NoAudio").Status == SongStatus.Broken, "broken folder is scanned too");
            File.WriteAllText(Path.Combine(moved, "a.mp3"), "x");
            Check(One("NoAudio").Status == SongStatus.Fixed, "fixed song is recognised");
            new Worker(P).MoveBack(One("NoAudio"));
            Check(!One("NoAudio").InBroken && One("NoAudio").Genre == "PJ", "fixed song moves back");
            Journal.UndoLast(P); File.Delete(Path.Combine(moved, "a.mp3")); Journal.UndoLast(P);
            Check(SameAs(before), "both moves can be undone");
        }

        static void Duplicates()
        {
            New();
            SekaiSong(@"A\One", "One", "1", 0, 1, 2, 3, 4);
            SekaiSong(@"B\One copy", "One", "1", 0, 1, 2, 3, 5);
            SekaiSong(@"B\Other", "Other", "1", 0, 1, 2, 3, 5);
            SekaiSong(@"B\Alone", "Alone", "77", 0, 1, 2, 3, 5);
            Song s = One("One");
            Check(s.Duplicates.Single(d => d.Other.Name == "One copy").Reason.Key == "dup.same", "copy is found although one is mapped");
            Check(s.Duplicates.Single(d => d.Other.Name == "Other").Reason.Key == "dup.id", "id clash is found");
            Check(One("Alone").Duplicates.Count == 0, "unique song is not marked");
        }

        static void Finder()
        {
            New();
            var hits = new List<string>();
            var shares = new List<double>();
            GameFinder.Walk(Path.GetDirectoryName(root), hits.Add, (x, d) => shares.Add(x), CancellationToken.None);
            Check(shares.SequenceEqual(shares.OrderBy(x => x)) && shares.Last() <= 1.0001, "search progress only grows");
            Check(hits.Contains(root), "folder walk finds the game");
            Check(GameFinder.FromInside(P.Music) == root, "data\\music leads to the game folder");
        }

        static void Languages()
        {
            foreach (var t in L.Table)
            {
                Check(t.Value.Length == L.Codes.Length && t.Value.All(x => x.Length > 0), "all languages have " + t.Key);
                Func<string, string> holes = x => string.Join("", System.Text.RegularExpressions.Regex.Matches(x, @"\{\d\}").Cast<object>().Select(m => m.ToString()).Distinct().OrderBy(m => m));
                Check(t.Value.All(x => holes(x) == holes(t.Value[0])), "same placeholders in " + t.Key);
            }
            foreach (string f in Directory.GetFiles("src", "*.cs").Where(f => !f.EndsWith("Lang.cs")))
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), "(?:L\\.T|new Msg|Say)\\(\"([^\"]+)\"\\s*[,)]"))
                    Check(L.Table.ContainsKey(m.Groups[1].Value), f + " uses unknown text " + m.Groups[1].Value);
            foreach (SongStatus s in Enum.GetValues(typeof(SongStatus))) Check(L.Table.ContainsKey("st." + s), "text for status " + s);

            New();
            var shares = new List<double>();
            SekaiSong(@"A\One", "One", "1", 0, 1, 2, 3, 4); SekaiSong(@"A\Two", "Two", "2", 0, 1, 2, 3, 4);
            new Scanner(P, (x, d) => shares.Add(x)).Scan();
            Check(shares.SequenceEqual(shares.OrderBy(x => x)) && shares.Last() > 0.4 && shares.Last() <= 1.0001, "scan progress grows");
        }

        static IEnumerable<Control> AllControls(Control c)
        {
            return c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(AllControls(x)));
        }

        static void Shot(string file, string lang, string game)
        {
            L.Use("en");
            if (game == null)
            {
                New();
                SekaiSong(@"Project Sekai\エイリアンエイリアン", "エイリアンエイリアン", "246", 0, 1, 2, 3, 4);
                SekaiSong(@"Project Sekai\ロキ", "ロキ", "4", 0, 1, 2, 3, 5);
                SekaiSong(@"Vocaloid\ロキ (2)", "ロキ", "4", 0, 1, 2, 3, 5);
                F(@"Project Sekai\Tell Your World\Tell Your World master.sus", Sus("Tell Your World", "1", 4, "a.mp3", true, "m"));
                F(@"Project Sekai\Tell Your World\charts\Tell Your World easy.sus", Sus("Tell Your World", "1", 0, "a.mp3", true, "e"));
                F(@"Project Sekai\Tell Your World\charts\a.mp3", "x");
                F(@"Project Sekai\No Audio\No Audio master.sus", Sus("No Audio", "8", 4, "vs_0008.mp3"));
                F(@"Chuni\Maybe\m.sus", Sus("Maybe", "m", 4, "a.mp3", false)); F(@"Chuni\Maybe\a.mp3", "x");
                game = root;
            }
            Application.EnableVisualStyles();
            bool searching = game == "search";     // the real start-up, caught while it searches
            var form = new MainForm(searching ? null : game) { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000) };
            form.Show();
            for (int i = 0; i < (searching ? 8 : 40); i++) { Application.DoEvents(); Thread.Sleep(50); }
            // Switch with songs loaded, the way a user does it.
            if (!searching) AllControls(form).OfType<ComboBox>().Single(c => c.Items.Contains("Français")).SelectedIndex = Array.IndexOf(L.Codes, lang);
            Application.DoEvents();
            var view = AllControls(form).OfType<ListView>().Single();
            Console.WriteLine("Focus on list: " + (form.ContainsFocus ? view.Focused.ToString() : "window not active"));
            if (view.Items.Count > 2) { view.Items[2].Selected = true; Application.DoEvents(); }
            using (var bmp = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                bmp.Save(file);
            }
            form.Close();
        }

        [STAThread]
        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (args.Length > 0) { Shot(args[0], args.Length > 1 ? args[1] : "en", args.Length > 2 ? args[2] : null); return 0; }
            foreach (Action t in new Action[] { Mapping, Repairing, Broken, Duplicates, Finder, Languages })
                try { t(); } catch (Exception ex) { failed++; Console.WriteLine("ERROR " + t.Method.Name + ": " + ex); }
            Console.WriteLine(passed + " passed, " + failed + " failed");
            return failed;
        }
    }
}
