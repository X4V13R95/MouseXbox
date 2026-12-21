using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace MouseXbox
{
    internal sealed class Language
    {
        private readonly string[] fields;
        public string Code => fields[0];
        public string Name => fields[1];
        public string LanguageLabel => fields[2];
        public string Shortcuts => fields[3];
        public string Desktop => fields[4];
        public string StartMenu => fields[5];
        public string Startup => fields[6];
        public string Launch => fields[7];
        public string Pause => fields[8];
        public string Resume => fields[9];
        public string Exit => fields[10];
        public string Active => fields[11];
        public string Paused => fields[12];
        public string Waiting => fields[13];
        public string KeyboardError => fields[14];
        public string StartupError => fields[15];
        public string Account => fields[16];
        public string Install => fields[17];
        public string Cancel => fields[18];
        public string Finish => fields[19];
        public string Done => fields[20];
        public string Failed => fields[21];
        public string Repair => fields[22];
        public string Remove => fields[23];
        public string Replace => fields[24];
        public string ChangeCombo => fields[25];
        public string PressCombo => fields[26];
        public bool IsRtl => Code == "ar-SA" || Code == "he-IL";
        public override string ToString() => Name;

        private Language(string line)
        {
            fields = line.Split('|');
            if (fields.Length != 27 || fields.Any(string.IsNullOrWhiteSpace))
                throw new InvalidDataException("Incomplete language: " + Code);
        }

        private static IEnumerable<Language> Read()
        {
            using (var stream = typeof(Language).Assembly.GetManifestResourceStream("Languages.txt"))
            using (var reader = new StreamReader(stream))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                    if (line.Length > 0 && !line.StartsWith("#")) yield return new Language(line);
            }
        }

        public static readonly Language[] All = Read().OrderBy(x => x.Code != "en-US")
            .ThenBy(x => x.Name, StringComparer.InvariantCultureIgnoreCase).ToArray();

        [DllImport("kernel32.dll")]
        private static extern ushort GetUserDefaultUILanguage();

        public static Language Find(string code)
        {
            string tag = (code ?? "").Trim().Replace('_', '-').ToLowerInvariant();
            var exact = All.FirstOrDefault(x => x.Code.Equals(tag, StringComparison.OrdinalIgnoreCase));
            if (exact != null) return exact;

            string primary = tag.Split('-')[0];
            switch (primary)
            {
                case "zh":
                    if (tag.Contains("-hk") || tag.Contains("-mo")) return Find("zh-HK");
                    if (tag.Contains("-hant") || tag.Contains("-tw") || tag == "zh-cht") return Find("zh-TW");
                    return Find("zh-CN");
                case "pt": return Find(tag.Contains("-br") ? "pt-BR" : "pt-PT");
                case "no":
                case "nn": return Find("nb-NO");
                case "iw": return Find("he-IL");
            }
            return All.FirstOrDefault(x => x.Code.StartsWith(primary + "-", StringComparison.OrdinalIgnoreCase))
                ?? All[0];
        }

        public static Language Current()
        {
            string value = Registry.GetValue(@"HKEY_CURRENT_USER\Software\MouseXbox", "Language", null) as string;
            if (!string.IsNullOrWhiteSpace(value)) return Find(value);
            // Use the display language of the signed-in user, independent of regional formatting.
            try { return Find(CultureInfo.GetCultureInfo(GetUserDefaultUILanguage()).Name); }
            catch (CultureNotFoundException) { return Find(CultureInfo.CurrentUICulture.Name); }
        }
    }
}
