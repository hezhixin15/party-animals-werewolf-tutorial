var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.DefaultGameObjects, UnityEditor.SceneManagement.NewSceneMode.Single);

System.Type tpc = null;
foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
{
    try
    {
        tpc = System.Array.Find(asm.GetTypes(), t => t.Name == "ThirdPersonPlayer" && typeof(UnityEngine.Component).IsAssignableFrom(t));
        if (tpc != null) break;
    }
    catch (System.Reflection.ReflectionTypeLoadException) { }
}
if (tpc == null) return "TYPE_NOT_FOUND";

if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Materials")) UnityEditor.AssetDatabase.CreateFolder("Assets", "Materials");
System.Func<string, string, UnityEngine.Material> makeMat = (name, hex) =>
{
    string path = "Assets/Materials/" + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m != null) return m;
    UnityEngine.Color c;
    UnityEngine.ColorUtility.TryParseHtmlString(hex, out c);
    var sh = UnityEngine.Shader.Find("Universal Render Pipeline/Lit");
    if (sh == null) sh = UnityEngine.Shader.Find("Standard");
    if (sh == null) sh = UnityEngine.Shader.Find("Sprites/Default");
    m = new UnityEngine.Material(sh);
    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); else m.color = c;
    UnityEditor.AssetDatabase.CreateAsset(m, path);
    return m;
};
var wallMat = makeMat("Wall", "#5A6B86");
var trimMat = makeMat("Trim", "#8496B0");
var floorMat = makeMat("Floor", "#EFE4CC");
var bodyMat = makeMat("Body", "#EFC693");
var earMat = makeMat("Ear", "#A9714B");
var faceMat = makeMat("Face", "#FFF0DA");
var eyeMat = makeMat("Eye", "#2B2B33");
var markMat = makeMat("Mark", "#F0A04B");

// U 形地板：右侧上下开口，左端折返。
var verts = new UnityEngine.Vector3[]
{
    new UnityEngine.Vector3(-12f, 0f, -8f), new UnityEngine.Vector3(12f, 0f, -8f),
    new UnityEngine.Vector3(12f, 0f, -4f), new UnityEngine.Vector3(-8f, 0f, -4f),
    new UnityEngine.Vector3(-8f, 0f, 4f), new UnityEngine.Vector3(12f, 0f, 4f),
    new UnityEngine.Vector3(12f, 0f, 8f), new UnityEngine.Vector3(-12f, 0f, 8f)
};
var tris = new int[] { 0,2,1, 0,3,2, 0,4,3, 0,7,4, 7,5,4, 7,6,5 };
var uvs = new UnityEngine.Vector2[verts.Length];
for (int i = 0; i < verts.Length; i++) uvs[i] = new UnityEngine.Vector2(verts[i].x * 0.12f, verts[i].z * 0.12f);
var mesh = new UnityEngine.Mesh();
mesh.name = "CorridorFloor";
mesh.vertices = verts;
mesh.triangles = tris;
mesh.uv = uvs;
mesh.RecalculateNormals();
var floor = new UnityEngine.GameObject("Floor");
floor.AddComponent<UnityEngine.MeshFilter>().sharedMesh = mesh;
floor.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial = floorMat;
floor.AddComponent<UnityEngine.MeshCollider>().sharedMesh = mesh;

System.Action<string, UnityEngine.Vector3, UnityEngine.Vector3, UnityEngine.Material> box = (name, pos, scale, material) =>
{
    var go = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);
    go.name = name;
    go.transform.position = pos;
    go.transform.localScale = scale;
    go.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = material;
};
var walls = new System.Tuple<string, UnityEngine.Vector3, UnityEngine.Vector3>[]
{
    new System.Tuple<string, UnityEngine.Vector3, UnityEngine.Vector3>("Wall_OuterTop", new UnityEngine.Vector3(0f,0.6f,-8f), new UnityEngine.Vector3(24f,1.2f,0.6f)),
    new System.Tuple<string, UnityEngine.Vector3, UnityEngine.Vector3>("Wall_OuterLeft", new UnityEngine.Vector3(-12f,0.6f,0f), new UnityEngine.Vector3(0.6f,1.2f,16f)),
    new System.Tuple<string, UnityEngine.Vector3, UnityEngine.Vector3>("Wall_OuterBottom", new UnityEngine.Vector3(0f,0.6f,8f), new UnityEngine.Vector3(24f,1.2f,0.6f)),
    new System.Tuple<string, UnityEngine.Vector3, UnityEngine.Vector3>("Wall_InnerTop", new UnityEngine.Vector3(2f,0.6f,-4f), new UnityEngine.Vector3(20f,1.2f,0.6f)),
    new System.Tuple<string, UnityEngine.Vector3, UnityEngine.Vector3>("Wall_InnerLeft", new UnityEngine.Vector3(-8f,0.6f,0f), new UnityEngine.Vector3(0.6f,1.2f,8f)),
    new System.Tuple<string, UnityEngine.Vector3, UnityEngine.Vector3>("Wall_InnerBottom", new UnityEngine.Vector3(2f,0.6f,4f), new UnityEngine.Vector3(20f,1.2f,0.6f))
};
foreach (var w in walls)
{
    box(w.Item1, w.Item2, w.Item3, wallMat);
    box(w.Item1 + "_Trim", new UnityEngine.Vector3(w.Item2.x, 1.25f, w.Item2.z),
        new UnityEngine.Vector3(w.Item3.x, 0.12f, w.Item3.z), trimMat);
}
box("Mark_Entrance", new UnityEngine.Vector3(10.5f,0.06f,-6f), new UnityEngine.Vector3(2.4f,0.12f,2.4f), markMat);
box("Mark_Exit", new UnityEngine.Vector3(10.5f,0.06f,6f), new UnityEngine.Vector3(2.4f,0.12f,2.4f), markMat);

// 角色：CharacterController + 用基础体拼出的小动物外观。
var player = new UnityEngine.GameObject("Player");
player.transform.position = new UnityEngine.Vector3(10f, 0.15f, -6f);
var cc = player.AddComponent<UnityEngine.CharacterController>();
cc.height = 1.8f;
cc.radius = 0.42f;
cc.center = new UnityEngine.Vector3(0f, 0.9f, 0f);
cc.stepOffset = 0.3f;
player.AddComponent(tpc);

System.Action<UnityEngine.PrimitiveType, string, UnityEngine.Vector3, UnityEngine.Vector3, UnityEngine.Material> part = (primitive, name, pos, scale, material) =>
{
    var go = UnityEngine.GameObject.CreatePrimitive(primitive);
    go.name = name;
    go.transform.SetParent(player.transform, false);
    go.transform.localPosition = pos;
    go.transform.localScale = scale;
    go.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = material;
    var col = go.GetComponent<UnityEngine.Collider>();
    if (col != null) UnityEngine.Object.DestroyImmediate(col);
};
part(UnityEngine.PrimitiveType.Sphere, "Body", new UnityEngine.Vector3(0f,0.85f,0f), new UnityEngine.Vector3(0.95f,0.95f,0.9f), bodyMat);
part(UnityEngine.PrimitiveType.Sphere, "Head", new UnityEngine.Vector3(0f,1.55f,0.02f), new UnityEngine.Vector3(0.82f,0.82f,0.8f), bodyMat);
part(UnityEngine.PrimitiveType.Sphere, "Ear_L", new UnityEngine.Vector3(-0.3f,1.95f,-0.02f), new UnityEngine.Vector3(0.34f,0.34f,0.3f), earMat);
part(UnityEngine.PrimitiveType.Sphere, "Ear_R", new UnityEngine.Vector3(0.3f,1.95f,-0.02f), new UnityEngine.Vector3(0.34f,0.34f,0.3f), earMat);
part(UnityEngine.PrimitiveType.Sphere, "Snout", new UnityEngine.Vector3(0f,1.44f,0.36f), new UnityEngine.Vector3(0.4f,0.34f,0.3f), faceMat);
part(UnityEngine.PrimitiveType.Sphere, "Nose", new UnityEngine.Vector3(0f,1.5f,0.54f), new UnityEngine.Vector3(0.14f,0.12f,0.12f), eyeMat);
part(UnityEngine.PrimitiveType.Sphere, "Eye_L", new UnityEngine.Vector3(-0.18f,1.7f,0.32f), new UnityEngine.Vector3(0.12f,0.14f,0.1f), eyeMat);
part(UnityEngine.PrimitiveType.Sphere, "Eye_R", new UnityEngine.Vector3(0.18f,1.7f,0.32f), new UnityEngine.Vector3(0.12f,0.14f,0.1f), eyeMat);
part(UnityEngine.PrimitiveType.Sphere, "Foot_L", new UnityEngine.Vector3(-0.25f,0.18f,0.16f), new UnityEngine.Vector3(0.34f,0.28f,0.36f), earMat);
part(UnityEngine.PrimitiveType.Sphere, "Foot_R", new UnityEngine.Vector3(0.25f,0.18f,0.16f), new UnityEngine.Vector3(0.34f,0.28f,0.36f), earMat);

var camGo = UnityEngine.GameObject.Find("Main Camera");
if (camGo == null) camGo = new UnityEngine.GameObject("Main Camera");
camGo.tag = "MainCamera";
var cam = camGo.GetComponent<UnityEngine.Camera>();
if (cam == null) cam = camGo.AddComponent<UnityEngine.Camera>();
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
cam.backgroundColor = new UnityEngine.Color(0.07f, 0.11f, 0.18f);
camGo.transform.position = new UnityEngine.Vector3(10f, 8f, -14f);
camGo.transform.LookAt(player.transform.position + UnityEngine.Vector3.up * 1.2f);

var light = UnityEngine.Object.FindObjectOfType<UnityEngine.Light>();
if (light != null)
{
    light.type = UnityEngine.LightType.Directional;
    light.intensity = 1.15f;
    light.color = new UnityEngine.Color(1f, 0.95f, 0.86f);
    light.transform.rotation = UnityEngine.Quaternion.Euler(50f, -30f, 0f);
}
UnityEngine.RenderSettings.ambientLight = new UnityEngine.Color(0.42f, 0.47f, 0.58f);

if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Scenes")) UnityEditor.AssetDatabase.CreateFolder("Assets", "Scenes");
bool saved = UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, "Assets/Scenes/Corridor3D.scene");
UnityEditor.AssetDatabase.SaveAssets();
var sv = UnityEditor.SceneView.lastActiveSceneView;
if (sv != null)
{
    sv.pivot = new UnityEngine.Vector3(0f, 0f, 0f);
    sv.rotation = UnityEngine.Quaternion.Euler(55f, -25f, 0f);
    sv.size = 30f;
    sv.Repaint();
}
return "saved=" + saved + "; walls=" + walls.Length + "; controller=" + (player.GetComponent(tpc) != null);
