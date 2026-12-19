using UnityEngine;

/// <summary>
/// 挂在 Player 上的输入组件：只负责读 C / F / V 三个键并维护「复制 → 变身」技能状态，
/// 教学流程（任务推进、对话、会议）全部交给 TutorialDirector。
/// </summary>
[DisallowMultipleComponent]
public class PlayerSkills : MonoBehaviour
{
    private InteractDetector detector;
    private AppearanceSystem appearance;
    private string ownAppearanceId = "App_Player";

    /// <summary>已复制的目标外观 ID（未复制为 null）。</summary>
    public string CopiedAppearanceId { get; private set; }
    public bool HasCopy { get { return !string.IsNullOrEmpty(CopiedAppearanceId); } }
    public bool IsTransformed { get; private set; }

    private void Awake()
    {
        detector = GetComponent<InteractDetector>();
        appearance = GetComponent<AppearanceSystem>();
        if (appearance != null) ownAppearanceId = appearance.ConfiguredId;
    }

    private void Update()
    {
        if (ThirdPersonPlayer.InputLocked) return;
        if (Input.GetKeyDown(KeyCode.C)) TryCopyOrTransform();
        if (Input.GetKeyDown(KeyCode.F)) DoInteract();
        if (Input.GetKeyDown(KeyCode.V)) DoInvestigate();
        // 角色试炼关额外监听：鼠标左键 / 右键 / Tab（给 炸弹/雷达/工程/普通杀手 用）
        var director = TutorialDirector.Instance;
        if (director != null && director.IsTrialLevel)
        {
            if (Input.GetMouseButtonDown(0)) director.TrialLeftClick();
            if (Input.GetMouseButtonDown(1)) director.TrialRightClick();
            if (Input.GetKeyDown(KeyCode.Tab)) director.TrialTab();
        }
    }

    public void ResetSkill()
    {
        CopiedAppearanceId = null;
        IsTransformed = false;
        if (appearance != null) appearance.SetAppearance(ownAppearanceId);
        if (TutorialDirector.Instance != null) TutorialDirector.Instance.RefreshAppearanceHud();
    }

    /// <summary>C 键：第一次 = 复制目标外观；第二次 = 变身；已变身后再按 = 恢复自己（教学便利）。</summary>
    public void TryCopyOrTransform()
    {
        var director = TutorialDirector.Instance;
        if (director == null) return;
        if (director.IsTrialLevel) { director.TrialKeyC(); return; }
        if (!director.CanUseFaceShift)
        {
            director.Toast("当前角色没有变脸技能（C 键）");
            return;
        }
        if (appearance == null) return;

        NpcController npc = CurrentNpc();
        if (!IsTransformed)
        {
            if (HasCopy)
            {
                appearance.SetAppearance(CopiedAppearanceId);
                IsTransformed = true;
                director.Toast(Loc.F("变身完成！当前外观：{0}", RoleDatabase.GetAppearanceLabel(CopiedAppearanceId)));
                director.RefreshAppearanceHud();
                director.NotifySkillEvent("transform");
                return;
            }

            if (npc == null)
            {
                director.Toast("靠近一名 NPC（2 米内）再按 C 复制它的外观");
                return;
            }
            CopiedAppearanceId = npc.Appearance != null ? npc.Appearance.AppearanceId : ("App_" + npc.npcIndex);
            director.Toast(Loc.F("已复制：{0} 的外观（再按一次 C 变身）", RoleDatabase.GetAppearanceLabel(CopiedAppearanceId)));
            director.NotifySkillEvent("copy");
            return;
        }

        appearance.SetAppearance(ownAppearanceId);
        IsTransformed = false;
        CopiedAppearanceId = null;
        director.Toast("已恢复自己的外观");
        director.RefreshAppearanceHud();
        director.NotifySkillEvent("revert");
    }

    /// <summary>F 键：与当前最近的可交互目标互动。</summary>
    public void DoInteract()
    {
        var director = TutorialDirector.Instance;
        if (director == null) return;
        if (director.IsTrialLevel && director.TrialPreInteractF()) return;
        IInteractable target = detector != null ? detector.CurrentTarget : null;
        if (target == null)
        {
            director.Toast("附近没有可互动目标（需 2 米内）");
            return;
        }
        target.OnInteract();
    }

    /// <summary>V 键：花生侠调查。</summary>
    public void DoInvestigate()
    {
        var director = TutorialDirector.Instance;
        if (director == null) return;
        if (director.IsTrialLevel) { director.TrialKeyV(); return; }
        if (!director.CanUseInvestigate)
        {
            director.Toast("本关 V 键未使用，留给其他角色");
            return;
        }
        NpcController npc = CurrentNpc();
        if (npc == null)
        {
            director.Toast("靠近一名玩家（2 米内）再按 V 调查");
            return;
        }
        director.HandleInvestigate(npc);
    }

    private NpcController CurrentNpc()
    {
        if (detector == null) return null;
        var comp = detector.CurrentTarget as Component;
        return comp != null ? comp.GetComponent<NpcController>() : null;
    }
}
