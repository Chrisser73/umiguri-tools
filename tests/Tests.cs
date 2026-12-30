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
                + "#TITLE \"" + title + "\"\n#ARTIST \"デモ\"\n"
                + (diff == null ? "" : "#DIFFICULTY " + diff + "\n") + "#PLAYLEVEL 9\n#SONGID \"" + id + "\"\n#WAVE \"" + wave + "\"\n#BPM01: 152\n"
                + "#JACKET \"j.png\"\n" + "#0041" + title.Length + ":1" + notes + "\n";
        }

        static readonly string[] Names = { "easy", "normal", "hard", "expert", "master" };

        static void SekaiSong(string dir, string title, string id, params int[] diffs)
        {
            for (int i = 0; i < 5; i++) F(dir + "\\" + title + " " + Names[i] + ".sus", Sus(title, id, diffs[i], "a.mp3", true, Names[i]));
            F(dir + "\\a.mp3", "audio");
        }

        // Most tests are not about covers, so every song folder gets one.
        static void Covers()
        {
            foreach (string d in Directory.GetDirectories(P.Music, "*", SearchOption.AllDirectories).Where(d => Directory.GetFiles(d).Any(Chart.IsChartFile)))
                if (!File.Exists(d + "\\j.png") && !File.Exists(d + "\\nocover")) File.WriteAllText(d + "\\j.png", "img");
        }

        static List<Song> Scan() { Covers(); return new Scanner(P, null).Scan().Songs; }
        static Song One(string name) { return Scan().Single(s => s.Name == name); }
        static string Diffs(Song s) { return string.Join("", s.Direct.OrderBy(c => c.Diff).Select(c => c.Diff.ToString())); }

        static Dictionary<string, string> Snapshot()
        {
            return Directory.GetFiles(P.Music, "*", SearchOption.AllDirectories).Where(f => !f.EndsWith("j.png")).ToDictionary(f => f, f => Convert.ToBase64String(File.ReadAllBytes(f)));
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
            Check(s.HeaderFixes.Count == 1 && !s.AudioMissing, "same name with another extension is used");
            new Worker(P).Repair(s);
            Check(One("Ext").Direct[0].Wave == "song.ogg" && One("Ext").Status == SongStatus.Ok, "audio entry is rewritten");
        }

        static void Broken()
        {
            New();
            F(@"PJ\NoAudio\n master.sus", Sus("NoAudio", "3", 4, "a.mp3"));
            F(@"PJ\Empty\n master.sus", Sus("Empty", "4", 5, "a.mp3")); F(@"PJ\Empty\a.mp3", "");
            F(@"EXAMPLE\Silent\mas.ugc", "@VER\t4\n@TITLE\tSilent\n@DIFF\t3\n@SONGID\ts\n@BGM\t\n@LEVEL\t1\n@JACKET\tj.png\n");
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

        // Reference files were written by Margrete 1.9.3 from the same SUS files.
        static string Canon(string ugc)
        {
            string til = "0";
            var head = new List<string>(); var blocks = new List<string>();
            foreach (string l in ugc.Replace("\r", "").Split('\n').Where(l => l.Length > 0 && !l.StartsWith("'")))
            {
                if (l.StartsWith("@USETIL")) til = l.Split('\t')[1];
                else if (l.StartsWith("@")) head.Add(l);
                else if (l.Contains(">")) blocks[blocks.Count - 1] += " " + l;
                else blocks.Add("[" + til + "] " + l);
            }
            return string.Join("\n", head) + "\n" + string.Join("\n", blocks.OrderBy(b => b, StringComparer.Ordinal));
        }

        static void Golden()
        {
            CompareGolden(@"tests\golden");
            foreach (string f in Directory.GetFiles(@"tests\refused", "*.sus"))
            {
                bool refused = false;
                try { SusConverter.Convert(File.ReadAllText(f), 3); } catch (SusConverter.Refused) { refused = true; }
                Check(refused, "chart that would lose notes is refused: " + Path.GetFileName(f));
            }
        }

        static void Converting()
        {
            New();
            SekaiSong(@"PJ\Conv", "Conv", "9", 0, 1, 2, 3, 4);
            foreach (string f in Directory.GetFiles(Path.Combine(P.Music, @"PJ\Conv"), "*.sus")) File.WriteAllText(f, File.ReadAllText(f).Replace("#0041", "#BPM01: 150\n#00008: 01\n#00110: 14\n;"));
            var before = Snapshot();
            var w = new Worker(P); w.Convert(One("Conv"));
            Song s = One("Conv");
            Check(w.Report.Errors.Count == 0 && w.Report.Converted == 5 && Diffs(s) == "01235" && !s.HasSus && s.Status == SongStatus.Ok, "converted song has all five difficulties, was " + Diffs(s) + " " + s.Status + string.Join(";", w.Report.Errors));
            Check(s.Direct.All(c => c.Title == "Conv" && c.SongId == "9" && c.Wave == "a.mp3" && c.Jacket == "j.png" && c.Level == "9"), "header survives");
            Check(Journal.UndoLast(P).Count == 0 && SameAs(before), "undo brings the sus files back");

            string hard = Path.Combine(P.Music, @"PJ\Conv\Conv hard.sus");
            File.AppendAllText(hard, "#00530a: 14\n");
            before = Snapshot();
            w = new Worker(P); w.Convert(One("Conv"));
            Check(w.Report.Errors.Count == 1 && w.Report.Converted == 0 && SameAs(before), "one bad chart leaves the whole song alone");
            Check(SusConverter.Convert("#DIFFICULTY 4:狂☆5\n#00010:14", 4).Contains("@LEVEL\t5\r\n@WEATTR\t狂\r\n"), "WORLD'S END attribute and stars");
        }

        static void AudioSwitch()
        {
            New();
            SekaiSong(@"PJ\Vocal", "Vocal", "1", 0, 1, 2, 3, 5);
            F(@"PJ\Vocal\u.ugc", "@TITLE\tVocal\r\n@DIFF\t4\r\n@LEVEL\t5\r\n@SONGID\t1we\r\n@BGM\ta.mp3\r\n@BGMOFS\t0.50000\r\n@JACKET\tj.png\r\n");
            F(@"PJ\Vocal\初音 solo.mp3", "other"); F(@"PJ\Vocal\empty.mp3", ""); F(@"PJ\Vocal\sub\far.mp3", "x");
            Song s = One("Vocal");
            Check(string.Join("|", s.AudioFiles) == "a.mp3|初音 solo.mp3" && s.CurrentAudio == "a.mp3", "choices are the usable files next to the charts, was " + string.Join("|", s.AudioFiles));
            var before = Snapshot();
            var w = new Worker(P); w.SwitchAudio(s, "初音 solo.mp3");
            var after = Snapshot();
            s = One("Vocal");
            Check(w.Report.Errors.Count == 0 && w.Report.Fixed == 6 && s.Direct.All(c => c.Wave == "初音 solo.mp3") && s.CurrentAudio == "初音 solo.mp3", "all six charts play the other file");
            Check(before.All(b => Encoding.UTF8.GetString(Convert.FromBase64String(b.Value)).Replace("a.mp3", "初音 solo.mp3") == Encoding.UTF8.GetString(Convert.FromBase64String(after[b.Key]))), "nothing but the audio entry changes");
            Check(Journal.UndoLast(P).Count == 0 && SameAs(before), "undo brings the old audio back");

            w = new Worker(P); w.SwitchAudio(One("Vocal"), "gone.mp3");
            Check(w.Report.Errors.Count == 1 && SameAs(before), "a missing file changes nothing");

            string one = Path.Combine(P.Music, @"PJ\Vocal\Vocal easy.sus");
            File.WriteAllText(one, File.ReadAllText(one).Replace("a.mp3", "初音 solo.mp3"));
            Check(One("Vocal").CurrentAudio == null, "charts with different audio have no common file");
            w = new Worker(P); w.SwitchAudio(One("Vocal"), "a.mp3");
            Check(w.Report.Fixed == 1 && One("Vocal").CurrentAudio == "a.mp3", "charts with different audio can be aligned");

            File.Delete(Path.Combine(P.Music, @"PJ\Vocal\a.mp3"));
            Check(One("Vocal").CurrentAudio == null, "missing audio is not shown as current");
            new Worker(P).SwitchAudio(One("Vocal"), "初音 solo.mp3");
            Check(!One("Vocal").AudioMissing, "switching also helps a song whose audio is gone");
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr w, IntPtr dc, int flags);

        /// <summary>Clicks a button in the real window and answers the question. Returns the text of the question.</summary>
        static string ClickAndAnswer(Button b, string answer)
        {
            string asked = null;
            using (var t = new System.Windows.Forms.Timer { Interval = 100 })
            {
                t.Tick += (s, e) =>
                {
                    Form d = Application.OpenForms.Cast<Form>().FirstOrDefault(f => !(f is MainForm));
                    if (d == null || asked != null) return;
                    asked = AllControls(d).OfType<Label>().Single().Text;
                    AllControls(d).OfType<Button>().Single(x => x.Text == answer).PerformClick();
                };
                t.Start();
                b.PerformClick();
            }
            Check(asked != null, "the question was asked for " + b.Text);
            Wait(40);
            return asked ?? "";
        }

        static MainForm Open()
        {
            // DoEvents would drop the context after each call, and the window code after an await would run on another thread.
            WindowsFormsSynchronizationContext.AutoInstall = false;
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            var form = new MainForm(root) { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000) };
            form.Show();
            Wait(30);
            return form;
        }

        static void Wait(int n) { for (int i = 0; i < n; i++) { Application.DoEvents(); Thread.Sleep(50); } }

        static void AudioSwitchInWindow()
        {
            New();
            L.Use("en");
            SekaiSong(@"PJ\Vocal", "Vocal", "1", 0, 1, 2, 3, 5); F(@"PJ\Vocal\b.mp3", "other");
            SekaiSong(@"PJ\Other", "Other", "2", 0, 1, 2, 3, 5);
            Covers();
            var before = Snapshot();
            using (MainForm form = Open())
            {
                var view = AllControls(form).OfType<ListView>().Single();
                var button = AllControls(form).OfType<Button>().Single(b => b.Text == "Switch audio");
                Func<ComboBox> box = () => button.Parent.Controls.OfType<ComboBox>().Single();
                Check(!button.Enabled && !box().Enabled, "no song selected, nothing to switch");
                view.Items.Cast<ListViewItem>().Single(i => i.Text == "Other").Selected = true;
                Check((string)box().SelectedItem == "a.mp3" && !box().Enabled && !button.Enabled, "a single audio file cannot be switched");
                view.Items.Cast<ListViewItem>().Single(i => i.Text == "Vocal").Selected = true;
                Check((string)box().SelectedItem == "a.mp3" && box().Enabled && !button.Enabled, "current audio is preselected");
                box().SelectedItem = "b.mp3";
                Check(button.Enabled && SameAs(before), "choosing alone changes nothing");
                ClickAndAnswer(button, "Yes");
                Check(One("Vocal").CurrentAudio == "b.mp3" && One("Other").CurrentAudio == "a.mp3", "only the selected song is switched");
                Check(view.SelectedItems.Count == 1 && view.SelectedItems[0].Text == "Vocal" && (string)box().SelectedItem == "b.mp3" && !button.Enabled, "song stays selected and shows the new audio");
                ClickAndAnswer(AllControls(form).OfType<Button>().Single(b => b.Text == "Undo"), "Yes");
                Check(SameAs(before) && (string)box().SelectedItem == "a.mp3", "undo in the window works");
                form.Close();
            }
        }

        static void DeleteAndMovedOut()
        {
            New();
            L.Use("de");
            SekaiSong(@"PJ\Keep", "Keep", "1", 0, 1, 2, 3, 5); SekaiSong(@"PJ\Gone", "Gone", "2", 0, 1, 2, 3, 5);
            F(@"PJ\NoAudio\n master.sus", Sus("NoAudio", "3", 5, "a.mp3")); F(@"Loose\n master.sus", Sus("Loose", "4", 5, "a.mp3"));
            Covers();
            foreach (string n in new[] { "NoAudio", "Loose" }) new Worker(P).MoveToBroken(One(n));
            Check(Scan().Count(s => s.InBroken) == 2, "two songs are moved out");
            var before = Snapshot();
            using (MainForm form = Open())
            {
                var view = AllControls(form).OfType<ListView>().Single();
                var box = AllControls(form).OfType<CheckBox>().Single();
                Func<string, Button> button = t => AllControls(form).OfType<Button>().Single(b => b.Text.StartsWith(t));
                Func<string, ListViewItem> row = t => view.Items.Cast<ListViewItem>().SingleOrDefault(i => i.Text == t);
                Check(box.Text == "Ausgelagerte anzeigen (2)" && !box.Checked && view.Items.Count == 2, "moved out songs are hidden at first, but counted");
                Check(!button("Löschen").Enabled && !button("Zurück").Enabled, "nothing checked, nothing to delete");

                row("Gone").Checked = true;
                string asked = ClickAndAnswer(button("Löschen (1)"), "Nein");
                Check(asked.Contains("Gone") && !asked.Contains("Keep"), "the question names the songs");
                Check(SameAs(before), "answering no deletes nothing");
                AllControls(form).OfType<TextBox>().Single(t => !t.Multiline).Text = "Keep";
                Check(!button("Löschen").Enabled, "a song hidden by the search cannot be deleted");
                AllControls(form).OfType<TextBox>().Single(t => !t.Multiline).Text = "";
                ClickAndAnswer(button("Löschen (1)"), "Ja");
                Check(row("Gone") == null && row("Keep") != null && !Directory.Exists(Path.Combine(P.Music, @"PJ\Gone")), "the checked song is deleted, the other one stays");
                ClickAndAnswer(button("Rückgängig"), "Ja");
                Check(row("Gone") != null && SameAs(before), "a deleted song can be brought back");

                box.Checked = true;
                Check(view.Items.Count == 4 && row("NoAudio").SubItems[0].ForeColor != row("Keep").SubItems[0].ForeColor && !row("NoAudio").Checked, "moved out songs are shown in grey");
                row("NoAudio").Checked = row("Loose").Checked = true;
                Check(button("Zurück").Text.EndsWith("(2)"), "songs that are still broken can go back as well");
                box.Checked = false;
                Check(!button("Zurück").Enabled, "hidden songs are never touched");
                box.Checked = true;
                ClickAndAnswer(button("Zurück"), "Ja");
                Check(Directory.Exists(Path.Combine(P.Music, @"PJ\NoAudio")) && Directory.Exists(Path.Combine(P.Music, "Loose")), "they return to where they came from");
                Check(box.Text.EndsWith("(0)") && row("NoAudio").SubItems[3].Text == "Kaputt" && row("NoAudio").SubItems[4].Text == "Audio", "they are checked again and show what is missing");
                form.Close();
            }
            L.Use("en");
        }

        static void MissingContent()
        {
            New();
            F(@"Blub\NoCover\n master.sus", Sus("NoCover", "3", 5, "a.mp3")); F(@"Blub\NoCover\a.mp3", "x"); F(@"Blub\NoCover\nocover", "");
            Song s = One("NoCover");
            Check(s.Status == SongStatus.Incomplete && s.Missing.Single() == "m.cover", "missing cover is not broken, was " + s.Status);
            F(@"Blub\NoCover\art\front.jpg", "img");
            s = One("NoCover");
            Check(s.Status == SongStatus.Repair, "the only image can be used");
            new Worker(P).Repair(s);
            s = One("NoCover");
            Check(s.Status == SongStatus.Ok && s.Direct[0].Jacket == "front.jpg" && s.Genre == "Blub", "cover entry is repaired, genre stays");

            New();
            F(@"Blub\Webp\n master.ugc", "@TITLE\tWebp\n@DIFF\t3\n@LEVEL\t13\n@SONGID\tw\n@BGM\ta.mp3\n@JACKET\tc.webp\n"); F(@"Blub\Webp\a.mp3", "x"); F(@"Blub\Webp\c.webp", "img");
            Check(One("Webp").Status == SongStatus.Ok, "webp cover counts, was " + One("Webp").Status);

            New();
            SekaiSong(@"PJ\Full", "Full", "1", 0, 1, 2, 3, 5); SekaiSong(@"Blub\Twin", "Full", "1", 0, 1, 2, 3, 5);
            File.Delete(Path.Combine(P.Music, @"Blub\Twin\a.mp3"));
            s = One("Twin");
            Check(s.Status == SongStatus.Repair && s.Missing.Contains("m.audio"), "audio can come from the duplicate, was " + s.Status);
            new Worker(P).Repair(s);
            Check(One("Twin").Status == SongStatus.Ok && One("Twin").Genre == "Blub" && File.Exists(Path.Combine(P.Music, @"PJ\Full\a.mp3")), "audio copied, both songs complete");

            New();
            F(@"PJ\NoId\n easy.sus", Sus("NoId", "", 0, "a.mp3", true, "1")); F(@"PJ\NoId\n hard.sus", Sus("NoId", "", 2, "a.mp3", true, "2")); F(@"PJ\NoId\a.mp3", "x");
            Check(One("NoId").Missing.Contains("m.id"), "missing song id is found");
            new Worker(P).Repair(One("NoId"));
            s = One("NoId");
            Check(s.Status == SongStatus.Ok && s.Direct.Select(c => c.SongId).Distinct().Count() == 1 && s.Direct[0].SongId.StartsWith("umt-"), "all charts get the same new id");
        }


        static void CompareGolden(string dir)
        {
            // Known differences: Margrete puts 4:X*5 into the attribute unsplit and loses a title behind a BOM.
            Func<string, string, string> trim = (name, x) => string.Join("\n", x.Split('\n').Where(l => !(name == "head" && (l.StartsWith("@LEVEL") || l.StartsWith("@WEATTR"))) && !(name == "rel" && l.StartsWith("@TITLE"))));
            foreach (string f in Directory.GetFiles(dir, "*.sus"))
            {
                string name = Path.GetFileNameWithoutExtension(f), mine;
                string want = Canon(File.ReadAllText(Path.ChangeExtension(f, ".ugc")));
                int diff = int.Parse(System.Text.RegularExpressions.Regex.Match(want, @"@DIFF\t(\d)").Groups[1].Value);
                try { mine = Canon(SusConverter.Convert(ChartText.Decode(File.ReadAllBytes(f)), diff)); }
                catch (SusConverter.Refused ex) { mine = "refused: " + ex.Reason; }
                want = trim(name, want); mine = trim(name, mine);
                if (name == "b1" || name == "b3")       // sampled Bezier curves may differ by a few ticks
                {
                    Func<string, List<string>> places = x => System.Text.RegularExpressions.Regex.Matches(x, @">(\w+)").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).ToList();
                    Func<string, List<int>> ticks = x => System.Text.RegularExpressions.Regex.Matches(x, @"#(\d+)>").Cast<System.Text.RegularExpressions.Match>().Select(m => int.Parse(m.Groups[1].Value)).ToList();
                    Check(places(want).SequenceEqual(places(mine)) && ticks(want).Zip(ticks(mine), (x, y) => Math.Abs(x - y)).Max() <= 3, "curve " + name);
                    continue;
                }
                var a = want.Split('\n'); var b = mine.Split('\n');
                Check(want == mine, "golden " + name + "\n   margrete only: " + string.Join(" | ", a.Except(b).Take(6)) + "\n   mine only: " + string.Join(" | ", b.Except(a).Take(6)));
            }
        }

        static IEnumerable<Control> AllControls(Control c)
        {
            return c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(AllControls(x)));
        }

        static void DemoSus(string dir, string title, string id, string name, int diff, string level)
        {
            F(dir + "\\" + title + " " + name + ".sus", Sus(title, id, diff, "song.mp3", true, name).Replace("#PLAYLEVEL 9", "#PLAYLEVEL " + level));
        }

        static void DemoSet(string dir, string title, string id, int master, params string[] levels)
        {
            for (int i = 0; i < 5; i++) DemoSus(dir, title, id, Names[i], i == 4 ? master : i, levels[i]);
            F(dir + "\\song.mp3", "x");
        }

        static void DemoUgc(string dir, string title, int diff, string level)
        {
            F(dir + "\\" + title + " " + diff + ".ugc", "@TITLE\t" + title + "\n@ARTIST\tデモ\n@DIFF\t" + diff + "\n@LEVEL\t" + level + "\n@SONGID\t" + title + "\n@BGM\tsong.mp3\n@JACKET\tj.png\n");
            F(dir + "\\song.mp3", "x");
        }

        /// <summary>A made-up library that shows every status, both formats, duplicates and songs that were moved out.</summary>
        static void Demo()
        {
            DemoSet(@"Pop\Blue Horizon", "Blue Horizon", "1", 4, "6", "11", "16", "23", "28");              // Map
            F(@"Pop\Blue Horizon\song (solo).mp3", "x"); F(@"Pop\Blue Horizon\song (duet).mp3", "x");
            DemoUgc(@"Pop\City Lights", "City Lights", 2, "9"); DemoUgc(@"Pop\City Lights", "City Lights", 3, "12+"); DemoUgc(@"Pop\City Lights", "City Lights", 5, "14");      // Ok
            DemoUgc(@"Pop\Paper Moon", "Paper Moon", 3, "11"); F(@"Pop\Paper Moon\nocover", "");               // Incomplete
            DemoSet(@"Vocal\桜の約束", "桜の約束", "2", 5, "5", "10", "15", "21", "26");                        // Ok, duplicate
            DemoSet(@"Favorites\桜の約束", "桜の約束", "2", 5, "5", "10", "15", "21", "26");
            DemoSet(@"Vocal\星屑ドライブ", "星屑ドライブ", "3", 4, "7", "13", "18", "25", "30");                 // MapRepair: Easy and the audio are in a subfolder
            Directory.CreateDirectory(Path.Combine(P.Music, @"Vocal\星屑ドライブ\files"));
            foreach (string f in new[] { "星屑ドライブ easy.sus", "song.mp3" }) File.Move(Path.Combine(P.Music, @"Vocal\星屑ドライブ", f), Path.Combine(P.Music, @"Vocal\星屑ドライブ\files", f));
            DemoSus(@"Electro\Neon Parade", "Neon Parade", "4", "expert", 3, "24"); DemoSus(@"Electro\Neon Parade", "Neon Parade", "4", "hard", 2, "17");      // Repair
            F(@"Electro\Neon Parade\audio\song.mp3", "x");
            DemoSus(@"Electro\Silent Sea", "Silent Sea", "5", "master", 5, "27");                                // Broken
            F(@"Electro\Last Wave\m.sus", Sus("Last Wave", "6", 4, "song.mp3", false)); F(@"Electro\Last Wave\song.mp3", "x");      // Check
            DemoSus(@"Electro\Mixed Signals", "Mixed Signals", "Mixed Signals", "hard", 2, "16"); DemoUgc(@"Electro\Mixed Signals", "Mixed Signals", 3, "13");      // both formats
            DemoSus(@"Vocal\Lost Tape", "Lost Tape", "7", "expert", 3, "22");                                    // Broken and moved out
            DemoUgc(@"Electro\Second Chance", "Second Chance", 3, "12");                                         // Fixed
            Covers();
            foreach (string f in new[] { @"Electro\Second Chance", @"Vocal\Lost Tape" })
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(P.Broken, f)));
                Directory.Move(Path.Combine(P.Music, f), Path.Combine(P.Broken, f));
            }
        }

        static void Statuses()
        {
            New();
            Demo();
            var seen = Scan().Select(s => s.Status).Distinct().ToList();
            Check(Enum.GetValues(typeof(SongStatus)).Cast<SongStatus>().All(seen.Contains), "demo library shows every status, was " + string.Join(" ", seen));
        }

        static void Shot(string file, string lang, string game, string song)
        {
            L.Use("en");
            if (game == null)
            {
                New();
                Demo();
                game = root;
            }
            Application.EnableVisualStyles();
            WindowsFormsSynchronizationContext.AutoInstall = false;     // see Open
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            bool searching = game == "search";     // the real start-up, caught while it searches
            var form = new MainForm(searching ? null : game) { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000) };
            form.Show();
            for (int i = 0; i < (searching ? 8 : 40); i++) { Application.DoEvents(); Thread.Sleep(50); }
            // Switch with songs loaded, the way a user does it.
            if (!searching) AllControls(form).OfType<ComboBox>().Single(c => c.Items.Contains("Français (French)")).SelectedIndex = Array.IndexOf(L.Codes, lang);
            Application.DoEvents();
            AllControls(form).OfType<CheckBox>().Single().Checked = true;
            if (!searching) { AllControls(form).OfType<Button>().Single(b => b.Text == L.T("rescan")).PerformClick(); Wait(20); }
            var view = AllControls(form).OfType<ListView>().Single();
            Console.WriteLine("Focus on list: " + (form.ContainsFocus ? view.Focused.ToString() : "window not active"));
            ListViewItem pick = view.Items.Cast<ListViewItem>().FirstOrDefault(x => x.Text == song) ?? view.Items.Cast<ListViewItem>().FirstOrDefault();
            if (song != "Blue Horizon")      // room for the repair plan
            {
                form.Height += 130;
                AllControls(form).OfType<SplitContainer>().Single().SplitterDistance = 380;
            }
            if (pick != null) pick.Selected = true;
            Wait(15);     // Windows fades controls in
            using (var bmp = new Bitmap(form.Width, form.Height))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    IntPtr dc = g.GetHdc();
                    PrintWindow(form.Handle, dc, 2);     // 2: as the desktop draws it, with the real title bar
                    g.ReleaseHdc(dc);
                }
                // The frame around a window is invisible and would show up as a black border.
                int side = (form.Width - form.ClientSize.Width) / 2;
                using (Bitmap cut = bmp.Clone(new Rectangle(side, 0, form.ClientSize.Width, form.Height - side), bmp.PixelFormat)) cut.Save(file);
            }
            form.Close();
        }

        [STAThread]
        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (args.Length == 2 && args[0] == "golden") { CompareGolden(args[1]); Console.WriteLine(passed + " same, " + failed + " different"); return failed; }
            if (args.Length == 2 && args[0] == "demo")        // demo library for the pictures in the READMEs
            {
                if (Directory.Exists(args[1])) throw new IOException(args[1] + " already exists");
                root = args[1]; P = new GamePaths(root);
                Directory.CreateDirectory(P.Music); File.WriteAllText(Path.Combine(root, "UMIGURI.exe"), "");
                Demo();
                return 0;
            }
            if (args.Length > 0) { Shot(args[0], args.Length > 1 ? args[1] : "en", args.Length > 2 ? args[2] : null, args.Length > 3 ? args[3] : "Blue Horizon"); return 0; }
            foreach (Action t in new Action[] { Mapping, Repairing, Broken, Duplicates, Finder, Languages, Golden, Converting, MissingContent, AudioSwitch, AudioSwitchInWindow, DeleteAndMovedOut, Statuses })
                try { t(); } catch (Exception ex) { failed++; Console.WriteLine("ERROR " + t.Method.Name + ": " + ex); }
            Console.WriteLine(passed + " passed, " + failed + " failed");
            return failed;
        }
    }
}
