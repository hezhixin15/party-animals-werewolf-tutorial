// M0：在现有 Corridor3D.scene 上补齐狼人杀教学关的共享场景骨架。
// 可重复运行：同名物体会被更新而不是重复创建。
var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();

var wallMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Materials/Wall.mat");
var markMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Materials/Mark.mat");

System.Func<Transform, string, GameObject> child = (parent, name) =>
{
    foreach (Transform t in parent) if (t.name == name) return t.gameObject;
    return null;
};

System.Func<string, Transform, UnityEngine.Vector3, GameObject> ensureEmpty = (name, parent, pos) =>
{
    GameObject go = parent == null ? UnityEngine.GameObject.Find(name) : child(parent, name);
    if (go == null)
    {
        go = new UnityEngine.GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
    }
    go.transform.position = pos;
    return go;
};

System.Func<string, UnityEngine.PrimitiveType, UnityEngine.Vector3, UnityEngine.Vector3, UnityEngine.Material, Transform, GameObject> ensurePrimitive =
    (name, type, pos, scale, mat, parent) =>
    {
        GameObject go = parent == null ? UnityEngine.GameObject.Find(name) : child(parent, name);
        if (go == null)
        {
            go = UnityEngine.GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
        }
        go.transform.position = pos;
        go.transform.localScale = scale;
        var mr = go.GetComponent<UnityEngine.MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;
        return go;
    };

// 1. 地板：按文档要求重写三角形索引（当前索引已含 0,7,4，此处显式再写一遍）。
var floorGo = UnityEngine.GameObject.Find("Floor");
var floorMesh = floorGo == null ? null : floorGo.GetComponent<UnityEngine.MeshFilter>()?.sharedMesh;
if (floorMesh == null) return "FLOOR_MESH_NOT_FOUND";
floorMesh.triangles = new int[] { 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 7, 4, 7, 5, 4, 7, 6, 5 };
floorMesh.RecalculateNormals();
floorMesh.RecalculateBounds();
UnityEditor.EditorUtility.SetDirty(floorMesh);
var floorCol = floorGo.GetComponent<UnityEngine.MeshCollider>();
if (floorCol != null) floorCol.sharedMesh = floorMesh;

// 2. 墙高 3m -> 1.2m，Trim 从 3.05m 降到 1.25m。
int wallCount = 0, trimCount = 0;
foreach (var go in UnityEngine.Object.FindObjectsOfType<UnityEngine.GameObject>())
{
    if (go.name.StartsWith("Wall_") && go.name.EndsWith("_Trim"))
    {
        var p = go.transform.position;
        go.transform.position = new UnityEngine.Vector3(p.x, 1.25f, p.z);
        trimCount++;
    }
    else if (go.name.StartsWith("Wall_"))
    {
        var p = go.transform.position;
        var s = go.transform.localScale;
        go.transform.position = new UnityEngine.Vector3(p.x, 0.6f, p.z);
        go.transform.localScale = new UnityEngine.Vector3(s.x, 1.2f, s.z);
        wallCount++;
    }
}

// 3. 出生点：第一关的 6 个位置，后续关卡由脚本改写。
var spawns = ensureEmpty("Spawns", null, UnityEngine.Vector3.zero);
var spawnPositions = new UnityEngine.Vector3[]
{
    new UnityEngine.Vector3(-4f, 0f, -6f),
    new UnityEngine.Vector3(-10f, 0f, 6f),
    new UnityEngine.Vector3(4f, 0f, -6f),
    new UnityEngine.Vector3(-10f, 0f, 0f),
    new UnityEngine.Vector3(4f, 0f, 6f),
    new UnityEngine.Vector3(-4f, 0f, 6f)
};
for (int i = 0; i < 6; i++) ensureEmpty("Spawn_" + (i + 1), spawns.transform, spawnPositions[i]);

// 4. 路点：段 A/B/C 中线 + 两个拐角，共 7 点。
var waypoints = ensureEmpty("Waypoints", null, UnityEngine.Vector3.zero);
var wpNames = new string[] { "WP_A_Entry", "WP_A_Mid", "WP_A_Bend", "WP_B_Mid", "WP_C_Bend", "WP_C_Mid", "WP_C_Exit" };
var wpPos = new UnityEngine.Vector3[]
{
    new UnityEngine.Vector3(10f, 0f, -6f), new UnityEngine.Vector3(2f, 0f, -6f),
    new UnityEngine.Vector3(-10f, 0f, -6f), new UnityEngine.Vector3(-10f, 0f, 0f),
    new UnityEngine.Vector3(-10f, 0f, 6f), new UnityEngine.Vector3(2f, 0f, 6f),
    new UnityEngine.Vector3(10f, 0f, 6f)
};
for (int i = 0; i < wpNames.Length; i++) ensureEmpty(wpNames[i], waypoints.transform, wpPos[i]);

// 5. 会议铃：段 C 中点，黄色圆柱 + 底座（复用 Mark 材质，不新增美术资源）。
var bell = ensureEmpty("MeetingBell", null, new UnityEngine.Vector3(0f, 0f, 6f));
ensurePrimitive("Bell_Base", UnityEngine.PrimitiveType.Cube, new UnityEngine.Vector3(0f, 0.06f, 6f),
    new UnityEngine.Vector3(0.9f, 0.12f, 0.9f), markMat, bell.transform);
ensurePrimitive("Bell_Body", UnityEngine.PrimitiveType.Cylinder, new UnityEngine.Vector3(0f, 0.4f, 6f),
    new UnityEngine.Vector3(0.6f, 0.3f, 0.6f), markMat, bell.transform);

// 6. 第一关的两个隔断屏风。
ensurePrimitive("Screen_1", UnityEngine.PrimitiveType.Cube, new UnityEngine.Vector3(-6f, 1f, -7.25f),
    new UnityEngine.Vector3(0.2f, 2f, 1.5f), wallMat, null);
ensurePrimitive("Screen_2", UnityEngine.PrimitiveType.Cube, new UnityEngine.Vector3(2f, 1f, 6.75f),
    new UnityEngine.Vector3(0.2f, 2f, 1.5f), wallMat, null);

// 7. Canvas / EventSystem / HUD 分区。
var canvasGo = UnityEngine.GameObject.Find("WolfCanvas");
if (canvasGo == null) canvasGo = new UnityEngine.GameObject("WolfCanvas");
var canvas = canvasGo.GetComponent<UnityEngine.Canvas>();
if (canvas == null) canvas = canvasGo.AddComponent<UnityEngine.Canvas>();
canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceOverlay;
canvas.sortingOrder = 10;
var scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
if (scaler == null) scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
scaler.referenceResolution = new UnityEngine.Vector2(1920f, 1080f);
scaler.matchWidthOrHeight = 0.5f;
if (canvasGo.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
    canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

var eventGo = UnityEngine.GameObject.Find("EventSystem");
if (eventGo == null) eventGo = new UnityEngine.GameObject("EventSystem");
if (eventGo.GetComponent<UnityEngine.EventSystems.EventSystem>() == null)
    eventGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
if (eventGo.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>() == null)
    eventGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

System.Func<string, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2, string, int, TMPro.TextMeshProUGUI> ensureHud =
    (name, min, max, pos, size, label, fontSize) =>
    {
        GameObject go = child(canvasGo.transform, name);
        if (go == null)
        {
            go = new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform));
            go.transform.SetParent(canvasGo.transform, false);
        }
        var rt = go.GetComponent<UnityEngine.RectTransform>();
        rt.anchorMin = min; rt.anchorMax = max; rt.pivot = new UnityEngine.Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var txt = go.GetComponent<TMPro.TextMeshProUGUI>();
        if (txt == null) txt = go.AddComponent<TMPro.TextMeshProUGUI>();
        txt.font = TMPro.TMP_Settings.defaultFontAsset;
        txt.fontSize = fontSize;
        txt.alignment = TMPro.TextAlignmentOptions.Center;
        txt.color = new UnityEngine.Color(1f, 0.96f, 0.82f, 1f);
        txt.raycastTarget = false;
        txt.text = label;
        return txt;
    };

ensureHud("HUD_Top", new UnityEngine.Vector2(0.5f, 1f), new UnityEngine.Vector2(0.5f, 1f), new UnityEngine.Vector2(0f, -60f), new UnityEngine.Vector2(900f, 80f), "上方：倒计时", 32);
ensureHud("HUD_Bottom", new UnityEngine.Vector2(0.5f, 0f), new UnityEngine.Vector2(0.5f, 0f), new UnityEngine.Vector2(0f, 70f), new UnityEngine.Vector2(1000f, 80f), "下方：调查 / 线索", 30);
ensureHud("HUD_BottomRight", new UnityEngine.Vector2(1f, 0f), new UnityEngine.Vector2(1f, 0f), new UnityEngine.Vector2(-220f, 150f), new UnityEngine.Vector2(400f, 70f), "右下：死亡提示 / 复仇刀", 26);
ensureHud("HUD_BottomLeft", new UnityEngine.Vector2(0f, 0f), new UnityEngine.Vector2(0f, 0f), new UnityEngine.Vector2(200f, 150f), new UnityEngine.Vector2(360f, 70f), "左下：技能图标", 26);
ensureHud("HUD_TopLeft", new UnityEngine.Vector2(0f, 1f), new UnityEngine.Vector2(0f, 1f), new UnityEngine.Vector2(220f, -70f), new UnityEngine.Vector2(400f, 70f), "左上：小地图", 26);
ensureHud("HUD_Center", new UnityEngine.Vector2(0.5f, 0.5f), new UnityEngine.Vector2(0.5f, 0.5f), new UnityEngine.Vector2(0f, 100f), new UnityEngine.Vector2(1000f, 160f), "中央：讲解卡 / 任务 / 会议", 34);

bool saved = UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, "Assets/Scenes/Corridor3D.scene");
UnityEditor.AssetDatabase.SaveAssets();
var font = TMPro.TMP_Settings.defaultFontAsset;
return "saved=" + saved + "; floorTris=" + (floorMesh.triangles.Length / 3) + "; walls=" + wallCount + "; trims=" + trimCount +
    "; spawns=6; waypoints=" + wpNames.Length + "; bell=" + (bell != null) + "; screens=2; hudZones=6" +
    "; font=" + (font != null ? font.name : "null") + "; hasChineseGlyph=" + (font != null && font.HasCharacter('你'));
