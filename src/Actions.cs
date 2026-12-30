using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace UmiguriTools
{
    /// <summary>
    /// Every change goes through here. The journal and the original files are stored under
    /// data\_umiguri-tools-backup\[time], so a run can be undone, even after a restart.
    /// </summary>
    public class Journal
    {
        const string FileName = "journal.txt";
        readonly GamePaths paths;
        readonly string dir;
        int count;

        public Journal(GamePaths paths)
        {
            this.paths = paths;
            dir = Scanner.FreeDir(Path.Combine(paths.Backup, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff")));
        }

        string Rel(string p) { return Scanner.Rel(p, paths.Data); }

        void Log(params string[] parts)
        {
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, FileName), string.Join("\t", parts) + "\r\n", new UTF8Encoding(false));
            count++;
        }

        public void Write(string path, byte[] content)
        {
            Directory.CreateDirectory(dir);
            string backup = count + ".orig";
            File.Copy(path, Path.Combine(dir, backup));
            Log("WRITE", Rel(path), backup);
            File.WriteAllBytes(path, content);
        }

        public void Create(string path, byte[] content)
        {
            if (File.Exists(path)) throw new IOException(path);
            using (var sha = SHA1.Create()) Log("CREATE", Rel(path), BitConverter.ToString(sha.ComputeHash(content)));
            File.WriteAllBytes(path, content);
        }

        /// <summary>Takes a file out of the song folder. The original stays in the backup.</summary>
        public void Remove(string path)
        {
            Directory.CreateDirectory(dir);
            string backup = count + ".orig";
            File.Copy(path, Path.Combine(dir, backup));
            Log("DELETE", Rel(path), backup);
            File.Delete(path);
        }

        public void Copy(string from, string to)
        {
            if (File.Exists(to)) { Write(to, File.ReadAllBytes(from)); return; }
            Log("CREATE", Rel(to), Hash(from));
            File.Copy(from, to);
        }

        public void MoveDir(string from, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            Log("MOVE", Rel(from), Rel(to));
            Directory.Move(from, to);
        }

        /// <summary>Takes a whole song out of the library. It stays in the backup, so it can be undone.</summary>
        public void RemoveDir(string from, string rel)
        {
            MoveDir(from, Scanner.FreeDir(Path.Combine(dir, "deleted", rel)));
        }

        static string Hash(string file)
        {
            using (var sha = SHA1.Create())
            using (var f = File.OpenRead(file)) return BitConverter.ToString(sha.ComputeHash(f));
        }

        public static string FindLast(GamePaths paths)
        {
            if (!Directory.Exists(paths.Backup)) return null;
            return Directory.GetDirectories(paths.Backup).Where(d => File.Exists(Path.Combine(d, FileName)))
                .OrderByDescending(d => d, StringComparer.Ordinal).FirstOrDefault();
        }

        /// <summary>Undoes the last run in reverse order. Returns the steps that could not be undone.</summary>
        public static List<string> UndoLast(GamePaths paths)
        {
            var errors = new List<string>();
            string dir = FindLast(paths);
            if (dir == null) return errors;
            string file = Path.Combine(dir, FileName);
            foreach (string line in File.ReadAllLines(file, Encoding.UTF8).Reverse())
            {
                string[] p = line.Split('\t');
                if (p.Length < 3) continue;
                string a = Path.Combine(paths.Data, p[1]);
                try
                {
                    if (p[0] == "WRITE") File.Copy(Path.Combine(dir, p[2]), a, true);
                    else if (p[0] == "DELETE")
                    {
                        if (File.Exists(a)) errors.Add(L.T("e.changed", a));
                        else File.Copy(Path.Combine(dir, p[2]), a);
                    }
                    else if (p[0] == "CREATE")
                    {
                        if (!File.Exists(a)) continue;
                        if (Hash(a) == p[2]) File.Delete(a);
                        else errors.Add(L.T("e.changed", a));
                    }
                    else if (p[0] == "MOVE")
                    {
                        string b = Path.Combine(paths.Data, p[2]);
                        if (!Directory.Exists(b)) { if (!Directory.Exists(a)) errors.Add(L.T("e.missing", b)); continue; }
                        Directory.CreateDirectory(Path.GetDirectoryName(a));
                        Directory.Move(b, a);
                        string parent = Path.GetDirectoryName(b);
                        if (parent != paths.Music && !Directory.EnumerateFileSystemEntries(parent).Any()) Directory.Delete(parent);
                    }
                }
                catch (Exception ex) { errors.Add(a + ": " + ex.Message); }
            }
            File.Move(file, Path.Combine(dir, "journal.undone.txt"));
            return errors;
        }
    }

    public class RunReport
    {
        public int Mapped, Copied, Fixed, Moved, Converted, Songs;
        public List<string> Errors = new List<string>();
    }

    public class Worker
    {
        readonly GamePaths paths;
        readonly Journal journal;
        public readonly RunReport Report = new RunReport();

        public Worker(GamePaths paths) { this.paths = paths; journal = new Journal(paths); }

        void Try(Song s, Action a)
        {
            try { a(); Report.Songs++; }
            catch (Exception ex) { Report.Errors.Add(s.Name + ": " + ex.Message); }
        }

        public void Map(Song s) { Try(s, () => DoMap(s)); }
        public void Repair(Song s) { Try(s, () => DoRepair(s)); }

        public void MapAndRepair(Song s)
        {
            Try(s, () =>
            {
                string dir = s.CanRepair ? DoRepair(s) : s.Dir;
                Song now = new Scanner(paths, null).Rescan(dir, s.Base);
                if (now == null) throw new IOException(L.T("e.missing", dir));
                DoMap(now);
            });
        }

        void DoMap(Song s)
        {
            if (s.MapBlocked) return;
            foreach (Chart c in s.Direct.Where(c => c.NeedsMap && c.Effective != null))
            {
                journal.Write(c.Path, ChartText.SetDifficulty(File.ReadAllBytes(c.Path), c.Effective.Value));
                Report.Mapped++;
            }
        }

        string DoRepair(Song s)
        {
            foreach (CopyPlan f in s.FileCopies) { journal.Copy(f.From, f.To); Report.Copied++; }
            foreach (Chart c in s.ToCopy) { journal.Copy(c.Path, s.CopyTarget[c]); Report.Copied++; }
            foreach (HeaderPlan a in s.HeaderFixes)
            {
                string p;
                if (!s.CopyTarget.TryGetValue(a.Chart, out p)) p = a.Chart.Path;
                journal.Write(p, ChartText.SetField(File.ReadAllBytes(p), a.Chart.IsUgc, a.Field, a.Value));
                Report.Fixed++;
            }
            if (s.MoveTo == null) return s.Dir;
            string to = Scanner.FreeDir(s.MoveTo);
            journal.MoveDir(s.Dir, to);
            Report.Moved++;
            return to;
        }

        /// <summary>All charts of a song or none. Nothing is written before every chart has been converted.</summary>
        public void Convert(Song s)
        {
            Try(s, () =>
            {
                var made = new List<KeyValuePair<string, byte[]>>();
                var sus = s.Direct.Where(c => !c.IsUgc).ToList();
                foreach (Chart c in sus)
                {
                    string to = Path.ChangeExtension(c.Path, ".ugc");
                    if (File.Exists(to)) throw new IOException(L.T("c.exists", Path.GetFileName(to)));
                    // An uncertain 4 stays what it is. Whoever wants Master there maps first.
                    int diff = c.Uncertain ? c.Diff.Value : c.Effective.Value;
                    try { made.Add(new KeyValuePair<string, byte[]>(to, new UTF8Encoding(false).GetBytes(SusConverter.Convert(ChartText.Decode(File.ReadAllBytes(c.Path)), diff)))); }
                    catch (SusConverter.Refused ex) { throw new IOException(c.FileName + ": " + ex.Reason); }
                }
                foreach (var m in made) journal.Create(m.Key, m.Value);
                // The game would list both formats, so the SUS files move to the backup.
                foreach (Chart c in sus) { journal.Remove(c.Path); Report.Converted++; }
            });
        }

        /// <summary>Lets every chart in the song folder play this file, which has to lie next to them.</summary>
        public void SwitchAudio(Song s, string file)
        {
            Try(s, () =>
            {
                string audio = Path.Combine(s.Dir, file);
                if (!File.Exists(audio)) throw new IOException(L.T("e.missing", audio));
                var made = s.Direct.Where(c => c.Wave != file)
                    .Select(c => new KeyValuePair<string, byte[]>(c.Path, ChartText.SetField(File.ReadAllBytes(c.Path), c.IsUgc, "m.audio", file))).ToList();
                foreach (var m in made) { journal.Write(m.Key, m.Value); Report.Fixed++; }
            });
        }

        public void MoveToBroken(Song s)
        {
            Try(s, () => Move(s, paths.Broken, Scanner.Rel(s.Dir, s.Base)));
        }

        public void MoveBack(Song s)
        {
            Try(s, () => Move(s, paths.Music, Scanner.Rel(s.Dir, s.Base)));
        }

        public void Delete(Song s)
        {
            Try(s, () =>
            {
                if (!s.Movable) throw new IOException(L.T("e.others"));
                journal.RemoveDir(s.Dir, Scanner.Rel(s.Dir, s.Base));
                Report.Moved++;
            });
        }

        void Move(Song s, string newBase, string rel)
        {
            if (!s.Movable) throw new IOException(L.T("e.others"));
            journal.MoveDir(s.Dir, Scanner.FreeDir(Path.Combine(newBase, rel)));
            Report.Moved++;
        }
    }
}
