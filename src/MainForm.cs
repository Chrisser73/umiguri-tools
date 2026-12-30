using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Umiguri Tools")]
[assembly: AssemblyProduct("Umiguri Tools")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyInformationalVersion("1.0.1")]     // shown in the title bar
[assembly: AssemblyCopyright("© 2026 Chrisser73, MIT")]

namespace UmiguriTools
{
    public class MainForm : Form
    {
        static readonly Color Ink = Color.FromArgb(32, 38, 56), Accent = Color.FromArgb(92, 62, 188);

        readonly ComboBox game = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
        readonly ComboBox language = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
        readonly Button search = Btn(), browse = Btn(), rescan = Btn(), all = Btn(), none = Btn();
        readonly ComboBox filter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210 };
        readonly TextBox find = new TextBox { Width = 200 };
        readonly Label gameLabel = new Label { AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
        readonly Label filterLabel = new Label { AutoSize = true, Margin = new Padding(0, 7, 8, 0) };
        readonly Label findLabel = new Label { AutoSize = true, Margin = new Padding(12, 7, 8, 0) };
        readonly Label summary = new Label { AutoSize = true, Margin = new Padding(12, 7, 0, 0) };
        readonly ListView list = new SongList();
        readonly TextBox details = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackColor = Color.White };
        readonly Button map = Btn(), repair = Btn(), both = Btn(), convert = Btn(), toBroken = Btn(), back = Btn(), undo = Btn(), open = Btn(), setAudio = Btn(), delete = Btn();
        readonly CheckBox showMoved = new CheckBox { AutoSize = true, Margin = new Padding(12, 6, 0, 0) };
        readonly ComboBox audio = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340, Margin = new Padding(0, 4, 8, 0) };
        readonly Label audioLabel = new Label { AutoSize = true, Margin = new Padding(0, 7, 8, 0) };
        readonly Label status = new Label { Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };

        readonly TableLayoutPanel content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(14) };
        readonly LoaderPanel loader = new LoaderPanel(Accent) { Dock = DockStyle.Fill, Visible = false };

        static readonly string[] Filters = { "all", "map", "repair", "broken", "check", "dup", "moved", "missing", "sus" };
        static readonly string[] Columns = { "col.song|194", "col.type|78", "col.genre|136", "col.status|130", "col.missing|104", "BASIC|62", "ADVANCED|96", "EXPERT|68", "MASTER|72", "WORLD'S END|118", "ULTIMA|68", "col.dup|129" };
        readonly HashSet<Song> marked = new HashSet<Song>();
        List<Song> songs = new List<Song>();
        List<string> scanErrors = new List<string>();
        CancellationTokenSource driveSearch;
        Msg lastStatus;
        bool busy, writing, filling;
        readonly bool remember;
        int sortColumn = -1;
        bool sortDown;

        public MainForm() : this(null) { }

        /// <summary>The window must not be larger than a small screen.</summary>
        protected override void OnLoad(EventArgs e)
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
            base.OnLoad(e);
        }

        /// <param name="fixedGame">Opens this game without searching and without touching the saved settings.</param>
        public MainForm(string fixedGame)
        {
            remember = fixedGame == null;
            if (remember) L.Use(Settings.Get("language"));
            Text = "Umiguri Tools " + Application.ProductVersion;
            Font = new Font("Segoe UI", 9f);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1440, 830);
            MinimumSize = new Size(900, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(244, 245, 249);
            ForeColor = Ink;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            if (remember) showMoved.Checked = Settings.Get("moved") == "1";
            Build();
            Localize();

            Shown += async (s, e) =>
            {
                if (fixedGame != null) AddGame(fixedGame); else await FindGames();
                await SelectFirstGame();
            };
            FormClosing += (s, e) =>
            {
                if (writing) e.Cancel = true;     // never stop in the middle of a change
                else if (driveSearch != null) driveSearch.Cancel();
            };
        }

        static Button Btn()
        {
            var b = new Button { AutoSize = true, FlatStyle = FlatStyle.Flat, BackColor = Color.White, Padding = new Padding(4, 3, 4, 3), Margin = new Padding(0, 0, 6, 0) };
            b.FlatAppearance.BorderColor = Color.FromArgb(200, 204, 216);
            return b;
        }

        void Build()
        {
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));

            var top = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 6, Margin = new Padding(0, 0, 0, 10) };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 4; i++) top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            game.Margin = new Padding(8, 4, 10, 0);
            language.Margin = new Padding(8, 4, 0, 0);
            language.Items.AddRange(L.Names);
            language.SelectedIndex = L.Current;
            top.Controls.AddRange(new Control[] { gameLabel, game, browse, search, rescan, language });

            var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
            bar.Controls.AddRange(new Control[] { filterLabel, filter, findLabel, find, all, none, showMoved, summary });
            filter.Margin = find.Margin = new Padding(0, 4, 8, 0);

            list.Dock = DockStyle.Fill;
            foreach (string c in Columns) list.Columns.Add("", int.Parse(c.Split('|')[1]));

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, Size = new Size(1000, 540), SplitterDistance = 350, SplitterWidth = 8, Margin = new Padding(0, 0, 0, 10) };
            split.Panel1.Controls.Add(list);
            var frame = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(10, 8, 4, 8) };
            var sound = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 0, 0, 6) };
            sound.Controls.AddRange(new Control[] { audioLabel, audio, setAudio });
            frame.Controls.Add(details);
            frame.Controls.Add(sound);
            split.Panel2.Controls.Add(frame);

            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 0, 0, 6) };
            both.BackColor = Accent; both.ForeColor = Color.White; both.FlatAppearance.BorderColor = Accent;
            convert.Margin = toBroken.Margin = delete.Margin = undo.Margin = new Padding(10, 0, 6, 0);
            actions.Controls.AddRange(new Control[] { both, map, repair, convert, toBroken, back, delete, undo, open });

            content.Controls.Add(top); content.Controls.Add(bar); content.Controls.Add(split); content.Controls.Add(actions); content.Controls.Add(status);
            Controls.Add(content);
            Controls.Add(loader);

            game.SelectedIndexChanged += (s, e) => { if (!busy && !filling) Scan(); };
            language.SelectedIndexChanged += (s, e) =>
            {
                L.Current = language.SelectedIndex;
                if (remember) Settings.Set("language", L.Codes[L.Current]);
                Localize();
            };
            loader.Cancel.Click += (s, e) => { if (driveSearch != null) driveSearch.Cancel(); };
            rescan.Click += (s, e) => Scan();
            browse.Click += (s, e) => Browse();
            search.Click += async (s, e) => { if (!busy) { await SearchDrives(); await SelectFirstGame(); } };
            filter.SelectedIndexChanged += (s, e) => { if (!filling) Fill(); };
            showMoved.CheckedChanged += (s, e) => { if (remember) Settings.Set("moved", showMoved.Checked ? "1" : "0"); Fill(); };
            find.TextChanged += (s, e) => Fill();
            all.Click += (s, e) => MarkVisible(true);
            none.Click += (s, e) => MarkVisible(false);
            list.ItemChecked += (s, e) =>
            {
                if (filling) return;
                if (e.Item.Checked) marked.Add((Song)e.Item.Tag); else marked.Remove((Song)e.Item.Tag);
                UpdateButtons();
            };
            list.SelectedIndexChanged += (s, e) => ShowDetails();
            list.DoubleClick += (s, e) => OpenFolder();
            list.ColumnClick += (s, e) => { sortDown = sortColumn == e.Column && !sortDown; sortColumn = e.Column; Fill(); };

            map.Click += (s, e) => Run("map", Mappable(), (w, x) => w.Map(x));
            repair.Click += (s, e) => Run("repair", Repairable(), (w, x) => w.Repair(x));
            both.Click += (s, e) => Run("both", Mappable().Union(Repairable()).ToList(), (w, x) => w.MapAndRepair(x));
            convert.Click += (s, e) => Run("convert", Convertible(), (w, x) => w.Convert(x));
            audio.SelectedIndexChanged += (s, e) => { if (!filling) UpdateAudioButton(); };
            setAudio.Click += (s, e) =>
            {
                Song x = Selected;
                var file = (string)audio.SelectedItem;
                if (x != null && file != null) Run("audio", new List<Song> { x }, (w, y) => w.SwitchAudio(y, file), file);
            };
            toBroken.Click += (s, e) => Run("out", ToBroken(), (w, x) => w.MoveToBroken(x));
            back.Click += (s, e) => Run("back", Returnable(), (w, x) => w.MoveBack(x));
            delete.Click += (s, e) =>
            {
                var x = Deletable();
                Run("delete", x, (w, y) => w.Delete(y), string.Join("\n", x.Take(12).Select(y => "  " + y.Genre + " \\ " + y.Name)) + (x.Count > 12 ? "\n  " + L.T("more", x.Count - 12) : ""));
            };
            undo.Click += (s, e) => Undo();
            open.Click += (s, e) => OpenFolder();
        }

        /// <summary>Puts every text into the active language. Also called while songs are loaded.</summary>
        void Localize()
        {
            gameLabel.Text = L.T("game"); browse.Text = L.T("browse"); search.Text = L.T("drives"); rescan.Text = L.T("rescan");
            filterLabel.Text = L.T("show"); findLabel.Text = L.T("find"); all.Text = L.T("all"); none.Text = L.T("none");
            undo.Text = L.T("undo"); open.Text = L.T("open"); loader.Cancel.Text = L.T("cancel");
            audioLabel.Text = L.T("m.audio") + ":"; setAudio.Text = L.T("act.audio");
            filling = true;
            int f = Math.Max(0, filter.SelectedIndex);
            filter.Items.Clear();
            filter.Items.AddRange(Filters.Select(x => L.T("filter." + x)).ToArray());
            filter.SelectedIndex = f;
            filling = false;
            for (int i = 0; i < Columns.Length; i++)
            {
                string c = Columns[i].Split('|')[0];
                list.Columns[i].Text = c.StartsWith("col.") ? L.T(c) : c;
            }
            if (lastStatus != null) status.Text = lastStatus.ToString();
            Fill();
        }

        GamePaths Paths { get { return game.SelectedItem == null ? null : new GamePaths((string)game.SelectedItem); } }

        void Say(string key, params object[] args)
        {
            lastStatus = new Msg(key, args);
            status.Text = lastStatus.ToString();
        }

        void Post(Action a) { try { if (!IsDisposed && IsHandleCreated) BeginInvoke(a); } catch (InvalidOperationException) { } }

        // ---- finding the game ------------------------------------------------------------------

        void AddGame(string root)
        {
            foreach (string g in game.Items) if (string.Equals(g, root, StringComparison.OrdinalIgnoreCase)) return;
            game.Items.Add(root);
            loader.Note = L.T("load.found", game.Items.Count);
        }

        /// <summary>Known places first. Without a game from last time, all drives are searched as well.</summary>
        async Task FindGames()
        {
            bool known = GameFinder.FromInside(Settings.Get("game") ?? "?") != null;
            SetBusy(true, L.T("load.games"));
            foreach (string g in await Task.Run(() => GameFinder.Quick())) AddGame(g);
            if (known) SetBusy(false, null); else await SearchDrives();
        }

        async Task SelectFirstGame()
        {
            if (game.Items.Count == 0) Say("say.nogame");
            if (game.Items.Count == 0 || game.SelectedIndex >= 0) return;
            filling = true;
            game.SelectedIndex = 0;
            filling = false;
            await ScanAsync(null);
        }

        void Browse()
        {
            using (var d = new FolderBrowserDialog { Description = L.T("browse.hint"), ShowNewFolderButton = false })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string root = GameFinder.FromInside(d.SelectedPath);
                if (root == null) { MessageBox.Show(this, L.T("browse.wrong"), Text); return; }
                AddGame(root);
                game.SelectedItem = game.Items.Cast<string>().First(g => string.Equals(g, root, StringComparison.OrdinalIgnoreCase));
            }
        }

        async Task SearchDrives()
        {
            var cancel = driveSearch = new CancellationTokenSource();
            SetBusy(true, L.T("load.games"));
            loader.Note = L.T("load.found", game.Items.Count);
            loader.Cancel.Visible = true;
            await Task.Run(() => GameFinder.Drives(g => Post(() => AddGame(g)), loader.Report, cancel.Token));
            driveSearch = null;
            SetBusy(false, null);
            Say("say.search", game.Items.Count);
        }

        // ---- scanning --------------------------------------------------------------------------

        async void Scan() { await ScanAsync(null); }

        /// <param name="message">Shown afterwards. null: the number of songs.</param>
        async Task ScanAsync(Msg message)
        {
            GamePaths p = Paths;
            if (p == null || busy) return;
            SetBusy(true, L.T("load.songs"));
            try
            {
                var r = await Task.Run(() => new Scanner(p, loader.Report).Scan());
                songs = r.Songs;
                scanErrors = r.Errors;
                marked.Clear();
                foreach (Song s in songs.Where(s => s.InBroken ? s.Status == SongStatus.Fixed : s.CanMap || s.CanRepair || s.AudioMissing)) marked.Add(s);
                if (remember) Settings.Set("game", p.Root);
            }
            catch (Exception ex) { message = new Msg("say.failed", ex.Message); }
            if (message == null) message = new Msg("say.scanned", songs.Count(Active));
            SetBusy(false, null);
            Fill();
            if (scanErrors.Count > 0) Say("say.unreadable", message, scanErrors.Count);
            else Say(message.Key, message.Args);
        }

        /// <summary>Swaps the window content for the loader while something runs.</summary>
        void SetBusy(bool b, string title)
        {
            busy = b;
            if (b) loader.Start(title);
            loader.Visible = b;
            content.Visible = !b;
            // Otherwise the focus lands on some button, and a key press meant for nothing triggers it.
            if (b) ActiveControl = null; else { loader.Stop(); list.Focus(); }
            UpdateButtons();
        }

        /// <summary>Songs that were moved out only count while they are shown. Nothing hidden is ever changed.</summary>
        bool Active(Song s) { return !s.InBroken || showMoved.Checked || filter.SelectedIndex == 6; }

        IEnumerable<Song> Picked { get { return marked.Where(Active); } }

        bool Matches(Song s)
        {
            if (!Active(s)) return false;
            switch (filter.SelectedIndex)
            {
                case 1: if (!s.CanMap) return false; break;
                case 2: if (!s.CanRepair) return false; break;
                case 3: if (!s.AudioMissing) return false; break;
                case 4: if (s.Problems.Count == 0) return false; break;
                case 5: if (s.Duplicates.Count == 0) return false; break;
                case 6: if (!s.InBroken) return false; break;
                case 7: if (s.Missing.Count == 0) return false; break;
                case 8: if (!s.HasSus) return false; break;
            }
            string q = find.Text.Trim();
            return q.Length == 0 || (s.Name + " " + s.Title + " " + s.Artist + " " + s.Genre).IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        static string Cell(Song s, int diff)
        {
            var parts = new List<string>();
            foreach (Chart c in s.Direct.Where(c => c.Diff == diff))
            {
                bool moves = c.NeedsMap && !s.MapBlocked;
                parts.Add(Level(c) + (moves ? " → " + Short(c.Effective) : ""));
            }
            foreach (Chart c in s.ToCopy.Where(c => c.Effective == diff)) parts.Add("+ " + Level(c));
            return string.Join(", ", parts);
        }

        static string Level(Chart c) { return c.Level.Length > 0 ? c.Level : L.T("yes"); }

        static string Short(int? d)
        {
            string n = Difficulty.Name(d);
            return n.Length > 3 ? n.Substring(0, 3) : n;
        }

        static string TypeText(Song s)
        {
            var charts = s.Direct.Count > 0 ? s.Direct : s.ToCopy;
            return string.Join("+", charts.Select(c => c.IsUgc ? "UGC" : "SUS").Distinct().OrderBy(t => t));
        }

        static string MissingText(Song s) { return string.Join(", ", s.Missing.Select(m => L.T(m))); }

        static string DuplicateText(Song s)
        {
            return s.Duplicates.Count == 0 ? "" : (s.Duplicates.Count > 1 ? s.Duplicates.Count + "× " : "") + s.Duplicates[0].Reason;
        }

        void Fill()
        {
            var rows = songs.Where(Matches).Select(s =>
            {
                var i = new ListViewItem(new[] { s.Name, TypeText(s), (s.InBroken ? L.T("moved.tag") + " " : "") + s.Genre, L.T("st." + s.Status), MissingText(s),
                    Cell(s, 0), Cell(s, 1), Cell(s, 2), Cell(s, 3), Cell(s, 4), Cell(s, 5), DuplicateText(s) });
                i.Tag = s;
                i.Checked = marked.Contains(s);
                i.UseItemStyleForSubItems = false;
                foreach (ListViewItem.ListViewSubItem sub in i.SubItems) sub.BackColor = Color.White;
                i.SubItems[1].BackColor = s.HasUgc && !s.HasSus ? Color.FromArgb(250, 190, 246) : Color.FromArgb(222, 224, 230);
                i.SubItems[3].BackColor = StatusColor(s.Status);
                if (s.Missing.Count > 0) i.SubItems[4].BackColor = StatusColor(s.Missing.Contains("m.audio") ? SongStatus.Broken : SongStatus.Incomplete);
                if (s.Duplicates.Count > 0) i.SubItems[11].BackColor = Color.FromArgb(226, 220, 250);
                if (s.InBroken)
                    foreach (ListViewItem.ListViewSubItem sub in i.SubItems) { sub.ForeColor = Color.FromArgb(140, 145, 158); sub.BackColor = Pale(sub.BackColor); }
                return i;
            });
            if (sortColumn >= 0)
            {
                Func<ListViewItem, string> key = i => i.SubItems[sortColumn].Text;
                rows = sortDown ? rows.OrderByDescending(key, new NaturalOrder()) : rows.OrderBy(key, new NaturalOrder());
            }
            string selected = Selected == null ? null : Selected.Dir;
            filling = true;
            list.BeginUpdate();
            list.Items.Clear();
            list.Items.AddRange(rows.ToArray());
            list.EndUpdate();
            ListViewItem again = list.Items.Cast<ListViewItem>().FirstOrDefault(i => ((Song)i.Tag).Dir == selected);
            if (again != null) { again.Selected = again.Focused = true; again.EnsureVisible(); }
            filling = false;

            Func<Func<Song, bool>, int> n = f => songs.Where(Active).Count(f);
            showMoved.Text = L.T("showmoved", songs.Count(s => s.InBroken));
            summary.Text = L.T("summary", n(s => true), n(s => s.CanMap), n(s => s.CanRepair), n(s => s.AudioMissing), n(s => s.Duplicates.Count > 0));
            ShowDetails();
            UpdateButtons();
        }

        /// <summary>Greyed out, but the status can still be told by its colour.</summary>
        static Color Pale(Color c) { return Color.FromArgb((c.R + 2 * 236) / 3, (c.G + 2 * 237) / 3, (c.B + 2 * 241) / 3); }

        static Color StatusColor(SongStatus s)
        {
            if (s == SongStatus.Ok || s == SongStatus.Fixed) return Color.FromArgb(214, 241, 220);
            if (s == SongStatus.Broken) return Color.FromArgb(252, 214, 214);
            if (s == SongStatus.Incomplete) return Color.FromArgb(255, 224, 196);
            if (s == SongStatus.Check) return Color.FromArgb(253, 238, 200);
            return Color.FromArgb(210, 228, 252);
        }

        void MarkVisible(bool on)
        {
            foreach (Song s in songs.Where(Matches)) if (on) marked.Add(s); else marked.Remove(s);
            Fill();
        }

        Song Selected { get { return list.SelectedItems.Count == 0 ? null : (Song)list.SelectedItems[0].Tag; } }

        void ShowAudio()
        {
            Song s = Selected;
            bool before = filling;
            filling = true;
            audio.Items.Clear();
            if (s != null)
            {
                audio.Items.AddRange(s.AudioFiles.ToArray());
                audio.SelectedItem = s.CurrentAudio;      // stays empty when the charts differ
            }
            filling = before;
            UpdateAudioButton();
        }

        void UpdateAudioButton()
        {
            Song s = Selected;
            bool any = !busy && s != null && s.Direct.Count > 0;
            audio.Enabled = any && s.AudioFiles.Count(f => f != s.CurrentAudio) > 0;
            setAudio.Enabled = any && audio.SelectedItem != null && (string)audio.SelectedItem != s.CurrentAudio;
        }

        void ShowDetails()
        {
            ShowAudio();
            if (list.SelectedItems.Count == 0)
            {
                details.Text = scanErrors.Count > 0 ? L.T("d.unreadable") + "\r\n" + string.Join("\r\n", scanErrors)
                    : songs.Count == 0 ? L.T("d.empty") : L.T("d.hint");
                return;
            }
            var s = (Song)list.SelectedItems[0].Tag;
            var t = new StringBuilder();
            t.AppendLine(s.Title + (s.Artist.Length > 0 ? "  –  " + s.Artist : "")).AppendLine(s.Dir).AppendLine();
            foreach (Chart c in s.Direct.OrderBy(c => c.Diff))
                t.AppendLine("  " + Difficulty.Name(c.Diff) + (c.NeedsMap && !s.MapBlocked ? " → " + Difficulty.Name(c.Effective) : "") + "   " + L.T("d.level") + " " + c.Level + "   " + c.FileName);
            if (s.Missing.Count > 0) t.AppendLine().AppendLine(L.T("col.missing") + ": " + MissingText(s));
            if (s.Problems.Count > 0) t.AppendLine().AppendLine(L.T("d.problems"));
            foreach (Msg p in s.Problems) t.AppendLine("  " + p);
            if (s.CanRepair) t.AppendLine().AppendLine(L.T("d.plan"));
            foreach (Chart c in s.ToCopy) t.AppendLine("  " + L.T("d.copychart", Difficulty.Name(c.Effective), Scanner.Rel(c.Path, s.Dir)));
            foreach (CopyPlan f in s.FileCopies) t.AppendLine("  " + L.T("d.copyfile", f.From.StartsWith(s.Dir + "\\", StringComparison.OrdinalIgnoreCase) ? Scanner.Rel(f.From, s.Dir) : f.From));
            foreach (HeaderPlan a in s.HeaderFixes) t.AppendLine("  " + L.T("d.header", L.T(a.Field), a.Chart.FileName, a.Value));
            if (s.MoveTo != null) t.AppendLine("  " + L.T("d.move", s.MoveTo));
            if (s.Duplicates.Count > 0) t.AppendLine().AppendLine(L.T("d.dups"));
            foreach (DuplicateRef d in s.Duplicates) t.AppendLine("  " + d.Reason + ": " + d.Other.Dir);
            if (s.Notes.Count > 0) t.AppendLine().AppendLine(L.T("d.notes"));
            foreach (Msg n in s.Notes) t.AppendLine("  " + n);
            details.Text = t.ToString();
        }

        // ---- actions ---------------------------------------------------------------------------

        List<Song> Mappable() { return Picked.Where(s => s.CanMap || s.CanMapUncertain).ToList(); }
        List<Song> Repairable() { return Picked.Where(s => s.CanRepair).ToList(); }
        List<Song> Convertible() { return Picked.Where(s => s.CanConvert).ToList(); }
        List<Song> ToBroken() { return Picked.Where(s => s.AudioMissing && !s.InBroken && s.Movable).ToList(); }
        List<Song> Returnable() { return Picked.Where(s => s.InBroken && s.Movable).ToList(); }
        // Only what the list shows right now. A search must not hide songs that are about to be deleted.
        List<Song> Deletable() { return Picked.Where(s => Matches(s) && s.Movable).OrderBy(s => s.Dir).ToList(); }

        void UpdateButtons()
        {
            Set(map, "map", Mappable().Count);
            Set(repair, "repair", Repairable().Count);
            Set(both, "both", Mappable().Union(Repairable()).Count());
            both.BackColor = both.Enabled ? Accent : Color.White;
            both.FlatAppearance.BorderColor = both.Enabled ? Accent : map.FlatAppearance.BorderColor;
            Set(convert, "convert", Convertible().Count);
            Set(toBroken, "out", ToBroken().Count);
            Set(back, "back", Returnable().Count);
            Set(delete, "delete", Deletable().Count);
            undo.Enabled = !busy && Paths != null && Journal.FindLast(Paths) != null;
            open.Enabled = !busy;
            UpdateAudioButton();
        }

        void Set(Button b, string action, int n)
        {
            b.Text = L.T("act." + action) + " (" + n + ")";
            b.Enabled = n > 0 && !busy;
        }

        async void Run(string action, List<Song> targets, Action<Worker, Song> work, params object[] args)
        {
            GamePaths p = Paths;
            if (busy || p == null || targets.Count == 0) return;
            string explain = L.T("why." + action, args);
            int unsure = action == "map" || action == "both" ? targets.Count(s => s.CanMapUncertain) : 0;
            if (unsure > 0) explain += "\n\n" + L.T("confirm.unsure", unsure);
            var name = new Msg("act." + action);
            if (!Ask(L.T("confirm", name, targets.Count, explain), action == "delete")) return;

            writing = true;
            SetBusy(true, name.ToString());
            var w = new Worker(p);
            await Task.Run(() =>
            {
                for (int i = 0; i < targets.Count; i++) { loader.Report((double)i / targets.Count, targets[i].Dir); work(w, targets[i]); }
            });
            writing = false;
            SetBusy(false, null);
            RunReport r = w.Report;
            ShowErrors(r.Errors);
            await ScanAsync(new Msg("say.done", name, r.Songs, r.Mapped, r.Copied, r.Fixed, r.Moved, r.Errors.Count, r.Converted));
        }

        async void Undo()
        {
            GamePaths p = Paths;
            string last = p == null ? null : Journal.FindLast(p);
            if (busy || last == null) return;
            if (!Ask(L.T("confirm.undo", Path.GetFileName(last)), false)) return;
            writing = true;
            SetBusy(true, L.T("load.undo"));
            List<string> errors;
            try { errors = await Task.Run(() => Journal.UndoLast(p)); }
            catch (Exception ex) { errors = new List<string> { ex.Message }; }
            writing = false;
            SetBusy(false, null);
            ShowErrors(errors);
            await ScanAsync(new Msg("say.undone", errors.Count));
        }

        /// <summary>A Windows message box would label its buttons in the language of Windows, not of this tool.</summary>
        bool Ask(string question, bool careful)
        {
            using (var d = new Form { Text = Text, Font = Font, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, ForeColor = Ink, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink })
            {
                Button yes = Btn(), no = Btn();
                yes.Text = L.T("ask.yes"); yes.DialogResult = DialogResult.Yes;
                no.Text = L.T("ask.no"); no.DialogResult = DialogResult.No;
                yes.MinimumSize = no.MinimumSize = new Size(Font.Height * 6, 0);
                yes.BackColor = careful ? Color.FromArgb(196, 43, 60) : Accent; yes.ForeColor = Color.White; yes.FlatAppearance.BorderColor = yes.BackColor;
                var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, Margin = new Padding(0, 16, 0, 0) };
                buttons.Controls.Add(no); buttons.Controls.Add(yes);
                var box = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Padding = new Padding(18) };
                box.Controls.Add(new Label { Text = question, AutoSize = true, UseMnemonic = false, MaximumSize = new Size(Font.Height * 32, 0) });
                box.Controls.Add(buttons);
                d.Controls.Add(box);
                d.AcceptButton = careful ? no : yes;      // Enter must not delete by accident
                d.CancelButton = no;
                d.ActiveControl = careful ? no : yes;
                return d.ShowDialog(this) == DialogResult.Yes;
            }
        }

        void ShowErrors(List<string> errors)
        {
            if (errors.Count == 0) return;
            MessageBox.Show(this, string.Join("\n", errors.Take(15)) + (errors.Count > 15 ? "\n…" : ""),
                L.T("errors", errors.Count), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        void OpenFolder()
        {
            string dir = Selected != null ? Selected.Dir : Paths == null ? null : Paths.Music;
            if (dir != null && Directory.Exists(dir)) Process.Start("explorer.exe", "\"" + dir + "\"");
        }

        /// <summary>Title, progress bar and current folder, centred in the window.</summary>
        class LoaderPanel : Panel
        {
            public readonly Button Cancel = Btn();
            readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 40 };
            readonly Color accent;
            readonly object gate = new object();
            double share, shownShare;
            string folder = "", shownFolder = "", title = "";
            public string Note = "";

            public LoaderPanel(Color accent)
            {
                this.accent = accent;
                DoubleBuffered = true;
                ResizeRedraw = true;
                Controls.Add(Cancel);
                timer.Tick += (s, e) => { lock (gate) { shownShare = share; shownFolder = folder; } Invalidate(); };
            }

            /// <summary>Called from worker threads. The timer picks the latest value up.</summary>
            public void Report(double done, string dir) { lock (gate) { share = Math.Max(0, Math.Min(1, done)); folder = dir; } }

            public void Start(string text)
            {
                title = text; Note = ""; Cancel.Visible = false;
                Report(0, "");
                shownShare = 0; shownFolder = "";
                timer.Start();
            }

            public void Stop() { timer.Stop(); }

            protected override void OnLayout(LayoutEventArgs e)
            {
                base.OnLayout(e);
                Cancel.Location = new Point((Width - Cancel.Width) / 2, Height / 2 + Font.Height * 5);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                int h = Font.Height, w = Math.Min(Width - 4 * h, 42 * h), x = (Width - w) / 2, y = Height / 2;
                const TextFormatFlags centred = TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
                using (var big = new Font(Font.FontFamily, 16f)) TextRenderer.DrawText(e.Graphics, title, big, new Rectangle(x, y - 4 * h, w, 3 * h), ForeColor, centred);
                using (var b = new SolidBrush(Color.FromArgb(222, 225, 235))) e.Graphics.FillRectangle(b, x, y - h / 4, w, h / 2);
                using (var b = new SolidBrush(accent)) e.Graphics.FillRectangle(b, x, y - h / 4, (int)(w * shownShare), h / 2);
                TextRenderer.DrawText(e.Graphics, (int)(shownShare * 100) + " %", Font, new Rectangle(x, y + h / 2, w, h * 3 / 2), ForeColor, centred);
                TextRenderer.DrawText(e.Graphics, shownFolder, Font, new Rectangle(x, y + 2 * h, w, h * 3 / 2), Color.FromArgb(100, 106, 124), centred | TextFormatFlags.PathEllipsis);
                TextRenderer.DrawText(e.Graphics, Note, Font, new Rectangle(x, y + h * 7 / 2, w, h * 3 / 2), ForeColor, centred);
            }
        }

        class SongList : ListView
        {
            public SongList()
            {
                View = View.Details; CheckBoxes = true; FullRowSelect = true; HideSelection = false; MultiSelect = false;
                BorderStyle = BorderStyle.None; DoubleBuffered = true; ShowItemToolTips = true;
            }
            // A double click opens the folder and must not toggle the check box.
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x203) { OnDoubleClick(EventArgs.Empty); m.Result = IntPtr.Zero; return; }
                base.WndProc(ref m);
            }
            protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
            {
                base.ScaleControl(factor, specified);
                foreach (ColumnHeader c in base.Columns) c.Width = (int)(c.Width * factor.Width);
            }
        }

        class NaturalOrder : IComparer<string>
        {
            public int Compare(string a, string b)
            {
                int x, y;
                bool na = int.TryParse(a.Split(' ')[0], out x), nb = int.TryParse(b.Split(' ')[0], out y);
                if (na && nb && x != y) return x.CompareTo(y);
                return string.Compare(a, b, StringComparison.CurrentCultureIgnoreCase);
            }
        }
    }
}
