using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// NPC 状态机：待机（站在岗位上）/ 巡逻（沿路点来回）/ 对话 / 开会。
/// 同时持有「认知表」：外观 ID → 印象（可信 / 可疑 / 未知），会议发言和投票都由它驱动。
/// </summary>
[DisallowMultipleComponent]
public class NpcController : MonoBehaviour, IInteractable
{
    public enum NpcState { Idle, Patrol, Dialogue, Meeting }

    public int npcIndex = 1;
    public string roleName = "普通良民";
    public Transform[] waypoints;
    public int patrolFrom = 0;
    public int patrolTo = 6;
    public float moveSpeed = 2.2f;
    public float laneOffset = 0.35f;
    public int startWaypointIndex = 1;
    public int startDirection = 1;
    public NpcState state = NpcState.Idle;

    /// <summary>本关「花生侠」的调查结果：true = 有嫌疑。</summary>
    public bool IsSuspicious { get; set; }
    /// <summary>本关「变脸杀手」：2 号是否同时看到了两个「3 号」。</summary>
    public bool WitnessedTwoThrees { get; set; }
    /// <summary>本关「花生侠」：是否已经被玩家告知线索。</summary>
    public bool ToldByPeanut { get; set; }

    public AppearanceSystem Appearance { get; private set; }
    public Dictionary<string, Impression> Cognition { get; private set; }
    /// <summary>教学试炼里被击杀 / 倒下的标记。</summary>
    public bool IsDead { get; private set; }

    /// <summary>为 true 时待机不再转头看玩家（逃走的 4 号要始终面朝逃跑方向）。</summary>
    public bool suppressLookAt;

    public string DisplayName { get { return Loc.F("{0} 号", npcIndex); } }
    public string Label { get { return Loc.F("{0}（{1}）", DisplayName, Loc.T(roleName)); } }
    public string KeyHint { get { return Loc.F("按 F 与 {0} 对话", DisplayName); } }

    private int currentIndex;
    private int direction = 1;
    private GameObject highlightRing;
    private Transform playerT;
    private GameObject nameTagRoot;
    private TMP_Text nameTagText;

    private void Awake()
    {
        Appearance = GetComponent<AppearanceSystem>();
        var ring = transform.Find("HighlightRing");
        highlightRing = ring != null ? ring.gameObject : null;
        if (highlightRing != null) highlightRing.SetActive(false);
        currentIndex = Mathf.Clamp(startWaypointIndex, patrolFrom, patrolTo);
        direction = startDirection >= 0 ? 1 : -1;
        ResetCognition();
        BuildNameTag();
    }

    /// <summary>在头顶生成「N 号」世界空间标签（始终水平朝向相机），每关都显示。</summary>
    private void BuildNameTag()
    {
        if (nameTagRoot != null) return;
        nameTagRoot = new GameObject("NameTag");
        nameTagRoot.transform.SetParent(transform, false);
        nameTagRoot.transform.localPosition = new Vector3(0f, 2.52f, 0f);
        nameTagRoot.transform.localRotation = Quaternion.identity;

        var canvasGo = new GameObject("NameTagCanvas", typeof(RectTransform), typeof(Canvas));
        canvasGo.transform.SetParent(nameTagRoot.transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        if (Camera.main != null) canvas.worldCamera = Camera.main;
        var rt = canvasGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(200f, 96f);
        rt.localPosition = Vector3.zero;
        rt.localRotation = Quaternion.identity;
        rt.localScale = new Vector3(0.0046f, 0.0046f, 0.0046f); // 世界尺寸约 0.92m × 0.44m

        // 深色底板
        var bgGo = new GameObject("Bg", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        var bg = bgGo.GetComponent<UnityEngine.UI.Image>();
        bg.color = new Color(0.04f, 0.07f, 0.12f, 0.84f);
        bg.raycastTarget = false;

        // 底部配色条：用该 NPC 外观的耳色，和角色本身颜色对应
        var ap = RoleDatabase.GetAppearance("App_" + npcIndex);
        var barGo = new GameObject("Accent", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        barGo.transform.SetParent(canvasGo.transform, false);
        var brt = barGo.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 0f); brt.pivot = new Vector2(0.5f, 0f);
        brt.anchoredPosition = Vector2.zero; brt.sizeDelta = new Vector2(0f, 9f);
        var bar = barGo.GetComponent<UnityEngine.UI.Image>();
        bar.color = Color.Lerp(ap.earColor, Color.white, 0.15f);
        bar.raycastTarget = false;

        // 文本：N 号
        var txtGo = new GameObject("NameTagText", typeof(RectTransform));
        txtGo.transform.SetParent(canvasGo.transform, false);
        var trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(6f, 12f); trt.offsetMax = new Vector2(-6f, -4f);
        var txt = txtGo.AddComponent<TextMeshProUGUI>();
        var font = Resources.Load<TMP_FontAsset>("NotoSansSC SDF");
        if (font == null) font = TMP_Settings.defaultFontAsset;
        txt.font = font;
        txt.fontSize = 64f;
        txt.fontStyle = FontStyles.Bold;
        txt.color = new Color(1f, 0.95f, 0.84f, 1f);
        txt.alignment = TextAlignmentOptions.Center;
        txt.enableWordWrapping = false;
        txt.enableAutoSizing = true;
        txt.fontSizeMax = 64f;
        txt.fontSizeMin = 28f;
        txt.overflowMode = TextOverflowModes.Ellipsis;
        txt.text = Loc.F("{0} 号", npcIndex);
        txt.raycastTarget = false;
        nameTagText = txt;

        nameTagRoot.AddComponent<WorldBillboard>();
    }

    /// <summary>重置认知表：每个 NPC 默认信任自己，其他外观默认「未知」。</summary>
    public void ResetCognition()
    {
        if (Cognition == null) Cognition = new Dictionary<string, Impression>();
        Cognition.Clear();
        Cognition["App_" + npcIndex] = Impression.Trusted;
        IsDead = false;
        suppressLookAt = false;
        WitnessedTwoThrees = false;
        ToldByPeanut = false;
    }

    public Impression GetImpression(string appearanceId)
    {
        Impression imp;
        return Cognition.TryGetValue(appearanceId, out imp) ? imp : Impression.Unknown;
    }

    public void SetImpression(string appearanceId, Impression impression)
    {
        Cognition[appearanceId] = impression;
    }

    public void StartPatrol(int fromIndex, int toIndex, int startIndex, int dir)
    {
        if (waypoints == null || waypoints.Length == 0) return;
        patrolFrom = Mathf.Clamp(fromIndex, 0, waypoints.Length - 1);
        patrolTo = Mathf.Clamp(toIndex, patrolFrom, waypoints.Length - 1);
        currentIndex = Mathf.Clamp(startIndex, patrolFrom, patrolTo);
        direction = dir >= 0 ? 1 : -1;
        state = NpcState.Patrol;
    }

    public void StopMoving()
    {
        state = NpcState.Idle;
    }

    public void FaceTowards(Vector3 worldPoint)
    {
        Vector3 to = worldPoint - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
    }

    private void Update()
    {
        if (IsDead) return;
        if (state == NpcState.Patrol) Patrol();
        else if (state == NpcState.Idle && !suppressLookAt) LookAtNearbyPlayer();
    }

    /// <summary>
    /// 开始倒地动画（用于要播放逐帧倒下过程的关卡）：立即标记死亡、停步、取消高亮、隐藏号码牌；
    /// 位置/朝向由调用方逐帧插值，落地后调 <see cref="GreyOut"/> 变灰（与 KillVisual 的最终姿态一致）。
    /// </summary>
    public void BeginDeathFall()
    {
        IsDead = true;
        StopMoving();
        SetHighlight(false);
        var tag = transform.Find("NameTag");
        if (tag != null) tag.gameObject.SetActive(false);
    }

    /// <summary>倒地后全身变灰。</summary>
    public void GreyOut()
    {
        Color grey = new Color(0.42f, 0.43f, 0.46f, 1f);
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            var m = r.material;
            if (m != null && m.HasProperty("_Color")) m.color = grey;
        }
    }

    /// <summary>击杀表现：放倒 90° + 换灰色 + 隐藏号码牌；hideBody = true 时直接隐藏（无尸体，如炸弹）。</summary>
    public void KillVisual(bool hideBody = false)
    {
        IsDead = true;
        StopMoving();
        SetHighlight(false);
        var tag = transform.Find("NameTag");
        if (tag != null) tag.gameObject.SetActive(false);
        if (hideBody)
        {
            gameObject.SetActive(false);
            return;
        }
        float yaw = transform.eulerAngles.y;
        transform.rotation = Quaternion.Euler(-90f, yaw, 0f);
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (r == null) continue;
            r.material.color = new Color(0.42f, 0.43f, 0.46f, 1f);
        }
    }

    private void LookAtNearbyPlayer()
    {
        if (playerT == null)
        {
            var p = GameObject.Find("Player");
            if (p == null) return;
            playerT = p.transform;
        }
        Vector3 to = playerT.position - transform.position;
        to.y = 0f;
        float sq = to.sqrMagnitude;
        if (sq > 16f || sq < 0.01f) return; // 4 米内才转头看玩家
        Quaternion face = Quaternion.LookRotation(to.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-4f * Time.deltaTime));
    }

    private void Patrol()
    {
        if (waypoints == null || waypoints.Length < 2) return;
        Vector3 target = waypoints[currentIndex].position;
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;
        // 用「到路点本身」的距离判定到点，避免侧向偏移造成绕点打转、永远到不了点。
        if (toTarget.magnitude < 0.55f)
        {
            Advance();
            return;
        }

        // 车道偏移：侧向按「上一路点 → 当前路点」的线段方向计算，保证一路直行。
        int prevIndex = Mathf.Clamp(currentIndex - direction, patrolFrom, patrolTo);
        Vector3 anchor = prevIndex == currentIndex ? transform.position : waypoints[prevIndex].position;
        Vector3 segDir = target - anchor;
        segDir.y = 0f;
        if (segDir.sqrMagnitude < 0.0001f) segDir = toTarget;
        segDir.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, segDir).normalized;
        Vector3 desired = target + side * laneOffset;

        Vector3 move = desired - transform.position;
        move.y = 0f;
        if (move.sqrMagnitude < 0.0001f) return;
        float step = Mathf.Min(moveSpeed * Time.deltaTime, move.magnitude);
        transform.position += move.normalized * step;
        Quaternion face = Quaternion.LookRotation(move.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-8f * Time.deltaTime));
    }

    private void Advance()
    {
        int next = currentIndex + direction;
        if (next > patrolTo) { direction = -1; next = currentIndex - 1; }
        else if (next < patrolFrom) { direction = 1; next = currentIndex + 1; }
        currentIndex = Mathf.Clamp(next, patrolFrom, patrolTo);
    }

    public void SetHighlight(bool on)
    {
        if (highlightRing != null) highlightRing.SetActive(on);
    }

    public void OnInteract()
    {
        if (TutorialDirector.Instance != null) TutorialDirector.Instance.OnNpcInteract(this);
    }

    /// <summary>切换语言后刷新头顶「N 号」标签。</summary>
    public void RefreshLanguage()
    {
        if (nameTagText != null) nameTagText.text = Loc.F("{0} 号", npcIndex);
    }
}
