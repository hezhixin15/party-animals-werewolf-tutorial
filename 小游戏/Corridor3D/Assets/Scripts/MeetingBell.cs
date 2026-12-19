using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 段 C 的会议铃：靠近 2 米内按 F 拉会，由 TutorialDirector 处理。
/// 花生侠教学关里会切换成「红色紧急按钮」模式：整体变红，并在上方显示红底白字的「紧急会议按钮」招牌。
/// </summary>
[DisallowMultipleComponent]
public class MeetingBell : MonoBehaviour, IInteractable
{
    public string Label { get { return redMode ? Loc.T("紧急会议按钮") : Loc.T("会议铃"); } }
    public string KeyHint { get { return redMode ? Loc.T("按 F 拉响紧急会议按钮") : Loc.T("按 F 拉响会议铃"); } }

    private static readonly Color BellOrange = new Color(0.94f, 0.63f, 0.29f, 1f);
    private static readonly Color BellBaseRed = new Color(0.78f, 0.11f, 0.09f, 1f);
    private static readonly Color BellBodyRed = new Color(0.96f, 0.21f, 0.15f, 1f);
    private static readonly Color RingRed = new Color(1f, 0.38f, 0.26f, 1f);

    private GameObject highlightRing;
    private MeshRenderer baseRenderer, bodyRenderer, ringRenderer;
    private GameObject signRoot;
    private TMP_Text signMainText;
    private TMP_Text signSubText;
    private bool redMode;

    private void Awake()
    {
        var r = transform.Find("HighlightRing");
        highlightRing = r != null ? r.gameObject : null;
        if (highlightRing != null) highlightRing.SetActive(false);
        if (r != null) ringRenderer = r.GetComponent<MeshRenderer>();
        var b = transform.Find("Bell_Base");
        if (b != null) baseRenderer = b.GetComponent<MeshRenderer>();
        var body = transform.Find("Bell_Body");
        if (body != null) bodyRenderer = body.GetComponent<MeshRenderer>();
    }

    /// <summary>切换成红色「紧急会议按钮」模式（花生侠教学关用）；false 恢复成橙色普通会议铃。</summary>
    public void SetRedMode(bool on)
    {
        redMode = on;
        if (baseRenderer != null) baseRenderer.material.color = on ? BellBaseRed : BellOrange;
        if (bodyRenderer != null) bodyRenderer.material.color = on ? BellBodyRed : BellOrange;
        if (ringRenderer != null) ringRenderer.material.color = on ? RingRed : BellOrange;
        if (on) EnsureSign();
        if (signRoot != null) signRoot.SetActive(on);
    }

    public void SetHighlight(bool on)
    {
        if (highlightRing != null) highlightRing.SetActive(on);
    }

    public void OnInteract()
    {
        if (TutorialDirector.Instance != null) TutorialDirector.Instance.HandleInteract(this);
    }

    /// <summary>运行时创建世界空间招牌（红底 + 「紧急会议按钮」+「靠近按 F 拉响」），始终朝向相机。</summary>
    private void EnsureSign()
    {
        if (signRoot != null) return;
        signRoot = new GameObject("Bell_Sign");
        signRoot.transform.SetParent(transform, false);
        signRoot.transform.localPosition = new Vector3(0f, 2.55f, 0f);
        signRoot.transform.localRotation = Quaternion.identity;

        var canvasGo = new GameObject("SignCanvas", typeof(RectTransform), typeof(Canvas));
        canvasGo.transform.SetParent(signRoot.transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        if (Camera.main != null) canvas.worldCamera = Camera.main;
        var rt = canvasGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(680f, 210f);
        rt.localPosition = Vector3.zero;
        rt.localRotation = Quaternion.identity;
        rt.localScale = new Vector3(0.005f, 0.005f, 0.005f);

        // 红底
        var bgGo = new GameObject("Bg", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        var bg = bgGo.GetComponent<Image>();
        bg.color = new Color(0.86f, 0.13f, 0.11f, 0.98f);
        bg.raycastTarget = false;

        // 亮色描边
        var frameGo = new GameObject("Frame", typeof(RectTransform), typeof(Image));
        frameGo.transform.SetParent(canvasGo.transform, false);
        var frt = frameGo.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = new Vector2(6f, 6f); frt.offsetMax = new Vector2(-6f, -6f);
        var frame = frameGo.GetComponent<Image>();
        frame.color = new Color(1f, 0.85f, 0.55f, 0.92f);
        frame.raycastTarget = false;
        var innerGo = new GameObject("Inner", typeof(RectTransform), typeof(Image));
        innerGo.transform.SetParent(frameGo.transform, false);
        var irt = innerGo.GetComponent<RectTransform>();
        irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one; irt.offsetMin = new Vector2(4f, 4f); irt.offsetMax = new Vector2(-4f, -4f);
        var inner = innerGo.GetComponent<Image>();
        inner.color = new Color(0.86f, 0.13f, 0.11f, 1f);
        inner.raycastTarget = false;

        var font = Resources.Load<TMP_FontAsset>("NotoSansSC SDF");
        if (font == null) font = TMP_Settings.defaultFontAsset;

        // 主文案：紧急会议按钮
        var mainGo = new GameObject("SignText", typeof(RectTransform));
        mainGo.transform.SetParent(canvasGo.transform, false);
        var mrt = mainGo.GetComponent<RectTransform>();
        mrt.anchorMin = new Vector2(0f, 0.30f); mrt.anchorMax = new Vector2(1f, 1f);
        mrt.offsetMin = new Vector2(12f, 0f); mrt.offsetMax = new Vector2(-12f, -8f);
        var main = mainGo.AddComponent<TextMeshProUGUI>();
        main.font = font;
        main.fontSize = 86f;
        main.fontStyle = FontStyles.Bold;
        main.color = new Color(1f, 0.97f, 0.88f, 1f);
        main.alignment = TextAlignmentOptions.Center;
        main.enableWordWrapping = false;
        main.overflowMode = TextOverflowModes.Overflow;
        main.text = Loc.T("紧急会议按钮");
        main.enableAutoSizing = true; // 其他语言译文更长：自动缩小字号保证放得进招牌
        main.fontSizeMin = 30f;
        main.fontSizeMax = 86f;
        main.raycastTarget = false;
        signMainText = main;

        // 副文案：靠近按 F 拉响
        var subGo = new GameObject("SignSubText", typeof(RectTransform));
        subGo.transform.SetParent(canvasGo.transform, false);
        var srt = subGo.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 0.32f);
        srt.offsetMin = new Vector2(12f, 8f); srt.offsetMax = new Vector2(-12f, 0f);
        var sub = subGo.AddComponent<TextMeshProUGUI>();
        sub.font = font;
        sub.fontSize = 40f;
        sub.color = new Color(1f, 0.90f, 0.70f, 1f);
        sub.alignment = TextAlignmentOptions.Center;
        sub.enableWordWrapping = false;
        sub.overflowMode = TextOverflowModes.Overflow;
        sub.text = Loc.T("靠近按 F 拉响");
        sub.enableAutoSizing = true;
        sub.fontSizeMin = 20f;
        sub.fontSizeMax = 40f;
        sub.raycastTarget = false;
        signSubText = sub;

        signRoot.AddComponent<WorldBillboard>();
    }

    /// <summary>切换语言后刷新世界空间招牌上的「紧急会议按钮」与副文案。</summary>
    public void RefreshLanguage()
    {
        if (signMainText != null) signMainText.text = Loc.T("紧急会议按钮");
        if (signSubText != null) signSubText.text = Loc.T("靠近按 F 拉响");
    }
}

/// <summary>世界空间招牌始终水平朝向相机（只绕 Y 轴旋转，保持竖立）。</summary>
public class WorldBillboard : MonoBehaviour
{
    private void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 dir = transform.position - cam.transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
    }
}
