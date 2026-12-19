using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// 狼人杀教学演示的总导演：显式任务状态机 + 认知表驱动的会议。
/// 两关共用同一套流程骨架：变脸杀手（第一关）、花生侠（第二关）。
/// 新增关卡时：在 TutorialCatalog 加数据，并在这里补对应的阶段规则即可。
/// </summary>
public class TutorialDirector : MonoBehaviour
{
    public static TutorialDirector Instance { get; private set; }

    /// <summary>跨场景重载保留：要进入的关卡（Select = 显示选关）。</summary>
    public static TutorialLevel PendingLevel = TutorialLevel.Select;

    public enum Phase { None, LevelSelect, IntroCard, Playing, Paused, Dialogue, ExposeCard, Meeting, ResultCard, Quiz, Finished }

    private const string RoleFaceShifter = "变脸杀手";
    private const string RolePeanut = "花生侠";
    private const float FaceBellZ = 10f;    // 第一关：会议铃在段 C 中点
    private const float PeanutBellZ = -10f; // 花生侠关：红色「紧急会议按钮」放在演示 NPC 身后
    private static readonly Color ColFactionGood = new Color(0.36f, 0.76f, 0.53f, 1f);
    private static readonly Color ColFactionKiller = new Color(0.93f, 0.40f, 0.38f, 1f);
    private static readonly Color ColFactionNeutral = new Color(0.66f, 0.62f, 0.86f, 1f);

    private bool selectFromPause;
    private Phase pauseReturnPhase = Phase.None;

    private WolfUI ui;
    private TutorialLevel level;
    private TutorialLevelDef def;
    private PlayerSkills skills;
    private AppearanceSystem playerApp;
    private InteractDetector detector;
    private Transform playerT;
    private readonly NpcController[] npcs = new NpcController[7];
    private NpcController npc2, npc3, npc4, npc5;
    private MeetingBell bell;

    private int stepIndex;
    private bool hintsVisible = true;
    private TMPro.TMP_Text pipeManholeLabel;
    private string controlsSource = "";
    private int modalOpenedFrame = -1;

    // 变脸关会议快照
    private bool meetingFramed;
    private bool meetingExposed;
    private bool meetingWin;
    private string lastVerdict = "";

    // 花生侠关状态
    private bool suspectFound;
    private NpcController informedNpc;
    private readonly bool[] investigated = new bool[7];

    // 小测状态
    private int quizIndex;
    private int quizCorrect;
    private int quizSkipped;

    // ---- 角色试炼（其余 22 个角色）状态 ----
    private TutorialLevelDef trialDef;          // 非空 = 当前是通用角色试炼关
    private const float TrialBellX = -8.4f;     // 试炼关：红色「紧急会议按钮」放在段 A 尽头
    private const float TrialBellZ = -11.4f;
    private int talkedMask;
    private int infectedMask;
    private float trialTimer;
    private bool trialTimerOn;
    private bool trialDone;
    private float holdFTimer;
    private bool inPipe;
    private float pipeTimer;
    private bool pipeIsEngineer;
    private GameObject pipeManhole;
    private GameObject radarDevice;
    private readonly List<GameObject> radarDots = new List<GameObject>();
    private GameObject bombVisual;
    private int bombPhase;       // 0 无 / 1 已安放(隐藏期) / 2 倒计时中 / 3 已爆炸
    private float bombTimer;
    private int bombHolder;
    private bool trialInvisible;
    private int trialRollDone;
    private string trialVoteCorrect = "", trialWinText = "", trialLoseText = "";
    // 自动化测试钩子（仅用于不模拟真实键盘时驱动「长按 F / 按 F」流程，正常游玩不受影响）
    [System.NonSerialized] public bool debugHoldF;
    [System.NonSerialized] public bool debugTapF;
    private bool trialTapF;
    // 主播侠关：被 2 号袭击 → 倒地演出的状态机（0 未触发 / 1 2 号冲撞中 / 2 倒地中 / 3 已倒地等待按 F 拉会）
    private int trialDownPhase;
    private float trialDownTimer;
    private Vector3 trialAttackFrom, trialAttackTo;
    private Vector3 trialFallFromPos, trialFallToPos;
    private Quaternion trialFallFromRot, trialFallToRot;
    private const float StreamerLungeTime = 0.45f;   // 2 号从原地冲到玩家身边
    private const float StreamerFallTime = 0.55f;    // 玩家被扑倒（倒地姿态 + 位置抬到贴地）
    private const float StreamerMeetingDelay = 1.6f; // 倒地后停多久自动进入会议（让玩家看清阵亡提示，无需再按 F）

    // ---- 复仇侠：走到按钮旁 → 4 号从背后刀倒 3 号（倒地动画）→ 追 4 号 → V 出刀 ----
    private int avengerPhase;        // 0 等待走到按钮旁 / 1 4号趋近出刀 / 2 3号倒地中(等待落地) / 3 4号逃跑 + 复仇刀倒计时 / 4 4号被击倒演出中
    private float avengerTimer;
    private Vector3 avengerStabFrom, avengerStabTo;
    private Vector3[] avengerFleePath;
    private int avengerFleeIndex;
    private const float AvengerStabTime = 0.30f;        // 4 号从 3 号身后扑上去出刀
    private const float AvengerFallTime = 0.55f;        // 3 号 / 4 号倒地动画时长
    private const float AvengerFleeSpeed = 4.6f;        // 4 号逃跑速度（玩家步行 6 / 冲刺 9）
    private const float AvengerKnifeTime = 15f;         // 复仇刀倒计时（够追上绕两三个弯的 4 号）
    private const float AvengerTriggerRadius = 2.3f;    // 玩家走到距紧急会议按钮这么近就触发
    private const float NpcFallLiftY = 0.50f;           // 倒地后抬起高度（与玩家倒地一致，贴在地面）

    /// <summary>NPC 倒地动画条目：位置/朝向插值到躺平，落地时灰化并回调。</summary>
    private class NpcFallItem
    {
        public NpcController npc;
        public float t, dur;
        public Vector3 fromPos, toPos;
        public Quaternion fromRot, toRot;
        public bool done;
        public System.Action onDone;
    }

    private readonly List<NpcFallItem> npcFalls = new List<NpcFallItem>();

    public Phase CurrentPhase { get; private set; }
    public TutorialLevel CurrentLevel { get { return level; } }
    public int StepIndex { get { return stepIndex; } }
    public bool HintsVisible { get { return hintsVisible; } }
    public bool SuspectFound { get { return suspectFound; } }
    public bool MeetingWin { get { return meetingWin; } }
    public int QuizCorrect { get { return quizCorrect; } }
    public int QuizSkipped { get { return quizSkipped; } }
    public bool IsModalOpen { get { return ui != null && ui.IsModalOpen; } }
    public bool CanUseFaceShift { get { return level == TutorialLevel.FaceShifter; } }
    public bool CanUseInvestigate { get { return level == TutorialLevel.Peanut; } }
    public bool IsTrialLevel { get { return trialDef != null; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        PendingLevel = TutorialLevel.Select;
        Instance = null;
    }

    private void Awake()
    {
        Instance = this;
        // UI 挂在 WolfCanvas 上（ScreenSpaceOverlay 画布），这样锚点和缩放都按 1920x1080 计算。
        var canvasGo = GameObject.Find("WolfCanvas");
        if (canvasGo != null)
        {
            ui = canvasGo.GetComponent<WolfUI>();
            if (ui == null) ui = canvasGo.AddComponent<WolfUI>();
        }
        else
        {
            ui = GetComponent<WolfUI>();
            if (ui == null) ui = gameObject.AddComponent<WolfUI>();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        QualitySettings.antiAliasing = 4; // 3D 画面开 4x MSAA，高分屏边缘更清晰
        var player = GameObject.Find("Player");
        if (player != null)
        {
            playerT = player.transform;
            skills = player.GetComponent<PlayerSkills>();
            playerApp = player.GetComponent<AppearanceSystem>();
            detector = player.GetComponent<InteractDetector>();
        }
        for (int i = 1; i <= 6; i++)
        {
            var go = GameObject.Find("Npc_" + i);
            if (go != null) npcs[i] = go.GetComponent<NpcController>();
        }
        npc2 = npcs[2];
        npc3 = npcs[3];
        npc4 = npcs[4];
        npc5 = npcs[5];
        var bellGo = GameObject.Find("MeetingBell");
        if (bellGo != null) bell = bellGo.GetComponent<MeetingBell>();

        level = PendingLevel;
        if (level == TutorialLevel.Select) ShowLevelSelect();
        else BeginLevel(level);
    }

    private void Update()
    {
        // R：重开本关（任何时候都可用，包括面板打开时）
        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartLevel();
            return;
        }

        // ESC：打开暂停菜单（重新开始此关卡 / 选择其他角色）；在暂停菜单里再按一次 ESC 继续游戏
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (CurrentPhase == Phase.Playing || CurrentPhase == Phase.IntroCard || CurrentPhase == Phase.LevelSelect) { OpenPauseMenu(); return; }
            if (CurrentPhase == Phase.Paused) { ClosePauseMenu(); return; }
        }

        if (CurrentPhase == Phase.IntroCard || CurrentPhase == Phase.ExposeCard)
        {
            if (Input.anyKeyDown && !Input.GetKeyDown(KeyCode.Escape) && Time.frameCount != modalOpenedFrame)
            {
                if (CurrentPhase == Phase.IntroCard) DismissIntro();
                else DismissExpose();
            }
            return;
        }

        if (CurrentPhase != Phase.Playing) return;

        if (Input.GetKeyDown(KeyCode.H)) ToggleHints();
        if (trialDef != null) UpdateTrial();
        else if (level == TutorialLevel.FaceShifter) UpdateFaceShifter();
        else if (level == TutorialLevel.Peanut) UpdatePeanut();
        if (CurrentPhase == Phase.Playing) UpdateInteractHint();
    }

    // ------------------------------------------------------------ 模态与光标

    private void SetModal(bool open)
    {
        ThirdPersonPlayer.InputLocked = open;
        if (ui != null)
        {
            ui.SetHudVisible(!open);
            if (!open) ui.SetTaskHintsVisible(hintsVisible);
        }
        if (open && ui != null) ui.SetInteractHint("");
        if (open)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
        else
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    public void Toast(string text, float seconds = 2.8f)
    {
        if (ui != null) ui.ShowPrompt(text, seconds);
    }

    public void ToggleHints()
    {
        hintsVisible = !hintsVisible;
        if (ui != null) ui.SetTaskHintsVisible(hintsVisible);
        Toast(hintsVisible ? "任务提示：显示" : "任务提示：隐藏（按 H 恢复）", 1.6f);
    }

    /// <summary>左上角角色卡：显示自己当前的角色、阵营与技能提示。</summary>
    private void ApplyRoleCard()
    {
        if (ui == null || def == null || level == TutorialLevel.Select) return;
        var role = RoleDatabase.GetRole(def.title);
        string factionShort = role.faction == Faction.Killer ? "杀手阵营" : role.faction == Faction.Good ? "良民阵营" : "中立阵营";
        string skillLine = !string.IsNullOrEmpty(def.cardSkillLine)
            ? def.cardSkillLine
            : (level == TutorialLevel.Peanut ? "主动技能 · 闻（按 V 调查）" : "主动技能 · 变脸（C：复制 → 变身）");
        ui.SetRoleCard(def.title, factionShort, skillLine, FactionColor(role.faction));
    }

    // ------------------------------------------------------------ 暂停菜单（ESC）

    public void OpenPauseMenu()
    {
        if (CurrentPhase != Phase.Playing && CurrentPhase != Phase.IntroCard && CurrentPhase != Phase.LevelSelect) return;
        pauseReturnPhase = CurrentPhase;
        if (CurrentPhase == Phase.LevelSelect) selectFromPause = false; // 选角界面直接 ESC 打开时不需要「返回游戏」
        ShowPauseMenu();
    }

    /// <summary>显示暂停菜单（右上角地球图标 +「语言管理」，点击弹出语言选项）。</summary>
    private void ShowPauseMenu()
    {
        CurrentPhase = Phase.Paused;
        modalOpenedFrame = Time.frameCount;
        SetModal(true);

        string info = "";
        if (def != null && pauseReturnPhase != Phase.LevelSelect)
        {
            var roleData = RoleDatabase.GetRole(def.title);
            info = "<color=#F0A04B>" + Loc.F("当前角色：{0} · {1}", def.title, Loc.T(ShortFaction(roleData.faction))) + "</color>";
        }
        if (pauseReturnPhase == Phase.Playing && def != null)
        {
            int i = Mathf.Clamp(stepIndex, 0, def.stepTasks.Length - 1);
            info += Loc.F("\n当前进度：{0}\n{1}", def.stepTitles[i], def.stepTasks[i]);
        }
        ui.ShowModal(new ModalOptions
        {
            title = Loc.T("游戏暂停"),
            body = info + Loc.T("\n\n<color=#A8B8D0>选择要进行的操作，或再按一次 ESC 继续游戏。</color>"),
            width = 1160f,
            height = 660f,
            bodyFontSize = 28f,
            buttonsPerRow = 3,
            buttons = new[]
            {
                new ModalButton { label = Loc.T("继续游戏"), accent = true, onClick = ClosePauseMenu },
                new ModalButton { label = Loc.T("重新开始此关卡"), onClick = RestartLevel },
                new ModalButton { label = Loc.T("选择其他角色"), onClick = () => ShowCharacterSelect(true) }
            },
            showLanguageButton = true,
            onLanguageClick = OpenLanguageMenu
        });
    }

    /// <summary>语言选项面板：10 种语言（原生名称），点击立即切换并记住选择，返回暂停菜单。</summary>
    private void OpenLanguageMenu()
    {
        if (CurrentPhase != Phase.Paused) return;
        modalOpenedFrame = Time.frameCount;
        var btns = new List<ModalButton>();
        foreach (var lang in Loc.MenuOrder)
        {
            GameLanguage l = lang;
            bool sel = Loc.Current == l;
            btns.Add(new ModalButton
            {
                label = (sel ? "√ " : "") + Loc.NativeName(l),
                accent = sel,
                onClick = () => ChooseLanguage(l)
            });
        }
        btns.Add(new ModalButton { label = Loc.T("返回"), muted = true, onClick = ShowPauseMenu });
        ui.ShowModal(new ModalOptions
        {
            title = Loc.T("语言管理"),
            body = Loc.T("点击选择界面语言（立即生效，并会记住你的选择）"),
            width = 1180f,
            height = 760f,
            bodyFontSize = 26f,
            buttonsPerRow = 2,
            buttons = btns.ToArray()
        });
    }

    private void ChooseLanguage(GameLanguage lang)
    {
        if (Loc.Current != lang)
        {
            Loc.SetLanguage(lang);
            RefreshLanguage();
        }
        ShowPauseMenu();
    }

    /// <summary>切换语言后刷新当前界面上所有可见文本（HUD、角色卡、任务、会议铃招牌、NPC 号码、暂停菜单 / 选角界面）。</summary>
    public void RefreshLanguage()
    {
        if (ui != null) ui.RefreshLanguage();
        if (bell != null) bell.RefreshLanguage();
        for (int i = 1; i <= 6; i++) if (npcs[i] != null) npcs[i].RefreshLanguage();
        if (pipeManholeLabel != null) pipeManholeLabel.text = Loc.T("井盖");
        ApplyRoleCard();
        UpdateTaskHud();
        ApplyControlsText();
        RefreshAppearanceHud();
        if (CurrentPhase == Phase.Paused)
        {
            ShowPauseMenu();
        }
        else if (CurrentPhase == Phase.LevelSelect)
        {
            modalOpenedFrame = Time.frameCount;
            SetModal(true);
            ui.SetRoleCard("", "", "", Color.white);
            ui.SetInteractHint("");
            BuildRoleSelectModal(null);
        }
        else if (CurrentPhase == Phase.Playing)
        {
            UpdateInteractHint();
        }
    }

    public void ClosePauseMenu()
    {
        if (CurrentPhase != Phase.Paused) return;
        RestoreAfterPause();
    }

    /// <summary>从「选择其他角色」大界面点「返回游戏」时回到暂停前的状态。</summary>
    public void ResumeFromPause()
    {
        if (CurrentPhase != Phase.LevelSelect) return;
        RestoreAfterPause();
    }

    private void RestoreAfterPause()
    {
        if (pauseReturnPhase == Phase.LevelSelect)
        {
            CurrentPhase = Phase.LevelSelect;
            modalOpenedFrame = Time.frameCount;
            SetModal(true);
            ui.SetRoleCard("", "", "", Color.white);
            ui.SetInteractHint("");
            BuildRoleSelectModal(null);
            return;
        }
        if (pauseReturnPhase == Phase.IntroCard && def != null)
        {
            CurrentPhase = Phase.IntroCard;
            modalOpenedFrame = Time.frameCount;
            ShowIntroModal();
            return;
        }
        ui.HideModal();
        CurrentPhase = Phase.Playing;
        SetModal(false);
        UpdateTaskHud();
        RefreshAppearanceHud();
        ApplyRoleCard();
    }

    // ------------------------------------------------------------ 选关（角色选择大界面）

    public void ShowLevelSelect()
    {
        ShowCharacterSelect(false);
    }

    /// <summary>打开「选择训练角色」大界面：fromPause = true 时多一个「返回游戏」按钮。</summary>
    public void ShowCharacterSelect(bool fromPause)
    {
        selectFromPause = fromPause;
        if (!fromPause) level = TutorialLevel.Select;
        CurrentPhase = Phase.LevelSelect;
        modalOpenedFrame = Time.frameCount;
        SetModal(true);
        ui.SetRoleCard("", "", "", Color.white);
        ui.SetInteractHint("");
        BuildRoleSelectModal(null);
    }

    private static string ShortFaction(Faction f)
    {
        if (f == Faction.Good) return "良民阵营";
        if (f == Faction.Killer) return "杀手阵营";
        return "中立阵营";
    }

    private static Color FactionColor(Faction f)
    {
        if (f == Faction.Good) return ColFactionGood;
        if (f == Faction.Killer) return ColFactionKiller;
        return ColFactionNeutral;
    }

    private static List<string> CardOrder()
    {
        // 前两张固定放两关代表角色，其余 22 个按规则表顺序，共 24 张
        var order = new List<string> { RoleFaceShifter, RolePeanut };
        foreach (var r in RoleDatabase.Roles)
        {
            if (r.name == RoleFaceShifter || r.name == RolePeanut) continue;
            order.Add(r.name);
        }
        return order;
    }

    private void BuildRoleSelectModal(string lockedRoleName)
    {
        var cards = new List<RoleCardInfo>();
        foreach (var roleName in CardOrder())
        {
            var lv = TrialCatalog.LevelOf(roleName);
            bool unlocked = lv != TutorialLevel.Select;
            var role = RoleDatabase.GetRole(roleName);
            var d = unlocked ? TutorialCatalog.Get(lv) : null;
            string skill = (d != null && !string.IsNullOrEmpty(d.cardSkillLine)) ? d.cardSkillLine : role.skillType;
            cards.Add(new RoleCardInfo
            {
                name = Loc.T(roleName),
                faction = ShortFaction(role.faction),
                skillType = skill,
                badge = unlocked ? "可训练" : "敬请期待",
                unlocked = unlocked,
                factionColor = FactionColor(role.faction)
            });
        }
        string subtitle = string.IsNullOrEmpty(lockedRoleName)
            ? Loc.T("你想选择什么进行训练？")
            : Loc.F("「{0}」的训练关卡还在制作中——先从已开放的角色里选一个吧！", Loc.T(lockedRoleName));
        ModalButton[] footer = selectFromPause
            ? new[] { new ModalButton { label = "返回游戏", accent = false, onClick = ResumeFromPause } }
            : null;
        ui.ShowRoleSelect("选择训练角色", subtitle, cards.ToArray(), OnRoleCardPicked, footer);
    }

    private string RoleNameAt(int idx)
    {
        var order = CardOrder();
        return (idx >= 0 && idx < order.Count) ? order[idx] : "";
    }

    /// <summary>角色选择大界面的卡片点击回调：24 个角色现在全部可训练（前两张 = 变脸杀手 / 花生侠，其余对应 TrialCatalog）。</summary>
    public void OnRoleCardPicked(int idx)
    {
        if (CurrentPhase != Phase.LevelSelect) return;
        string name = RoleNameAt(idx);
        var lv = TrialCatalog.LevelOf(name);
        if (lv != TutorialLevel.Select) { SelectLevel(lv); return; }
        BuildRoleSelectModal(name);
    }

    public void SelectLevel(TutorialLevel lv)
    {
        PendingLevel = lv;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToSelect()
    {
        PendingLevel = TutorialLevel.Select;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void BeginLevel(TutorialLevel lv)
    {
        level = lv;
        PendingLevel = lv;
        def = TutorialCatalog.Get(lv);
        stepIndex = 0;
        hintsVisible = true;
        suspectFound = false;
        informedNpc = null;
        meetingFramed = false;
        meetingExposed = false;
        meetingWin = false;
        lastVerdict = "";
        quizIndex = 0;
        quizCorrect = 0;
        quizSkipped = 0;
        selectFromPause = false;
        pauseReturnPhase = Phase.None;
        for (int i = 0; i < investigated.Length; i++) investigated[i] = false;

        if (skills != null) skills.ResetSkill();
        bool peanut = level == TutorialLevel.Peanut;
        trialDef = (level != TutorialLevel.FaceShifter && level != TutorialLevel.Peanut) ? def : null;
        ResetTrialState();
        for (int i = 1; i <= 6; i++)
        {
            var npc = npcs[i];
            if (npc == null) continue;
            npc.ResetCognition();
            npc.IsSuspicious = false;
            npc.StopMoving();
            bool active = true;
            // 花生侠关只留正前方的 3 号做演示；哈卡关只演示 1/2/3 号三名玩家
            if (peanut) active = i == 3;
            else if (trialDef != null && level == TutorialLevel.NeutralHaka) active = i <= 3;
            npc.gameObject.SetActive(active);
        }
        // 花生侠教学关：只保留正前方的 3 号做演示——把他放到玩家正前方，并直接判定为「有嫌疑」
        if (peanut && npc3 != null)
        {
            npc3.transform.position = new Vector3(4f, 0f, -10f);
            npc3.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            npc3.IsSuspicious = true;
        }
        // 复仇侠试炼：3 号站在紧急会议按钮旁（面朝按钮/西侧，背朝来路），4 号贴在 3 号身后——
        // 玩家一走到按钮旁，4 号就从背后把 3 号刀倒（3 号倒地动画），随后 4 号向东逃跑
        if (trialDef != null && level == TutorialLevel.GoodAvenger)
        {
            if (npc3 != null)
            {
                npc3.transform.position = new Vector3(-7.3f, 0f, -10.3f);
                npc3.transform.rotation = Quaternion.Euler(0f, 270f, 0f);
            }
            if (npc4 != null)
            {
                npc4.transform.position = new Vector3(-5.7f, 0f, -10.3f);
                npc4.transform.rotation = Quaternion.Euler(0f, 270f, 0f);
                npc4.suppressLookAt = false;
            }
        }

        // 每一关的会议按钮都是醒目的红色「紧急会议按钮」：
        // 变脸杀手在段 C (0,0,10)；花生侠在 3 号身后 (0,0,-10)；其余 22 个试炼集中在段 A 尽头 (-8.4,-11.4)
        if (bell != null)
        {
            if (trialDef != null) bell.transform.position = new Vector3(TrialBellX, 0f, TrialBellZ);
            else bell.transform.position = new Vector3(0f, 0f, peanut ? PeanutBellZ : FaceBellZ);
            bell.SetRedMode(true);
        }

        ui.SetHudVisible(true);
        ui.SetTaskHintsVisible(true);
        ApplyRoleCard();
        // 左下角操作条按关卡显示：试炼关的技能键各不相同，统一提示「技能键见角色卡 / 任务提示」
        ApplyControlsText();
        ui.SetInteractHint("");
        RefreshAppearanceHud();

        CurrentPhase = Phase.IntroCard;
        modalOpenedFrame = Time.frameCount;
        SetModal(true);
        ShowIntroModal();
    }

    private void ShowIntroModal()
    {
        ui.ShowModal(new ModalOptions
        {
            title = def.title + " · " + def.faction,
            body = def.roleText + "\n\n<color=#F0A04B>" + def.objective + "</color>\n\n<color=#A8B8D0><size=24>" + def.notes + "</size></color>",
            width = 1360f,
            height = 900f,
            bodyFontSize = 28f,
            buttons = new[]
            {
                new ModalButton { label = "开始教学", accent = true, onClick = DismissIntro }
            }
        });
    }

    public void DismissIntro()
    {
        if (CurrentPhase != Phase.IntroCard) return;
        ui.HideModal();
        SetModal(false);
        CurrentPhase = Phase.Playing;
        stepIndex = 0;
        UpdateTaskHud();
        Toast("跟着上方的任务提示行动吧！滑动鼠标可以转动视角", 3.2f);
        if (trialDef != null) OnTrialStart();
    }

    private void ApplyControlsText()
    {
        if (ui == null) return;
        controlsSource = trialDef != null
            ? "WASD 移动 · 鼠标滑动 转动视角 · Shift 冲刺 · Space 跳 · 技能键见角色卡 / 任务提示 · F 互动 · ESC 暂停 · R 重开 · H 隐藏提示"
            : level == TutorialLevel.Peanut
                ? "WASD 移动 · 鼠标滑动 转动视角 · Shift 冲刺 · Space 跳 · V 调查 · F 互动 · ESC 暂停 · R 重开 · H 隐藏提示"
                : "WASD 移动 · 鼠标滑动 转动视角 · Shift 冲刺 · Space 跳 · C 复制/变身 · F 互动 · ESC 暂停 · R 重开 · H 隐藏提示";
        ui.SetControlsText(controlsSource);
    }

    private void UpdateTaskHud()
    {
        if (def == null) return;
        int i = Mathf.Clamp(stepIndex, 0, def.stepTasks.Length - 1);
        ui.SetTask(def.stepTitles[i], def.stepTasks[i]);
    }

    private void AdvanceStep()
    {
        if (def == null) return;
        stepIndex = Mathf.Min(stepIndex + 1, def.stepTasks.Length - 1);
        UpdateTaskHud();
    }

    public void RefreshAppearanceHud()
    {
        if (ui == null) return;
        if (trialDef != null)
        {
            ui.SetAppearance(Loc.F("操作提示：{0}", trialDef.cardSkillLine));
            return;
        }
        if (level == TutorialLevel.Peanut)
        {
            ui.SetAppearance("提示：按 V 调查 · 按 F 互动（红色按钮拉会）");
            return;
        }
        if (skills == null)
        {
            ui.SetAppearance("当前外观：自己");
            return;
        }
        if (skills.IsTransformed && skills.HasCopy)
            ui.SetAppearance(Loc.F("当前外观：{0}（已变身）", RoleDatabase.GetAppearanceLabel(skills.CopiedAppearanceId)));
        else if (skills.HasCopy)
            ui.SetAppearance(Loc.F("已复制：{0}（再按一次 C 变身）", RoleDatabase.GetAppearanceLabel(skills.CopiedAppearanceId)));
        else
            ui.SetAppearance("当前外观：自己");
    }

    // ------------------------------------------------------------ 技能事件

    public void NotifySkillEvent(string evt)
    {
        if (CurrentPhase != Phase.Playing) return;
        RefreshAppearanceHud();
        if (level != TutorialLevel.FaceShifter || skills == null) return;

        if (evt == "copy")
        {
            if (stepIndex == 0 && skills.CopiedAppearanceId == "App_3") AdvanceStep();
            else if (stepIndex == 0)
                Toast(Loc.F("复制到了 {0} 的外观；不过本关要模仿的是 3 号，再按 C 恢复后可重新复制", RoleDatabase.GetAppearanceLabel(skills.CopiedAppearanceId)), 3.2f);
        }
        else if (evt == "transform")
        {
            if (stepIndex == 1 && skills.IsTransformed && skills.CopiedAppearanceId == "App_3")
            {
                AdvanceStep();
                // 真 3 号从折返段岗位出发，经拐角 (-10,-10) 走进段 A，
                // 然后在 2 号所在的这一段来回走（路点索引 2=WP_A_Bend(-10,-10) ↔ 1=WP_A_Mid(2,-10)），
                // 这样它一定会走到 2 号身边，被 2 号看到「两个 3 号」。
                if (npc3 != null) npc3.StartPatrol(1, 2, 2, -1);
                Toast("变身成功！真 3 号开始沿走廊巡逻——去 5 号面前演戏吧", 3.4f);
            }
            else if (stepIndex <= 1)
            {
                Toast("你要变成 3 号的样子才行");
            }
        }
        else if (evt == "revert")
        {
            if (stepIndex >= 2 && stepIndex <= 3)
                Toast("已恢复自己的外观；行骗和被撞见时都得是 3 号的样子（靠近 NPC 按 C 复制，再按一次 C 变身）", 3.6f);
        }
    }

    // ------------------------------------------------------------ 每帧逻辑

    private void UpdateFaceShifter()
    {
        if (stepIndex == 3 && npc2 != null && npc3 != null && playerT != null && !npc2.WitnessedTwoThrees)
        {
            if (ExposeCondition()) TriggerExpose();
        }
    }

    /// <summary>
    /// 露馅判定（教学简化）：2 号同时看到两个「3 号」——
    ///   ① 玩家当前确实是 3 号的外观；
    ///   ② 玩家站在 2 号身边（同一段走廊、距离够近）；
    ///   ③ 真 3 号也走到了 2 号身边。
    /// 三个条件都满足就触发露馅卡。
    /// </summary>
    private bool ExposeCondition()
    {
        Vector3 p3 = npc3.transform.position;
        Vector3 p2 = npc2.transform.position; // 2 号在段 A (-4, -10)，面朝 +x（入口方向）
        Vector3 pp = playerT.position;

        bool looksLike3 = playerApp != null && playerApp.AppearanceId == "App_3"; // 玩家当前是 3 号外观

        // 玩家与真 3 号都在 2 号身边（同一段走廊 z<-7.5、距离 2 号 < 7 米）
        bool playerNear2 = pp.z < -7.5f && (pp - p2).magnitude < 7f;
        bool npc3Near2 = p3.z < -7.5f && (p3 - p2).magnitude < 7f;

        // 玩家与真 3 号不能站在一起——必须是「两个 3 号」被分别看到
        bool separated = (pp - p3).magnitude > 1.6f;

        return looksLike3 && playerNear2 && npc3Near2 && separated;
    }

    private void TriggerExpose()
    {
        if (npc2 != null)
        {
            npc2.WitnessedTwoThrees = true;
            npc2.SetImpression("App_Player", Impression.Suspicious);
            if (playerT != null) npc2.FaceTowards(playerT.position);
        }
        if (npc3 != null)
        {
            npc3.StopMoving();
            if (playerT != null) npc3.FaceTowards(playerT.position);
        }
        CurrentPhase = Phase.ExposeCard;
        modalOpenedFrame = Time.frameCount;
        SetModal(true);
        ui.SetInteractHint("");
        ui.ShowModal(new ModalOptions
        {
            title = "露馅！两个「3 号」",
            body = "2 号：「等等……怎么有两个 3 号？！」\n\n2 号同时看到了两个「3 号」：一个是沿走廊走过来的真 3 号，另一个是变身成 3 号的你。\n\n变脸能复制外观，却没办法让本人消失——这就是变脸杀手的破绽。2 号已经认定有人在冒充 3 号。\n\n<color=#A8B8D0><size=25>（教学简化：露馅由脚本判定——真 3 号走到 2 号附近，同时你以 3 号外观出现在段 A 的 2 号面前。）</size></color>",
            width = 1320f,
            height = 860f,
            bodyFontSize = 29f,
            buttons = new[]
            {
                new ModalButton { label = "继续", accent = true, onClick = DismissExpose }
            }
        });
    }

    public void DismissExpose()
    {
        if (CurrentPhase != Phase.ExposeCard) return;
        ui.HideModal();
        SetModal(false);
        CurrentPhase = Phase.Playing;
        stepIndex = 4;
        UpdateTaskHud();
        Toast("2 号已经起疑。去段 C 的会议铃（0, 0, 10）按 F 拉会！", 3.4f);
    }

    private void UpdatePeanut()
    {
        // 花生侠关的推进全部由 V 调查 / F 互动触发，这里不需要额外逻辑。
    }

    private void UpdateInteractHint()
    {
        if (ui == null) return;
        if (trialDef != null) { UpdateTrialInteractHint(); return; }
        IInteractable target = detector != null ? detector.CurrentTarget : null;
        var comp = target as Component;
        if (comp == null)
        {
            ui.SetInteractHint("");
            return;
        }
        var npc = comp.GetComponent<NpcController>();
        if (npc != null)
        {
            string hint;
            if (level == TutorialLevel.Peanut)
            {
                hint = Loc.F("按 V 调查 {0} · 按 F 对话", npc.DisplayName);
            }
            else if (skills != null && !skills.IsTransformed && skills.HasCopy)
            {
                hint = Loc.F("按 C 变身成 {0} · 按 F 对话", RoleDatabase.GetAppearanceLabel(skills.CopiedAppearanceId));
            }
            else if (skills != null && !skills.IsTransformed && stepIndex <= 1)
            {
                hint = Loc.F("按 C 复制 {0} 的外观 · 按 F 对话", npc.DisplayName);
            }
            else
            {
                hint = target.KeyHint;
            }
            ui.SetInteractHint(hint);
        }
        else
        {
            ui.SetInteractHint(target.KeyHint);
        }
    }

    // ------------------------------------------------------------ 互动入口

    public void HandleInteract(NpcController npc)
    {
        if (CurrentPhase != Phase.Playing || npc == null) return;
        if (trialDef != null) { TrialInteractNpc(npc); return; }
        if (level == TutorialLevel.FaceShifter) InteractFaceShifter(npc);
        else InteractPeanut(npc);
    }

    public void OnNpcInteract(NpcController npc)
    {
        HandleInteract(npc);
    }

    public void HandleInteract(MeetingBell b)
    {
        if (CurrentPhase != Phase.Playing) return;
        if (trialDef != null) { TrialInteractBell(); return; }
        if (level == TutorialLevel.FaceShifter)
        {
            if (stepIndex < 4)
            {
                string t = stepIndex <= 1 ? "先把「复制 → 变身」做完，再去拉会议铃"
                    : stepIndex == 2 ? "先去 5 号那里完成行骗，再拉会议铃"
                    : "还没露馅呢：回到段 A 的 2 号附近，等真 3 号走过来被 2 号撞见";
                Toast(t, 3.0f);
                return;
            }
            StartMeeting();
        }
        else
        {
            if (stepIndex < 1)
            {
                Toast("还没调查呢：先靠近正前方的 3 号按 V 调查他", 3.0f);
                return;
            }
            StartMeeting();
        }
    }

    private void InteractFaceShifter(NpcController npc)
    {
        if (npc == npc5)
        {
            if (playerApp == null || playerApp.AppearanceId != "App_3")
            {
                Toast("5 号：「你是新来的吧？我只跟 3 号说话。」——先变身成 3 号再来", 3.2f);
                return;
            }
            if (npc5.GetImpression("App_3") == Impression.Trusted && npc5.GetImpression("App_2") == Impression.Suspicious)
            {
                Toast("5 号：「我已经知道了，2 号有问题，开会时我会说出来！」");
                return;
            }
            OpenDeceiveDialogue();
            return;
        }
        if (npc == npc2)
        {
            Toast(npc2.WitnessedTwoThrees ? "2 号：「两个 3 号……我记住你了，冒牌货！」" : "2 号：「别在我面前晃来晃去，我盯着你呢。」");
            return;
        }
        if (npc == npc3)
        {
            bool sameLook = skills != null && skills.IsTransformed && skills.CopiedAppearanceId == "App_3";
            Toast(sameLook ? "3 号：「你怎么跟我长得一模一样？！」" : "3 号：「你好呀，今天走廊里人真多。」");
            return;
        }
        if (npc.npcIndex == 1) Toast("1 号：「我什么都没看到，会议时听大家怎么说吧。」");
        else if (npc.npcIndex == 4) Toast("4 号：「听说一会儿要开会？」");
        else Toast("6 号：「5 号人最好了，有事你找它聊。」");
    }

    private void InteractPeanut(NpcController npc)
    {
        if (npc == null) return;
        if (!suspectFound)
            Toast(Loc.F("{0}：「找我有什么事吗？先按 V 调查我试试。」", npc.DisplayName));
        else
            Toast(Loc.F("{0}：「你凭什么怀疑我？！有本事开会投我！」", npc.DisplayName), 3.0f);
    }

    // ------------------------------------------------------------ 调查 & 行骗对话

    public void HandleInvestigate(NpcController npc)
    {
        if (CurrentPhase != Phase.Playing || level != TutorialLevel.Peanut || npc == null) return;
        bool already = investigated[npc.npcIndex];
        investigated[npc.npcIndex] = true;

        string line = Loc.F("调查结果：{0}{1}{2}", npc.DisplayName, npc.IsSuspicious ? Loc.T("【有嫌疑】") : Loc.T("【没嫌疑】"), already ? Loc.T("（已调查过）") : "");
        ui.ShowBottom(line, 3.8f);

        if (npc.IsSuspicious)
        {
            if (!suspectFound)
            {
                suspectFound = true;
                if (stepIndex == 0) AdvanceStep();
            }
            Toast(Loc.F("{0} 有嫌疑！去拉响他身后的红色「紧急会议按钮」（按 F）", npc.DisplayName), 3.6f);
        }
        else
        {
            Toast(Loc.F("{0} 没嫌疑，再调查其他人看看", npc.DisplayName), 2.6f);
        }
    }

    private void OpenDeceiveDialogue()
    {
        CurrentPhase = Phase.Dialogue;
        modalOpenedFrame = Time.frameCount;
        SetModal(true);
        ui.SetInteractHint("");
        ui.ShowModal(new ModalOptions
        {
            title = "行骗 · 对 5 号说……",
            body = "5 号：「3 号，你刚才在走廊里看到什么了吗？」\n选一句你会说的话（点击选项）：",
            width = 1420f,
            height = 760f,
            bodyFontSize = 27f,
            verticalChoices = true,
            buttons = new[]
            {
                new ModalButton { label = "A. 「2 号刚才在拐角鬼鬼祟祟的，我觉得他很有问题。」", accent = true, onClick = () => ChooseDeceive(0) },
                new ModalButton { label = "B. 「没什么，我先去会议铃那边看看。」", onClick = () => ChooseDeceive(1) },
                new ModalButton { label = "C. 「其实……我是变脸杀手，我摊牌了。」", onClick = () => ChooseDeceive(2) }
            }
        });
    }

    public void ChooseDeceive(int choice)
    {
        if (CurrentPhase != Phase.Dialogue) return;
        ui.HideModal();
        CurrentPhase = Phase.Playing;

        if (choice == 0)
        {
            if (npc5 != null)
            {
                npc5.SetImpression("App_3", Impression.Trusted);
                npc5.SetImpression("App_2", Impression.Suspicious);
                if (playerT != null) npc5.FaceTowards(playerT.position);
            }
            SetModal(false);
            Toast("5 号的认知已改写：3 号可信 / 2 号可疑", 3.2f);
            stepIndex = 3;
            UpdateTaskHud();
        }
        else if (choice == 1)
        {
            SetModal(false);
            Toast("5 号：「好吧，那你小心点。」——5 号的认知没有改变");
        }
        else
        {
            if (npc5 != null) npc5.SetImpression("App_Player", Impression.Suspicious);
            SetModal(false);
            Toast("5 号：「什么？！我记住你了！」——5 号开始怀疑你，先完成行骗任务吧", 3.4f);
        }
    }

    // ------------------------------------------------------------ 会议

    public void StartMeeting()
    {
        CurrentPhase = Phase.Meeting;
        modalOpenedFrame = Time.frameCount;
        SetModal(true);
        ui.SetInteractHint("");
        if (level == TutorialLevel.FaceShifter) BuildFaceMeeting();
        else BuildPeanutMeeting();
    }

    private ModalButton[] BuildVoteButtons()
    {
        var list = new List<ModalButton>();
        for (int i = 1; i <= 6; i++)
        {
            string target = i + " 号";
            list.Add(new ModalButton { label = Loc.F("投 {0}", Loc.Player(target)), onClick = () => ChooseVote(target) });
        }
        list.Add(new ModalButton { label = "弃票", onClick = () => ChooseVote("弃票") });
        return list.ToArray();
    }

    private void BuildFaceMeeting()
    {
        meetingFramed = npc5 != null && npc5.GetImpression("App_3") == Impression.Trusted && npc5.GetImpression("App_2") == Impression.Suspicious;
        meetingExposed = npc2 != null && npc2.WitnessedTwoThrees;
        bool framed = meetingFramed, exposed = meetingExposed;

        string follow = framed ? Loc.T("既然 5 号说 2 号有问题，3 号也这么说，那我也投 2 号。") : Loc.T("我还没看出谁是杀手，先听听大家怎么说。");
        string s1 = Loc.F("{0}：{1}", Loc.Player("1 号"), follow);
        string s2 = Loc.F("{0}：{1}", Loc.Player("2 号"), exposed ? Loc.T("我亲眼看到两个 3 号！其中有一个肯定是变脸杀手假扮的！") : Loc.T("我一直站在拐角，什么都不知道。"));
        string s3 = Loc.F("{0}：{1}", Loc.Player("3 号"), exposed ? Loc.T("它变成了我的样子！我才是真正的 3 号！") : Loc.T("我一直在巡逻，没看到什么异常。"));
        string s4 = Loc.F("{0}：{1}", Loc.Player("4 号"), follow);
        string s5 = Loc.F("{0}：{1}", Loc.Player("5 号"), framed ? Loc.T("我信 3 号！3 号刚才告诉我，2 号在拐角鬼鬼祟祟——2 号有问题！") : Loc.T("3 号？我还没跟它说过话……"));
        string s6 = Loc.F("{0}：{1}", Loc.Player("6 号"), follow);

        string body = s1 + "\n" + s2 + "\n" + s3 + "\n" + s4 + "\n" + s5 + "\n" + s6 + Loc.T("\n\n<color=#A8B8D0>请投出你觉得最可疑的人（点击下方按钮）：</color>");
        ui.ShowModal(new ModalOptions
        {
            title = "会议 · 谁最可疑？",
            body = body,
            width = 1480f,
            height = 920f,
            bodyFontSize = 27f,
            bodyLineSpacing = 12f,
            bodyAlign = TextAlignmentOptions.TopLeft,
            buttonsPerRow = 4,
            buttons = BuildVoteButtons()
        });
    }

    private void BuildPeanutMeeting()
    {
        // 花生侠教学关：场上只有 1 个演示 NPC（3 号，有嫌疑），会议只做「你说出调查结果 + 投票」。
        string suspect = npc3 != null ? npc3.DisplayName : Loc.Player("3 号");
        string body = Loc.F("你（花生侠）：「我调查过了——{0}有嫌疑，我投 {1}！」\n{2}：「胡说！我什么都没做！凭什么查我？」\n\n", suspect, suspect, suspect) +
                      Loc.T("<color=#A8B8D0>点击下方按钮投票。教学简化：本关只有你这一票。</color>");
        ui.ShowModal(new ModalOptions
        {
            title = "会议 · 谁最可疑？（花生侠）",
            body = body,
            width = 1360f,
            height = 700f,
            bodyFontSize = 29f,
            bodyLineSpacing = 14f,
            bodyAlign = TextAlignmentOptions.TopLeft,
            buttonsPerRow = 2,
            buttons = new[]
            {
                new ModalButton { label = Loc.F("投 {0}", suspect), accent = true, onClick = () => ChooseVote(suspect) },
                new ModalButton { label = "弃票", onClick = () => ChooseVote("弃票") }
            }
        });
    }

    public void ChooseVote(string playerVote)
    {
        if (CurrentPhase != Phase.Meeting) return;

        // 花生侠教学关：只有 1 个演示 NPC，投票规则极简——投他就过关，弃票就失败。
        if (level == TutorialLevel.Peanut)
        {
            string suspect = npc3 != null ? npc3.DisplayName : Loc.Player("3 号");
            bool votedSuspect = playerVote == suspect;
            meetingWin = votedSuspect;
            lastVerdict = votedSuspect
                ? Loc.F("{0}被投出！好人阵营获胜。", suspect)
                : Loc.F("你没有投 {0}——无人被投出，好人阵营失败。", suspect);
            var sbp = new StringBuilder();
            sbp.Append(Loc.T("你的投票：")).Append(playerVote == "弃票" ? Loc.T("弃票") : Loc.F("投给 {0}", Loc.Player(playerVote))).Append("\n");
            sbp.Append(suspect).Append(" → ").Append(Loc.T("弃票")).Append("\n\n");
            sbp.Append(votedSuspect ? "<color=#7FDDA0>" + lastVerdict + "</color>" : "<color=#F27A75>" + lastVerdict + "</color>");
            ShowVoteResultModal(sbp.ToString(), votedSuspect);
            return;
        }

        string[] npcVotes = new string[7];
        for (int i = 0; i < npcVotes.Length; i++) npcVotes[i] = "弃票";

        if (level == TutorialLevel.FaceShifter)
        {
            if (meetingFramed)
            {
                npcVotes[1] = "2 号"; npcVotes[4] = "2 号"; npcVotes[5] = "2 号"; npcVotes[6] = "2 号";
            }
            else if (npc5 != null && npc5.GetImpression("App_Player") == Impression.Suspicious)
            {
                npcVotes[5] = "你";
            }
            if (meetingExposed)
            {
                npcVotes[2] = "你"; npcVotes[3] = "你";
            }
        }
        else
        {
            if (informedNpc != null)
            {
                for (int i = 1; i <= 6; i++) if (i != 2) npcVotes[i] = "2 号";
                npcVotes[2] = "你";
            }
        }

        string[] targets = { "1 号", "2 号", "3 号", "4 号", "5 号", "6 号", "你" };
        var counts = new Dictionary<string, int>();
        foreach (var t in targets) counts[t] = 0;
        if (playerVote != "弃票" && counts.ContainsKey(playerVote)) counts[playerVote]++;
        for (int i = 1; i <= 6; i++)
        {
            string v = npcVotes[i];
            if (v != "弃票" && counts.ContainsKey(v)) counts[v]++;
        }

        int max = 0;
        foreach (var t in targets) if (counts[t] > max) max = counts[t];
        string top = null;
        int topCount = 0;
        foreach (var t in targets)
        {
            if (counts[t] == max && max > 0) { top = t; topCount++; }
        }

        bool win = false;
        string verdict;
        if (max == 0 || topCount > 1)
        {
            verdict = Loc.T("平票 / 无人得票：本轮无人被投出，任务失败。");
        }
        else if (top == "你")
        {
            verdict = level == TutorialLevel.FaceShifter ? Loc.T("你被投出了！变脸杀手出局，任务失败。") : Loc.T("你被投出了！好人阵营错失机会，任务失败。");
        }
        else if (level == TutorialLevel.FaceShifter)
        {
            win = true;
            verdict = top == "2 号" ? Loc.T("2 号被投出！你成功把锅甩给了 2 号。") : Loc.F("{0} 被投出，你暂时安全。", Loc.Player(top));
        }
        else
        {
            if (top == "2 号") { win = true; verdict = Loc.T("2 号被投出！好人阵营获胜。"); }
            else verdict = Loc.F("{0} 被投出……凶手 2 号还留在场上，好人阵营失败。", Loc.Player(top));
        }

        meetingWin = win;
        lastVerdict = verdict;

        var sb = new StringBuilder();
        sb.Append(Loc.T("你的投票：")).Append(playerVote == "弃票" ? Loc.T("弃票") : Loc.F("投给 {0}", Loc.Player(playerVote))).Append("\n");
        for (int i = 1; i <= 6; i++) sb.Append(Loc.Player(i + " 号")).Append(" → ").Append(Loc.Player(npcVotes[i])).Append("\n");
        sb.Append("\n<color=#F0A04B>").Append(Loc.T("得票情况："));
        foreach (var t in targets) if (counts[t] > 0) sb.Append(Loc.Player(t)).Append(" ").Append(Loc.F("{0} 票", counts[t])).Append("    ");
        sb.Append("</color>\n\n");
        sb.Append(win ? "<color=#7FDDA0>" + verdict + "</color>" : "<color=#F27A75>" + verdict + "</color>");

        ShowVoteResultModal(sb.ToString(), win);
    }

    /// <summary>唱票结果弹窗（成功 / 失败两种样式），两关共用。</summary>
    private void ShowVoteResultModal(string body, bool win)
    {
        CurrentPhase = Phase.ResultCard;
        if (win)
        {
            ui.ShowModal(new ModalOptions
            {
                title = "唱票结果 · 成功！",
                body = body,
                width = 1240f,
                height = 860f,
                bodyFontSize = 27f,
                buttons = new[]
                {
                    new ModalButton { label = "查看结算", accent = true, onClick = ShowResultCard }
                }
            });
        }
        else
        {
            string hint = !string.IsNullOrEmpty(def.failureHint)
                ? def.failureHint
                : (level == TutorialLevel.FaceShifter
                    ? "要过关：变身成 3 号取得 5 号信任 → 对 5 号说「2 号有问题」→ 被 2 号撞见两个 3 号 → 会议上 5 号才会替你带票投 2 号。"
                    : "要过关：先按 V 调查正前方的 3 号 → 走到 3 号身后的红色「紧急会议按钮」按 F 拉响 → 会议上投 3 号。");
            ui.ShowModal(new ModalOptions
            {
                title = "唱票结果 · 失败",
                body = body + Loc.F("\n\n<color=#A8B8D0><size=25>提示：{0}</size></color>", Loc.T(hint)),
                width = 1240f,
                height = 900f,
                bodyFontSize = 27f,
                buttonsPerRow = 2,
                buttons = new[]
                {
                    new ModalButton { label = "重新开始（R）", accent = true, onClick = RestartLevel },
                    new ModalButton { label = "返回选关", onClick = ReturnToSelect }
                }
            });
        }
    }

    // ------------------------------------------------------------ 结算 & 小测

    public void ShowResultCard()
    {
        CurrentPhase = Phase.ResultCard;
        SetModal(true);
        string title = !string.IsNullOrEmpty(def.successTitle)
            ? def.successTitle
            : (level == TutorialLevel.FaceShifter ? "过关！成功甩锅" : "过关！好人阵营获胜");
        string body = "<color=#7FDDA0>" + lastVerdict + "</color>\n\n" + def.reviewText +
                      Loc.T("\n\n接下来是 3 道小测题，答错会给出解释；不想做也可以点「跳过题目」直接完成教学。");
        ui.ShowModal(new ModalOptions
        {
            title = title,
            body = body,
            width = 1340f,
            height = 920f,
            bodyFontSize = 27f,
            buttonsPerRow = 2,
            buttons = new[]
            {
                new ModalButton { label = "进入小测（3 题）", accent = true, onClick = StartQuiz },
                new ModalButton { label = "跳过题目", muted = true, onClick = SkipQuiz }
            }
        });
    }

    /// <summary>在结算卡上点「跳过题目」：不做小测，直接进入教学完成页。</summary>
    public void SkipQuiz()
    {
        if (CurrentPhase != Phase.ResultCard || def == null) return;
        quizIndex = def.quiz.Length;
        quizCorrect = 0;
        quizSkipped = def.quiz.Length;
        ShowFinished();
    }

    public void StartQuiz()
    {
        SetModal(true);
        quizIndex = 0;
        quizCorrect = 0;
        quizSkipped = 0;
        ShowQuizQuestion();
    }

    private static string Letter(int index)
    {
        return index == 0 ? "A" : index == 1 ? "B" : "C";
    }

    private ModalButton MakeQuizButton(int idx, QuizQuestion q)
    {
        return new ModalButton
        {
            label = Letter(idx) + ". " + q.options[idx],
            onClick = () => AnswerQuiz(idx)
        };
    }

    private void ShowQuizQuestion()
    {
        CurrentPhase = Phase.Quiz;
        var q = def.quiz[quizIndex];
        ui.ShowModal(new ModalOptions
        {
            title = Loc.F("小测 {0} / {1}", quizIndex + 1, def.quiz.Length),
            body = q.question,
            width = 1380f,
            height = 880f,
            bodyFontSize = 33f,
            bodyAlign = TextAlignmentOptions.TopLeft,
            verticalChoices = true,
            buttons = new[]
            {
                MakeQuizButton(0, q), MakeQuizButton(1, q), MakeQuizButton(2, q),
                new ModalButton { label = "跳过此题（不计分）", muted = true, onClick = SkipQuizQuestion }
            }
        });
    }

    public void AnswerQuiz(int chosen)
    {
        if (CurrentPhase != Phase.Quiz) return;
        var q = def.quiz[quizIndex];
        bool right = chosen == q.correct;
        if (right) quizCorrect++;
        string feedback = right
            ? Loc.F("<color=#7FDDA0>√ 答对了！</color>\n{0}", q.explanation)
            : Loc.F("<color=#F27A75>× 答错了。</color>正确答案是 {0}：{1}\n{2}", Letter(q.correct), q.options[q.correct], q.explanation);
        bool last = quizIndex >= def.quiz.Length - 1;
        ui.ShowModal(new ModalOptions
        {
            title = Loc.F(right ? "小测 {0} / {1} · 正确" : "小测 {0} / {1} · 错误", quizIndex + 1, def.quiz.Length),
            body = q.question + "\n\n" + feedback,
            width = 1380f,
            height = 840f,
            bodyFontSize = 29f,
            bodyAlign = TextAlignmentOptions.TopLeft,
            buttons = new[]
            {
                new ModalButton { label = last ? "查看教学结果" : "下一题", accent = true, onClick = NextQuiz }
            }
        });
    }

    public void NextQuiz()
    {
        if (CurrentPhase != Phase.Quiz) return;
        quizIndex++;
        if (quizIndex < def.quiz.Length) ShowQuizQuestion();
        else ShowFinished();
    }

    /// <summary>跳过当前小测题：不计分、不给解释，直接进入下一题（最后一题则进入教学完成）。</summary>
    public void SkipQuizQuestion()
    {
        if (CurrentPhase != Phase.Quiz) return;
        quizSkipped++;
        quizIndex++;
        if (quizIndex < def.quiz.Length) ShowQuizQuestion();
        else ShowFinished();
    }

    public void ShowFinished()
    {
        CurrentPhase = Phase.Finished;
        SetModal(true);
        string other = level == TutorialLevel.FaceShifter ? "第二关「花生侠」"
            : level == TutorialLevel.Peanut ? "第一关「变脸杀手」" : "其他角色";
        string scoreText = quizSkipped >= def.quiz.Length
            ? Loc.F("你跳过了全部 {0} 道小测题。", def.quiz.Length)
            : (quizSkipped > 0
                ? Loc.F("你答对了 {0} / {1} 道题，跳过 {2} 题。", quizCorrect, def.quiz.Length, quizSkipped)
                : Loc.F("你答对了 {0} / {1} 道题。", quizCorrect, def.quiz.Length));
        string body = scoreText + "\n\n" + def.reviewText +
                      Loc.F("\n\n你已走完「{0}」的教学链路。按 R 重玩本关，或返回选关体验{1}。", def.title, Loc.T(other));
        ui.ShowModal(new ModalOptions
        {
            title = "教学完成！",
            body = body,
            width = 1340f,
            height = 920f,
            bodyFontSize = 27f,
            buttonsPerRow = 2,
            buttons = new[]
            {
                new ModalButton { label = "重玩本关（R）", accent = true, onClick = RestartLevel },
                new ModalButton { label = "返回选关", onClick = ReturnToSelect }
            }
        });
    }

    // ============================================================ 角色试炼（其余 22 个角色共用）
    // 统一布局：1~6 号按 1→6 站岗；红色「紧急会议按钮」放在段 A 尽头 (-8.4, 0, -11.4)。
    // 角色差异全部通过 level 分支处理；文案 / 小测数据在 TrialCatalog.cs。

    private void ResetTrialState()
    {
        talkedMask = 0; infectedMask = 0;
        trialTimer = 0f; trialTimerOn = false; trialDone = false;
        holdFTimer = 0f; inPipe = false; pipeTimer = 0f; pipeIsEngineer = false;
        if (radarDevice != null) { Destroy(radarDevice); radarDevice = null; }
        foreach (var d in radarDots) if (d != null) Destroy(d);
        radarDots.Clear();
        if (bombVisual != null) { Destroy(bombVisual); bombVisual = null; }
        bombPhase = 0; bombTimer = 0f; bombHolder = 0;
        trialInvisible = false; trialRollDone = 0;
        trialDownPhase = 0; trialDownTimer = 0f;
        avengerPhase = 0; avengerTimer = 0f;
        avengerFleePath = null; avengerFleeIndex = 0;
        npcFalls.Clear();
        trialVoteCorrect = ""; trialWinText = ""; trialLoseText = "";
        if (pipeManhole != null) { Destroy(pipeManhole); pipeManhole = null; }
        if (ui != null) ui.SetNotice("");
    }

    private NpcController TargetNpc()
    {
        if (detector == null) return null;
        var comp = detector.CurrentTarget as Component;
        var npc = comp != null ? comp.GetComponent<NpcController>() : null;
        if (npc != null && npc.IsDead) return null;
        return npc;
    }

    private NpcController ActiveNpcNear(float maxDist)
    {
        if (playerT == null) return null;
        NpcController best = null;
        float bestSq = maxDist * maxDist;
        for (int i = 1; i <= 6; i++)
        {
            var n = npcs[i];
            if (n == null || !n.gameObject.activeInHierarchy || n.IsDead) continue;
            float sq = (n.transform.position - playerT.position).sqrMagnitude;
            if (sq < bestSq) { bestSq = sq; best = n; }
        }
        return best;
    }

    private void TrialSetStep(int s)
    {
        if (def == null) return;
        stepIndex = Mathf.Clamp(s, 0, def.stepTasks.Length - 1);
        UpdateTaskHud();
    }

    private void TrialStatus(string s)
    {
        if (ui != null) ui.SetAppearance(s);
    }

    private void OnTrialStart()
    {
        if (trialDef == null) return;
        trialDone = false;
        trialTimerOn = false;
        if (level == TutorialLevel.KillerBerserker)
        {
            trialTimer = 20f; trialTimerOn = true;
            TrialStatus("狂战倒计时：20.0 秒（击杀一名玩家后重置）");
            Toast("狂战倒计时开始！20 秒内走到任意 NPC 身边按 V 击杀。", 3.6f);
        }
        else
        {
            TrialStatus(Loc.F("操作提示：{0}", trialDef.cardSkillLine));
        }
    }

    private void TrialWin(string verdictText)
    {
        if (trialDone) return;
        trialDone = true; trialTimerOn = false; meetingWin = true; lastVerdict = Loc.T(verdictText);
        if (ui != null) ui.SetNotice("");
        ShowResultCard();
    }

    private void TrialFail(string title, string body)
    {
        if (trialDone) return;
        title = Loc.T(title);
        body = Loc.T(body);
        trialDone = true; trialTimerOn = false; meetingWin = false; lastVerdict = title;
        if (ui != null) ui.SetNotice("");
        CurrentPhase = Phase.ResultCard;
        SetModal(true);
        ui.ShowModal(new ModalOptions
        {
            title = title,
            body = body,
            width = 1280f,
            height = 720f,
            bodyFontSize = 28f,
            buttonsPerRow = 2,
            buttons = new[]
            {
                new ModalButton { label = "重新开始（R）", accent = true, onClick = RestartLevel },
                new ModalButton { label = "返回选关", onClick = ReturnToSelect }
            }
        });
    }

    private void OpenTrialVote(string title, string body, string[] options, string correctLabel, string winText, string loseText)
    {
        trialVoteCorrect = correctLabel; trialWinText = Loc.T(winText); trialLoseText = Loc.T(loseText);
        var btns = new List<ModalButton>();
        foreach (var o in options)
        {
            string label = o;
            btns.Add(new ModalButton { label = label, onClick = () => OnTrialVoted(label) });
        }
        CurrentPhase = Phase.Meeting;
        modalOpenedFrame = Time.frameCount;
        SetModal(true);
        ui.ShowModal(new ModalOptions
        {
            title = title,
            body = body,
            width = 1440f,
            height = 900f,
            bodyFontSize = 27f,
            bodyLineSpacing = 12f,
            bodyAlign = TextAlignmentOptions.TopLeft,
            buttonsPerRow = 4,
            buttons = btns.ToArray()
        });
    }

    public void OnTrialVoted(string label)
    {
        if (CurrentPhase != Phase.Meeting) return;
        bool win = label == trialVoteCorrect;
        meetingWin = win;
        lastVerdict = win ? trialWinText : trialLoseText;
        var sb = new StringBuilder();
        sb.Append(Loc.F("你的投票：{0}\n\n", Loc.T(label)));
        sb.Append(win ? "<color=#7FDDA0>" + lastVerdict + "</color>" : "<color=#F27A75>" + lastVerdict + "</color>");
        ShowVoteResultModal(sb.ToString(), win);
    }

    // ---------------- 输入入口（由 PlayerSkills 转发） ----------------

    /// <summary>F 键在进入通用互动前的拦截：食肉动物腹中对话 / 井盖（长按 F 自己处理）。</summary>
    public bool TrialPreInteractF()
    {
        if (trialDef == null || CurrentPhase != Phase.Playing || trialDone) return false;
        if (level == TutorialLevel.NeutralCarnivore && stepIndex == 1)
        {
            Toast("你（食肉动物）对腹中的 1 号说：「别出声，等开完会再说……」\n1 号（腹中）：「放我出去！」（外面的人听不到）", 4.4f);
            TrialSetStep(2);
            return true;
        }
        if (level == TutorialLevel.GoodEngineer || level == TutorialLevel.KillerCommon) return true;
        return false;
    }

    public void TrialTab()
    {
        if (trialDef == null || CurrentPhase != Phase.Playing || trialDone) return;
        if (level == TutorialLevel.GoodEngineer || level == TutorialLevel.KillerCommon)
        {
            Toast("地图（教学简化）：井盖在段 A 靠墙处（带「井盖」标签的灰色圆盘），靠近后长按 F 钻入。", 3.4f);
            if (stepIndex == 0) TrialSetStep(1);
        }
        else
        {
            Toast("本关用不到地图（Tab 地图只有工程侠 / 普通杀手有井盖标识）", 2.4f);
        }
    }

    public void TrialRightClick()
    {
        if (trialDef == null || CurrentPhase != Phase.Playing || trialDone) return;
        if (level == TutorialLevel.GoodRadar && trialTimerOn)
        {
            StopRadar(true);
        }
    }

    public void TrialLeftClick()
    {
        if (trialDef == null || CurrentPhase != Phase.Playing || trialDone) return;
        if (level == TutorialLevel.KillerBomber)
        {
            if (bombPhase != 2) { Toast("等炸弹倒计时出现后，再靠近 2 号按鼠标左键抓人传递", 2.6f); return; }
            var npc = ActiveNpcNear(2.8f);
            if (npc == null) { Toast("靠近一名玩家（2 米内）再按鼠标左键把炸弹传给他", 2.6f); return; }
            if (npc.npcIndex == bombHolder) { Toast(Loc.F("炸弹就在 {0} 身上——传给别的玩家！", npc.DisplayName), 2.6f); return; }
            bombHolder = npc.npcIndex;
            AttachBomb(npc);
            TrialSetStep(2);
            Toast(Loc.F("炸弹已传给 {0}！等倒计时结束。", npc.DisplayName), 3.0f);
            TrialStatus(Loc.F("炸弹倒计时：{0} 秒（已传给 {1}）", Mathf.Max(0f, bombTimer).ToString("F1"), npc.DisplayName));
        }
    }

    public void TrialKeyC()
    {
        if (trialDef == null || CurrentPhase != Phase.Playing || trialDone) return;
        switch (level)
        {
            case TutorialLevel.KillerInvisible:
                if (stepIndex == 0 && !trialInvisible)
                {
                    trialInvisible = true;
                    SetPlayerVisible(false);
                    trialTimer = 10f; trialTimerOn = true;
                    TrialSetStep(1);
                    Toast("隐身开启（10 秒）：其他玩家看不到你，隐身结束前按 V 击杀！", 3.4f);
                    TrialStatus("隐身中：剩余 10.0 秒（按 V 击杀）");
                }
                else if (trialInvisible) Toast("你已经在隐身中了——按 V 击杀");
                break;
            case TutorialLevel.KillerSilent:
                {
                    var npc = TargetNpc();
                    if (npc == null) { Toast("靠近一名玩家（2 米内）再按 C 使用静音"); return; }
                    if (stepIndex == 0 && npc.npcIndex != 2) { Toast("本关演示目标：对 2 号使用静音（按 C）"); return; }
                    if (stepIndex == 0)
                    {
                        TrialSetStep(1);
                        Toast("已对 2 号使用静音：下一场会议中 2 号无法打字也无法发言（会议结束后解除）。", 3.6f);
                    }
                    else Toast("2 号已经被静音了——去拉红色「紧急会议按钮」开会吧");
                }
                break;
            case TutorialLevel.NeutralReaper:
                if (stepIndex == 1)
                {
                    if (trialRollDone == 0)
                    {
                        trialRollDone = 1;
                        if (playerT != null)
                        {
                            var cc = playerT.GetComponent<CharacterController>();
                            if (cc != null) cc.Move(-playerT.forward * 1.4f);
                        }
                        Toast("翻滚！你向身后翻了一圈（教学简化：原作为翻滚动作）。", 2.8f);
                    }
                    else Toast("翻滚已经演示过了（一次即可）");
                }
                else Toast("当前阶段不能翻滚：先按 V 击杀一名玩家，触发猎杀时刻后才解锁奔跑与翻滚。");
                break;
            default:
                Toast("当前角色没有 C 键技能：请按上方任务提示操作");
                break;
        }
    }

    public void TrialKeyV()
    {
        if (trialDef == null || CurrentPhase != Phase.Playing || trialDone) return;
        NpcController npc = TargetNpc();
        switch (level)
        {
            case TutorialLevel.GoodGuard:
                if (stepIndex == 0) { Toast("先听 2 号的线索（走近 2 号按 F），再决定对谁出刀", 2.8f); return; }
                if (npc == null) { Toast("靠近一名玩家（2 米内）再按 V 出刀"); return; }
                if (npc.npcIndex == 3)
                {
                    npc.KillVisual();
                    TrialWin("出刀命中！3 号是杀手（坏人），你没有死亡——出刀后技能进入冷却。");
                }
                else
                {
                    TrialFail("误刀好人！自己死亡", Loc.F("你一刀砍向了好人 {0}——\n规则：误刀好人时，保安侠自己也会死亡。\n\n<color=#A8B8D0>提示：本关要刀的是 3 号。按 R 重来。</color>", npc.DisplayName));
                }
                break;
            case TutorialLevel.GoodSingleKnife:
                if (stepIndex == 0) { Toast("先听 2 号的线索（走近 2 号按 F），再决定对谁出刀", 2.8f); return; }
                if (npc == null) { Toast("靠近一名玩家（2 米内）再按 V 出刀"); return; }
                npc.KillVisual();
                // 不再要求按第二次 V：人倒下后直接进入小测（3 题答完 / 跳过后到教学完成页）
                trialDone = true;
                trialTimerOn = false;
                meetingWin = true;
                lastVerdict = npc.npcIndex == 3
                    ? Loc.T("出刀命中！3 号是杀手（坏人），你没有死亡；整局只有这一刀——技能已经用尽。")
                    : Loc.F("你出刀击杀了 {0}（单刀侠误刀好人不会像保安侠那样死亡）；整局只有这一刀——技能已经用尽。", npc.DisplayName);
                if (ui != null) ui.SetNotice("");
                StartQuiz();
                break;
            case TutorialLevel.GoodAvenger:
                if (avengerPhase < 3 || !trialTimerOn)
                {
                    if (avengerPhase == 0) Toast("先走到红色「紧急会议按钮」旁：4 号会在那里从背后对 3 号下手", 3.0f);
                    else Toast("复仇刀还没激活——等 3 号被刀倒、附近有人死亡时才出现", 2.8f);
                    return;
                }
                if (avengerPhase == 4) return;
                if (npc == null) { Toast("还没追上 4 号：靠近 4 号（2 米内）再按 V 出刀", 2.8f); return; }
                if (npc.npcIndex != 4)
                {
                    trialTimerOn = false;
                    TrialFail("复仇刀挥空了 · 砍错了人", Loc.F("复仇刀只有一次机会——你砍了 {0}，真凶 4 号趁机逃走了。\n\n<color=#A8B8D0>提示：刚才 3 号是被站在它身后的 4 号刀倒的，追上 4 号再按 V 出刀。按 R 重来。</color>", npc.DisplayName));
                    return;
                }
                trialTimerOn = false;
                avengerPhase = 4; avengerTimer = 0f;
                if (ui != null) ui.SetNotice("");
                Toast("复仇刀出刀命中！4 号被击倒了——", 2.2f);
                StartNpcFall(npc, AvengerFallTime, NpcFallLiftY, () =>
                {
                    if (!trialDone) TrialWin("你追上 4 号一刀将它击倒——3 号正是被 4 号从背后刀倒的，复仇成功！复仇刀使用后暂时消失，直到附近再次有人死亡才会重新激活。");
                });
                break;
            case TutorialLevel.KillerInvisible:
                if (!trialInvisible) { Toast("先按 C 开启隐身（10 秒），隐身期间才能按 V 击杀"); return; }
                if (npc == null) { Toast("靠近一名玩家（2 米内）再按 V 击杀"); return; }
                npc.KillVisual();
                trialTimerOn = false; trialInvisible = false;
                SetPlayerVisible(true);
                TrialWin(Loc.F("你隐身击杀了 {0}，随后现出真身。", npc.DisplayName));
                break;
            case TutorialLevel.KillerProfessional:
                if (stepIndex != 0) { Toast("2 号已经倒下了——去拉红色「紧急会议按钮」模拟好人踩到尸体"); return; }
                if (npc == null) { Toast("靠近一名玩家（2 米内）再按 V 暗杀"); return; }
                if (npc.npcIndex != 2) { Toast("本关演示目标：对 2 号按 V 暗杀"); return; }
                npc.KillVisual();
                TrialSetStep(1);
                Toast("无声击杀完成！2 号倒下了（好人视角看不到这具尸体）。", 3.6f);
                break;
            case TutorialLevel.KillerBerserker:
                if (npc == null) { Toast("靠近一名玩家（2 米内）再按 V 出刀"); return; }
                npc.KillVisual();
                TrialWin(Loc.F("你在倒计时结束前击杀了 {0}，倒计时重置（狂战杀手出刀更快）。", npc.DisplayName));
                break;
            case TutorialLevel.NeutralReaper:
                if (stepIndex != 0) { Toast("猎杀时刻中：按 C 翻滚、Shift 奔跑，存活到倒计时结束即可"); return; }
                if (npc == null) { Toast("靠近一名玩家（2 米内）再按 V 出刀"); return; }
                npc.KillVisual();
                TrialSetStep(1);
                trialTimer = 12f; trialTimerOn = true;
                Toast("击杀成功！猎杀时刻开启：存活 12 秒（按 C 翻滚，Shift 奔跑）。", 3.8f);
                TrialStatus("猎杀时刻：存活 12.0 秒（按 C 翻滚，Shift 奔跑）");
                break;
            case TutorialLevel.NeutralCarnivore:
                if (stepIndex == 0)
                {
                    if (npc == null) { Toast("靠近一名玩家（2 米内）再按 V 吞噬"); return; }
                    if (npc.npcIndex != 1) { Toast("本关演示目标：对 1 号按 V 吞噬"); return; }
                    npc.gameObject.SetActive(false);
                    TrialSetStep(1);
                    ui.SetNotice("医疗面板：1 号 被吞\n生命体征：仍在（不会立即死亡）");
                    Toast("1 号已被吞入腹中：不会立即死亡，医疗面板仍显示生命体征。按 F 与腹中的他说话。", 4.0f);
                }
                else Toast("腹中已经吞着 1 号了：按 F 与他沟通，或去拉红色「紧急会议按钮」");
                break;
            case TutorialLevel.NeutralHaka:
                if (npc == null) { Toast("靠近一名玩家（2 米内）再按 V 感染"); return; }
                {
                    int bit = 1 << npc.npcIndex;
                    if ((infectedMask & bit) != 0) { Toast(Loc.F("{0} 已经被感染了", npc.DisplayName)); return; }
                    infectedMask |= bit;
                    AttachInfectionSmoke(npc);
                    int count = 0;
                    for (int i = 1; i <= 3; i++) if ((infectedMask & (1 << i)) != 0) count++;
                    Toast(Loc.F("已感染 {0}（绿色烟雾只有你能看到）  已感染 {1} / 3", npc.DisplayName, count), 3.0f);
                    if (count >= 3)
                    {
                        TrialWin("3 名玩家全部被感染！只要会议不开启、不被消毒，哈卡就能获胜（教学简化：以感染全部演示玩家为胜）。");
                    }
                }
                break;
            case TutorialLevel.KillerBomber:
                if (stepIndex == 0)
                {
                    if (npc == null) { Toast("靠近一名玩家（2 米内）再按 V 安放炸弹"); return; }
                    if (npc.npcIndex != 1) { Toast("本关演示目标：对 1 号按 V 安放炸弹"); return; }
                    bombHolder = 1;
                    AttachBomb(npc);
                    bombPhase = 1; bombTimer = 2.0f;
                    TrialSetStep(1);
                    Toast("炸弹已安放在 1 号身上：短时间内不会显示倒计时……", 3.2f);
                    TrialStatus("炸弹已安放：1 号暂时看不到倒计时…");
                }
                else Toast("炸弹已经安放好了：倒计时出现后靠近 2 号按鼠标左键把炸弹传过去");
                break;
            case TutorialLevel.GoodRadar:
                if (stepIndex == 0 && !trialTimerOn) StartRadar();
                else if (trialTimerOn) Toast("雷达正在开启中：按鼠标右键（或等 8 秒）收起设备");
                else Toast("雷达已经收起过了");
                break;
            default:
                Toast("当前角色没有 V 键技能：请按上方任务提示操作");
                break;
        }
    }

    private void TrialInteractNpc(NpcController npc)
    {
        if (npc == null || trialDone) return;
        if (npc.IsDead) { Toast(Loc.F("{0} 已经倒下了", npc.DisplayName)); return; }
        switch (level)
        {
            case TutorialLevel.GoodCommon:
                if (npc.npcIndex == 1 || npc.npcIndex == 3)
                {
                    if (stepIndex == 0)
                    {
                        int bit = 1 << npc.npcIndex;
                        talkedMask |= bit;
                        Toast(npc.npcIndex == 1
                            ? "1 号：「我刚才看到 2 号在拐角鬼鬼祟祟，肯定有问题！」"
                            : "3 号：「2 号一直盯着别人的包看，我也觉得他很可疑。」", 3.4f);
                        if ((talkedMask & (1 << 1)) != 0 && (talkedMask & (1 << 3)) != 0)
                        {
                            TrialSetStep(1);
                            Toast("两条线索都打听到了！去拉响红色「紧急会议按钮」开会吧。", 3.2f);
                        }
                    }
                    else Toast(Loc.F("{0}：「我知道的都告诉你啦，快去开会吧。」", npc.DisplayName));
                }
                else Toast(Loc.F("{0}：「我什么都不知道，你去问问 1 号和 3 号吧。」", npc.DisplayName));
                break;
            case TutorialLevel.GoodGuard:
            case TutorialLevel.GoodSingleKnife:
                if (npc.npcIndex == 2 && stepIndex == 0)
                {
                    TrialSetStep(1);
                    Toast("2 号：「我刚才看到 3 号在拐角偷偷摸摸的，肯定有问题！」", 3.6f);
                }
                else Toast(Loc.F("{0}：「……（先按任务提示行动）」", npc.DisplayName));
                break;
            case TutorialLevel.GoodWolfGrandma:
                if (npc.npcIndex == 2 && stepIndex == 0)
                {
                    TrialSetStep(1);
                    Toast("2 号（杀手）：「自己人，等会儿开会我们就把 5 号票出去，别露馅。」", 4.0f);
                }
                else Toast(Loc.F("{0}：「……（先按任务提示行动）」", npc.DisplayName));
                break;
            case TutorialLevel.GoodScreamer:
                if (npc.npcIndex == 2 && stepIndex == 0) StartStreamerAmbush(); // 2 号扑上来把你击杀（演出）→ 尖叫被动强制拉会（自动）
                else Toast(Loc.F("{0}：「……（先按任务提示行动）」", npc.DisplayName));
                break;
            case TutorialLevel.NeutralFool:
                if (npc.npcIndex == 1 && stepIndex == 0)
                {
                    TrialSetStep(1);
                    Toast("你：「昨晚的事我都看到了，嘿嘿……」\n1 号：「你这话什么意思？！」（你已经成功引起怀疑）", 4.0f);
                }
                else Toast(Loc.F("{0}：「……（先按任务提示行动）」", npc.DisplayName));
                break;
            default:
                Toast(Loc.F("{0}：「……（按上方任务提示操作）」", npc.DisplayName));
                break;
        }
    }

    private void TrialInteractBell()
    {
        if (trialDone) return;
        switch (level)
        {
            case TutorialLevel.GoodCommon:
                if (stepIndex < 1) { Toast("先去向 1 号和 3 号打听消息（按 F），再来开会", 3.0f); return; }
                TrialSetStep(2);
                OpenTrialVote("会议 · 谁最可疑？",
                    "1 号：「我看到 2 号在拐角鬼鬼祟祟！」\n2 号：「我没有！我只是路过！」\n3 号：「2 号一直盯着别人的包，我也觉得他可疑。」\n4 号：「听起来 2 号确实有问题。」\n5 号：「我还没看出谁是杀手，听听大家怎么说。」\n6 号：「我也觉得 2 号最可疑。」\n\n<color=#A8B8D0>请投出你觉得最可疑的人：</color>",
                    new[] { "投 1 号", "投 2 号", "投 3 号", "投 4 号", "投 5 号", "投 6 号", "弃票" },
                    "投 2 号", "2 号被投出！好人阵营获胜。", "你投错了人——2 号还留在场上，好人阵营失败。");
                break;
            case TutorialLevel.GoodStreamer:
                if (stepIndex == 0) StartStreamerAmbush();
                else Toast("你已阵亡，不能操作——等好人队友自动开会（马上进入会议）。", 2.0f);
                break;
            case TutorialLevel.GoodWolfGrandma:
                if (stepIndex < 1) { Toast("先去接近 2 号（杀手）套话，再来拉会传线索", 3.0f); return; }
                TrialSetStep(2);
                OpenTrialVote("会议 · 谁最可疑？",
                    "1 号：「2 号刚才私下说要把 5 号票出去——是潜伏的狼外婆侠把情报告诉了我们！」\n2 号：「你……你不是我们的人！你头上明明有狼角！」\n5 号：「差点被你们得逞，我投 2 号。」\n6 号：「我也投 2 号。」\n\n<color=#A8B8D0>请投出你觉得最可疑的人：</color>",
                    new[] { "投 1 号", "投 2 号", "投 3 号", "投 4 号", "投 5 号", "投 6 号", "弃票" },
                    "投 2 号", "2 号被投出！狼外婆侠潜伏成功，帮好人传递了关键线索。", "你投错了人——2 号还留在场上，教学失败。");
                break;
            case TutorialLevel.GoodBigEars:
                if (stepIndex < 1) { Toast("先走到 2 号附近（10 米内）偷听他说什么，再来开会", 3.2f); return; }
                OpenTrialVote("会议 · 谁最可疑？",
                    "1 号：「我什么都没听到。」\n2 号：「我一直在角落自言自语，没人听见吧？」\n你（大耳侠）：「我听见你说『等会儿开会就说是 3 号干的』。」\n3 号：「原来是 2 号想栽赃我！我投 2 号。」\n\n<color=#A8B8D0>请投出你觉得最可疑的人：</color>",
                    new[] { "投 1 号", "投 2 号", "投 3 号", "投 4 号", "投 5 号", "投 6 号", "弃票" },
                    "投 2 号", "2 号被投出！大耳侠偷听到的线索帮好人锁定了凶手。", "你投错了人——2 号还留在场上，教学失败。");
                break;
            case TutorialLevel.GoodForensic:
                if (stepIndex == 0)
                {
                    ui.ShowBottom("法医线索：凶手不是猫科动物（教学占位示例：原表缺少角色→科属数据）", 6f);
                    TrialSetStep(1);
                }
                OpenTrialVote("会议 · 谁最可疑？",
                    "有人发现了尸体，会议被拉起！\n屏幕下方出现法医线索：「凶手不是猫科动物」（占位示例）。\n\n2 号：「我……我刚才一直一个人待着！」\n1 号：「只有 2 号没有不在场证明，我投 2 号。」\n（教学简化：原规则表缺少角色→科属数据，这里用示例线索演示流程。）\n\n<color=#A8B8D0>请投出你觉得最可疑的人：</color>",
                    new[] { "投 1 号", "投 2 号", "投 3 号", "投 4 号", "投 5 号", "投 6 号", "弃票" },
                    "投 2 号", "2 号被投出！法医线索帮好人缩小了范围。", "你投错了人——2 号还留在场上，教学失败。");
                break;
            case TutorialLevel.KillerRiddle:
                OpenRiddleSniper();
                break;
            case TutorialLevel.KillerSilent:
                if (stepIndex < 1) { Toast("先走到 2 号身边按 C 对他使用静音，再来开会", 3.2f); return; }
                TrialSetStep(2);
                OpenTrialVote("会议 · 谁最可疑？",
                    "1 号：「2 号怎么一直不说话？」\n2 号：「（被静静杀手强制静音，无法发言）」\n3 号：「2 号一声不吭，太可疑了，我投 2 号。」\n4 号：「我也投 2 号。」\n\n<color=#A8B8D0>被静音的 2 号无法为自己辩解——请投票：</color>",
                    new[] { "投 1 号", "投 2 号", "投 3 号", "投 4 号", "投 5 号", "投 6 号", "弃票" },
                    "投 2 号", "2 号被投出！被静音的 2 号无法辩解，静静杀手的战术成功。", "你没有投 2 号——2 号逃过一劫，静静杀手的战术白费了。");
                break;
            case TutorialLevel.KillerProfessional:
                if (stepIndex < 1) { Toast("先走到 2 号身边按 V 完成无声暗杀，再来模拟好人踩到尸体", 3.2f); return; }
                TrialSetStep(1);
                // 弹窗必须走「模态阶段 + SetModal(true)」：解锁并显示光标、隐藏 HUD、冻结移动输入，
                // 否则光标还锁在屏幕中心，玩家鼠标点不到「完成演练」按钮。
                CurrentPhase = Phase.Dialogue;
                modalOpenedFrame = Time.frameCount;
                SetModal(true);
                ui.ShowModal(new ModalOptions
                {
                    title = "强制拉会！",
                    body = "1 号好人走过拐角，一脚踩到了 2 号的尸体——\n\n被专业杀手击杀的尸体在好人视角中是隐身的，只有踩到才会触发强制拉会。\n\n<color=#A8B8D0>（教学简化：用拉响按钮模拟「好人踩到尸体」。）</color>",
                    width = 1200f,
                    height = 640f,
                    bodyFontSize = 29f,
                    buttons = new[]
                    {
                        new ModalButton { label = "完成演练", accent = true, onClick = () => { ui.HideModal(); TrialWin("1 号踩到尸体，强制拉会！击杀无声、尸体对好人不可见——没人知道是谁动的手，专业杀手完美暗杀。"); } }
                    }
                });
                break;
            case TutorialLevel.NeutralFool:
                if (stepIndex < 1) { Toast("先去对 1 号说点可疑的话（按 F），再来拉会", 3.2f); return; }
                TrialSetStep(2);
                CurrentPhase = Phase.Meeting;
                modalOpenedFrame = Time.frameCount;
                SetModal(true);
                ui.ShowModal(new ModalOptions
                {
                    title = "会议 · 谁最可疑？",
                    body = "1 号：「阿呆刚才说的话太可疑了，必须把他票出去！」\n2 号：「我也投阿呆！」\n3 号：「+1」\n4 号：「阿呆太可疑了。」\n5 号：「我投阿呆。」\n6 号：「全票阿呆吧。」\n\n<color=#A8B8D0>阿呆的目标就是被好人票出去——点击下方按钮开始唱票：</color>",
                    width = 1380f,
                    height = 860f,
                    bodyFontSize = 27f,
                    bodyLineSpacing = 12f,
                    bodyAlign = TextAlignmentOptions.TopLeft,
                    buttons = new[]
                    {
                        new ModalButton { label = "开始唱票", accent = true, onClick = OnFoolReveal }
                    }
                });
                break;
            case TutorialLevel.NeutralCarnivore:
                if (stepIndex < 2) { Toast("先按任务提示吞噬 1 号并与他说话，再来拉会", 3.2f); return; }
                // 同专业杀手：模态弹窗必须 SetModal(true)，否则光标锁定、点不到「完成演练」。
                CurrentPhase = Phase.Dialogue;
                modalOpenedFrame = Time.frameCount;
                SetModal(true);
                ui.ShowModal(new ModalOptions
                {
                    title = "会议开始 · 被吞者死亡",
                    body = "你拉响了紧急会议按钮——\n\n规则：食肉动物吞人后如果开启会议，被吞入腹中的玩家会死亡。\n\n<color=#F27A75>腹中的 1 号在会议开始时死亡。</color>\n\n<color=#A8B8D0>（教学简化：猎杀时刻规则见讲解卡与小测。）</color>",
                    width = 1200f,
                    height = 660f,
                    bodyFontSize = 29f,
                    buttons = new[]
                    {
                        new ModalButton { label = "完成演练", accent = true, onClick = () => { ui.HideModal(); TrialWin("会议开始，腹中的 1 号死亡。食肉动物只要存活到猎杀时刻结束即可获胜。"); } }
                    }
                });
                break;
            default:
                Toast("本关不需要拉会议，按上方任务提示操作即可", 2.4f);
                break;
        }
    }

    private void OnFoolReveal()
    {
        if (trialDone) return;
        meetingWin = true;
        lastVerdict = Loc.T("1–6 号全票把你（阿呆）投出——阿呆被成功票出，阿呆获胜！");
        var sb = new StringBuilder();
        sb.Append(Loc.F("你的投票：阿呆（你）\n1 号 → 你\n2 号 → 你\n3 号 → 你\n4 号 → 你\n5 号 → 你\n6 号 → 你\n\n<color=#7FDDA0>{0}</color>", lastVerdict));
        ShowVoteResultModal(sb.ToString(), true);
    }

    private void OpenRiddleSniper()
    {
        CurrentPhase = Phase.Dialogue;
        modalOpenedFrame = Time.frameCount;
        SetModal(true);
        ui.ShowModal(new ModalOptions
        {
            title = "会议 · 谜语杀手狙击",
            body = "你通过线索锁定了 3 号，可以在会议期间对他使用狙击并猜测身份：猜中则 3 号死亡；猜错则你自己死亡。\n线索：3 号说过「我不怕被刀，附近有人死了我反而更强」——听起来像哪个身份？\n<color=#A8B8D0>（注意：狙击身份选项里没有「普通良民」。）</color>",
            width = 1440f,
            height = 860f,
            bodyFontSize = 28f,
            bodyLineSpacing = 10f,
            verticalChoices = true,
            buttons = new[]
            {
                new ModalButton { label = "A. 狙击 3 号，猜他是【复仇侠】", accent = true, onClick = () => ResolveRiddle(0) },
                new ModalButton { label = "B. 狙击 3 号，猜他是【保安侠】", onClick = () => ResolveRiddle(1) },
                new ModalButton { label = "C. 收起狙击，先不开枪", muted = true, onClick = CancelRiddle }
            }
        });
    }

    private void CancelRiddle()
    {
        if (CurrentPhase != Phase.Dialogue) return;
        ui.HideModal();
        SetModal(false);
        CurrentPhase = Phase.Playing;
        Toast("已收起狙击。想好 3 号的身份后，再按 F 拉响红色「紧急会议按钮」进入狙击。", 3.4f);
    }

    private void ResolveRiddle(int choice)
    {
        if (CurrentPhase != Phase.Dialogue) return;
        ui.HideModal();
        if (choice == 0)
        {
            if (npc3 != null) npc3.KillVisual();
            SetModal(false);
            TrialWin("狙击成功！3 号确实是复仇侠（复仇刀被动），3 号死亡，谜语杀手获胜。");
            Toast("3 号：「呃啊……」", 2.2f);
        }
        else if (choice == 1)
        {
            TrialFail("狙击失败 · 自己死亡", "猜错了！3 号不是保安侠——狙击身份与目标真实身份不一致，谜语杀手自己死亡。\n\n<color=#A8B8D0>提示：3 号的话暗示他是「复仇侠」。按 R 重来。</color>");
        }
    }

    // ---------------- 被 2 号袭击的演出 + 阵亡后自动开会（主播侠 / 尖叫侠共用） ----------------
    // 主播侠：走到紧急会议按钮旁按 F → 2 号从旁边冲出来把你扑倒 → 右下角「主播侠阵亡提示（仅好人可见）」→ 自动开会旁观投票。
    // 尖叫侠：走到 2 号身边按 F → 2 号扑上来把你击杀 → 下方「尖叫侠被击杀！被动触发：系统强制拉起会议！」→ 自动进入强制会议旁观投票。

    private bool IsAmbushTrial { get { return level == TutorialLevel.GoodStreamer || level == TutorialLevel.GoodScreamer; } }

    private string AmbushRoleName { get { return level == TutorialLevel.GoodScreamer ? "尖叫侠" : "主播侠"; } }

    /// <summary>触发袭击：2 号冲到玩家身边（主播侠从旁边伏击 / 尖叫侠当面扑上来）把玩家击倒，演完进入阵亡状态。</summary>
    private void StartStreamerAmbush()
    {
        if (playerT == null || npc2 == null) return;
        trialDownPhase = 1;
        trialDownTimer = 0f;
        Vector3 pp = playerT.position;
        Vector3 from = npc2.transform.position;
        Vector3 dir = pp - from;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = -playerT.forward;
        dir.Normalize();
        trialAttackFrom = new Vector3(from.x, 0f, from.z);
        // 主播侠：停在玩家面前 1.15m 处（从远处冲过来）；尖叫侠：2 号本来就在身边，贴到面前 0.55m 处
        float stop = level == TutorialLevel.GoodScreamer ? 0.55f : 1.15f;
        trialAttackTo = new Vector3(pp.x - dir.x * stop, 0f, pp.z - dir.z * stop);
        npc2.StopMoving();
        npc2.FaceTowards(pp);
        // 冻结玩家移动与视角（不锁光标：后面还要用鼠标点会议里的按钮），并暂停重力便于摆放倒地姿态
        ThirdPersonPlayer.InputLocked = true;
        var tpp = playerT.GetComponent<ThirdPersonPlayer>();
        if (tpp != null) tpp.movementSuspended = true;
        ui.SetInteractHint("");
        Toast(level == TutorialLevel.GoodScreamer ? "2 号突然翻脸朝你扑了上来——" : "2 号突然从旁边冲了出来，朝你猛扑过来——", 2.2f);
        TrialStatus("2 号正在袭击你……");
    }

    private void UpdateStreamerTrial()
    {
        if (trialDownPhase == 0) return;
        // 暂停菜单关闭时 SetModal(false) 会把 InputLocked 清掉，这里每帧兜底锁住（阵亡后不能走动）
        if (CurrentPhase == Phase.Playing) ThirdPersonPlayer.InputLocked = true;
        trialDownTimer += Time.deltaTime;

        if (trialDownPhase == 1)
        {
            // 2 号冲向玩家
            float t = Mathf.Clamp01(trialDownTimer / StreamerLungeTime);
            float e = t * t * (3f - 2f * t);
            if (npc2 != null)
            {
                npc2.transform.position = Vector3.Lerp(trialAttackFrom, trialAttackTo, e);
                if (playerT != null) npc2.FaceTowards(playerT.position);
            }
            if (t >= 1f)
            {
                trialDownPhase = 2;
                trialDownTimer = 0f;
                // 倒地目标：绕 X 轴向前倒 90°，并把角色抬到 0.53（胶囊体躺平后刚好贴在地面上，脚为轴）
                trialFallFromPos = playerT.position;
                trialFallToPos = new Vector3(playerT.position.x, 0.53f, playerT.position.z);
                trialFallFromRot = playerT.rotation;
                trialFallToRot = Quaternion.Euler(-90f, playerT.eulerAngles.y, 0f);
                Toast(Loc.F("你（{0}）被 2 号扑倒在地！", Loc.T(AmbushRoleName)), 2.4f);
            }
        }
        else if (trialDownPhase == 2)
        {
            // 被扑倒：加速倒下（平缓起步）+ 抬起贴地
            float t = Mathf.Clamp01(trialDownTimer / StreamerFallTime);
            float e = t * t;
            if (playerT != null)
            {
                playerT.position = Vector3.Lerp(trialFallFromPos, trialFallToPos, e);
                playerT.rotation = Quaternion.Slerp(trialFallFromRot, trialFallToRot, e);
            }
            if (t >= 1f)
            {
                trialDownPhase = 3;
                if (playerT != null)
                {
                    playerT.position = trialFallToPos;
                    playerT.rotation = trialFallToRot;
                    GreyOutPlayer();
                }
                if (level == TutorialLevel.GoodScreamer)
                {
                    // 尖叫侠：被击杀 → 尖叫触发被动 → 强制拉起会议
                    ui.ShowBottom("尖叫侠被击杀！被动触发：系统强制拉起紧急会议！", 4.5f);
                    Toast("你（尖叫侠）被 2 号袭击阵亡！尖叫声强制拉起了会议（马上自动进入，无需按键）。", 4.2f);
                    TrialStatus("你已阵亡：尖叫被动强制拉会（马上自动进入会议，无需按键）");
                }
                else
                {
                    // 主播侠：阵亡 → 好人队友屏幕右下角出现阵亡提示 → 队友赶来开会
                    ui.SetNotice("主播侠阵亡提示（仅好人可见）\n你（主播侠）被 2 号袭击倒下了 → 好人队友的屏幕右下角出现了这条提示");
                    Toast("你（主播侠）被 2 号扑倒阵亡！右下角出现「主播侠阵亡提示」（仅好人可见）。", 4.0f);
                    TrialStatus("你已阵亡：好人队友正在赶来开会（马上自动进入会议，无需按键）");
                }
                TrialSetStep(1);
                trialDownTimer = 0f;
            }
        }
        else if (trialDownPhase == 3)
        {
            // 倒地后不用再按 F：停 1.6 秒让玩家看清阵亡提示，然后自动进入会议
            if (trialDownTimer >= StreamerMeetingDelay)
            {
                if (level == TutorialLevel.GoodScreamer) OpenScreamerMeeting();
                else OpenStreamerMeeting();
            }
        }
    }

    /// <summary>阵亡演出：角色各部件材质变灰（与 NPC 的 KillVisual 一致）。</summary>
    private void GreyOutPlayer()
    {
        if (playerT == null) return;
        Color grey = new Color(0.42f, 0.43f, 0.46f, 1f);
        foreach (var r in playerT.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            var m = r.material;
            if (m != null && m.HasProperty("_Color")) m.color = grey;
        }
    }

    /// <summary>
    /// 阵亡后自动弹出的会议（主播侠 / 尖叫侠共用形态）：
    /// 玩家已经阵亡 → 7 个投票按钮（投 1~6 号、弃票）全部 disabled（灰、点不动），只能旁观，
    /// 点唯一可点的「查看投票结果」看好人队友的唱票。
    /// </summary>
    private void OpenDeadMeetingModal(string title, string body, string verdict)
    {
        title = Loc.T(title);
        body = Loc.T(body);
        verdict = Loc.T(verdict);
        ui.SetNotice("");
        CurrentPhase = Phase.Meeting;
        modalOpenedFrame = Time.frameCount;
        SetModal(true);
        ui.ShowModal(new ModalOptions
        {
            title = title,
            body = body,
            width = 1440f,
            height = 780f,
            bodyFontSize = 27f,
            bodyLineSpacing = 10f,
            bodyAlign = TextAlignmentOptions.TopLeft,
            buttonsPerRow = 4,
            buttons = new[]
            {
                new ModalButton { label = "投 1 号", muted = true, disabled = true },
                new ModalButton { label = "投 2 号", muted = true, disabled = true },
                new ModalButton { label = "投 3 号", muted = true, disabled = true },
                new ModalButton { label = "投 4 号", muted = true, disabled = true },
                new ModalButton { label = "投 5 号", muted = true, disabled = true },
                new ModalButton { label = "投 6 号", muted = true, disabled = true },
                new ModalButton { label = "弃票", muted = true, disabled = true },
                new ModalButton { label = "查看投票结果", accent = true, onClick = () => ShowDeadVoteResult(verdict) }
            }
        });
    }

    /// <summary>旁观唱票：好人队友 5 票投 2 号，阵亡玩家显示「无投票权」。</summary>
    private void ShowDeadVoteResult(string verdict)
    {
        if (CurrentPhase != Phase.Meeting) return;
        meetingWin = true;
        lastVerdict = Loc.T(verdict);
        var sb = new StringBuilder();
        sb.Append(Loc.T("你的投票：<color=#A8B8D0>无（你已阵亡，没有投票权，只能旁观）</color>\n\n"));
        sb.Append(Loc.T("1 号 → 2 号\n2 号 → 弃票\n3 号 → 2 号\n4 号 → 2 号\n5 号 → 2 号\n6 号 → 2 号\n\n"));
        sb.Append(Loc.T("<color=#F0A04B>得票情况：2 号 5 票    弃票 1 票</color>\n\n"));
        sb.Append("<color=#7FDDA0>" + lastVerdict + "</color>");
        ShowVoteResultModal(sb.ToString(), true);
    }

    /// <summary>主播侠：1 号亲眼看到 2 号刀人，好人互相印证并票 2 号。</summary>
    private void OpenStreamerMeeting()
    {
        OpenDeadMeetingModal("会议 · 谁最可疑？（你已阵亡，只能旁观）",
            Loc.T("1 号（好人）：「主播侠在会议按钮旁边被刀了！我亲眼看到 2 号动的手！」\n") +
            Loc.T("2 号：「不是我！我根本没靠近过它！你们别听 1 号瞎说！」\n") +
            Loc.T("3 号：「我也看到了，案发时只有 2 号在主播侠身边，它身上还沾着灰。」\n") +
            Loc.T("4 号：「主播侠的阵亡提示也确认它出局了——凶手就是 2 号！我投 2 号。」\n") +
            Loc.T("5 号：「我跟票，投 2 号。」\n") +
            Loc.T("6 号：「2 号别装了，我也投 2 号。」\n\n") +
            Loc.T("<color=#A8B8D0>你（主播侠）已经阵亡：阵亡玩家没有投票权，只能旁观好人队友投票。\n") +
            Loc.T("下面的投票按钮全部不可点击（灰色）：</color>"),
            "2 号被投出！好人阵营根据主播侠的阵亡提示和 1 号的目击证词锁定了凶手。");
    }

    /// <summary>尖叫侠：被击杀后尖叫强制拉起会议，好人队友当场票 2 号。</summary>
    private void OpenScreamerMeeting()
    {
        OpenDeadMeetingModal("会议（尖叫被动强制拉起）· 谁最可疑？（你已阵亡，只能旁观）",
            Loc.T("1 号（好人）：「刚才那声刺耳的尖叫，是尖叫侠被击杀时的被动——会议被强制拉起来了！」\n") +
            Loc.T("2 号：「胡说！我只是刚好站在它旁边！」\n") +
            Loc.T("3 号：「尖叫侠只有被击杀才会强制拉会，而且案发时只有 2 号在它身边。」\n") +
            Loc.T("4 号：「尖叫侠的被动不会骗人——它被刀了才拉会，凶手就是 2 号！我投 2 号。」\n") +
            Loc.T("5 号：「我跟票，投 2 号。」\n") +
            Loc.T("6 号：「2 号别装了，我也投 2 号。」\n\n") +
            Loc.T("<color=#A8B8D0>你（尖叫侠）已经阵亡：阵亡玩家没有投票权，只能旁观好人队友投票。\n") +
            Loc.T("下面的投票按钮全部不可点击（灰色）：</color>"),
            "2 号被投出！尖叫侠的尖叫强制拉起会议，好人队友当场把凶手 2 号投出。");
    }

    // ---------------- 复仇侠：走到按钮旁 → 4 号从背后刀倒 3 号 → 追 4 号 → V 出刀 ----------------

    private void UpdateAvengerTrial()
    {
        if (playerT == null) return;
        if (avengerPhase == 0)
        {
            if (bell == null) return;
            Vector3 b = bell.transform.position; b.y = 0f;
            Vector3 p = playerT.position; p.y = 0f;
            if (Vector3.Distance(p, b) <= AvengerTriggerRadius) BeginAvengerStab();
            return;
        }
        if (avengerPhase == 1)
        {
            // 4 号从 3 号身后扑上去出刀（0.3s）
            avengerTimer += Time.deltaTime;
            float k = Mathf.Clamp01(avengerTimer / AvengerStabTime);
            float e = k * k * (3f - 2f * k);
            if (npc4 != null) npc4.transform.position = Vector3.Lerp(avengerStabFrom, avengerStabTo, e);
            if (k >= 1f)
            {
                avengerPhase = 2;
                avengerTimer = 0f;
                Toast("4 号从背后一刀刺向 3 号——", 1.8f);
                StartNpcFall(npc3, AvengerFallTime, NpcFallLiftY, () =>
                {
                    if (CurrentPhase == Phase.Playing && !trialDone) OnAvengerVictimDown();
                });
            }
            return;
        }
        if (avengerPhase == 3)
        {
            UpdateAvengerFlee();
            if (trialTimerOn)
            {
                trialTimer -= Time.deltaTime;
                float left = Mathf.Max(0f, trialTimer);
                ui.SetNotice(Loc.F("复仇刀：倒计时 {0} 秒\n追上 4 号，靠近 2 米内按 V 出刀（或不出刀）", left.ToString("F1")));
                TrialStatus(Loc.F("复仇刀倒计时：{0} 秒 · 追上 4 号并按 V 出刀", left.ToString("F1")));
                if (trialTimer <= 0f)
                {
                    trialTimerOn = false;
                    TrialFail("复仇刀消失 · 4 号逃走了", "倒计时 15 秒结束，你没能追上 4 号——复仇刀暂时消失，4 号逃走了。\n\n<color=#A8B8D0>提示：3 号是被站在它身后的 4 号刀倒的，倒计时内追上 4 号（靠近 2 米内按 V）出刀。按 R 重来。</color>");
                }
            }
        }
        // avengerPhase == 2：等 3 号倒地动画落地回调；== 4：等 4 号被击倒落地回调
    }

    private void BeginAvengerStab()
    {
        avengerPhase = 1;
        avengerTimer = 0f;
        trialTimerOn = false;
        avengerStabFrom = npc4 != null ? new Vector3(npc4.transform.position.x, 0f, npc4.transform.position.z) : Vector3.zero;
        // 出刀落点：3 号身后 1.05m（3 号面朝 -x，4 号从 +x 侧扑上去）
        avengerStabTo = npc3 != null ? new Vector3(npc3.transform.position.x + 1.05f, 0f, npc3.transform.position.z) : avengerStabFrom;
        if (npc4 != null)
        {
            npc4.StopMoving();
            npc4.suppressLookAt = true;
            if (npc3 != null) npc4.FaceTowards(npc3.transform.position);
        }
        ui.SetInteractHint("");
        Toast("你刚走到紧急会议按钮旁——4 号突然从背后扑向 3 号，抽出了刀！", 2.6f);
        TrialStatus("4 号正从背后袭击 3 号……");
    }

    /// <summary>3 号倒地落地：复仇侠被动激活（附近有人死亡），4 号开始向东逃跑。</summary>
    private void OnAvengerVictimDown()
    {
        avengerPhase = 3;
        avengerTimer = 0f;
        trialTimer = AvengerKnifeTime;
        trialTimerOn = true;
        TrialSetStep(1);
        ui.SetNotice(Loc.F("复仇刀：倒计时 {0} 秒\n追上 4 号，靠近 2 米内按 V 出刀（或不出刀）", AvengerKnifeTime.ToString("F0") + ".0"));
        Toast("3 号倒下了！复仇刀激活——快追上 4 号按 V 出刀！", 4.0f);
        TrialStatus(Loc.F("复仇刀倒计时：{0} 秒 · 追上 4 号并按 V 出刀", AvengerKnifeTime.ToString("F0") + ".0"));
        // 4 号逃跑路线：从 3 号身后沿段 A 北侧向东跑到入口方向
        avengerFleePath = new[]
        {
            new Vector3(-5.6f, 0f, -9.2f),
            new Vector3(-0.8f, 0f, -8.6f),
            new Vector3(5.0f, 0f, -8.6f),
            new Vector3(10.2f, 0f, -8.8f)
        };
        avengerFleeIndex = 0;
        if (npc4 != null) npc4.suppressLookAt = true;
    }

    private void UpdateAvengerFlee()
    {
        if (npc4 == null || avengerFleePath == null || avengerFleeIndex >= avengerFleePath.Length) return;
        Vector3 tgt = avengerFleePath[avengerFleeIndex];
        Vector3 pos = npc4.transform.position;
        Vector3 to = tgt - pos;
        to.y = 0f;
        float step = AvengerFleeSpeed * Time.deltaTime;
        if (to.magnitude <= Mathf.Max(0.35f, step))
        {
            npc4.transform.position = tgt;
            avengerFleeIndex++;
            return;
        }
        Vector3 dir = to.normalized;
        npc4.transform.position = pos + dir * step;
        npc4.transform.rotation = Quaternion.Slerp(npc4.transform.rotation, Quaternion.LookRotation(dir, Vector3.up), 1f - Mathf.Exp(-14f * Time.deltaTime));
    }

    // ---------------- NPC 倒地动画（复仇侠的 3 号 / 4 号） ----------------

    /// <summary>让 NPC 播倒地动画：立刻标记死亡（不可再交互/转头），约 0.5s 绕 X 轴倒地 + 抬起贴地，落地时灰化并回调。</summary>
    private void StartNpcFall(NpcController npc, float dur, float liftY, System.Action onDone)
    {
        if (npc == null) return;
        npc.BeginDeathFall();
        npcFalls.Add(new NpcFallItem
        {
            npc = npc,
            dur = Mathf.Max(0.05f, dur),
            fromPos = npc.transform.position,
            toPos = npc.transform.position + new Vector3(0f, liftY, 0f),
            fromRot = npc.transform.rotation,
            toRot = Quaternion.Euler(-90f, npc.transform.eulerAngles.y, 0f),
            onDone = onDone
        });
    }

    private void UpdateNpcFalls()
    {
        for (int i = 0; i < npcFalls.Count; i++)
        {
            NpcFallItem f = npcFalls[i];
            if (f.done || f.npc == null) continue;
            f.t += Time.deltaTime;
            float k = Mathf.Clamp01(f.t / f.dur);
            float e = k * k;
            Transform tr = f.npc.transform;
            tr.position = Vector3.Lerp(f.fromPos, f.toPos, e);
            tr.rotation = Quaternion.Slerp(f.fromRot, f.toRot, e);
            if (k >= 1f)
            {
                f.done = true;
                tr.position = f.toPos;
                tr.rotation = f.toRot;
                f.npc.GreyOut();
                var cb = f.onDone;
                f.onDone = null;
                if (cb != null) cb();
            }
        }
    }

    // ---------------- 每帧逻辑 ----------------

    private void UpdateTrialInteractHint()
    {
        if (ui == null) return;
        if (inPipe) { ui.SetInteractHint(""); return; }
        if (IsAmbushTrial && trialDownPhase > 0)
        {
            // 遇袭 / 倒地 / 等自动开会期间都不显示交互提示（2 号就在旁边，别误显示「按 F 与 2 号对话」）
            ui.SetInteractHint("");
            return;
        }
        if (level == TutorialLevel.GoodAvenger && avengerPhase > 0)
        {
            // 行凶 / 倒地 / 追击期间固定提示（别显示「按 F 与 4 号对话」）
            ui.SetInteractHint(avengerPhase == 3 ? "按 V 出刀（追上 4 号，靠近 2 米内）" : "");
            return;
        }
        IInteractable target = detector != null ? detector.CurrentTarget : null;
        var comp = target as Component;
        if (comp != null)
        {
            var npc = comp.GetComponent<NpcController>();
            if (npc != null)
            {
                ui.SetInteractHint(npc.IsDead ? "" : Loc.F("按 F 与 {0} 对话", npc.DisplayName));
                return;
            }
            ui.SetInteractHint(target.KeyHint);
            return;
        }
        if ((level == TutorialLevel.GoodEngineer || level == TutorialLevel.KillerCommon) && pipeManhole != null && playerT != null
            && Vector3.Distance(playerT.position, pipeManhole.transform.position) <= 2.6f)
        {
            ui.SetInteractHint("井盖：长按 F 钻入");
            return;
        }
        ui.SetInteractHint("");
    }

    private void UpdateTrial()
    {
        if (trialDef == null || CurrentPhase != Phase.Playing) return;
        trialTapF = Input.GetKeyDown(KeyCode.F) || debugTapF;
        debugTapF = false;
        UpdateNpcFalls();
        UpdateTrialInteractHint();
        if (trialDone) return;

        switch (level)
        {
            case TutorialLevel.GoodStreamer:
            case TutorialLevel.GoodScreamer:
                UpdateStreamerTrial();
                break;
            case TutorialLevel.GoodBigEars:
                if (stepIndex == 0 && playerT != null && npc2 != null)
                {
                    float d = Vector3.Distance(playerT.position, npc2.transform.position);
                    if (d <= 10f)
                    {
                        TrialSetStep(1);
                        ui.ShowBottom("听到 2 号嘀咕：「等会儿开会就说是 3 号干的……」", 5f);
                        Toast("大耳侠被动触发：10 米内的说话声听清了！去拉红色「紧急会议按钮」开会。", 3.6f);
                    }
                }
                break;
            case TutorialLevel.GoodAvenger:
                UpdateAvengerTrial();
                break;
            case TutorialLevel.GoodEngineer:
            case TutorialLevel.KillerCommon:
                UpdateManholeTrial();
                break;
            case TutorialLevel.GoodRadar:
                if (trialTimerOn)
                {
                    trialTimer -= Time.deltaTime;
                    TrialStatus(Loc.F("雷达开启中：全图绿色光点已显示 · 剩余 {0} 秒（按鼠标右键收起设备）", Mathf.Max(0f, trialTimer).ToString("F1")));
                    if (trialTimer <= 0f) StopRadar(false);
                }
                break;
            case TutorialLevel.KillerInvisible:
                if (trialInvisible && trialTimerOn)
                {
                    trialTimer -= Time.deltaTime;
                    TrialStatus(Loc.F("隐身中：剩余 {0} 秒（按 V 击杀）", Mathf.Max(0f, trialTimer).ToString("F1")));
                    if (trialTimer <= 0f)
                    {
                        trialTimerOn = false; trialInvisible = false;
                        SetPlayerVisible(true);
                        TrialFail("隐身时间结束 · 现形了", "隐身时间结束，你现出了真身——没能在隐身期间完成击杀。\n\n<color=#A8B8D0>提示：按 C 隐身后 10 秒内，走到任意 NPC 身边按 V 击杀。按 R 重来。</color>");
                    }
                }
                break;
            case TutorialLevel.KillerBerserker:
                if (trialTimerOn)
                {
                    trialTimer -= Time.deltaTime;
                    TrialStatus(Loc.F("狂战倒计时：{0} 秒（击杀一名玩家后重置）", Mathf.Max(0f, trialTimer).ToString("F1")));
                    if (trialTimer <= 0f)
                    {
                        trialTimerOn = false;
                        TrialFail("倒计时结束 · 被饿死了", "倒计时结束前没有击杀任何玩家——狂战杀手被「饿死」了！\n\n（教学简化：原作死亡时会发出类似动物惨叫的声音。）\n\n<color=#A8B8D0>提示：20 秒内走到任意 NPC 身边按 V 击杀。按 R 重来。</color>");
                    }
                }
                break;
            case TutorialLevel.KillerBomber:
                UpdateBomberTrial();
                break;
            case TutorialLevel.NeutralReaper:
                if (stepIndex == 1 && trialTimerOn)
                {
                    trialTimer -= Time.deltaTime;
                    TrialStatus(Loc.F("猎杀时刻：存活 {0} 秒（按 C 翻滚，Shift 奔跑）", Mathf.Max(0f, trialTimer).ToString("F1")));
                    if (trialTimer <= 0f)
                    {
                        trialTimerOn = false;
                        TrialWin("你在猎杀时刻存活到了结束——死神获胜！");
                    }
                }
                break;
        }
    }

    // ---------------- 小工具 ----------------

    private void SetPlayerVisible(bool visible)
    {
        if (playerT == null) return;
        foreach (Transform c in playerT)
        {
            if (c.name == "RadarDevice") continue;
            if (c.gameObject.activeSelf != visible) c.gameObject.SetActive(visible);
        }
    }

    private void StartRadar()
    {
        trialTimerOn = true; trialTimer = 8f;
        TrialSetStep(1);
        if (radarDevice == null && playerT != null)
        {
            radarDevice = GameObject.CreatePrimitive(PrimitiveType.Cube);
            radarDevice.name = "RadarDevice";
            var c = radarDevice.GetComponent<Collider>(); if (c != null) Destroy(c);
            radarDevice.transform.SetParent(playerT, false);
            radarDevice.transform.localPosition = new Vector3(0.62f, 1.05f, 0.28f);
            radarDevice.transform.localScale = new Vector3(0.22f, 0.34f, 0.09f);
            var mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.95f, 0.80f, 0.25f, 1f);
            radarDevice.GetComponent<Renderer>().material = mat;
        }
        foreach (var d in radarDots) if (d != null) Destroy(d);
        radarDots.Clear();
        for (int i = 1; i <= 6; i++)
        {
            var n = npcs[i];
            if (n == null || !n.gameObject.activeInHierarchy) continue;
            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = "RadarDot";
            var c = dot.GetComponent<Collider>(); if (c != null) Destroy(c);
            dot.transform.SetParent(n.transform, false);
            dot.transform.localPosition = new Vector3(0f, 2.95f, 0f);
            dot.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f);
            var mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.25f, 1f, 0.45f, 1f);
            dot.GetComponent<Renderer>().material = mat;
            radarDots.Add(dot);
        }
        Toast("雷达已开启（8 秒）：手持设备所有人都能看到，绿色光点显示全图玩家位置。", 3.6f);
        TrialStatus("雷达开启中：全图绿色光点已显示 · 剩余 8.0 秒（按鼠标右键收起设备）");
    }

    private void StopRadar(bool byPlayer)
    {
        if (!trialTimerOn && radarDevice == null) return;
        trialTimerOn = false;
        if (radarDevice != null) { Destroy(radarDevice); radarDevice = null; }
        foreach (var d in radarDots) if (d != null) Destroy(d);
        radarDots.Clear();
        TrialWin(byPlayer
            ? "你按鼠标右键收起了设备——之后只剩左上角小地图的一小部分，看不到整张地图和所有玩家状态。"
            : "雷达持续 8 秒后自动结束——收起设备后只剩左上角小地图的一小部分，看不到整张地图和所有玩家状态。");
    }

    private void AttachInfectionSmoke(NpcController npc)
    {
        if (npc.transform.Find("InfectionSmoke") != null) return;
        var root = new GameObject("InfectionSmoke");
        root.transform.SetParent(npc.transform, false);
        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.24f, 0.88f, 0.38f, 1f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", new Color(0.05f, 0.30f, 0.10f, 1f));
        Vector3[] offs = { new Vector3(0f, 1.95f, 0f), new Vector3(-0.42f, 1.35f, 0.15f), new Vector3(0.42f, 1.1f, -0.12f) };
        Vector3[] scl = { new Vector3(0.42f, 0.34f, 0.42f), new Vector3(0.5f, 0.42f, 0.5f), new Vector3(0.55f, 0.45f, 0.55f) };
        for (int i = 0; i < offs.Length; i++)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s.name = "Smoke" + i;
            var c = s.GetComponent<Collider>(); if (c != null) Destroy(c);
            s.transform.SetParent(root.transform, false);
            s.transform.localPosition = offs[i];
            s.transform.localScale = scl[i];
            s.GetComponent<Renderer>().material = mat;
        }
    }

    private void AttachBomb(NpcController npc)
    {
        if (bombVisual == null)
        {
            bombVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bombVisual.name = "BombVisual";
            var c = bombVisual.GetComponent<Collider>(); if (c != null) Destroy(c);
            var mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.95f, 0.16f, 0.10f, 1f);
            bombVisual.GetComponent<Renderer>().material = mat;
        }
        bombVisual.transform.SetParent(npc.transform, false);
        bombVisual.transform.localPosition = new Vector3(0.38f, 1.75f, 0.1f);
        bombVisual.transform.localScale = new Vector3(0.32f, 0.24f, 0.24f);
        bombVisual.SetActive(true);
    }

    private void SpawnExplosionMark(Vector3 worldPos)
    {
        var mark = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        mark.name = "ExplosionMark";
        var c = mark.GetComponent<Collider>(); if (c != null) Destroy(c);
        mark.transform.position = new Vector3(worldPos.x, 0.03f, worldPos.z);
        mark.transform.localScale = new Vector3(1.5f, 0.02f, 1.5f);
        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.07f, 0.06f, 0.06f, 1f);
        mark.GetComponent<Renderer>().material = mat;
    }

    private void UpdateBomberTrial()
    {
        if (bombPhase == 1)
        {
            bombTimer -= Time.deltaTime;
            if (bombTimer <= 0f)
            {
                bombPhase = 2;
                bombTimer = 12f;
                Toast("炸弹倒计时开始（12 秒）！在结束前靠近 2 号，按鼠标左键把炸弹传给他！", 3.8f);
            }
            return;
        }
        if (bombPhase != 2) return;
        bombTimer -= Time.deltaTime;
        string holderName = Loc.Player(bombHolder + " 号");
        TrialStatus(Loc.F("炸弹倒计时：{0} 秒（在 {1} 身上 · 靠近另一名玩家按鼠标左键传递）", Mathf.Max(0f, bombTimer).ToString("F1"), holderName));
        if (bombTimer <= 0f)
        {
            bombPhase = 3;
            var holder = (bombHolder >= 1 && bombHolder <= 6) ? npcs[bombHolder] : null;
            if (holder != null)
            {
                Vector3 pos = holder.transform.position;
                SpawnExplosionMark(pos);
                holder.KillVisual(true);
            }
            if (bombHolder == 2)
            {
                TrialWin("倒计时结束，炸弹在 2 号身上爆炸——2 号被炸死，现场只留下爆炸痕迹（没有尸体）。");
            }
            else
            {
                TrialFail(Loc.F("炸弹在 {0} 身上爆炸", holderName), Loc.F("你没有在倒计时结束前把炸弹传给 2 号——炸弹在 {0} 身上爆炸了。\n\n<color=#A8B8D0>提示：对 1 号按 V 安放 → 倒计时出现后走到 2 号身边按鼠标左键传递。按 R 重来。</color>", holderName));
            }
        }
    }

    private void UpdateManholeTrial()
    {
        if (playerT == null) return;
        EnsureManhole();
        if (inPipe)
        {
            if (pipeIsEngineer)
            {
                pipeTimer -= Time.deltaTime;
                TrialStatus(Loc.F("管道内停留倒计时：{0} 秒（按 F 提前离开）", Mathf.Max(0f, pipeTimer).ToString("F1")));
                if (trialTapF) { ExitPipe(false); return; }
                if (pipeTimer <= 0f) { ExitPipe(true); return; }
            }
            else
            {
                TrialStatus("管道内（普通杀手无停留时间限制）· 按 F 离开");
                if (trialTapF) ExitPipe(false);
            }
            return;
        }
        if (stepIndex == 1)
        {
            float d = Vector3.Distance(playerT.position, pipeManhole.transform.position);
            if (d <= 2.4f)
            {
                if (Input.GetKey(KeyCode.F) || debugHoldF)
                {
                    holdFTimer += Time.deltaTime;
                    TrialStatus(Loc.F("长按 F 钻入井盖… {0}", Mathf.Min(1f, holdFTimer).ToString("0%")));
                    if (holdFTimer >= 1f) { holdFTimer = 0f; EnterPipe(); }
                }
                else
                {
                    holdFTimer = 0f;
                    TrialStatus(Loc.F("在井盖旁长按 F 约 1 秒钻入（当前 {0} 米）", d.ToString("F1")));
                }
            }
        }
    }

    private void EnterPipe()
    {
        inPipe = true; holdFTimer = 0f;
        pipeIsEngineer = level == TutorialLevel.GoodEngineer;
        if (pipeIsEngineer) pipeTimer = 8f;
        SetPlayerVisible(false);
        ThirdPersonPlayer.InputLocked = true;
        TrialSetStep(2);
        Toast(pipeIsEngineer ? "已钻入管道：停留倒计时 8 秒，按 F 可提前离开。" : "已钻入井盖：普通杀手没有时间限制，按 F 离开。", 3.4f);
    }

    private void ExitPipe(bool autoEjected)
    {
        inPipe = false;
        SetPlayerVisible(true);
        ThirdPersonPlayer.InputLocked = false;
        if (pipeIsEngineer)
        {
            TrialWin(autoEjected
                ? "管道停留倒计时结束，你被自动弹出——离开后技能进入冷却（演示结束）。"
                : "你提前离开了管道——无论提前离开还是超时弹出，离开后技能都会进入冷却（演示结束）。");
        }
        else
        {
            TrialWin("你按 F 离开了井盖——普通杀手钻入和钻出井盖都没有时间限制。");
        }
    }

    private void EnsureManhole()
    {
        if (pipeManhole != null) return;
        pipeManhole = new GameObject("Manhole_1");
        pipeManhole.transform.position = new Vector3(7.2f, 0.03f, -12.2f);
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "ManholeDisc";
        var col = disc.GetComponent<Collider>(); if (col != null) Destroy(col);
        disc.transform.SetParent(pipeManhole.transform, false);
        disc.transform.localPosition = Vector3.zero;
        disc.transform.localScale = new Vector3(1.3f, 0.04f, 1.3f);
        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.20f, 0.21f, 0.25f, 1f);
        disc.GetComponent<Renderer>().material = mat;

        var labelGo = new GameObject("ManholeLabel");
        labelGo.transform.SetParent(pipeManhole.transform, false);
        labelGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
        var canvasGo = new GameObject("LabelCanvas", typeof(RectTransform), typeof(Canvas));
        canvasGo.transform.SetParent(labelGo.transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        if (Camera.main != null) canvas.worldCamera = Camera.main;
        var rt = canvasGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(240f, 84f);
        rt.localPosition = Vector3.zero; rt.localRotation = Quaternion.identity;
        rt.localScale = new Vector3(0.0046f, 0.0046f, 0.0046f);
        var bgGo = new GameObject("Bg", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        var bg = bgGo.GetComponent<UnityEngine.UI.Image>();
        bg.color = new Color(0.04f, 0.07f, 0.12f, 0.84f); bg.raycastTarget = false;
        var txtGo = new GameObject("LabelText", typeof(RectTransform));
        txtGo.transform.SetParent(canvasGo.transform, false);
        var trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(6f, 4f); trt.offsetMax = new Vector2(-6f, -4f);
        var txt = txtGo.AddComponent<TMPro.TextMeshProUGUI>();
        var font = Resources.Load<TMPro.TMP_FontAsset>("NotoSansSC SDF");
        if (font == null) font = TMPro.TMP_Settings.defaultFontAsset;
        txt.font = font; txt.fontSize = 50f; txt.fontStyle = TMPro.FontStyles.Bold;
        txt.color = new Color(1f, 0.95f, 0.84f, 1f);
        txt.alignment = TMPro.TextAlignmentOptions.Center;
        txt.enableWordWrapping = false;
        txt.overflowMode = TMPro.TextOverflowModes.Overflow;
        txt.text = Loc.T("井盖");
        txt.raycastTarget = false;
        pipeManholeLabel = txt;
        labelGo.AddComponent<WorldBillboard>();
    }
}
