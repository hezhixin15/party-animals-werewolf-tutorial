using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>模态面板按钮描述。</summary>
public class ModalButton
{
    public string label;
    public Action onClick;
    public bool accent;
    public bool muted; // 次要按钮：更深底色，用于「跳过此题」这类不计分操作
    public bool disabled; // 不可点击（如阵亡玩家的投票按钮）：灰色、鼠标点不动
}

/// <summary>模态面板描述（讲解卡 / 对话 / 教学卡 / 会议 / 结算 / 小测共用）。</summary>
public class ModalOptions
{
    public string title = "";
    public string body = "";
    public float width = 1180f;
    public float height = 760f;
    public float titleFontSize = 44f;
    public float bodyFontSize = 30f;
    public float bodyLineSpacing = 10f;
    public TextAlignmentOptions bodyAlign = TextAlignmentOptions.TopLeft;
    public ModalButton[] buttons;
    public bool verticalChoices = false; // 长文案选项：纵向整行排列
    public int buttonsPerRow = 4;
    public bool showLanguageButton = false; // 暂停菜单：右上角显示地球图标 +「语言管理」
    public Action onLanguageClick;
}

/// <summary>角色选择界面里的一张角色卡。</summary>
public class RoleCardInfo
{
    public string name;
    public string faction;
    public string skillType;
    public string badge;
    public bool unlocked;
    public Color factionColor;
}

/// <summary>
/// 运行时生成的 HUD 与模态面板（uGUI + TextMeshPro，字体为 Resources/NotoSansSC SDF）。
/// 所有界面元素都在这里建，不依赖场景里手摆的 UI，方便复现。
/// </summary>
public class WolfUI : MonoBehaviour
{
    public static WolfUI Instance { get; private set; }

    private static readonly Color ColPanel = new Color(0.06f, 0.10f, 0.17f, 0.90f);
    private static readonly Color ColDim = new Color(0.02f, 0.04f, 0.08f, 0.76f);
    private static readonly Color ColCream = new Color(1f, 0.95f, 0.84f, 1f);
    private static readonly Color ColAccent = new Color(0.94f, 0.63f, 0.29f, 1f);
    private static readonly Color ColMuted = new Color(0.66f, 0.74f, 0.86f, 1f);
    private static readonly Color ColGood = new Color(0.50f, 0.86f, 0.62f, 1f);
    private static readonly Color ColBad = new Color(0.95f, 0.48f, 0.46f, 1f);

    private TMP_FontAsset font;

    private GameObject taskPanel;
    private TMP_Text taskStepText;
    private TMP_Text taskText;
    private TMP_Text appearanceText;
    private GameObject roleBadge;
    private TMP_Text roleCaptionText;
    private TMP_Text roleText;
    private TMP_Text roleSkillText;
    private Image roleAccentBar;
    private bool hasRole;
    private bool hudVisibleFlag = true;
    private bool taskHintsVisibleFlag = true;
    private GameObject controlsBar;
    private TMP_Text controlsText;

    private GameObject interactBox;
    private TMP_Text interactText;
    private GameObject promptBox;
    private TMP_Text promptText;
    private GameObject bottomBox;
    private TMP_Text bottomText;
    private GameObject noticeBox;
    private TMP_Text noticeText;
    private string noticeContent = ""; // 供显示的已翻译文本
    private string noticeSource = "";  // 原文（切换语言时重新翻译）
    private static Sprite globeSprite;

    private GameObject modalRoot;
    private GameObject currentCard;

    private Coroutine promptCo;
    private Coroutine bottomCo;

    public bool IsModalOpen { get { return modalRoot != null && modalRoot.activeSelf; } }

    private void Awake()
    {
        Instance = this;
        font = Resources.Load<TMP_FontAsset>("NotoSansSC SDF");
        if (font == null) font = TMP_Settings.defaultFontAsset;
        BuildHud();
        BuildModalRoot();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------------------------------------------------------------- 构建

    private RectTransform NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static void Stretch(RectTransform rt, float left, float right, float top, float bottom)
    {
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private Image AddImage(RectTransform rt, Color color, bool raycast)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    private TextMeshProUGUI NewText(string name, Transform parent, string text, float fontSize, Color color,
        TextAlignmentOptions align, bool wrap)
    {
        var rt = NewRect(name, parent, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = align;
        t.text = Loc.T(text);
        t.raycastTarget = false;
        t.richText = true;
        t.enableWordWrapping = wrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.lineSpacing = 6f;
        return t;
    }

    private void BuildHud()
    {
        var canvasRt = (RectTransform)transform;

        // 顶部任务面板
        var tp = NewRect("TaskPanel", canvasRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(1000f, 190f));
        AddImage(tp, ColPanel, false);
        taskPanel = tp.gameObject;
        var strip = NewRect("AccentStrip", tp, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 5f));
        AddImage(strip, new Color(ColAccent.r, ColAccent.g, ColAccent.b, 0.95f), false);

        taskStepText = NewText("TaskStep", tp, "任务", 24f, ColAccent, TextAlignmentOptions.MidlineLeft, false);
        Stretch(taskStepText.rectTransform, 30f, 30f, 14f, 190f - 48f);
        EnableShrink(taskStepText, 24f, 14f, false);

        taskText = NewText("TaskText", tp, "", 31f, ColCream, TextAlignmentOptions.TopLeft, true);
        Stretch(taskText.rectTransform, 30f, 30f, 50f, 46f);
        EnableShrink(taskText, 31f, 18f, true);

        appearanceText = NewText("AppearanceText", tp, "当前外观：自己", 23f, ColMuted, TextAlignmentOptions.MidlineLeft, false);
        Stretch(appearanceText.rectTransform, 30f, 30f, 190f - 42f, 10f);
        EnableShrink(appearanceText, 23f, 13f, false);

        // 左上角角色卡：一直显示自己当前是什么角色
        var rb = NewRect("RoleBadge", canvasRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -22f), new Vector2(430f, 118f));
        AddImage(rb, ColPanel, false);
        roleBadge = rb.gameObject;
        var bar = NewRect("AccentBar", rb, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(7f, 0f));
        roleAccentBar = AddImage(bar, ColAccent, false);
        var cap = NewText("RoleCaption", rb, "你的角色", 20f, ColMuted, TextAlignmentOptions.MidlineLeft, false);
        roleCaptionText = cap;
        Stretch(cap.rectTransform, 24f, 14f, 10f, 98f - 28f);
        EnableShrink(cap, 20f, 12f, false);
        roleText = NewText("RoleText", rb, "未选择", 31f, ColCream, TextAlignmentOptions.MidlineLeft, false);
        roleText.fontStyle = FontStyles.Bold;
        Stretch(roleText.rectTransform, 24f, 12f, 38f, 118f - 80f);
        EnableShrink(roleText, 31f, 15f, false);
        roleSkillText = NewText("RoleSkill", rb, "", 20f, ColMuted, TextAlignmentOptions.MidlineLeft, false);
        Stretch(roleSkillText.rectTransform, 24f, 12f, 82f, 8f);
        EnableShrink(roleSkillText, 20f, 11f, false);
        hasRole = false;
        roleBadge.SetActive(false);

        // 左下操作条
        var cb = NewRect("ControlsBar", canvasRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 14f), new Vector2(1880f, 42f));
        AddImage(cb, new Color(0.02f, 0.03f, 0.06f, 0.52f), false);
        controlsBar = cb.gameObject;
        var ct = NewText("ControlsText", cb,
            "WASD 移动 · 鼠标滑动 转动视角 · Shift 冲刺 · Space 跳 · C 复制/变身 · V 调查 · F 互动 · ESC 暂停 · R 重开 · H 隐藏提示",
            21f, new Color(0.82f, 0.88f, 0.95f, 0.95f), TextAlignmentOptions.MidlineLeft, false);
        Stretch(ct.rectTransform, 16f, 12f, 4f, 4f);
        EnableShrink(ct, 21f, 12f, false);
        controlsText = ct;

        // 靠近交互提示
        var ib = NewRect("InteractBox", canvasRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 68f), new Vector2(980f, 48f));
        AddImage(ib, new Color(0.05f, 0.08f, 0.14f, 0.82f), false);
        interactBox = ib.gameObject;
        interactText = NewText("InteractText", ib, "", 27f, ColAccent, TextAlignmentOptions.Center, false);
        Stretch(interactText.rectTransform, 14f, 14f, 2f, 2f);
        EnableShrink(interactText, 27f, 15f, false);
        interactBox.SetActive(false);

        // 中央下方临时提示
        var pb = NewRect("PromptBox", canvasRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 126f), new Vector2(1340f, 56f));
        AddImage(pb, new Color(0.02f, 0.04f, 0.08f, 0.82f), false);
        promptBox = pb.gameObject;
        promptText = NewText("PromptText", pb, "", 28f, ColCream, TextAlignmentOptions.Center, true);
        Stretch(promptText.rectTransform, 16f, 16f, 2f, 2f);
        EnableShrink(promptText, 28f, 14f, true);
        promptBox.SetActive(false);

        // 屏幕下方（调查结果）
        var bb = NewRect("BottomBox", canvasRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 194f), new Vector2(980f, 54f));
        AddImage(bb, new Color(0.12f, 0.11f, 0.05f, 0.88f), false);
        bottomBox = bb.gameObject;
        bottomText = NewText("BottomText", bb, "", 29f, new Color(1f, 0.86f, 0.42f, 1f), TextAlignmentOptions.Center, true);
        Stretch(bottomText.rectTransform, 16f, 16f, 2f, 2f);
        EnableShrink(bottomText, 29f, 14f, true);
        bottomBox.SetActive(false);

        // 屏幕右下角提示（主播侠阵亡提示 / 复仇刀 / 医疗面板等）
        var nb = NewRect("NoticeBox", canvasRt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-22f, 74f), new Vector2(470f, 108f));
        AddImage(nb, new Color(0.10f, 0.05f, 0.05f, 0.88f), false);
        noticeBox = nb.gameObject;
        noticeText = NewText("NoticeText", nb, "", 23f, new Color(1f, 0.90f, 0.72f, 1f), TextAlignmentOptions.MidlineLeft, true);
        Stretch(noticeText.rectTransform, 16f, 14f, 6f, 6f);
        EnableShrink(noticeText, 23f, 12f, true);
        noticeBox.SetActive(false);
    }

    private void BuildModalRoot()
    {
        var canvasRt = (RectTransform)transform;
        var root = NewRect("ModalRoot", canvasRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(root, 0f, 0f, 0f, 0f);
        AddImage(root, ColDim, true);
        modalRoot = root.gameObject;
        modalRoot.SetActive(false);
    }

    // ---------------------------------------------------------------- HUD 接口

    public void SetTask(string step, string task)
    {
        if (taskStepText != null) taskStepText.text = Loc.T(step);
        if (taskText != null) taskText.text = Loc.T(task);
    }

    public void SetAppearance(string text)
    {
        if (appearanceText != null) appearanceText.text = Loc.T(text);
    }

    /// <summary>左下角操作条：不同关卡（变脸杀手 / 花生侠 / 22 个角色试炼）显示各自用得到的按键。</summary>
    public void SetControlsText(string text)
    {
        if (controlsText != null) controlsText.text = Loc.T(text);
    }

    /// <summary>左上角角色卡：角色名 + 阵营 + 技能提示；roleName 为空则隐藏。</summary>
    public void SetRoleCard(string roleName, string faction, string skillLine, Color accent)
    {
        hasRole = !string.IsNullOrEmpty(roleName);
        if (roleBadge != null) roleBadge.SetActive(hasRole && hudVisibleFlag);
        if (!hasRole) return;
        if (roleAccentBar != null) roleAccentBar.color = accent;
        if (roleText != null) roleText.text = Loc.T(roleName) + " · " + Loc.T(faction);
        if (roleSkillText != null) roleSkillText.text = Loc.T(skillLine);
    }

    public void SetInteractHint(string text)
    {
        if (interactBox == null) return;
        bool show = !string.IsNullOrEmpty(text);
        if (interactBox.activeSelf != show) interactBox.SetActive(show);
        string shown = Loc.T(text);
        if (show && interactText.text != shown) interactText.text = shown;
    }

    /// <summary>整体 HUD 开关（打开模态面板时关闭；角色卡在非模态时始终显示）。</summary>
    public void SetHudVisible(bool visible)
    {
        hudVisibleFlag = visible;
        if (taskPanel != null) taskPanel.SetActive(visible && taskHintsVisibleFlag);
        if (controlsBar != null) controlsBar.SetActive(visible && taskHintsVisibleFlag);
        if (roleBadge != null) roleBadge.SetActive(visible && hasRole);
        if (noticeBox != null) noticeBox.SetActive(visible && !string.IsNullOrEmpty(noticeContent));
    }

    /// <summary>屏幕右下角提示（传空字符串隐藏）。</summary>
    public void SetNotice(string text)
    {
        noticeSource = text ?? "";
        noticeContent = Loc.T(noticeSource);
        if (noticeBox == null) return;
        bool show = hudVisibleFlag && !string.IsNullOrEmpty(noticeContent);
        if (noticeBox.activeSelf != show) noticeBox.SetActive(show);
        if (show && noticeText.text != noticeContent) noticeText.text = noticeContent;
    }

    /// <summary>只开关任务提示（H 键），不影响左上角角色卡。</summary>
    public void SetTaskHintsVisible(bool visible)
    {
        taskHintsVisibleFlag = visible;
        if (!hudVisibleFlag) return;
        if (taskPanel != null) taskPanel.SetActive(visible);
        if (controlsBar != null) controlsBar.SetActive(visible);
    }

    /// <summary>临时提示（2.8 秒后自动消失）。</summary>
    public void ShowPrompt(string text, float seconds = 2.8f)
    {
        if (promptBox == null) return;
        promptBox.SetActive(true);
        promptText.text = Loc.T(text);
        if (promptCo != null) StopCoroutine(promptCo);
        promptCo = StartCoroutine(HideAfter(promptBox, seconds));
    }

    /// <summary>屏幕下方的结果提示（花生侠调查结果，3.6 秒后自动消失）。</summary>
    public void ShowBottom(string text, float seconds = 3.6f)
    {
        if (bottomBox == null) return;
        bottomBox.SetActive(true);
        bottomText.text = Loc.T(text);
        if (bottomCo != null) StopCoroutine(bottomCo);
        bottomCo = StartCoroutine(HideAfter(bottomBox, seconds));
    }

    private IEnumerator HideAfter(GameObject go, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (go != null) go.SetActive(false);
    }

    // ---------------------------------------------------------------- 模态面板

    private Button CreateButton(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
        string label, Action onClick, bool accent, float fontSize, TextAlignmentOptions align, bool muted = false,
        bool disabled = false)
    {
        var rt = NewRect("Button", parent, anchor, anchor, pivot, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = Color.white;
        img.raycastTarget = true;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        Color baseCol = accent ? ColAccent : (muted ? new Color(0.11f, 0.15f, 0.23f, 1f) : new Color(0.17f, 0.25f, 0.38f, 1f));
        Color textCol = accent ? new Color(0.06f, 0.09f, 0.14f, 1f) : (muted ? new Color(0.82f, 0.88f, 0.95f, 1f) : ColCream);
        var cb = btn.colors;
        cb.normalColor = baseCol;
        cb.highlightedColor = Color.Lerp(baseCol, Color.white, 0.25f);
        cb.pressedColor = Color.Lerp(baseCol, Color.black, 0.18f);
        cb.selectedColor = baseCol;
        cb.disabledColor = new Color(0.30f, 0.34f, 0.40f, 0.7f);
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        btn.colors = cb;

        var txt = NewText("Label", rt, label, fontSize, textCol, align, true);
        Stretch(txt.rectTransform, 24f, 24f, 4f, 4f);
        EnableShrink(txt, fontSize, Mathf.Min(fontSize, 14f), true);
        txt.fontStyle = FontStyles.Bold;
        if (disabled)
        {
            // 不可点击：灰底灰字，Button.interactable=false（鼠标/代码都点不动）
            cb.disabledColor = new Color(0.19f, 0.22f, 0.27f, 1f);
            btn.colors = cb;
            btn.interactable = false;
            txt.color = new Color(0.55f, 0.60f, 0.67f, 1f);
            return btn;
        }
        Action handler = onClick;
        btn.onClick.AddListener(() => { if (handler != null) handler(); });
        return btn;
    }

    /// <summary>显示模态面板（会替换掉上一个）。</summary>
    public void ShowModal(ModalOptions opt)
    {
        if (modalRoot == null) BuildModalRoot();
        modalRoot.SetActive(true);
        if (currentCard != null) Destroy(currentCard);

        float w = opt.width, h = opt.height;
        var card = NewRect("Card", modalRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
        AddImage(card, new Color(0.065f, 0.105f, 0.175f, 0.985f), true);
        currentCard = card.gameObject;

        var strip = NewRect("AccentStrip", card, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 6f));
        AddImage(strip, ColAccent, false);

        // 标题
        var title = NewText("Title", card, opt.title, opt.titleFontSize, ColCream, TextAlignmentOptions.Center, true);
        title.fontStyle = FontStyles.Bold;
        EnableShrink(title, opt.titleFontSize, 22f, true);
        var trt = title.rectTransform;
        trt.anchorMin = new Vector2(0f, 1f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.offsetMin = new Vector2(0f, 0f);
        trt.offsetMax = new Vector2(0f, 0f);
        trt.anchoredPosition = new Vector2(0f, -30f);
        trt.sizeDelta = new Vector2(-80f, 66f);

        if (opt.showLanguageButton) AddLanguageButton(card, opt.onLanguageClick);

        float topPad = 30f + 66f + 12f; // 标题区域底部
        ModalButton[] buttons = opt.buttons ?? new ModalButton[0];
        int n = buttons.Length;
        float buttonsArea;

        if (opt.verticalChoices)
        {
            float bodyH = string.IsNullOrEmpty(opt.body) ? 0f : 128f;
            buttonsArea = n * (78f + 16f);
            if (!string.IsNullOrEmpty(opt.body))
            {
                var body = NewText("Body", card, opt.body, opt.bodyFontSize, ColCream, TextAlignmentOptions.TopLeft, true);
                body.lineSpacing = opt.bodyLineSpacing;
                EnableShrink(body, opt.bodyFontSize, 16f, true);
                var brt = body.rectTransform;
                brt.anchorMin = new Vector2(0f, 1f);
                brt.anchorMax = new Vector2(1f, 1f);
                brt.pivot = new Vector2(0.5f, 1f);
                brt.anchoredPosition = new Vector2(0f, -topPad);
                brt.sizeDelta = new Vector2(-112f, bodyH);
            }
            float startY = topPad + bodyH + 14f;
            for (int i = 0; i < n; i++)
            {
                var b = buttons[i];
                CreateButton(card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -(startY + i * 94f)), new Vector2(w - 160f, 78f),
                    b.label, b.onClick, b.accent, 26f, TextAlignmentOptions.MidlineLeft, b.muted, b.disabled);
            }
        }
        else
        {
            int perRow = Mathf.Max(1, opt.buttonsPerRow);
            int rows = n > 0 ? Mathf.CeilToInt((float)n / perRow) : 0;
            buttonsArea = rows * (64f + 14f);
            float bodyBottom = 34f + buttonsArea + 12f;

            if (!string.IsNullOrEmpty(opt.body))
            {
                var body = NewText("Body", card, opt.body, opt.bodyFontSize, ColCream, opt.bodyAlign, true);
                body.lineSpacing = opt.bodyLineSpacing;
                EnableShrink(body, opt.bodyFontSize, 16f, true);
                Stretch(body.rectTransform, 58f, 58f, topPad, bodyBottom);
                EnableShrink(body, opt.bodyFontSize, 14f, true);
            }

            float btnW = Mathf.Min(330f, (w - 100f - (perRow - 1) * 18f) / perRow);
            for (int i = 0; i < n; i++)
            {
                int row = i / perRow;
                int col = i % perRow;
                int countInRow = Mathf.Min(perRow, n - row * perRow);
                float x = (col - (countInRow - 1) * 0.5f) * (btnW + 18f);
                float y = 34f + (rows - 1 - row) * (64f + 14f);
                var b = buttons[i];
                CreateButton(card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(x, y), new Vector2(btnW, 64f),
                    b.label, b.onClick, b.accent, 28f, TextAlignmentOptions.Center, b.muted, b.disabled);
            }
        }
    }

    /// <summary>右上角地球图标按钮 + 下方「语言管理」文字（仅暂停菜单显示）。</summary>
    private void AddLanguageButton(RectTransform card, Action onClick)
    {
        var box = NewRect("LanguageButton", card, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -22f), new Vector2(62f, 62f));
        var bg = box.gameObject.AddComponent<Image>();
        bg.color = new Color(0.17f, 0.25f, 0.38f, 1f);
        bg.raycastTarget = true;
        var btn = box.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        var cb = btn.colors;
        cb.normalColor = new Color(0.17f, 0.25f, 0.38f, 1f);
        cb.highlightedColor = new Color(0.27f, 0.39f, 0.56f, 1f);
        cb.pressedColor = new Color(0.12f, 0.18f, 0.28f, 1f);
        cb.selectedColor = cb.normalColor;
        cb.disabledColor = cb.normalColor;
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        btn.colors = cb;
        Action handler = onClick;
        btn.onClick.AddListener(() => { if (handler != null) handler(); });

        var iconRt = NewRect("GlobeIcon", box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
        var img = iconRt.gameObject.AddComponent<Image>();
        img.sprite = GetGlobeSprite();
        img.color = ColCream;
        img.raycastTarget = false;
        img.preserveAspect = true;

        var capRt = NewRect("LanguageCaption", card, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-26f, -92f), new Vector2(280f, 32f));
        var cap = capRt.gameObject.AddComponent<TextMeshProUGUI>();
        cap.font = font;
        cap.fontSize = 22f;
        cap.color = ColMuted;
        cap.alignment = TextAlignmentOptions.MidlineRight;
        cap.enableWordWrapping = false;
        cap.overflowMode = TextOverflowModes.Overflow;
        cap.raycastTarget = false;
        cap.text = Loc.T("语言管理");
    }

    /// <summary>程序化绘制的地球图标（无外部美术资源）：外圆 + 两条经线椭圆 + 两条纬线椭圆 + 赤道。</summary>
    private static Sprite GetGlobeSprite()
    {
        if (globeSprite != null) return globeSprite;
        const int sz = 64;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color32[] px = new Color32[sz * sz];
        float c = (sz - 1) * 0.5f;
        float R = 26f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = x - c, dy = y - c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                bool on = Mathf.Abs(r - R) <= 2.1f;
                if (!on && r <= R + 1f)
                {
                    // 竖直经线椭圆（左右各一条）
                    float v = Mathf.Sqrt((dx * dx) / (10.5f * 10.5f) + (dy * dy) / (R * R));
                    if (Mathf.Abs(v - 1f) * 17f <= 1.6f) on = true;
                    // 水平纬线椭圆（上下各一条）
                    float h = Mathf.Sqrt((dx * dx) / (R * R) + (dy * dy) / (9.5f * 9.5f));
                    if (Mathf.Abs(h - 1f) * 17f <= 1.6f) on = true;
                    // 赤道
                    if (Mathf.Abs(dy) <= 1.1f && Mathf.Abs(dx) <= R - 2f) on = true;
                }
                px[y * sz + x] = on ? new Color(1f, 1f, 1f, 1f) : new Color(1f, 1f, 1f, 0f);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        globeSprite = Sprite.Create(tex, new Rect(0f, 0f, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        globeSprite.name = "GlobeIcon";
        return globeSprite;
    }

    /// <summary>切换语言后刷新 HUD 上的固定文字（角色卡标题、右下角提示）。</summary>
    public void RefreshLanguage()
    {
        if (roleCaptionText != null) roleCaptionText.text = Loc.T("你的角色");
        if (roleText != null)
        {
            // 角色卡正文由 TutorialDirector.ApplyRoleCard 重新设置
        }
        if (noticeBox != null)
        {
            noticeContent = Loc.T(noticeSource);
            bool show = hudVisibleFlag && !string.IsNullOrEmpty(noticeContent);
            if (noticeBox.activeSelf != show) noticeBox.SetActive(show);
            if (show) noticeText.text = noticeContent;
        }
    }

    // ---------------------------------------------------------------- 角色选择大界面

    /// <summary>界面文字自动缩小（多在长译文时触发）：给定最大/最小字号与是否换行，超出时省略号收尾。</summary>
    private static void EnableShrink(TMP_Text t, float maxSize, float minSize, bool wrap)
    {
        if (t == null) return;
        t.enableAutoSizing = true;
        t.fontSizeMax = maxSize;
        t.fontSizeMin = minSize;
        t.enableWordWrapping = wrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
    }

    /// <summary>很大的角色选择界面：标题 + 「你想选择什么进行训练？」+ 6 列角色卡网格。</summary>
    public void ShowRoleSelect(string title, string subtitle, RoleCardInfo[] cards, Action<int> onPick, ModalButton[] footerButtons)
    {
        if (modalRoot == null) BuildModalRoot();
        modalRoot.SetActive(true);
        if (currentCard != null) Destroy(currentCard);

        float w = 1800f, h = 1000f;
        var card = NewRect("Card", modalRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
        AddImage(card, new Color(0.055f, 0.09f, 0.155f, 0.99f), true);
        currentCard = card.gameObject;

        var strip = NewRect("AccentStrip", card, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 6f));
        AddImage(strip, ColAccent, false);

        var titleT = NewText("Title", card, title, 50f, ColCream, TextAlignmentOptions.Center, false);
        titleT.fontStyle = FontStyles.Bold;
        EnableShrink(titleT, 50f, 26f, false);
        var trt = titleT.rectTransform;
        trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f); trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -26f); trt.sizeDelta = new Vector2(-80f, 72f);

        var subT = NewText("Subtitle", card, subtitle, 30f, ColAccent, TextAlignmentOptions.Center, true);
        EnableShrink(subT, 30f, 17f, true);
        var srt = subT.rectTransform;
        srt.anchorMin = new Vector2(0f, 1f); srt.anchorMax = new Vector2(1f, 1f); srt.pivot = new Vector2(0.5f, 1f);
        srt.anchoredPosition = new Vector2(0f, -104f); srt.sizeDelta = new Vector2(-120f, 44f);

        // 角色卡网格：6 列，卡片 272 x 168，间距 12（译文更长，卡片比中文版高一些）
        const int cols = 6;
        const float cw = 272f, ch = 168f, gap = 12f;
        float gridW = cols * cw + (cols - 1) * gap;
        float startX = -gridW * 0.5f;
        float gridTop = 150f;
        int count = cards != null ? cards.Length : 0;

        for (int i = 0; i < count; i++)
        {
            var info = cards[i];
            int row = i / cols, col = i % cols;
            float x = startX + col * (cw + gap);
            float y = -(gridTop + row * (ch + gap));
            var cell = NewRect("RoleCard_" + i, card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(x, y), new Vector2(cw, ch));
            Color baseCol = info.unlocked ? new Color(0.13f, 0.21f, 0.33f, 1f) : new Color(0.085f, 0.11f, 0.16f, 0.95f);
            var cimg = cell.gameObject.AddComponent<Image>();
            cimg.color = Color.white;
            cimg.raycastTarget = true;
            var btn = cell.gameObject.AddComponent<Button>();
            btn.targetGraphic = cimg;
            var cb = btn.colors;
            cb.normalColor = baseCol;
            cb.highlightedColor = Color.Lerp(baseCol, Color.white, info.unlocked ? 0.16f : 0.08f);
            cb.pressedColor = Color.Lerp(baseCol, Color.black, 0.2f);
            cb.selectedColor = baseCol;
            cb.disabledColor = baseCol;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            int idx = i;
            btn.onClick.AddListener(() => { if (onPick != null) onPick(idx); });

            var top = NewRect("TopStrip", cell, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 5f));
            Color fc = info.factionColor;
            AddImage(top, info.unlocked ? fc : new Color(0.35f, 0.40f, 0.48f, 0.8f), false);

            Color nameCol = info.unlocked ? ColCream : new Color(0.58f, 0.64f, 0.73f, 1f);
            var nameT = NewText("Name", cell, info.name, 29f, nameCol, TextAlignmentOptions.MidlineLeft, false);
            nameT.fontStyle = FontStyles.Bold;
            Stretch(nameT.rectTransform, 12f, 12f, 8f, ch - 46f);
            EnableShrink(nameT, 29f, 12f, false);

            var badgeT = NewText("Badge", cell, info.badge, 19f, info.unlocked ? ColAccent : new Color(0.48f, 0.54f, 0.63f, 1f), TextAlignmentOptions.MidlineRight, false);
            Stretch(badgeT.rectTransform, cw - 102f, 10f, 46f, ch - 70f);
            EnableShrink(badgeT, 18f, 11f, false);

            var facT = NewText("Faction", cell, info.faction, 20f, info.unlocked ? Color.Lerp(fc, Color.white, 0.25f) : new Color(0.46f, 0.52f, 0.60f, 1f), TextAlignmentOptions.MidlineLeft, false);
            Stretch(facT.rectTransform, 12f, 96f, 46f, ch - 70f);
            EnableShrink(facT, 20f, 11f, false);

            var skillT = NewText("Skill", cell, info.skillType, 18f, info.unlocked ? ColMuted : new Color(0.40f, 0.45f, 0.53f, 1f), TextAlignmentOptions.TopLeft, true);
            skillT.lineSpacing = 0f;
            Stretch(skillT.rectTransform, 12f, 12f, 74f, 8f);
            EnableShrink(skillT, 18f, 11f, true);
        }

        // 底部说明
        var footNote = NewText("FooterNote", card, "点击任意角色卡，即可开始该角色的教学训练（24 个角色全部开放）", 22f, ColMuted, TextAlignmentOptions.Center, false);
        EnableShrink(footNote, 22f, 14f, false);
        var frt = footNote.rectTransform;
        frt.anchorMin = new Vector2(0f, 0f); frt.anchorMax = new Vector2(1f, 0f); frt.pivot = new Vector2(0.5f, 0f);
        frt.anchoredPosition = new Vector2(0f, 22f); frt.sizeDelta = new Vector2(-80f, 34f);

        if (footerButtons != null && footerButtons.Length > 0)
        {
            int perRow = Mathf.Min(footerButtons.Length, 3);
            float bw = 260f;
            for (int i = 0; i < footerButtons.Length; i++)
            {
                int col = i % perRow, row = i / perRow;
                int countInRow = Mathf.Min(perRow, footerButtons.Length - row * perRow);
                float x = (col - (countInRow - 1) * 0.5f) * (bw + 20f);
                float y = 78f + row * 74f;
                var b = footerButtons[i];
                CreateButton(card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, y), new Vector2(bw, 56f), b.label, b.onClick, b.accent, 26f, TextAlignmentOptions.Center);
            }
        }
    }

    public void HideModal()
    {
        if (currentCard != null)
        {
            Destroy(currentCard);
            currentCard = null;
        }
        if (modalRoot != null) modalRoot.SetActive(false);
    }
}
