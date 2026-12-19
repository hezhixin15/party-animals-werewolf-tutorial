using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// 编辑器侧的工程配置：1) 重建可用的中文 TMP 动态字体；2) 一键把 Corridor3D 场景配置成
/// 狼人杀教学演示的最终状态（玩家朝向 / 相机 / 6 个 NPC / 会议铃 / 导演组件）。
/// 可通过 scripts/build_wolf_final.csx 调用。
/// </summary>
public static class WolfSceneSetup
{
    public const string ScenePath = "Assets/Scenes/Corridor3D.scene";
    // 字体：开源 Noto Sans SC（SIL OFL 1.1，可随项目自由再分发；授权文本见 Assets/Fonts/OFL.txt）
    public const string FontAssetName = "NotoSansSC SDF";
    public const string FontAssetPath = "Assets/Resources/" + FontAssetName + ".asset";
    public const string OldFontAssetPath = "Assets/Resources/MSYH SDF.asset"; // 旧版微软雅黑字体资产（已弃用，仅用于清理）
    public const string FontSourcePath = "Assets/Fonts/NotoSansSC-Regular.otf";

    // ---------------------------------------------------------------- 字体

    private static string CollectGlyphs()
    {
        var sb = new System.Text.StringBuilder();
        var levels = new List<TutorialLevelDef> { TutorialCatalog.FaceShifter, TutorialCatalog.Peanut };
        levels.AddRange(TrialCatalog.All);
        foreach (var lv in levels)
        {
            sb.Append(lv.title).Append(lv.subtitle).Append(lv.faction).Append(lv.roleText).Append(lv.objective).Append(lv.notes).Append(lv.reviewText);
            foreach (var s in lv.stepTitles) sb.Append(s);
            foreach (var s in lv.stepTasks) sb.Append(s);
            foreach (var q in lv.quiz)
            {
                sb.Append(q.question).Append(q.explanation);
                foreach (var o in q.options) sb.Append(o);
            }
        }
        // 运行时动态拼出来的文案里用到的字符（保险起见整段塞进去）
        sb.Append("狼人杀模式教学演示第一关第二关变脸杀手花生侠角色选择要体验的关卡复制变身行骗露馅会议调查告知好人阵营杀手坏人良民自己当前外观已复制再按一次成按与对话互动隐藏提示显示重开本关返回选关跳过开始继续查看结算进入小测题下一题结果正确错误答对了答错正确答案是平票无人得票本轮被投出任务失败成功甩锅暂时安全获胜出局错失机会凶手还留在场上唱票得票情况你的投票弃票投给号你怀疑起疑冒牌货摊牌记住认知表改写可信可疑未知零一二三四五六七票有嫌疑没嫌疑先听听大家怎么说我什么都没看到听大家吧一会儿开会人最好有事找它聊刚才在走廊里到什吗是来的只跟说话变成样子才行把做完再去拉铃等真被撞见还没线索靠近后调出查把消息告诉名跟着上方提示行动滑动鼠标可以转动视角任意键跳过本卡为单人脚本驱动不代表完整对局流程坐标段出口侧声音重要");
        // 后续新增 UI / 文案用字（角色选择大界面、暂停菜单、红色紧急会议按钮等）
        sb.Append("紧急会议按钮靠近拉响凭什么查本事投我试正前方演示省略环节红色普通暂停继续重新开始此关卡选择其他角色你的角色可训练敬请期待制作中先从已开放里选一个吧点击卡片即可其余正在训练关卡还在想什么进行尚未调查呢有嫌疑去身后走路真实对局还要把告诉好人们再转述第一次上手更顺留场明确提示互动当前进度游戏暂停");
        var set = new HashSet<char>();
        var result = new System.Text.StringBuilder();
        foreach (char c in sb.ToString()) if (c > 31 && set.Add(c)) result.Append(c);
        return result.ToString();
    }

    /// <summary>重建 Resources/NotoSansSC SDF（主字体）+ NotoSansKR SDF / NotoSansThai SDF（韩语 / 泰语回退字体）动态字体资产，并设为 TMP 默认字体。</summary>
    public static string RebuildFont()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontSourcePath);
        if (font == null) return "FONT_SOURCE_NOT_FOUND: " + FontSourcePath;

        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        DeleteIfExists(FontAssetPath);
        DeleteIfExists(OldFontAssetPath);
        DeleteIfExists("Assets/Resources/NotoSansKR SDF.asset");
        DeleteIfExists("Assets/Resources/NotoSansThai SDF.asset");
        AssetDatabase.Refresh();

        // 主字体：简体中文 + 欧洲语言 + 繁体 / 日语用字（日文假名、繁体字、带重音的拉丁字母都在 Noto Sans SC 内）
        // 采样 96 / padding 10 / 4096 单图集；开启多图集后，运行时遇到没预烘的字会自动开新页，不会缺字。
        string mainChars = CollectGlyphs() + "语言管理点击选择界面语言立即生效并会记住你的选择返回" + CollectLocaleChars(new[] { "zh-TW", "ja", "en", "pt-BR", "es-ES", "fr", "de" });
        string mainMissing;
        var fa = BuildFontAsset(font, FontAssetName, mainChars, 4096, out mainMissing);
        if (fa == null) return "CreateFontAsset_FAILED(main)";

        // 韩语回退字体（Noto Sans SC 不含谚文）
        var krFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSansKR-Regular.ttf");
        TMP_FontAsset krFa = null;
        string krMissing = "";
        if (krFont != null)
        {
            krFa = BuildFontAsset(krFont, "NotoSansKR SDF", CollectLocaleChars(new[] { "ko" }), 2048, out krMissing);
            if (krFa == null) return "CreateFontAsset_FAILED(kr)";
        }
        // 泰语回退字体（Noto Sans SC 不含泰文）
        var thFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSansThai-Regular.ttf");
        TMP_FontAsset thFa = null;
        string thMissing = "";
        if (thFont != null)
        {
            thFa = BuildFontAsset(thFont, "NotoSansThai SDF", CollectLocaleChars(new[] { "th" }), 1024, out thMissing);
            if (thFa == null) return "CreateFontAsset_FAILED(th)";
        }

        if (fa.fallbackFontAssetTable == null) fa.fallbackFontAssetTable = new List<TMP_FontAsset>();
        fa.fallbackFontAssetTable.Clear();
        if (krFa != null) fa.fallbackFontAssetTable.Add(krFa);
        if (thFa != null) fa.fallbackFontAssetTable.Add(thFa);
        EditorUtility.SetDirty(fa);

        // 设为 TMP 默认字体
        var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
        if (settings != null)
        {
            var so = new SerializedObject(settings);
            var prop = so.FindProperty("m_defaultFontAsset");
            if (prop != null)
            {
                prop.objectReferenceValue = fa;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
            }
        }
        AssetDatabase.SaveAssets();

        return "main: font=" + AssetDatabase.GetAssetPath(fa) +
               "; atlas=" + (fa.atlasTextures != null ? fa.atlasTextures.Length : 0) +
               "; glyphs=" + (fa.characterTable != null ? fa.characterTable.Count : 0) +
               "; tryAddOk=" + (mainMissing == null) + "; missing=" + (mainMissing != null && mainMissing.Length > 20 ? mainMissing.Length + "chars" : mainMissing) +
               "; has你=" + fa.HasCharacter('你') + "; has杀=" + fa.HasCharacter('杀') +
               " | kr: " + (krFa != null ? ("glyphs=" + (krFa.characterTable != null ? krFa.characterTable.Count : 0) + "; atlas=" + krFa.atlasTextures.Length + "; missing=" + (krMissing != null && krMissing.Length > 20 ? krMissing.Length + "chars" : krMissing)) : "NONE") +
               " | th: " + (thFa != null ? ("glyphs=" + (thFa.characterTable != null ? thFa.characterTable.Count : 0) + "; atlas=" + thFa.atlasTextures.Length + "; missing=" + (thMissing != null && thMissing.Length > 20 ? thMissing.Length + "chars" : thMissing)) : "NONE");
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
    }

    /// <summary>读取 Resources/Loc/loc_&lt;code&gt;.json 里所有译文的字符集合（去重）。</summary>
    private static string CollectLocaleChars(string[] codes)
    {
        var set = new HashSet<char>();
        foreach (var code in codes)
        {
            string path = Path.Combine(Application.dataPath, "Resources/Loc/loc_" + code + ".json");
            if (!File.Exists(path)) continue;
            try
            {
                var file = JsonUtility.FromJson<LocFile>(File.ReadAllText(path));
                if (file != null && file.items != null)
                {
                    foreach (var it in file.items)
                    {
                        if (string.IsNullOrEmpty(it.v)) continue;
                        foreach (char c in it.v) if (c > 31) set.Add(c);
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[RebuildFont] read locale failed " + code + ": " + e.Message);
            }
        }
        var sb = new System.Text.StringBuilder();
        foreach (char c in set) sb.Append(c);
        return sb.ToString();
    }

    /// <summary>创建一个动态 TMP 字体资产（含材质与图集子资产），预烘 chars，开启多图集。</summary>
    private static TMP_FontAsset BuildFontAsset(Font font, string assetName, string chars, int atlasSize, out string missing)
    {
        missing = "";
        string assetPath = "Assets/Resources/" + assetName + ".asset";
        var fa = TMP_FontAsset.CreateFontAsset(font, 96, 10, GlyphRenderMode.SDFAA, atlasSize, atlasSize, AtlasPopulationMode.Dynamic, true);
        if (fa == null) return null;
        fa.name = assetName;
        fa.isMultiAtlasTexturesEnabled = true;

        if (fa.material == null)
        {
            var sh = Shader.Find("TextMeshPro/Distance Field");
            if (sh == null) sh = Shader.Find("TextMeshPro/Mobile/Distance Field");
            if (sh == null) return null;
            var mat = new Material(sh);
            fa.material = mat;
        }
        fa.material.name = assetName + " Material";

        AssetDatabase.CreateAsset(fa, assetPath);
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        var added = new HashSet<Object>();
        added.Add(fa.material);
        if (fa.atlasTextures != null)
        {
            foreach (var tex in fa.atlasTextures)
            {
                if (tex == null || added.Contains(tex)) continue;
                tex.name = assetName + " Atlas";
                AssetDatabase.AddObjectToAsset(tex, fa);
                added.Add(tex);
            }
        }

        string miss = "";
        bool ok = false;
        try { ok = fa.TryAddCharacters(chars, out miss); }
        catch (System.Exception e) { miss = "EX:" + e.Message; }
        missing = ok ? "" : miss;

        if (fa.atlasTextures != null)
        {
            foreach (var tex in fa.atlasTextures)
            {
                if (tex == null || added.Contains(tex)) continue;
                tex.name = assetName + " Atlas";
                AssetDatabase.AddObjectToAsset(tex, fa);
                added.Add(tex);
            }
            if (fa.atlasTextures.Length > 0 && fa.atlasTextures[0] != null)
            {
                var atlas = fa.atlasTextures[0];
                if (fa.material.HasProperty("_MainTex")) fa.material.SetTexture("_MainTex", atlas);
                if (fa.material.HasProperty("_TextureWidth")) fa.material.SetFloat("_TextureWidth", atlas.width);
                if (fa.material.HasProperty("_TextureHeight")) fa.material.SetFloat("_TextureHeight", atlas.height);
            }
        }

        EditorUtility.SetDirty(fa);
        EditorUtility.SetDirty(fa.material);
        return fa;
    }

    // ---------------------------------------------------------------- 场景

    public static string BuildScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "STOP_PLAY_MODE_FIRST";
        var active = EditorSceneManager.GetActiveScene();
        if (active.path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var scene = EditorSceneManager.GetActiveScene();

        // --- 玩家 ---
        var player = GameObject.Find("Player");
        if (player == null) return "PLAYER_NOT_FOUND";
        player.transform.position = new Vector3(10f, 0.15f, -LegCenterZ);
        player.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // 面朝 -x（走廊深处），相机默认在他背后（+x 侧）

        var tpp = player.GetComponent<ThirdPersonPlayer>();
        if (tpp == null) return "TPP_NOT_FOUND";
        tpp.cameraDistance = 9f;
        tpp.cameraHeight = 1.4f;
        tpp.cameraPitch = 24f;
        tpp.minPitch = 6f;
        tpp.maxPitch = 68f;
        tpp.yawSpeed = 110f;
        tpp.mouseSensitivity = 3f;
        tpp.cameraSmooth = 10f;
        EditorUtility.SetDirty(tpp);

        var app = player.GetComponent<AppearanceSystem>();
        if (app == null) app = player.AddComponent<AppearanceSystem>();
        app.appearanceId = "App_Player";
        EditorUtility.SetDirty(app);
        if (player.GetComponent<InteractDetector>() == null) player.AddComponent<InteractDetector>();
        if (player.GetComponent<PlayerSkills>() == null) player.AddComponent<PlayerSkills>();

        // 相机初始位置：玩家正后方（与 ThirdPersonPlayer 的 yaw=玩家朝向 一致）
        var cam = Camera.main;
        if (cam != null)
        {
            Vector3 offset = Quaternion.Euler(tpp.cameraPitch, -90f, 0f) * new Vector3(0f, tpp.cameraHeight, -tpp.cameraDistance);
            cam.transform.position = player.transform.position + offset;
            cam.transform.LookAt(player.transform.position + Vector3.up * 1.2f);
            EditorUtility.SetDirty(cam.transform);
        }

        // --- 路点 & NPC ---
        var wpRoot = GameObject.Find("Waypoints");
        if (wpRoot == null) return "WAYPOINTS_NOT_FOUND";
        var wps = new List<Transform>();
        foreach (Transform t in wpRoot.transform) wps.Add(t);

        var spawnRoot = GameObject.Find("Spawns");
        var floors = new Transform[6];
        floor_TryAdd(spawnRoot, floors);

        // 1/2 号面朝玩家来路 +x；3/4 号面朝 -z（迎接从拐角上来的玩家）；5/6 号面朝 -x（迎接沿段 C 走来的玩家）
        float[] yaws = { 90f, 90f, 180f, 180f, 270f, 270f };
        var npcsRoot = GameObject.Find("NPCs");
        for (int i = 1; i <= 6; i++)
        {
            var npcGo = GameObject.Find("Npc_" + i);
            if (npcGo == null) return "NPC_NOT_FOUND: Npc_" + i;
            Vector3 pos = floors[i - 1] != null ? floors[i - 1].position : npcGo.transform.position;
            npcGo.transform.position = pos;
            npcGo.transform.rotation = Quaternion.Euler(0f, yaws[i - 1], 0f);

            var a = npcGo.GetComponent<AppearanceSystem>();
            if (a != null) { a.appearanceId = "App_" + i; EditorUtility.SetDirty(a); }
            var npc = npcGo.GetComponent<NpcController>();
            if (npc == null) npc = npcGo.AddComponent<NpcController>();
            npc.npcIndex = i;
            npc.roleName = "普通良民";
            npc.waypoints = wps.ToArray();
            npc.state = NpcController.NpcState.Idle;
            npc.patrolFrom = 1;
            npc.patrolTo = 5;
            npc.startWaypointIndex = 1;
            npc.startDirection = 1;
            npc.moveSpeed = 2.2f;
            npc.laneOffset = 0.35f;
            EditorUtility.SetDirty(npc);
        }

        // --- 会议铃 ---
        var bellGo = GameObject.Find("MeetingBell");
        if (bellGo == null) return "MEETING_BELL_NOT_FOUND";
        if (bellGo.GetComponent<MeetingBell>() == null) bellGo.AddComponent<MeetingBell>();
        var ring = bellGo.transform.Find("HighlightRing");
        if (ring == null)
        {
            var markMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mark.mat");
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "HighlightRing";
            go.transform.SetParent(bellGo.transform, false);
            go.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            go.transform.localScale = new Vector3(1.5f, 0.02f, 1.5f);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && markMat != null) mr.sharedMaterial = markMat;
            go.SetActive(false);
        }

        // --- Canvas：清空 M0/M1 的占位 HUD，运行时由 WolfUI 统一生成 ---
        var canvasGo = GameObject.Find("WolfCanvas");
        if (canvasGo == null) return "CANVAS_NOT_FOUND";
        for (int i = canvasGo.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(canvasGo.transform.GetChild(i).gameObject);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
        if (scaler == null) scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        if (canvasGo.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        var oldUi = canvasGo.GetComponent<WolfUI>();
        if (oldUi != null) Object.DestroyImmediate(oldUi);

        // --- 导演：重建 WolfDirector（清掉旧的 HudController 丢失脚本） ---
        var oldDirector = GameObject.Find("WolfDirector");
        if (oldDirector != null) Object.DestroyImmediate(oldDirector);
        var directorGo = new GameObject("WolfDirector");
        directorGo.transform.position = Vector3.zero;
        directorGo.AddComponent<TutorialDirector>();

        // EventSystem
        var eventGo = GameObject.Find("EventSystem");
        if (eventGo == null) eventGo = new GameObject("EventSystem");
        if (eventGo.GetComponent<UnityEngine.EventSystems.EventSystem>() == null)
            eventGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
        if (eventGo.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>() == null)
            eventGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();

        return "saved=" + saved +
               "; playerPos=" + player.transform.position.ToString("F2") + " rotY=" + player.transform.eulerAngles.y.ToString("F0") +
               "; camPos=" + (cam != null ? cam.transform.position.ToString("F2") : "null") +
               "; npcs=6; bell=" + (bellGo.GetComponent<MeetingBell>() != null) +
               "; director=" + (directorGo.GetComponent<TutorialDirector>() != null) +
               "; canvasChildren=" + canvasGo.transform.childCount;
    }

    private static void floor_TryAdd(GameObject spawnRoot, Transform[] floors)
    {
        if (spawnRoot == null) return;
        for (int i = 1; i <= 6; i++)
        {
            var t = spawnRoot.transform.Find("Spawn_" + i);
            floors[i - 1] = t;
        }
    }

    // ---------------------------------------------------------------- 走廊加长

    public const float LegCenterZ = 10f;       // 段 A / 段 C 的中线：z = -10 / +10
    public const float LegHalfWidth = 3f;      // 每段宽 6 m
    public const float BendHalfLength = 7f;    // 中间折返段 z ∈ [-7, 7]，长 14 m
    public const float InnerEdgeX = -6f;       // 中间段内侧边界
    public const float OuterLeftX = -12f;
    public const float OuterRightX = 12f;

    private static void SetBox(string name, Vector3 pos, Vector3 scale)
    {
        var go = GameObject.Find(name);
        if (go == null) return;
        go.transform.position = pos;
        go.transform.localScale = scale;
        EditorUtility.SetDirty(go.transform);
    }

    private static void SetLocal(Transform parent, string childName, Vector3 localPos)
    {
        var t = parent != null ? parent.Find(childName) : null;
        if (t == null) return;
        t.localPosition = localPos;
        EditorUtility.SetDirty(t);
    }

    /// <summary>
    /// 把 U 形走廊的中间折返段（段 B）从 4 m 加长到 14 m：段 A / 段 C 移到 z = ∓10，
    /// 同步更新地板网格、墙体、FloorExtension、边界、地垫、屏风、出生点、路点、会议铃。可重复运行。
    /// </summary>
    public static string ExtendCorridor()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "STOP_PLAY_MODE_FIRST";
        var active = EditorSceneManager.GetActiveScene();
        if (active.path != ScenePath) EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var scene = EditorSceneManager.GetActiveScene();

        float zOuter = LegCenterZ + LegHalfWidth;   // 13
        float zInner = BendHalfLength;              // 7

        // 1) 地板：三个矩形拼成 U 形（段 A / 中间折返段 / 段 C），12 顶点 6 三角形，法线朝上
        var floorGo = GameObject.Find("Floor");
        if (floorGo == null) return "FLOOR_NOT_FOUND";
        var mf = floorGo.GetComponent<MeshFilter>();
        var mesh = mf != null ? mf.sharedMesh : null;
        if (mesh == null) return "FLOOR_MESH_NOT_FOUND";

        var quads = new[]
        {
            new[] { new Vector3(OuterLeftX, 0f, -zOuter), new Vector3(OuterRightX, 0f, -zOuter), new Vector3(OuterRightX, 0f, -zInner), new Vector3(OuterLeftX, 0f, -zInner) },
            new[] { new Vector3(OuterLeftX, 0f, -zInner), new Vector3(InnerEdgeX, 0f, -zInner), new Vector3(InnerEdgeX, 0f, zInner), new Vector3(OuterLeftX, 0f, zInner) },
            new[] { new Vector3(OuterLeftX, 0f, zInner), new Vector3(OuterRightX, 0f, zInner), new Vector3(OuterRightX, 0f, zOuter), new Vector3(OuterLeftX, 0f, zOuter) }
        };
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var uvs = new List<Vector2>();
        foreach (var q in quads)
        {
            int b = verts.Count;
            for (int i = 0; i < 4; i++)
            {
                verts.Add(q[i]);
                uvs.Add(new Vector2(q[i].x * 0.12f, q[i].z * 0.12f));
            }
            // 绕向与旧地板一致：从上方看顺时针，法线 +y
            tris.Add(b + 0); tris.Add(b + 2); tris.Add(b + 1);
            tris.Add(b + 0); tris.Add(b + 3); tris.Add(b + 2);
        }
        mesh.Clear();
        mesh.name = "CorridorFloor";
        mesh.vertices = verts.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        var floorCol = floorGo.GetComponent<MeshCollider>();
        if (floorCol != null) floorCol.sharedMesh = mesh;
        EditorUtility.SetDirty(floorGo);

        // 2) 墙体 + Trim（墙高 1.2 m，Trim 在 1.25 m）
        float wallH = 1.2f, wallT = 0.6f, trimH = 0.12f, trimY = 1.25f, wallY = 0.6f;
        SetBox("Wall_OuterTop", new Vector3(0f, wallY, -zOuter), new Vector3(24f, wallH, wallT));
        SetBox("Wall_OuterTop_Trim", new Vector3(0f, trimY, -zOuter), new Vector3(24f, trimH, wallT));
        SetBox("Wall_OuterBottom", new Vector3(0f, wallY, zOuter), new Vector3(24f, wallH, wallT));
        SetBox("Wall_OuterBottom_Trim", new Vector3(0f, trimY, zOuter), new Vector3(24f, trimH, wallT));
        SetBox("Wall_OuterLeft", new Vector3(OuterLeftX, wallY, 0f), new Vector3(wallT, wallH, 2f * zOuter));
        SetBox("Wall_OuterLeft_Trim", new Vector3(OuterLeftX, trimY, 0f), new Vector3(wallT, trimH, 2f * zOuter));

        float innerMidX = (InnerEdgeX + OuterRightX) * 0.5f;
        float innerLen = OuterRightX - InnerEdgeX;
        SetBox("Wall_InnerTop", new Vector3(innerMidX, wallY, -zInner), new Vector3(innerLen, wallH, wallT));
        SetBox("Wall_InnerTop_Trim", new Vector3(innerMidX, trimY, -zInner), new Vector3(innerLen, trimH, wallT));
        SetBox("Wall_InnerBottom", new Vector3(innerMidX, wallY, zInner), new Vector3(innerLen, wallH, wallT));
        SetBox("Wall_InnerBottom_Trim", new Vector3(innerMidX, trimY, zInner), new Vector3(innerLen, trimH, wallT));
        SetBox("Wall_InnerLeft", new Vector3(InnerEdgeX, wallY, 0f), new Vector3(wallT, wallH, 2f * zInner));
        SetBox("Wall_InnerLeft_Trim", new Vector3(InnerEdgeX, trimY, 0f), new Vector3(wallT, trimH, 2f * zInner));

        // 3) 右侧地面延伸 & 边界
        var extensions = new List<GameObject>();
        foreach (var go in scene.GetRootGameObjects())
            if (go.name == "FloorExtension") extensions.Add(go);
        if (extensions.Count < 2) return "FLOOR_EXTENSION_COUNT=" + extensions.Count;
        for (int i = 0; i < 2; i++)
        {
            float z = extensions[i].transform.position.z < 0f ? -LegCenterZ : LegCenterZ;
            extensions[i].transform.position = new Vector3(13f, -0.05f, z);
            extensions[i].transform.localScale = new Vector3(2f, 0.1f, 2f * LegHalfWidth);
            EditorUtility.SetDirty(extensions[i]);
        }

        var boundary = GameObject.Find("Boundary_Right");
        if (boundary != null)
        {
            boundary.transform.position = new Vector3(14.2f, 1.5f, 0f);
            var bc = boundary.GetComponent<BoxCollider>();
            if (bc != null) { bc.size = new Vector3(0.4f, 3f, 2f * zOuter + 6f); EditorUtility.SetDirty(bc); }
        }

        // 4) 地垫 / 屏风
        SetBox("Mark_Entrance", new Vector3(10.5f, 0.06f, -LegCenterZ), new Vector3(2.4f, 0.12f, 2.4f));
        SetBox("Mark_Exit", new Vector3(10.5f, 0.06f, LegCenterZ), new Vector3(2.4f, 0.12f, 2.4f));
        SetBox("Screen_1", new Vector3(-6f, 1f, -zOuter + 0.75f), new Vector3(0.2f, 2f, 1.5f));
        SetBox("Screen_2", new Vector3(2f, 1f, zOuter - 1.25f), new Vector3(0.2f, 2f, 1.5f));

        // 5) 出生点
        var spawnRoot = GameObject.Find("Spawns");
        if (spawnRoot != null)
        {
            // 第一关 NPC 按玩家行进路线 1→2→3→4→5→6 的顺序排：
            // 1 号(段A入口侧) → 2 号(段A靠拐角) → 3 号(折返段) → 4 号(段C拐角) → 5 号(段C前半) → 6 号(段C后半)
            var spawnPos = new[]
            {
                new Vector3(4f, 0f, -LegCenterZ),   // 1 号
                new Vector3(-4f, 0f, -LegCenterZ),  // 2 号
                new Vector3(-10f, 0f, 2f),          // 3 号
                new Vector3(-10f, 0f, LegCenterZ),  // 4 号
                new Vector3(-4f, 0f, LegCenterZ),   // 5 号
                new Vector3(4f, 0f, LegCenterZ)     // 6 号
            };
            for (int i = 1; i <= 6; i++)
            {
                var t = spawnRoot.transform.Find("Spawn_" + i);
                if (t != null) { t.position = spawnPos[i - 1]; EditorUtility.SetDirty(t); }
            }
        }

        // 6) 路点
        var wpRoot = GameObject.Find("Waypoints");
        if (wpRoot != null)
        {
            var wpPos = new Dictionary<string, Vector3>
            {
                { "WP_A_Entry", new Vector3(10f, 0f, -LegCenterZ) },
                { "WP_A_Mid", new Vector3(2f, 0f, -LegCenterZ) },
                { "WP_A_Bend", new Vector3(-10f, 0f, -LegCenterZ) },
                { "WP_B_Mid", new Vector3(-10f, 0f, 0f) },
                { "WP_C_Bend", new Vector3(-10f, 0f, LegCenterZ) },
                { "WP_C_Mid", new Vector3(2f, 0f, LegCenterZ) },
                { "WP_C_Exit", new Vector3(10f, 0f, LegCenterZ) }
            };
            foreach (var kv in wpPos)
            {
                var t = wpRoot.transform.Find(kv.Key);
                if (t != null) { t.position = kv.Value; EditorUtility.SetDirty(t); }
            }
        }

        // 7) 会议铃：根移到 (0,0,10)，子物体改为局部坐标跟随根
        var bell = GameObject.Find("MeetingBell");
        if (bell != null)
        {
            bell.transform.position = new Vector3(0f, 0f, LegCenterZ);
            SetLocal(bell.transform, "Bell_Base", new Vector3(0f, 0.06f, 0f));
            SetLocal(bell.transform, "Bell_Body", new Vector3(0f, 0.40f, 0f));
            SetLocal(bell.transform, "HighlightRing", new Vector3(0f, 0.04f, 0f));
            EditorUtility.SetDirty(bell);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        return "saved=" + saved + "; floorVerts=" + mesh.vertexCount + "; floorTris=" + (mesh.triangles.Length / 3) +
               "; innerZ=" + zInner + "; outerZ=" + zOuter + "; bellZ=" + LegCenterZ;
    }
}
