using System;

public enum TutorialLevel
{
    Select = 0, FaceShifter = 1, Peanut = 2,
    // 其余 22 个角色的教学试炼（数据见 TrialCatalog.cs）
    GoodCommon = 10, GoodStreamer = 11, GoodScreamer = 12, GoodGuard = 13, GoodSingleKnife = 14,
    GoodWolfGrandma = 15, GoodAvenger = 16, GoodBigEars = 17, GoodEngineer = 18, GoodForensic = 19, GoodRadar = 20,
    KillerCommon = 30, KillerInvisible = 31, KillerProfessional = 32, KillerRiddle = 33, KillerBerserker = 34,
    KillerSilent = 35, KillerBomber = 36,
    NeutralFool = 40, NeutralReaper = 41, NeutralCarnivore = 42, NeutralHaka = 43
}

public class QuizQuestion
{
    public string question;
    public string[] options;
    public int correct;
    public string explanation;
}

/// <summary>一关教学的数据：角色卡、任务列表（数据驱动）、结算回顾、小测题目。</summary>
public class TutorialLevelDef
{
    public TutorialLevel id;
    public string title;
    public string subtitle;
    public string faction;
    public string roleText;
    public string objective;
    public string notes;
    public string[] stepTitles;
    public string[] stepTasks;
    public string reviewText;
    public QuizQuestion[] quiz;

    // ---- 24 关通用扩展字段（旧两关留空走默认逻辑） ----
    public string cardSkillLine;   // 左上角角色卡 & 角色选择卡上的技能提示
    public string successTitle;    // 过关结算卡标题
    public string failureHint;     // 失败弹窗的过关提示
}

/// <summary>教学关卡目录：新增第三关时只需要在这里加一份数据。</summary>
public static class TutorialCatalog
{
    public static readonly TutorialLevelDef FaceShifter = new TutorialLevelDef
    {
        cardSkillLine = "主动技能 · 变脸（复制 → 变身）",
        id = TutorialLevel.FaceShifter,
        title = "变脸杀手",
        subtitle = "第一关 · 伪装行骗",
        faction = "杀手（坏人）",
        roleText = "你是【变脸杀手】，杀手阵营。\n\n主动技能【变脸】：靠近任意一名玩家，按 C 复制对方的装扮；再按一次 C，变成对方的样子。\n\n变脸之后，别人看到的是那副外表——他们认的是「外观」，不是你本人。",
        objective = "本关目标：伪装成 3 号，骗取好人 5 号的信任，栽赃 2 号，并在会议里把 2 号投出去。",
        notes = "教学简化：本关是单人脚本教学，6 个 NPC 的发言和投票由「认知表」驱动，不代表完整对局流程。\n操作：WASD 移动 · 滑动鼠标转动视角 · Shift 冲刺 · Space 跳 · C 复制/变身 · F 互动 · ESC 暂停 · R 重开 · H 隐藏提示",
        stepTitles = new[] { "任务 1/5 · 复制", "任务 2/5 · 变身", "任务 3/5 · 行骗", "任务 4/5 · 露馅", "任务 5/5 · 会议" },
        stepTasks = new[]
        {
            "走到 3 号 NPC 身边（2 米内），按 C 复制它的外观。",
            "再按一次 C，变成 3 号的样子。",
            "以 3 号的外形走到 5 号面前（2 米内），按 F 说话，选一句栽赃 2 号的话。",
            "真 3 号正沿走廊走向段 A（入口侧）。回到 2 号附近（2 号面朝入口方向），让 2 号同时撞见两个「3 号」。",
            "走到段 C 的红色「紧急会议按钮」（0, 0, 10）旁按 F 拉响会议，然后在会议里投票把 2 号投出去。"
        },
        reviewText = "结果回顾：\n① 复制：靠近 3 号按 C，记住它的外观。\n② 变身：再按一次 C，你的外观 ID 变成 3 号。\n③ 行骗：以 3 号的外形对 5 号说「2 号有问题」，5 号的认知表被改写为「3 号可信 / 2 号可疑」。\n④ 露馅：真 3 号沿走廊走到 2 号附近（段 A），2 号同时看到两个「3 号」，识破有人冒充——这就是变脸的破绽。\n⑤ 会议：5 号按认知表发言并带票，摇摆好人跟着投，2 号被投出，你成功甩锅。",
        quiz = new[]
        {
            new QuizQuestion
            {
                question = "变脸杀手按 C 键的正确用法是？",
                options = new[]
                {
                    "按一次 C 复制对方装扮，再按一次 C 变成对方的样子",
                    "按 C 直接击杀面前的玩家",
                    "按 C 隐身一段时间"
                },
                correct = 0,
                explanation = "规则原文：靠近任意一名玩家，按 C 键可以复制对方的装扮，再按一次 C 键即可变成对方的样子。"
            },
            new QuizQuestion
            {
                question = "为什么 5 号会相信「3 号」说的话？",
                options = new[]
                {
                    "因为 5 号看穿了你的真身",
                    "因为 NPC 认的是外观：你的外观 ID 变成 3 号后，5 号的认知表查到的就是 3 号",
                    "因为你是杀手，好人必须服从"
                },
                correct = 1,
                explanation = "NPC 的认知表用「外观 ID」查印象。你变成 3 号后，5 号查表查到的就是它印象里的 3 号，所以把话当成了 3 号说的。"
            },
            new QuizQuestion
            {
                question = "本关里变脸杀手在哪里露出了破绽？",
                options = new[]
                {
                    "在会议铃旁边被好人包围",
                    "被 2 号同时看到两个「3 号」——真的 3 号和变身后的你",
                    "走路速度太快被怀疑"
                },
                correct = 1,
                explanation = "变脸只能复制外观，没法让本人消失。真 3 号走到 2 号附近后，2 号同时看到两个「3 号」，这就是变脸的破绽。"
            }
        }
    };

    public static readonly TutorialLevelDef Peanut = new TutorialLevelDef
    {
        cardSkillLine = "主动技能 · 闻（按 V 调查）",
        id = TutorialLevel.Peanut,
        title = "花生侠",
        subtitle = "第二关 · 调查线索",
        faction = "良民（好人）",
        roleText = "你是【花生侠】，好人阵营。\n\n主动技能【闻】：靠近你怀疑的玩家，按 V 对其进行一次调查，屏幕下方会提示他「有嫌疑」或「没嫌疑」。\n\n查出嫌疑后，把线索带到会议里，靠投票把凶手投出去——花生侠没有刀。",
        objective = "本关目标：用 V 调查正前方的 NPC，然后拉响他身后的红色「紧急会议按钮」，在会议里把有嫌疑的人投出去。",
        notes = "教学简化：本关只在你正前方放 1 个 NPC（3 号）做演示，他离你最近、直接就是「有嫌疑」的人；为方便第一次上手，省略了「把线索告诉其他好人」的环节，调查后直接去拉红色紧急会议按钮。\n补充规则（原表标注待核实）：狼外婆侠有可能被调查出有嫌疑，所以「有嫌疑」不等于一定是杀手。\n操作：WASD 移动 · 滑动鼠标转动视角 · Shift 冲刺 · Space 跳 · V 调查 · F 互动 · ESC 暂停 · R 重开 · H 隐藏提示",
        stepTitles = new[] { "任务 1/2 · 调查", "任务 2/2 · 会议" },
        stepTasks = new[]
        {
            "走到正前方的 3 号身边（2 米内），按 V 调查他。",
            "走到 3 号身后的红色「紧急会议按钮」旁按 F 拉响会议，然后在会议上投票。"
        },
        reviewText = "结果回顾：\n① 调查：靠近正前方的 3 号按 V，屏幕下方提示「3 号有嫌疑」。\n② 会议：走到 3 号身后的红色「紧急会议按钮」旁按 F 拉响会议。\n③ 投票：投 3 号，3 号被投出，好人阵营获胜。\n（教学简化：本关只放 1 个 NPC 演示；真实对局里还要把线索告诉其他好人，再在会议里转述。）",
        quiz = new[]
        {
            new QuizQuestion
            {
                question = "花生侠用什么键调查玩家？",
                options = new[] { "C 键", "V 键", "F 键" },
                correct = 1,
                explanation = "规则原文：靠近你怀疑的玩家，按 V 键对其进行一次调查。"
            },
            new QuizQuestion
            {
                question = "调查出「有嫌疑」之后，花生侠应该怎么做？",
                options = new[]
                {
                    "直接击杀对方",
                    "把消息告诉其他好人，并在会议里说出来",
                    "什么都不用做"
                },
                correct = 1,
                explanation = "花生侠没有刀：查出嫌疑后要把消息告诉其他好人，靠会议投票把凶手投出去。"
            },
            new QuizQuestion
            {
                question = "被花生侠调查出「有嫌疑」的人一定是杀手吗？",
                options = new[]
                {
                    "一定是",
                    "不一定——规则表标注待核实：狼外婆侠也有可能被调查出有嫌疑",
                    "绝对不是"
                },
                correct = 1,
                explanation = "规则表在花生侠一行标注【待核实】：狼外婆侠有可能被调查出有嫌疑（尚未确认），所以有嫌疑不等于一定是杀手。"
            }
        }
    };

    public static TutorialLevelDef Get(TutorialLevel id)
    {
        if (id == TutorialLevel.Peanut) return Loc.LocalizeLevel(Peanut);
        if (id == TutorialLevel.FaceShifter) return Loc.LocalizeLevel(FaceShifter);
        return TrialCatalog.Get(id);
    }
}
