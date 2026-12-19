// M1：生成 6 个 NPC、给 Player 挂技能组件、补 HUD 文本。可重复运行。
var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();

System.Func<string, System.Type> findType = (name) =>
{
    foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
    {
        System.Type[] types = null;
        try { types = asm.GetTypes(); }
        catch (System.Reflection.ReflectionTypeLoadException e) { types = e.Types; }
        catch { continue; }
        if (types == null) continue;
        foreach (var t in types)
            if (t != null && t.Name == name) return t;
    }
    return null;
};

var npcType = findType("NpcController");
var appType = findType("AppearanceSystem");
var detectorType = findType("InteractDetector");
var skillsType = findType("PlayerSkills");
var hudType = findType("HudController");
if (npcType == null || appType == null || detectorType == null || skillsType == null || hudType == null)
    return "TYPE_NOT_FOUND npc=" + (npcType != null) + " app=" + (appType != null) + " detector=" + (detectorType != null) + " skills=" + (skillsType != null) + " hud=" + (hudType != null);

System.Action<object, string, object> setField = (o, name, value) =>
{
    var f = o.GetType().GetField(name);
    if (f == null) throw new System.Exception("FIELD_NOT_FOUND:" + name);
    f.SetValue(o, value);
};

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

System.Func<GameObject, System.Type, UnityEngine.Component> ensureComp = (go, type) =>
{
    var comp = go.GetComponent(type);
    if (comp == null) comp = go.AddComponent(type);
    return comp;
};

var bodyMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Materials/Body.mat");
var earMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Materials/Ear.mat");
var faceMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Materials/Face.mat");
var eyeMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Materials/Eye.mat");
var markMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Materials/Mark.mat");

var wpRoot = UnityEngine.GameObject.Find("Waypoints");
if (wpRoot == null) return "WAYPOINTS_NOT_FOUND";
var wps = new UnityEngine.Transform[wpRoot.transform.childCount];
for (int i = 0; i < wps.Length; i++) wps[i] = wpRoot.transform.GetChild(i);

var spawnRoot = UnityEngine.GameObject.Find("Spawns");
var defaultSpawns = new UnityEngine.Vector3[]
{
    new UnityEngine.Vector3(-4f, 0f, -6f), new UnityEngine.Vector3(-10f, 0f, 6f),
    new UnityEngine.Vector3(4f, 0f, -6f), new UnityEngine.Vector3(-10f, 0f, 0f),
    new UnityEngine.Vector3(4f, 0f, 6f), new UnityEngine.Vector3(-4f, 0f, 6f)
};
var startIndices = new int[] { 1, 4, 0, 3, 5, 6 };
var lanes = new float[] { 0.35f, -0.35f, 0.5f, -0.5f, 0.35f, -0.35f };

System.Func<Transform, string, UnityEngine.PrimitiveType, UnityEngine.Vector3, UnityEngine.Vector3, UnityEngine.Material, GameObject> part =
    (parent, name, type, pos, scale, mat) =>
    {
        var go = child(parent, name);
        if (go == null)
        {
            go = UnityEngine.GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
        }
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        var mr = go.GetComponent<UnityEngine.MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;
        var col = go.GetComponent<UnityEngine.Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
        go.SetActive(true);
        return go;
    };

var npcsRoot = ensureEmpty("NPCs", null, UnityEngine.Vector3.zero);
for (int i = 1; i <= 6; i++)
{
    var spawn = spawnRoot != null ? child(spawnRoot.transform, "Spawn_" + i) : null;
    var pos = spawn != null ? spawn.transform.position : defaultSpawns[i - 1];
    var go = child(npcsRoot.transform, "Npc_" + i);
    if (go == null)
    {
        go = new UnityEngine.GameObject("Npc_" + i);
        go.transform.SetParent(npcsRoot.transform, false);
    }
    go.transform.position = pos;

    var app = ensureComp(go, appType);
    setField(app, "appearanceId", "App_" + i);
    var npc = ensureComp(go, npcType);
    setField(npc, "npcIndex", i);
    setField(npc, "waypoints", wps);
    setField(npc, "startWaypointIndex", startIndices[i - 1]);
    setField(npc, "laneOffset", lanes[i - 1]);

    part(go.transform, "Body", UnityEngine.PrimitiveType.Sphere, new UnityEngine.Vector3(0f, 0.85f, 0f), new UnityEngine.Vector3(0.95f, 0.95f, 0.9f), bodyMat);
    part(go.transform, "Head", UnityEngine.PrimitiveType.Sphere, new UnityEngine.Vector3(0f, 1.55f, 0.02f), new UnityEngine.Vector3(0.82f, 0.82f, 0.8f), bodyMat);
    part(go.transform, "Ear_L", UnityEngine.PrimitiveType.Sphere, new UnityEngine.Vector3(-0.3f, 1.95f, -0.02f), new UnityEngine.Vector3(0.34f, 0.34f, 0.3f), earMat);
    part(go.transform, "Ear_R", UnityEngine.PrimitiveType.Sphere, new UnityEngine.Vector3(0.3f, 1.95f, -0.02f), new UnityEngine.Vector3(0.34f, 0.34f, 0.3f), earMat);
    part(go.transform, "Snout", UnityEngine.PrimitiveType.Sphere, new UnityEngine.Vector3(0f, 1.44f, 0.36f), new UnityEngine.Vector3(0.4f, 0.34f, 0.3f), faceMat);
    part(go.transform, "Nose", UnityEngine.PrimitiveType.Sphere, new UnityEngine.Vector3(0f, 1.5f, 0.54f), new UnityEngine.Vector3(0.14f, 0.12f, 0.12f), eyeMat);
    part(go.transform, "Eye_L", UnityEngine.PrimitiveType.Sphere, new UnityEngine.Vector3(-0.18f, 1.7f, 0.32f), new UnityEngine.Vector3(0.12f, 0.14f, 0.1f), eyeMat);
    part(go.transform, "Eye_R", UnityEngine.PrimitiveType.Sphere, new UnityEngine.Vector3(0.18f, 1.7f, 0.32f), new UnityEngine.Vector3(0.12f, 0.14f, 0.1f), eyeMat);
    part(go.transform, "Foot_L", UnityEngine.PrimitiveType.Sphere, new UnityEngine.Vector3(-0.25f, 0.18f, 0.16f), new UnityEngine.Vector3(0.34f, 0.28f, 0.36f), earMat);
    part(go.transform, "Foot_R", UnityEngine.PrimitiveType.Sphere, new UnityEngine.Vector3(0.25f, 0.18f, 0.16f), new UnityEngine.Vector3(0.34f, 0.28f, 0.36f), earMat);
    part(go.transform, "Accessory", UnityEngine.PrimitiveType.Sphere, new UnityEngine.Vector3(0f, 2.18f, 0f), new UnityEngine.Vector3(0.22f, 0.22f, 0.22f), earMat).SetActive(false);
    part(go.transform, "HighlightRing", UnityEngine.PrimitiveType.Cylinder, new UnityEngine.Vector3(0f, 0.03f, 0f), new UnityEngine.Vector3(0.8f, 0.02f, 0.8f), markMat).SetActive(false);
}

var player = UnityEngine.GameObject.Find("Player");
if (player == null) return "PLAYER_NOT_FOUND";
var playerApp = ensureComp(player, appType);
setField(playerApp, "appearanceId", "App_Player");
ensureComp(player, detectorType);
ensureComp(player, skillsType);

var director = ensureEmpty("WolfDirector", null, UnityEngine.Vector3.zero);
ensureComp(director, hudType);

var canvasGo = UnityEngine.GameObject.Find("WolfCanvas");
if (canvasGo == null) return "CANVAS_NOT_FOUND";
var hudFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/MSYH SDF.asset");
System.Func<string, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2, string, int, TMPro.TextMeshProUGUI> ensureHud =
    (name, min, max, pos, size, text, fontSize) =>
    {
        var go = child(canvasGo.transform, name);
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
        txt.font = hudFont;
        txt.fontSize = fontSize;
        txt.alignment = TMPro.TextAlignmentOptions.Center;
        txt.color = new UnityEngine.Color(1f, 0.96f, 0.82f, 1f);
        txt.raycastTarget = false;
        txt.text = text;
        return txt;
    };
ensureHud("HUD_Appearance", new UnityEngine.Vector2(0.5f, 1f), new UnityEngine.Vector2(0.5f, 1f), new UnityEngine.Vector2(0f, -120f), new UnityEngine.Vector2(900f, 60f), "当前外观：自己", 30);
ensureHud("HUD_Prompt", new UnityEngine.Vector2(0.5f, 0.5f), new UnityEngine.Vector2(0.5f, 0.5f), new UnityEngine.Vector2(0f, -40f), new UnityEngine.Vector2(1000f, 60f), "", 28);

bool saved = UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, "Assets/Scenes/Corridor3D.scene");
UnityEditor.AssetDatabase.SaveAssets();
return "saved=" + saved + "; npcs=" + npcsRoot.transform.childCount + "; waypoints=" + wps.Length +
    "; playerComps=" + player.GetComponents<UnityEngine.Component>().Length + "; hud=8";
