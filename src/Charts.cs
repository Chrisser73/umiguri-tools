using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace UmiguriTools
{
    /// <summary>Difficulty numbers as UMIGURI reads them, and how Project Sekai names map onto them.</summary>
    public static class Difficulty
    {
        public const int WorldsEnd = 4;
        public const int Ultima = 5;

        public static readonly string[] Names = { "BASIC", "ADVANCED", "EXPERT", "MASTER", "WORLD'S END", "ULTIMA" };

        // Project Sekai numbers master as 4, which UMIGURI reads as WORLD'S END.
        static readonly Dictionary<string, int> SekaiNames = new Dictionary<string, int>
        {
            { "easy", 0 }, { "normal", 1 }, { "hard", 2 }, { "expert", 3 }, { "master", Ultima }, { "append", Ultima }
        };

        public static string Name(int? d)
        {
            if (d == null) return "?";
            return d >= 0 && d < Names.Length ? Names[d.Value] : "#" + d;
        }

        public static int? FromSekaiName(string token)
        {
            int d;
            return token != null && SekaiNames.TryGetValue(token, out d) ? d : (int?)null;
        }
    }

    /// <summary>One .sus or .ugc file with the header fields the tool needs.</summary>
    public class Chart
    {
        public string Path;
        public bool IsUgc;
        public bool Disabled;          // *.sus.off
        public string Title = "", Artist = "", SongId = "", Wave = "", Jacket = "", Level = "";
        public int? Diff;
        public bool HasWorldsEndAttribute;
        public bool SekaiMarker;
        public string NameToken;       // easy, normal, ... taken from the file name
        public string BodyHash;        // content without the header lines this tool edits

        // Filled in by the analyzer.
        public int? Effective;         // difficulty after mapping
        public bool Uncertain;
        public bool NeedsMap { get { return Effective != Diff; } }

        public string Dir { get { return System.IO.Path.GetDirectoryName(Path); } }
        public string FileName { get { return System.IO.Path.GetFileName(Path); } }

        static readonly Regex TokenRx = new Regex(@"(?<![a-z])(easy|normal|hard|expert|master|append)(?![a-z])",
            RegexOptions.IgnoreCase | RegexOptions.RightToLeft);

        public static bool IsChartFile(string path)
        {
            string p = path.ToLowerInvariant();
            return p.EndsWith(".sus") || p.EndsWith(".ugc") || p.EndsWith(".sus.off");
        }

        public static Chart Load(string path)
        {
            var c = new Chart { Path = path };
            string lower = path.ToLowerInvariant();
            c.IsUgc = lower.EndsWith(".ugc");
            c.Disabled = lower.EndsWith(".off");

            byte[] bytes = File.ReadAllBytes(path);
            string text = ChartText.Decode(bytes).TrimStart('\uFEFF');

            c.Title = Get(text, c.IsUgc, "TITLE");
            c.Artist = Get(text, c.IsUgc, "ARTIST");
            c.SongId = Get(text, c.IsUgc, "SONGID");
            c.Jacket = Get(text, c.IsUgc, "JACKET");
            c.Wave = Get(text, c.IsUgc, c.IsUgc ? "BGM" : "WAVE");
            c.Level = Get(text, c.IsUgc, c.IsUgc ? "LEVEL" : "PLAYLEVEL");

            string diff = Get(text, c.IsUgc, c.IsUgc ? "DIFF" : "DIFFICULTY");
            Match dm = Regex.Match(diff, @"^(\d{1,3})(.*)$");
            if (dm.Success)
            {
                c.Diff = int.Parse(dm.Groups[1].Value);
                c.HasWorldsEndAttribute = dm.Groups[2].Value.Trim().Length > 0;   // e.g. 4:X*5
            }
            c.Effective = c.Diff;

            if (!c.IsUgc)
            {
                foreach (string line in text.Substring(0, Math.Min(text.Length, 4096)).Split('\n'))
                    if (!line.StartsWith("#") && Regex.IsMatch(line, "Project ?Sekai|PjskSUSPatcher", RegexOptions.IgnoreCase))
                        c.SekaiMarker = true;
            }

            Match tm = TokenRx.Match(System.IO.Path.GetFileName(path));
            if (tm.Success) c.NameToken = tm.Value.ToLowerInvariant();

            string body = Regex.Replace(text, @"(?im)^(#DIFFICULTY|#WAVE|#JACKET|#SONGID|@DIFF|@BGM|@JACKET|@SONGID)[ \t].*\r?\n?", "");
            using (var sha = SHA1.Create())
                c.BodyHash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(body)));
            return c;
        }

        static string Get(string text, bool ugc, string key)
        {
            Match m = ChartText.HeaderRegex(ugc, key).Match(text);
            return m.Success ? m.Groups[2].Value.Trim().Trim('"').Trim() : "";
        }

        /// <summary>True when both files belong to the same song. Files without any identity count as matching.</summary>
        public bool SameSong(Chart o)
        {
            if (SongId.Length > 0 && SongId == o.SongId) return true;
            string a = Norm(Title), b = Norm(o.Title);
            if (a.Length > 0 && a == b) return true;
            return (SongId.Length == 0 && a.Length == 0) || (o.SongId.Length == 0 && b.Length == 0);
        }

        public static string Norm(string s)
        {
            return Regex.Replace((s ?? "").Normalize(NormalizationForm.FormKC).ToLowerInvariant(), @"\s+", "");
        }
    }

    /// <summary>Reads and edits single header lines and leaves every other byte of the file alone.</summary>
    public static class ChartText
    {
        static readonly Encoding Latin1 = Encoding.GetEncoding(28591);

        static Encoding Detect(byte[] bytes)
        {
            try { new UTF8Encoding(false, true).GetString(bytes); return new UTF8Encoding(false); }
            catch (DecoderFallbackException) { return Encoding.GetEncoding(932); }
        }

        public static string Decode(byte[] bytes) { return Detect(bytes).GetString(bytes); }

        public static Regex HeaderRegex(bool ugc, string key)
        {
            return new Regex(@"(?im)^(" + (ugc ? "@" : "#") + key + @"[ \t]+)([^\r\n]*?)(?=[ \t]*\r?$)");
        }

        public static byte[] SetHeader(byte[] bytes, bool ugc, string key, string value)
        {
            // Latin-1 maps each byte to one char, so everything around the edited value survives unchanged.
            string raw = Latin1.GetString(bytes);
            string val = Latin1.GetString(Detect(bytes).GetBytes(value));
            string bom = raw.StartsWith("\u00EF\u00BB\u00BF") ? raw.Substring(0, 3) : "";
            raw = raw.Substring(bom.Length);

            Match m = HeaderRegex(ugc, key).Match(raw);
            if (m.Success)
            {
                Group g = m.Groups[2];
                raw = raw.Substring(0, g.Index) + val + raw.Substring(g.Index + g.Length);
            }
            else
            {
                string nl = raw.Contains("\r\n") ? "\r\n" : "\n";
                raw = (ugc ? "@" : "#") + key + (ugc ? "\t" : " ") + val + nl + raw;
            }
            return Latin1.GetBytes(bom + raw);
        }

        public static byte[] SetDifficulty(byte[] bytes, int diff)
        {
            return SetHeader(bytes, false, "DIFFICULTY", diff.ToString());
        }

        /// <param name="field">m.audio, m.cover or m.id, the same keys that name the missing content.</param>
        public static byte[] SetField(byte[] bytes, bool ugc, string field, string value)
        {
            string key = field == "m.audio" ? (ugc ? "BGM" : "WAVE") : field == "m.cover" ? "JACKET" : "SONGID";
            return SetHeader(bytes, ugc, key, ugc ? value : "\"" + value + "\"");
        }
    }
}
