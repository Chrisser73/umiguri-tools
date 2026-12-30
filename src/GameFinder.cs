using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace UmiguriTools
{
    /// <summary>Finds UMIGURI on any PC without a fixed path.</summary>
    public static class GameFinder
    {
        static readonly HashSet<string> Skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "Windows", "$Recycle.Bin", "System Volume Information", "Recovery", "$WinREAgent", "node_modules", ".git" };

        public static bool IsGame(string dir)
        {
            try
            {
                return Directory.Exists(Path.Combine(dir, @"data\music"))
                    && (File.Exists(Path.Combine(dir, "UMIGURI.exe")) || File.Exists(Path.Combine(dir, @"core\bin\app.exe")));
            }
            catch (Exception) { return false; }
        }

        /// <summary>Accepts the game folder itself or anything inside it, such as data\music.</summary>
        public static string FromInside(string path)
        {
            try
            {
                for (var d = new DirectoryInfo(path); d != null; d = d.Parent)
                    if (IsGame(d.FullName)) return d.FullName.TrimEnd('\\');
            }
            catch (Exception) { }
            return null;
        }

        /// <summary>Last used folder, own location, running game and shortcuts.</summary>
        public static List<string> Quick()
        {
            var hits = new List<string>();
            Action<string> add = p =>
            {
                string g = string.IsNullOrEmpty(p) ? null : FromInside(p);
                if (g != null && !hits.Contains(g, StringComparer.OrdinalIgnoreCase)) hits.Add(g);
            };
            add(Settings.Get("game"));
            add(AppDomain.CurrentDomain.BaseDirectory);
            foreach (string name in new[] { "UMIGURI", "app" })
                foreach (Process p in Process.GetProcessesByName(name))
                    try { add(Path.GetDirectoryName(p.MainModule.FileName)); } catch (Exception) { }
            foreach (string target in ShortcutTargets()) add(target);
            return hits;
        }

        static IEnumerable<string> ShortcutTargets()
        {
            var result = new List<string>();
            try
            {
                dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                foreach (var f in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory,
                                          Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.CommonStartMenu })
                {
                    try
                    {
                        foreach (string l in Directory.GetFiles(Environment.GetFolderPath(f), "*umiguri*.lnk", SearchOption.AllDirectories))
                            result.Add(Path.GetDirectoryName((string)shell.CreateShortcut(l).TargetPath));
                    }
                    catch (Exception) { }
                }
            }
            catch (Exception) { }
            return result;
        }

        /// <summary>Walks all local drives. Progress reports the share done from 0 to 1 and the current folder.</summary>
        public static void Drives(Action<string> found, Action<double, string> progress, CancellationToken cancel)
        {
            var roots = new List<string>();
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                if (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable) continue;
                try { if (d.IsReady) roots.Add(d.RootDirectory.FullName); } catch (Exception) { }
            }
            for (int i = 0; i < roots.Count; i++)
            {
                int n = i;
                Walk(roots[i], found, (share, dir) => progress((n + share) / roots.Count, dir), cancel);
            }
        }

        public static void Walk(string root, Action<string> found, Action<double, string> progress, CancellationToken cancel)
        {
            // Each folder hands its share of the progress on to its subfolders.
            var stack = new Stack<KeyValuePair<string, double>>();
            stack.Push(new KeyValuePair<string, double>(root, 1));
            double done = 0;
            while (stack.Count > 0 && !cancel.IsCancellationRequested)
            {
                var item = stack.Pop();
                progress(done, item.Key);
                var subs = new List<string>();
                if (IsGame(item.Key)) found(item.Key);
                else
                {
                    try
                    {
                        foreach (var sub in new DirectoryInfo(item.Key).GetDirectories())
                            if (!Skip.Contains(sub.Name) && (sub.Attributes & FileAttributes.ReparsePoint) == 0) subs.Add(sub.FullName);
                    }
                    catch (Exception) { }     // no access
                }
                if (subs.Count == 0) done += item.Value;
                for (int i = subs.Count - 1; i >= 0; i--) stack.Push(new KeyValuePair<string, double>(subs[i], item.Value / subs.Count));
            }
        }
    }
}
