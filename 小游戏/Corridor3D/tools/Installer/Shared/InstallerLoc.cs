using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.Win32;

namespace MengshouShared
{
    /// <summary>安装程序 / 卸载程序支持的界面语言（顺序与游戏语言管理面板一致）。</summary>
    public enum AppLanguage
    {
        ZhCN = 0, PtBR = 1, Ja = 2, Th = 3, ZhTW = 4, EsES = 5, Ko = 6, Fr = 7, De = 8, En = 9
    }

    /// <summary>
    /// 安装程序 / 卸载程序共用的多语言表：
    /// 首次运行按 Windows 界面语言（CultureInfo.CurrentUICulture）自动选择，不在支持范围内回退英语；
    /// 玩家在界面右上角「语言管理」切换后写入 HKCU\Software\MengshouParty\WolfTutorial\UiLang，两个程序共享并记住选择。
    /// 翻译数据嵌在 InstallerLoc.txt（每行：语言代码 \t key \t base64(UTF-8 文本)）。
    /// </summary>
    public static class InstallerLoc
    {
        public const string PrefKeyPath = @"Software\MengshouParty\WolfTutorial";
        private const string PrefValueName = "UiLang";

        public static readonly AppLanguage[] MenuOrder =
        {
            AppLanguage.ZhCN, AppLanguage.PtBR, AppLanguage.Ja, AppLanguage.Th, AppLanguage.ZhTW,
            AppLanguage.EsES, AppLanguage.Ko, AppLanguage.Fr, AppLanguage.De, AppLanguage.En
        };

        private static bool inited;
        private static AppLanguage current = AppLanguage.En;
        private static readonly Dictionary<string, Dictionary<string, string>> tables = new Dictionary<string, Dictionary<string, string>>();

        public static AppLanguage Current
        {
            get { Init(); return current; }
        }

        public static void Init()
        {
            if (inited) return;
            inited = true;
            LoadTables();
            AppLanguage lang = DetectSystemLanguage();
            string saved = ReadSaved();
            AppLanguage savedLang;
            if (!string.IsNullOrEmpty(saved) && TryParseCode(saved, out savedLang)) lang = savedLang;
            current = lang;
        }

        public static string Code(AppLanguage l)
        {
            switch (l)
            {
                case AppLanguage.ZhCN: return "zh-CN";
                case AppLanguage.PtBR: return "pt-BR";
                case AppLanguage.Ja: return "ja";
                case AppLanguage.Th: return "th";
                case AppLanguage.ZhTW: return "zh-TW";
                case AppLanguage.EsES: return "es-ES";
                case AppLanguage.Ko: return "ko";
                case AppLanguage.Fr: return "fr";
                case AppLanguage.De: return "de";
                default: return "en";
            }
        }

        public static string NativeName(AppLanguage l)
        {
            switch (l)
            {
                case AppLanguage.ZhCN: return "简体中文";
                case AppLanguage.PtBR: return "Português (Brasil)";
                case AppLanguage.Ja: return "日本語";
                case AppLanguage.Th: return "ไทย";
                case AppLanguage.ZhTW: return "繁體中文（台灣）";
                case AppLanguage.EsES: return "Español (España)";
                case AppLanguage.Ko: return "한국어";
                case AppLanguage.Fr: return "Français";
                case AppLanguage.De: return "Deutsch";
                default: return "English";
            }
        }

        public static bool TryParseCode(string code, out AppLanguage lang)
        {
            lang = AppLanguage.En;
            if (string.IsNullOrEmpty(code)) return false;
            string c = code.Trim().Replace("_", "-").ToLowerInvariant();
            if (c == "zh" || c == "zh-cn" || c == "zh-hans" || c == "zh-sg") { lang = AppLanguage.ZhCN; return true; }
            if (c == "zh-tw" || c == "zh-hk" || c == "zh-mo" || c == "zh-hant") { lang = AppLanguage.ZhTW; return true; }
            if (c == "pt" || c == "pt-br" || c == "pt-pt") { lang = AppLanguage.PtBR; return true; }
            if (c == "ja" || c == "ja-jp") { lang = AppLanguage.Ja; return true; }
            if (c == "th" || c == "th-th") { lang = AppLanguage.Th; return true; }
            if (c == "es" || c == "es-es" || c == "es-419") { lang = AppLanguage.EsES; return true; }
            if (c == "ko" || c == "ko-kr") { lang = AppLanguage.Ko; return true; }
            if (c == "fr" || c == "fr-fr") { lang = AppLanguage.Fr; return true; }
            if (c == "de" || c == "de-de") { lang = AppLanguage.De; return true; }
            if (c == "en" || c == "en-us" || c == "en-gb") { lang = AppLanguage.En; return true; }
            return false;
        }

        /// <summary>按 Windows 显示语言判断；不支持的语言（含无对应翻译的）回退英语。</summary>
        public static AppLanguage DetectSystemLanguage()
        {
            try
            {
                AppLanguage l;
                if (TryFromCulture(CultureInfo.CurrentUICulture, out l)) return l;
                if (TryFromCulture(CultureInfo.CurrentCulture, out l)) return l;
                if (TryFromCulture(CultureInfo.InstalledUICulture, out l)) return l;
            }
            catch { }
            return AppLanguage.En;
        }

        private static bool TryFromCulture(CultureInfo ci, out AppLanguage lang)
        {
            lang = AppLanguage.En;
            if (ci == null) return false;
            string n = (ci.Name ?? "").ToLowerInvariant();
            if (n.Length == 0) return false;
            if (n == "zh-tw" || n == "zh-hk" || n == "zh-mo" || n.StartsWith("zh-hant") || n == "zh-tw" || ci.TwoLetterISOLanguageName == "zh" && (n.Contains("tw") || n.Contains("hk") || n.Contains("mo") || n.Contains("hant")))
            {
                lang = AppLanguage.ZhTW; return true;
            }
            switch (ci.TwoLetterISOLanguageName.ToLowerInvariant())
            {
                case "zh": lang = AppLanguage.ZhCN; return true;
                case "pt": lang = AppLanguage.PtBR; return true;
                case "ja": lang = AppLanguage.Ja; return true;
                case "th": lang = AppLanguage.Th; return true;
                case "es": lang = AppLanguage.EsES; return true;
                case "ko": lang = AppLanguage.Ko; return true;
                case "fr": lang = AppLanguage.Fr; return true;
                case "de": lang = AppLanguage.De; return true;
                case "en": lang = AppLanguage.En; return true;
                default: return false;
            }
        }

        public static void SetLanguage(AppLanguage lang, bool save)
        {
            Init();
            current = lang;
            if (save) Save(lang);
        }

        public static string T(string key)
        {
            Init();
            Dictionary<string, string> table;
            string v;
            if (tables.TryGetValue(Code(current), out table) && table.TryGetValue(key, out v) && !string.IsNullOrEmpty(v)) return v;
            if (tables.TryGetValue("en", out table) && table.TryGetValue(key, out v) && !string.IsNullOrEmpty(v)) return v;
            if (tables.TryGetValue("zh-CN", out table) && table.TryGetValue(key, out v)) return v;
            return key;
        }

        public static string F(string key, params object[] args)
        {
            string fmt = T(key);
            if (args == null || args.Length == 0) return fmt;
            try { return string.Format(CultureInfo.InvariantCulture, fmt, args); }
            catch { return fmt; }
        }

        private static void Save(AppLanguage lang)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(PrefKeyPath))
                {
                    if (k != null) k.SetValue(PrefValueName, Code(lang), RegistryValueKind.String);
                }
            }
            catch { }
        }

        private static string ReadSaved()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(PrefKeyPath))
                {
                    if (k != null) return k.GetValue(PrefValueName) as string;
                }
            }
            catch { }
            return null;
        }

        private static void LoadTables()
        {
            if (tables.Count > 0) return;
            try
            {
                Assembly asm = typeof(InstallerLoc).Assembly;
                using (Stream s = asm.GetManifestResourceStream("InstallerLoc.txt"))
                {
                    if (s == null) return;
                    using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                    {
                        string line;
                        while ((line = sr.ReadLine()) != null)
                        {
                            if (line.Length == 0) continue;
                            string[] parts = line.Split('\t');
                            if (parts.Length < 3) continue;
                            string code = parts[0], key = parts[1];
                            string val;
                            try { val = Encoding.UTF8.GetString(Convert.FromBase64String(parts[2])); }
                            catch { continue; }
                            Dictionary<string, string> t;
                            if (!tables.TryGetValue(code, out t))
                            {
                                t = new Dictionary<string, string>();
                                tables[code] = t;
                            }
                            t[key] = val;
                        }
                    }
                }
            }
            catch { }
        }
    }
}
