using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>支持的界面语言（顺序与语言管理面板一致：简中、巴葡、日语、泰语、台繁、西语、韩语、法语、德语、英语）。</summary>
public enum GameLanguage
{
    ZhCN = 0, PtBR = 1, Ja = 2, Th = 3, ZhTW = 4, EsES = 5, Ko = 6, Fr = 7, De = 8, En = 9
}

[Serializable]
public class LocItem
{
    public string k;
    public string v;
}

[Serializable]
public class LocFile
{
    public LocItem[] items;
}

/// <summary>
/// 运行时多语言：中文原文作为 key，翻译表放在 Resources/Loc/loc_&lt;code&gt;.json。
/// 首次启动按系统语言决定界面语言（简体中文 / 繁体中文 / 日语 / 泰语 / 葡萄牙语 / 西班牙语 / 韩语 / 法语 / 德语 / 英语），
/// 系统语言不在支持范围内时回退英语；玩家在暂停菜单的「语言管理」里选择后会写入 PlayerPrefs 并立即生效。
/// 命令行 -lang &lt;code&gt; 仅供测试（不写偏好）。
/// </summary>
public static class Loc
{
    public const string PrefKey = "WolfLang";

    public static readonly GameLanguage[] MenuOrder =
    {
        GameLanguage.ZhCN, GameLanguage.PtBR, GameLanguage.Ja, GameLanguage.Th, GameLanguage.ZhTW,
        GameLanguage.EsES, GameLanguage.Ko, GameLanguage.Fr, GameLanguage.De, GameLanguage.En
    };

    private static bool inited;
    private static GameLanguage current = GameLanguage.En;
    private static readonly Dictionary<string, string> dict = new Dictionary<string, string>();
    private static readonly Dictionary<string, string> fallbackEn = new Dictionary<string, string>();
    private static bool dictLoaded;

    public static GameLanguage Current
    {
        get { EnsureInit(); return current; }
    }

    public static void EnsureInit()
    {
        if (inited) return;
        inited = true;
        GameLanguage lang = DetectSystemLanguage();
        string saved = PlayerPrefs.GetString(PrefKey, "");
        GameLanguage savedLang;
        if (!string.IsNullOrEmpty(saved) && TryParseCode(saved, out savedLang)) lang = savedLang;
        // 仅用于自动化测试 / 截图：Corridor3D.exe -lang ja ...
        string cli = GetCommandLineArg("-lang");
        GameLanguage cliLang;
        if (!string.IsNullOrEmpty(cli) && TryParseCode(cli, out cliLang)) lang = cliLang;
        SetLoaded(lang);
    }

    public static string Code(GameLanguage l)
    {
        switch (l)
        {
            case GameLanguage.ZhCN: return "zh-CN";
            case GameLanguage.PtBR: return "pt-BR";
            case GameLanguage.Ja: return "ja";
            case GameLanguage.Th: return "th";
            case GameLanguage.ZhTW: return "zh-TW";
            case GameLanguage.EsES: return "es-ES";
            case GameLanguage.Ko: return "ko";
            case GameLanguage.Fr: return "fr";
            case GameLanguage.De: return "de";
            default: return "en";
        }
    }

    /// <summary>语言选项里显示的原生名称（不随界面语言变化，方便任何语言的玩家认出自己的语言）。</summary>
    public static string NativeName(GameLanguage l)
    {
        switch (l)
        {
            case GameLanguage.ZhCN: return "简体中文";
            case GameLanguage.PtBR: return "Português (Brasil)";
            case GameLanguage.Ja: return "日本語";
            case GameLanguage.Th: return "ไทย";
            case GameLanguage.ZhTW: return "繁體中文（台灣）";
            case GameLanguage.EsES: return "Español (España)";
            case GameLanguage.Ko: return "한국어";
            case GameLanguage.Fr: return "Français";
            case GameLanguage.De: return "Deutsch";
            default: return "English";
        }
    }

    public static bool TryParseCode(string code, out GameLanguage lang)
    {
        lang = GameLanguage.En;
        if (string.IsNullOrEmpty(code)) return false;
        string c = code.Trim().Replace("_", "-").ToLowerInvariant();
        if (c == "zh" || c == "zh-cn" || c == "zh-hans" || c == "zh-sg" || c == "chs") { lang = GameLanguage.ZhCN; return true; }
        if (c == "zh-tw" || c == "zh-hk" || c == "zh-mo" || c == "zh-hant" || c == "cht") { lang = GameLanguage.ZhTW; return true; }
        if (c == "pt" || c == "pt-br" || c == "pt-pt") { lang = GameLanguage.PtBR; return true; }
        if (c == "ja" || c == "ja-jp" || c == "jp") { lang = GameLanguage.Ja; return true; }
        if (c == "th" || c == "th-th") { lang = GameLanguage.Th; return true; }
        if (c == "es" || c == "es-es" || c == "es-419") { lang = GameLanguage.EsES; return true; }
        if (c == "ko" || c == "ko-kr") { lang = GameLanguage.Ko; return true; }
        if (c == "fr" || c == "fr-fr") { lang = GameLanguage.Fr; return true; }
        if (c == "de" || c == "de-de") { lang = GameLanguage.De; return true; }
        if (c == "en" || c == "en-us" || c == "en-gb" || c == "en-au" || c == "en-ca") { lang = GameLanguage.En; return true; }
        return false;
    }

    public static GameLanguage DetectSystemLanguage()
    {
        // 不支持的 SystemLanguage 一律回退英语
        switch (Application.systemLanguage)
        {
            case SystemLanguage.ChineseSimplified: return GameLanguage.ZhCN;
            case SystemLanguage.ChineseTraditional: return GameLanguage.ZhTW;
            case SystemLanguage.Chinese: return GameLanguage.ZhCN;
            case SystemLanguage.Portuguese: return GameLanguage.PtBR;
            case SystemLanguage.Japanese: return GameLanguage.Ja;
            case SystemLanguage.Thai: return GameLanguage.Th;
            case SystemLanguage.Spanish: return GameLanguage.EsES;
            case SystemLanguage.Korean: return GameLanguage.Ko;
            case SystemLanguage.French: return GameLanguage.Fr;
            case SystemLanguage.German: return GameLanguage.De;
            case SystemLanguage.English: return GameLanguage.En;
            default: return GameLanguage.En;
        }
    }

    /// <summary>切换语言并记住选择（播放器内调用）。</summary>
    public static void SetLanguage(GameLanguage lang)
    {
        EnsureInit();
        SetLoaded(lang);
        PlayerPrefs.SetString(PrefKey, Code(lang));
        PlayerPrefs.Save();
    }

    /// <summary>自动化回归专用：仅本次运行强制语言（不写 PlayerPrefs；找按钮仍按简体中文文案）。</summary>
    public static void ForceForTest(GameLanguage lang)
    {
        EnsureInit();
        SetLoaded(lang);
    }

    private static void SetLoaded(GameLanguage lang)
    {
        current = lang;
        dict.Clear();
        fallbackEn.Clear();
        dictLoaded = true;
        if (lang == GameLanguage.ZhCN) return;
        LoadTable("Loc/loc_" + Code(lang), dict);
        // 英文兜底表：某条译文缺失时回退英语（而不是露出中文原文）
        if (lang != GameLanguage.En) LoadTable("Loc/loc_en", fallbackEn);
    }

    private static void LoadTable(string resourcePath, Dictionary<string, string> target)
    {
        TextAsset ta = Resources.Load<TextAsset>(resourcePath);
        if (ta == null)
        {
            Debug.LogWarning("[Loc] missing language file: " + resourcePath);
            return;
        }
        try
        {
            LocFile file = JsonUtility.FromJson<LocFile>(ta.text);
            if (file != null && file.items != null)
            {
                foreach (LocItem it in file.items)
                {
                    if (!string.IsNullOrEmpty(it.k)) target[it.k] = it.v ?? "";
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Loc] failed to parse " + resourcePath + ": " + e.Message);
        }
    }

    /// <summary>按中文原文查翻译；没有对应条目时回退英语，再没有则原样返回中文。</summary>
    public static string T(string zh)
    {
        if (string.IsNullOrEmpty(zh)) return zh ?? "";
        EnsureInit();
        if (current == GameLanguage.ZhCN || dict.Count == 0) return zh;
        string v;
        if (dict.TryGetValue(zh, out v) && !string.IsNullOrEmpty(v)) return v;
        if (fallbackEn.TryGetValue(zh, out v) && !string.IsNullOrEmpty(v)) return v;
        return zh;
    }

    /// <summary>模板翻译 + string.Format（模板里的 {0} {1} 为占位符）。</summary>
    public static string F(string zhFmt, params object[] args)
    {
        string fmt = T(zhFmt);
        if (args == null || args.Length == 0) return fmt;
        try { return string.Format(CultureInfo.InvariantCulture, fmt, args); }
        catch { return zhFmt; }
    }

    /// <summary>投票 / 对话里用到的玩家称呼（"你"、"弃票"、"3 号"）。</summary>
    public static string Player(string name)
    {
        if (string.IsNullOrEmpty(name)) return "";
        EnsureInit();
        if (current == GameLanguage.ZhCN) return name;
        if (name == "你" || name == "弃票") return T(name);
        if (name.Length >= 3 && name.EndsWith(" 号"))
        {
            string num = name.Substring(0, name.Length - 2).Trim();
            return F("{0} 号", num);
        }
        return T(name);
    }

    /// <summary>本地化角色静态数据（逻辑用的 RoleDatabase.Roles 原表不动）。</summary>
    public static RoleData LocalizeRole(RoleData r)
    {
        if (Current == GameLanguage.ZhCN) return r;
        r.name = T(r.name);
        r.shortName = T(r.shortName);
        r.skillType = T(r.skillType);
        r.skillEffect = T(r.skillEffect);
        return r;
    }

    /// <summary>本地化关卡数据（复制一份并翻译所有展示字段，原目录数据保持中文以兼容逻辑判断）。</summary>
    public static TutorialLevelDef LocalizeLevel(TutorialLevelDef d)
    {
        if (d == null || Current == GameLanguage.ZhCN) return d;
        TutorialLevelDef c = new TutorialLevelDef();
        c.id = d.id;
        c.title = TS(d.title);
        c.subtitle = TS(d.subtitle);
        c.faction = TS(d.faction);
        c.roleText = TS(d.roleText);
        c.objective = TS(d.objective);
        c.notes = TS(d.notes);
        c.reviewText = TS(d.reviewText);
        c.cardSkillLine = TS(d.cardSkillLine);
        c.successTitle = TS(d.successTitle);
        c.failureHint = TS(d.failureHint);
        if (d.stepTitles != null)
        {
            c.stepTitles = new string[d.stepTitles.Length];
            for (int i = 0; i < d.stepTitles.Length; i++) c.stepTitles[i] = TS(d.stepTitles[i]);
        }
        if (d.stepTasks != null)
        {
            c.stepTasks = new string[d.stepTasks.Length];
            for (int i = 0; i < d.stepTasks.Length; i++) c.stepTasks[i] = TS(d.stepTasks[i]);
        }
        if (d.quiz != null)
        {
            c.quiz = new QuizQuestion[d.quiz.Length];
            for (int i = 0; i < d.quiz.Length; i++)
            {
                QuizQuestion q = d.quiz[i];
                QuizQuestion cq = new QuizQuestion();
                cq.question = TS(q.question);
                cq.correct = q.correct;
                cq.explanation = TS(q.explanation);
                if (q.options != null)
                {
                    cq.options = new string[q.options.Length];
                    for (int j = 0; j < q.options.Length; j++) cq.options[j] = TS(q.options[j]);
                }
                c.quiz[i] = cq;
            }
        }
        return c;
    }

    private static string TS(string s)
    {
        return string.IsNullOrEmpty(s) ? s : T(s);
    }

    private static string GetCommandLineArg(string flag)
    {
        try
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == flag && i + 1 < args.Length) return args[i + 1];
                if (args[i].StartsWith(flag + "=", StringComparison.OrdinalIgnoreCase)) return args[i].Substring(flag.Length + 1);
            }
        }
        catch { }
        return null;
    }
}
