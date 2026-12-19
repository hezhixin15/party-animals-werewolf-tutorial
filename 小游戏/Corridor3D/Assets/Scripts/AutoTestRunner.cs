using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 自动化回归测试（只在开发/验证时由外部创建，不属于游戏玩法）：
/// 逐个角色走「角色选择卡点击 → 讲解卡 → 任务链 → 结算 → 3 题小测 → 教学完成」，并把结果写到 Temp/autotest_report.txt。
/// </summary>
public class AutoTestRunner : MonoBehaviour
{
    private static readonly TutorialLevel[] Levels =
    {
        TutorialLevel.FaceShifter, TutorialLevel.Peanut,
        TutorialLevel.GoodCommon, TutorialLevel.GoodStreamer, TutorialLevel.GoodScreamer, TutorialLevel.GoodGuard,
        TutorialLevel.GoodSingleKnife, TutorialLevel.GoodWolfGrandma, TutorialLevel.GoodAvenger, TutorialLevel.GoodBigEars,
        TutorialLevel.GoodEngineer, TutorialLevel.GoodForensic, TutorialLevel.GoodRadar,
        TutorialLevel.KillerCommon, TutorialLevel.KillerInvisible, TutorialLevel.KillerProfessional, TutorialLevel.KillerRiddle,
        TutorialLevel.KillerBerserker, TutorialLevel.KillerSilent, TutorialLevel.KillerBomber,
        TutorialLevel.NeutralFool, TutorialLevel.NeutralReaper, TutorialLevel.NeutralCarnivore, TutorialLevel.NeutralHaka
    };

    private string reportPath;
    private StringBuilder log;
    private int passCount, failCount;
    private bool scenarioOk;
    private string scenarioNote;

    private static string tracePath;
    private static bool quitWhenDone;

    private static void Trace(string line)
    {
        try { if (!string.IsNullOrEmpty(tracePath)) File.AppendAllText(tracePath, line + "\n"); }
        catch (System.Exception) { }
    }

    /// <summary>
    /// 打包后的可执行程序可用命令行 `Corridor3D.exe -autotest &lt;报告路径&gt;` 启动做 24 关整机回归：
    /// 跑完写报告并以退出码 0（全过）/ 1（有失败）自动退出。编辑器和正常游玩不传该参数时不会触发。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootFromCommandLine()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-autoshot")
            {
                // 打包后的程序：`Corridor3D.exe -autoshot <png路径>` 启动后截整图再自动退出（验证用）
                var go = new GameObject("AutoShot");
                DontDestroyOnLoad(go);
                go.AddComponent<AutoTestRunner>().StartCoroutine(AutoShotRoutine(args[i + 1]));
                return;
            }
            if (args[i] == "-autotest")
            {
                quitWhenDone = true;
                StartRun(args[i + 1]);
                return;
            }
        }
    }

    private static IEnumerator AutoShotRoutine(string pngPath)
    {
        yield return new WaitForSeconds(2.5f);
        ScreenCapture.CaptureScreenshot(pngPath);
        yield return new WaitForSeconds(1.2f);
        Application.Quit(0);
    }

    public static void StartRun(string path)
    {
        Loc.ForceForTest(GameLanguage.ZhCN); // 回归脚本按中文文案找按钮：先关闭手动/系统语言的影响
        tracePath = path.Replace("autotest_report.txt", "autotest_trace.txt");
        try { if (File.Exists(tracePath)) File.Delete(tracePath); } catch (System.Exception) { }
        var go = new GameObject("AutoTestRunner");
        DontDestroyOnLoad(go);
        var r = go.AddComponent<AutoTestRunner>();
        r.reportPath = path;
        r.log = new StringBuilder();
        r.log.AppendLine("=== AutoTest 24 levels ===");
        r.StartCoroutine(r.RunAll());
    }

    private void WriteReport()
    {
        try { File.WriteAllText(reportPath, "PASS=" + passCount + " FAIL=" + failCount + "\n" + log.ToString()); }
        catch (System.Exception) { }
    }

    // ------------------------------------------------------------ 主流程

    private IEnumerator RunAll()
    {
        yield return null;
        for (int i = 0; i < Levels.Length; i++)
        {
            var lv = Levels[i];
            var def = TutorialCatalog.Get(lv);
            scenarioOk = false; scenarioNote = "";

            // 1) 回到角色选择大界面
            TutorialDirector.PendingLevel = TutorialLevel.Select;
            SceneManager.LoadScene(0);
            yield return null; yield return null;
            float t0 = Time.realtimeSinceStartup;
            while (TutorialDirector.Instance == null && Time.realtimeSinceStartup - t0 < 6f) yield return null;
            var d = TutorialDirector.Instance;
            if (d == null) { Fail(lv, def.title, "director null @select"); continue; }
            yield return null;
            if (d.CurrentPhase != TutorialDirector.Phase.LevelSelect) { Fail(lv, def.title, "not at level select: " + d.CurrentPhase); continue; }

            // 2) 找到该角色在 24 张卡里的序号并点击卡片
            int cardIdx = IndexOfTitle(def.title);
            Button cardBtn = FindRoleCardButton(cardIdx);
            if (cardBtn == null) { Fail(lv, def.title, "role card not found idx=" + cardIdx); continue; }
            cardBtn.onClick.Invoke();
            yield return null; yield return null;

            // 3) 等新场景进入讲解卡
            t0 = Time.realtimeSinceStartup;
            bool entered = false;
            while (Time.realtimeSinceStartup - t0 < 8f)
            {
                d = TutorialDirector.Instance;
                if (d != null && d.CurrentLevel == lv && d.CurrentPhase == TutorialDirector.Phase.IntroCard) { entered = true; break; }
                yield return null;
            }
            if (!entered) { Fail(lv, def.title, "failed to enter intro"); continue; }

            // 讲解卡：左上角角色卡应已写入角色名（HUD 此时隐藏但文本已设置）
            string roleCard = ReadRoleCardText();
            if (!roleCard.Contains(def.title)) { scenarioNote += " | 角色卡未显示角色名: [" + roleCard + "]"; scenarioOk = false; }

            d.DismissIntro();
            yield return null; yield return null;
            if (d.CurrentPhase != TutorialDirector.Phase.Playing) { Fail(lv, def.title, "dismiss intro failed phase=" + d.CurrentPhase); continue; }

            // 4) 跑该角色任务链
            Trace("=== " + lv + " (" + def.title + ") f=" + Time.frameCount + " dLive=" + (d == TutorialDirector.Instance) + " dActive=" + d.isActiveAndEnabled
                + " ts=" + Time.timeScale + " dt=" + Time.deltaTime.ToString("F4") + " player=" + (GameObject.Find("Player") != null));
            yield return RunScenario(lv, d);
            yield return null;

            // 5) 结算卡处理（单刀侠：出刀后跳过结算卡直接进入小测）
            d = TutorialDirector.Instance;
            if (d == null) { Fail(lv, def.title, "director null after scenario"); continue; }
            if (d.CurrentPhase == TutorialDirector.Phase.Quiz)
            {
                // 直接进入小测的分支：仍要求已判定命中、且小测界面正常出现
                if (!d.MeetingWin) { Fail(lv, def.title, "直接进入小测但未判定命中 " + scenarioNote); continue; }
            }
            else
            {
                if (FindButton("查看结算") != null)
                {
                    ClickButton("查看结算");
                    yield return null; yield return null;
                }
                bool won = d.CurrentPhase == TutorialDirector.Phase.ResultCard && d.MeetingWin;
                if (!won)
                {
                    Fail(lv, def.title, "not win. phase=" + d.CurrentPhase + " win=" + d.MeetingWin + " " + scenarioNote);
                    continue;
                }
                bool hasQuizBtn = FindButton("进入小测") != null;
                bool hasSkipBtn = FindButton("跳过题目") != null;
                if (!hasQuizBtn || !hasSkipBtn)
                {
                    Fail(lv, def.title, "结算卡按钮缺失 quizBtn=" + hasQuizBtn + " skipBtn=" + hasSkipBtn + " " + scenarioNote);
                    continue;
                }

                // 6) 进入小测，3 题全答对 → 教学完成
                ClickButton("进入小测");
                yield return null; yield return null;
                if (d.CurrentPhase != TutorialDirector.Phase.Quiz) { Fail(lv, def.title, "quiz not started: " + d.CurrentPhase); continue; }
            }
            bool skipPerQ = FindButton("跳过此题") != null;
            int qn = def.quiz.Length;
            for (int qi = 0; qi < qn; qi++)
            {
                d.AnswerQuiz(def.quiz[qi].correct);
                yield return null;
                if (d.CurrentPhase != TutorialDirector.Phase.Quiz) break;
                d.NextQuiz();
                yield return null; yield return null;
            }
            if (d.CurrentPhase != TutorialDirector.Phase.Finished)
            {
                Fail(lv, def.title, "quiz not finished: " + d.CurrentPhase + " correct=" + d.QuizCorrect + " skipPerQ=" + skipPerQ);
                continue;
            }
            if (d.QuizCorrect != qn) { Fail(lv, def.title, "quizCorrect=" + d.QuizCorrect + "/" + qn); continue; }
            if (!skipPerQ) { Fail(lv, def.title, "少了「跳过此题」按钮"); continue; }

            if (scenarioOk && string.IsNullOrEmpty(scenarioNote))
            {
                passCount++;
                log.AppendLine("PASS  " + lv + " (" + def.title + ")");
            }
            else
            {
                failCount++;
                log.AppendLine("FAIL  " + lv + " (" + def.title + ") " + scenarioNote);
            }
            WriteReport();
        }
        log.AppendLine("=== DONE ===");
        WriteReport();
        if (quitWhenDone)
        {
            yield return null;
            Application.Quit(failCount == 0 ? 0 : 1);
        }
    }

    private void Fail(TutorialLevel lv, string title, string why)
    {
        failCount++;
        log.AppendLine("FAIL  " + lv + " (" + title + ") " + why);
        WriteReport();
    }

    // ------------------------------------------------------------ 各角色任务链

    private IEnumerator RunScenario(TutorialLevel lv, TutorialDirector d)
    {
        var player = GameObject.Find("Player");
        var skills = player.GetComponent<PlayerSkills>();
        Trace("  start lv=" + lv + " player=" + (player != null) + " skills=" + (skills != null) + " dLive=" + (d == TutorialDirector.Instance) + " pos=" + (player != null ? player.transform.position.ToString("F2") : "-"));
        switch (lv)
        {
            case TutorialLevel.FaceShifter:
                // 新布局：3 号在折返段 (-10, 2)，先去复制 → 变身成 3 号
                yield return Teleport(-8.8f, 2f);
                skills.TryCopyOrTransform(); yield return null;
                skills.TryCopyOrTransform(); yield return null;
                yield return Teleport(-4f, 8.8f);
                skills.DoInteract(); yield return null;
                ClickButton("A.");
                yield return null; yield return null;
                yield return Teleport(0f, -10f);
                float t0 = Time.realtimeSinceStartup;
                while (d.CurrentPhase == TutorialDirector.Phase.Playing && Time.realtimeSinceStartup - t0 < 26f) yield return null;
                if (d.CurrentPhase != TutorialDirector.Phase.ExposeCard) { scenarioNote += " | 露馅未触发 phase=" + d.CurrentPhase; yield break; }
                d.DismissExpose(); yield return null;
                yield return Teleport(0f, 8.8f);
                skills.DoInteract(); yield return null;
                ClickButton("投 2 号"); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.Peanut:
                yield return Teleport(5.2f, -10f);
                skills.DoInvestigate(); yield return null;
                yield return Teleport(0f, -8.8f);
                skills.DoInteract(); yield return null;
                ClickButton("投 3 号"); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.GoodCommon:
                yield return Teleport(5.2f, -10f); skills.DoInteract(); yield return null;
                yield return Teleport(-8.8f, 2f); skills.DoInteract(); yield return null;
                yield return Teleport(-8.4f, -9.8f); skills.DoInteract(); yield return null;
                ClickButton("投 2 号"); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.GoodStreamer:
                yield return Teleport(-8.4f, -9.8f);
                skills.DoInteract();                 // 按 1 次 F：2 号冲撞 0.45s → 被扑倒 0.55s → 倒地提示 → 自动开会（无需再按 F）
                yield return new WaitForSeconds(1.55f); // 倒地完成、自动会议尚未弹出
                var nb = GameObject.Find("NoticeBox");
                if (nb == null || !nb.activeSelf) scenarioNote += " | 右下角提示未出现";
                if (d.StepIndex != 1) scenarioNote += " | 遇袭后 step=" + d.StepIndex;
                if (!ThirdPersonPlayer.InputLocked) scenarioNote += " | 阵亡后未锁定操作";
                var tppS = GameObject.Find("Player").GetComponent<ThirdPersonPlayer>();
                if (tppS == null || !tppS.movementSuspended) scenarioNote += " | 阵亡后未冻结移动";
                var pT = GameObject.Find("Player").transform;
                if (Quaternion.Angle(pT.rotation, Quaternion.Euler(0f, pT.eulerAngles.y, 0f)) < 60f) scenarioNote += " | 角色没有倒地姿态";
                // 不按任何键：等好人队友自动开会
                float tMeet = Time.realtimeSinceStartup;
                while (d.CurrentPhase == TutorialDirector.Phase.Playing && Time.realtimeSinceStartup - tMeet < 5f) yield return null;
                if (d.CurrentPhase != TutorialDirector.Phase.Meeting) scenarioNote += " | 倒地后没有自动进入会议 phase=" + d.CurrentPhase;
                else
                {
                    var voteBtn = FindButton("投 2 号");
                    if (voteBtn == null) scenarioNote += " | 会议缺少投票按钮";
                    else if (voteBtn.interactable) scenarioNote += " | 阵亡玩家仍可点击投票按钮";
                }
                yield return null;
                ClickButton("查看投票结果"); yield return null; yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.GoodScreamer:
                yield return Teleport(-2.8f, -10f);
                skills.DoInteract();                 // 对 2 号按 F：2 号扑上来 → 被击倒 → 尖叫被动强制拉会（自动，无需再按键）
                yield return new WaitForSeconds(1.55f);
                var bb = GameObject.Find("BottomBox");
                if (bb == null || !bb.activeSelf) scenarioNote += " | 下方「强制拉会」提示未出现";
                if (d.StepIndex != 1) scenarioNote += " | 遇袭后 step=" + d.StepIndex;
                if (!ThirdPersonPlayer.InputLocked) scenarioNote += " | 阵亡后未锁定操作";
                var tppC = GameObject.Find("Player").GetComponent<ThirdPersonPlayer>();
                if (tppC == null || !tppC.movementSuspended) scenarioNote += " | 阵亡后未冻结移动";
                var pC = GameObject.Find("Player").transform;
                if (Quaternion.Angle(pC.rotation, Quaternion.Euler(0f, pC.eulerAngles.y, 0f)) < 60f) scenarioNote += " | 角色没有倒地姿态";
                // 不按任何键：等尖叫被动自动拉起会议
                float tMeetC = Time.realtimeSinceStartup;
                while (d.CurrentPhase == TutorialDirector.Phase.Playing && Time.realtimeSinceStartup - tMeetC < 5f) yield return null;
                if (d.CurrentPhase != TutorialDirector.Phase.Meeting) scenarioNote += " | 倒地后没有自动进入强制会议 phase=" + d.CurrentPhase;
                else
                {
                    var voteBtnC = FindButton("投 2 号");
                    if (voteBtnC == null) scenarioNote += " | 会议缺少投票按钮";
                    else if (voteBtnC.interactable) scenarioNote += " | 阵亡玩家仍可点击投票按钮";
                }
                yield return null;
                ClickButton("查看投票结果"); yield return null; yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.GoodGuard:
                yield return Teleport(-2.8f, -10f); skills.DoInteract(); yield return null;
                yield return Teleport(-8.8f, 2f); d.TrialKeyV(); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.GoodSingleKnife:
                yield return Teleport(-2.8f, -10f); skills.DoInteract(); yield return null;
                yield return Teleport(-8.8f, 2f); d.TrialKeyV(); yield return null; yield return null;
                // 只按这一次 V：人倒下后直接进入小测（不需要再按第二次 V）
                if (d.CurrentPhase != TutorialDirector.Phase.Quiz) scenarioNote += " | 单刀后没有直接进入小测 phase=" + d.CurrentPhase;
                if (!d.MeetingWin) scenarioNote += " | 单刀后未判定命中";
                if (!GameObject.Find("Npc_3").GetComponent<NpcController>().IsDead) scenarioNote += " | 3 号没有倒下";
                scenarioOk = true;
                break;

            case TutorialLevel.GoodWolfGrandma:
                yield return Teleport(-2.8f, -10f); skills.DoInteract(); yield return null;
                yield return Teleport(-8.4f, -9.8f); skills.DoInteract(); yield return null;
                ClickButton("投 2 号"); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.GoodAvenger:
                // 走到紧急会议按钮旁即触发：4 号 0.3s 出刀 + 3 号 0.55s 倒地 → 复仇刀激活、4 号向东逃跑
                yield return Teleport(-8.4f, -10.2f);
                yield return null;
                yield return new WaitForSeconds(1.3f);
                if (d.StepIndex != 1) scenarioNote += " | 3号倒地后 step=" + d.StepIndex;
                var nb2 = GameObject.Find("NoticeBox");
                if (nb2 == null || !nb2.activeSelf) scenarioNote += " | 复仇刀提示未出现";
                var n3t = GameObject.Find("Npc_3").transform;
                if (Quaternion.Angle(n3t.rotation, Quaternion.Euler(0f, n3t.eulerAngles.y, 0f)) < 60f) scenarioNote += " | 3号没有倒地动画结果";
                // 追上 4 号（每帧贴到它身后 0.7m 模拟奔跑追击），然后按 V 出刀
                var n4go = GameObject.Find("Npc_4");
                var tppA = GameObject.Find("Player").GetComponent<ThirdPersonPlayer>();
                for (int chase = 0; chase < 8; chase++)
                {
                    Vector3 n4p = n4go.transform.position;
                    tppA.TeleportTo(new Vector3(n4p.x - 0.7f, 0.15f, n4p.z));
                    yield return null;
                }
                d.TrialKeyV();
                yield return null;
                if (!n4go.GetComponent<NpcController>().IsDead) scenarioNote += " | 对 4 号按 V 后 4 号没有倒下";
                yield return new WaitForSeconds(0.75f); // 等 4 号倒地动画落地 → 自动结算
                scenarioOk = true;
                break;

            case TutorialLevel.GoodBigEars:
                yield return Teleport(0f, -10f);
                yield return null; yield return null;
                if (d.StepIndex < 1) scenarioNote += " | 进入 10 米未触发偷听";
                yield return Teleport(-8.4f, -9.8f); skills.DoInteract(); yield return null;
                ClickButton("投 2 号"); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.GoodEngineer:
                d.TrialTab(); yield return null;
                if (d.StepIndex != 1) scenarioNote += " | Tab 后 step=" + d.StepIndex;
                yield return Teleport(7.2f, -10.7f);
                d.debugHoldF = true; yield return new WaitForSeconds(1.3f); d.debugHoldF = false;
                yield return null;
                if (d.StepIndex != 2) scenarioNote += " | 长按 F 未钻入 step=" + d.StepIndex;
                yield return new WaitForSeconds(0.3f);
                d.debugTapF = true; yield return null; yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.GoodForensic:
                yield return Teleport(-8.4f, -9.8f); skills.DoInteract(); yield return null;
                ClickButton("投 2 号"); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.GoodRadar:
                d.TrialKeyV(); yield return new WaitForSeconds(0.3f);
                d.TrialRightClick(); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.KillerCommon:
                d.TrialTab(); yield return null;
                yield return Teleport(7.2f, -10.7f);
                d.debugHoldF = true; yield return new WaitForSeconds(1.3f); d.debugHoldF = false;
                yield return null;
                if (d.StepIndex != 2) scenarioNote += " | 长按 F 未钻入 step=" + d.StepIndex;
                yield return new WaitForSeconds(0.3f);
                d.debugTapF = true; yield return null; yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.KillerInvisible:
                d.TrialKeyC(); yield return new WaitForSeconds(0.2f);
                yield return Teleport(5.2f, -10f);
                d.TrialKeyV(); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.KillerProfessional:
                yield return Teleport(-2.8f, -10f); d.TrialKeyV(); yield return null;
                yield return Teleport(-8.4f, -9.8f); skills.DoInteract(); yield return null;
                ClickButton("完成演练"); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.KillerRiddle:
                yield return Teleport(-8.4f, -9.8f); skills.DoInteract(); yield return null;
                ClickButton("复仇侠"); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.KillerBerserker:
                yield return Teleport(5.2f, -10f); d.TrialKeyV(); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.KillerSilent:
                yield return Teleport(-2.8f, -10f); d.TrialKeyC(); yield return null;
                yield return Teleport(-8.4f, -9.8f); skills.DoInteract(); yield return null;
                ClickButton("投 2 号"); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.KillerBomber:
                yield return Teleport(5.2f, -10f); d.TrialKeyV(); yield return null;
                yield return new WaitForSeconds(2.4f);
                yield return Teleport(-2.8f, -10f);
                d.TrialLeftClick(); yield return null;
                if (d.StepIndex != 2) scenarioNote += " | 传递后 step=" + d.StepIndex;
                yield return new WaitForSeconds(12.6f);
                scenarioOk = true;
                break;

            case TutorialLevel.NeutralFool:
                yield return Teleport(5.2f, -10f); skills.DoInteract(); yield return null;
                yield return Teleport(-8.4f, -9.8f); skills.DoInteract(); yield return null;
                ClickButton("开始唱票"); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.NeutralReaper:
                yield return Teleport(5.2f, -10f); d.TrialKeyV(); yield return null;
                d.TrialKeyC(); yield return new WaitForSeconds(0.3f);
                yield return new WaitForSeconds(12.8f);
                scenarioOk = true;
                break;

            case TutorialLevel.NeutralCarnivore:
                yield return Teleport(5.2f, -10f); d.TrialKeyV(); yield return new WaitForSeconds(0.3f);
                skills.DoInteract(); yield return null;
                if (d.StepIndex != 2) scenarioNote += " | 腹中对话后 step=" + d.StepIndex;
                yield return Teleport(-8.4f, -9.8f); skills.DoInteract(); yield return null;
                ClickButton("完成演练"); yield return null;
                scenarioOk = true;
                break;

            case TutorialLevel.NeutralHaka:
                yield return Teleport(5.2f, -10f); d.TrialKeyV(); yield return null;
                yield return Teleport(-2.8f, -10f); d.TrialKeyV(); yield return null;
                yield return Teleport(-8.8f, 2f); d.TrialKeyV(); yield return null;
                scenarioOk = true;
                break;

            default:
                scenarioNote += " | 未实现该角色的测试脚本";
                break;
        }
    }

    // ------------------------------------------------------------ 工具

    private IEnumerator Teleport(float x, float z)
    {
        var p = GameObject.Find("Player");
        if (p != null)
        {
            var tpp = p.GetComponent<ThirdPersonPlayer>();
            if (tpp != null) tpp.TeleportTo(new Vector3(x, 0.15f, z));
            else p.transform.position = new Vector3(x, 0.15f, z);
        }
        yield return null;
        var det = p != null ? p.GetComponent<InteractDetector>() : null;
        if (det != null) det.Refresh();
        yield return null;
        if (det != null) det.Refresh();
        yield return null;
        var dc = TutorialDirector.Instance;
        Trace("  TP(" + x.ToString("F1") + "," + z.ToString("F1") + ") f=" + Time.frameCount + " pos=" + (p != null ? p.transform.position.ToString("F2") : "null")
            + " target=" + (det != null && det.CurrentTarget != null ? det.CurrentTarget.ToString() : "null")
            + " phase=" + (dc != null ? dc.CurrentPhase.ToString() : "null") + " step=" + (dc != null ? dc.StepIndex : -1)
            + " lock=" + ThirdPersonPlayer.InputLocked + " dt=" + Time.deltaTime.ToString("F4"));
    }

    private static List<string> CardOrderNames()
    {
        var order = new List<string> { "变脸杀手", "花生侠" };
        foreach (var r in RoleDatabase.Roles)
        {
            if (r.name == "变脸杀手" || r.name == "花生侠") continue;
            order.Add(r.name);
        }
        return order;
    }

    private static int IndexOfTitle(string title)
    {
        return CardOrderNames().IndexOf(title);
    }

    private Button FindRoleCardButton(int idx)
    {
        var canvas = GameObject.Find("WolfCanvas");
        if (canvas == null) return null;
        var modal = canvas.transform.Find("ModalRoot");
        if (modal == null) return null;
        // 最新的卡片是最后一个子物体
        Transform card = null;
        for (int i = modal.childCount - 1; i >= 0; i--)
        {
            var c = modal.GetChild(i);
            if (c.name == "Card" && c.gameObject.activeInHierarchy) { card = c; break; }
        }
        if (card == null) return null;
        var cell = card.Find("RoleCard_" + idx);
        return cell != null ? cell.GetComponent<Button>() : null;
    }

    private Button FindButton(string labelContains)
    {
        var canvas = GameObject.Find("WolfCanvas");
        if (canvas == null) return null;
        var modal = canvas.transform.Find("ModalRoot");
        if (modal == null || !modal.gameObject.activeSelf) return null;
        Transform card = null;
        for (int i = modal.childCount - 1; i >= 0; i--)
        {
            var c = modal.GetChild(i);
            if (c.name == "Card" && c.gameObject.activeInHierarchy) { card = c; break; }
        }
        if (card == null) return null;
        foreach (var b in card.GetComponentsInChildren<Button>(false))
        {
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            var tmp = b.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (tmp != null && tmp.text.Contains(labelContains)) return b;
        }
        return null;
    }

    private bool ClickButton(string labelContains)
    {
        var b = FindButton(labelContains);
        if (b == null) return false;
        // 模拟真实鼠标点击的前提：模态框弹出后光标必须解锁且可见、按钮图形能接收射线。
        // 只调 onClick.Invoke() 会漏掉「弹窗出现了但光标还锁着 / 输入没冻结，鼠标根本点不到」这类 bug。
        bool cursorUsable = Cursor.lockState == CursorLockMode.None && Cursor.visible;
        var g = b.targetGraphic;
        bool hittable = g != null && g.raycastTarget && g.gameObject.activeInHierarchy;
        if (!cursorUsable || !hittable || ThirdPersonPlayer.InputLocked != true)
        {
            string why = " | 按钮「" + labelContains + "」鼠标点不到：cursorLock=" + Cursor.lockState + " cursorVisible=" + Cursor.visible
                + " raycastTarget=" + hittable + " inputLocked=" + ThirdPersonPlayer.InputLocked;
            scenarioNote += why;
            Trace("  CLICK-BLOCKED" + why + " phase=" + TutorialDirector.Instance.CurrentPhase);
            return false;
        }
        b.onClick.Invoke();
        return true;
    }

    private string ReadRoleCardText()
    {
        var canvas = GameObject.Find("WolfCanvas");
        if (canvas == null) return "";
        var rb = canvas.transform.Find("RoleBadge");
        if (rb == null) return "";
        var sb = new StringBuilder();
        foreach (var t in rb.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)) sb.Append(t.text).Append("|");
        return sb.ToString();
    }
}
