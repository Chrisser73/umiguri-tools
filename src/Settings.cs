using System;
using System.IO;
using System.Linq;
using System.Text;

namespace UmiguriTools
{
    /// <summary>Remembers the last game folder and the language in %APPDATA%\UmiguriTools\settings.txt.</summary>
    public static class Settings
    {
        static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "UmiguriTools", "settings.txt"); }
        }

        static string[] Lines()
        {
            try { return File.Exists(FilePath) ? File.ReadAllLines(FilePath, Encoding.UTF8) : new string[0]; }
            catch (Exception) { return new string[0]; }
        }

        public static string Get(string key)
        {
            string line = Lines().FirstOrDefault(l => l.StartsWith(key + "="));
            return line == null ? null : line.Substring(key.Length + 1);
        }

        public static void Set(string key, string value)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllLines(FilePath, Lines().Where(l => !l.StartsWith(key + "=")).Concat(new[] { key + "=" + value }), Encoding.UTF8);
            }
            catch (Exception) { }     // settings are a convenience only
        }
    }
}
