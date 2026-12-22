using System.Collections.Generic;
using System.IO;
using ToonShadersPro.URP;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class SunumKurulum
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string GeneratedFolder = "Assets/Generated";
    const string MeshFolder = "Assets/Generated/LOD";
    const string WallGeneratedFolder = "Assets/Generated/Walls";
    const string InnerWallMatPath = "Assets/Generated/Walls/Duvar_Desen_Ic.mat";
    const string WallTrimMatPath = "Assets/Generated/Walls/Duvar_Ust_Serit.mat";
    const string PlayerAnimatorPath = "Assets/Generated/PlayerAnimator.controller";

    const float WallHeight = 3.20f;
    const float WallTileMeters = 3.20f;
    const float WallTrimHeight = 0.14f;
    const float WallTrimOverhang = 0.12f;

    // Wall prefab
    const string GuidWallPrefab = "3d86f9a4bca84674ba3c804044851242";

    // Real Materials vol.10 - Patterns
    const string GuidTexPattern08D = "b04e2ff78a290ca41b84c1273ec7807e";
    const string GuidTexPattern08N = "c6968b58da5140944900fd8fc8d96b8a";
    const string GuidTexPattern01D = "cdc45bfeaade5934d82ee3c45860b6c2";
    const string GuidTexPattern01N = "dfe245c9ca71d2a43bbf244bf37c0a8f";
    const string GuidTexPattern06D = "4bdf8113865f82b43b6fbd85bd0ef56d";
    const string GuidTexPattern06N = "62809007baa8b1243aee010fd28dd84b";

    // Project materials
    const string GuidYesil = "5421b5ab3c6ccb64384778b97e0bae1f";
    const string GuidKahverengi = "2db720f3e808bc243ba988b579a2f624";
    const string GuidBeyaz = "6b124161caf92364e99a6ceda6e6d416";
    const string GuidKirmizi = "9b7bf68c0ff5e544ba00fe46d6d4f43e";
    const string GuidSari = "08f011e7e30a3fc48a691f7d800519ac";
    const string GuidSiyah = "43a0f55b9d386a047bd3f313a45697af";
    const string GuidGri = "4df321ef2b46e824c8929aab99284d6f";
    const string GuidMor = "70fbd0c7938f7344581b81c8a8965482";

    // Toon Shaders Pro
    const string GuidToonShader = "1035ba4200ea08f41befac01b4c9d952";

    // Blink FREE Low Poly Human
    const string GuidHumanPrefab = "60770bdb4dc667c45bea53db0339dc05";
    const string GuidAnimIdle = "c346a9e2503cda64ba4698db6aa5e707";
    const string GuidAnimRun = "081930da5e255e348940373200bbeaca";
    const string GuidAnimDeath = "6d63f48bf2bc2e64a9295d5b1a4b44bf";
    const string GuidMatArmor = "22e7fb49e2b49e0418ef97b61b1c8db5";
    const string GuidTexArmor = "b2377c5920b3a8b4f9e683b0edbfa8f0";
    const string GuidMatBody = "95fcf9331ca635c459a201f2c56f44dc";
    const string GuidMatEyes = "64b04a6e3187c8247b209aac6c56b9fe";
    const string GuidMatHair = "0ec77e506658168428e174ef6ddb4abe";
    const string GuidMatUnderwear = "fbac7c1722f262145b9ed0c0e940864d";

    // Building Apartment
    const string GuidBuilding10Prefab = "cad78765caccb034584e2d71888df418";
    const string GuidBuilding13Prefab = "010ab566711b9084fad5f5ed2c31d831";
    const string GuidMatBuilding10 = "b267a8af220d84d418ede3ddfa5cbe43";
    const string GuidTexBuilding10 = "b7d49d772e34f5e4b8046646dd824b85";
    const string GuidMatBuilding14 = "fcf8b8e51f3410a4cacc5b20f8e4798c";
    const string GuidTexBuilding13 = "7c557e27f3d74a046a6c12b45c8b2be1";

    const float TrunkHeight = 2.2f;
    const float CanopyRadius = 1.6f;
    const int MaxTrees = 140;
    const float TreeSpacing = 17f;

    static readonly HashSet<string> PlaceholderBackdropCubes = new HashSet<string>
    {
        "Cube (4)", "Cube (5)", "Cube (7)", "Cube (8)", "Cube (9)", "Cube (10)"
    };

    struct BuildingPlacement
    {
        public Vector3 Pos;
        public float RotY;
        public float Scale;
        public bool Use13;

        public BuildingPlacement(float x, float y, float z, float rotY, float scale, bool use13)
        {
            Pos = new Vector3(x, y, z);
            RotY = rotY;
            Scale = scale;
            Use13 = use13;
        }
    }

    [MenuItem("Tools/Sunum/Hepsini Kur (Oyun + LOD + Culling)")]
    static void HepsiniKurMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Kur(scene);
        EditorSceneManager.SaveScene(scene);
        OcclusionBake(scene);
    }

    [MenuItem("Tools/Sunum/Occlusion Culling Bake")]
    static void OcclusionBakeMenu()
    {
        OcclusionBake(SceneManager.GetActiveScene());
    }

    // Batch mode: Unity.exe -batchmode -executeMethod SunumKurulum.BatchKur -quit
    public static void BatchKur()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Kur(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.Exception("[Sunum] Sahne kaydedilemedi.");
        OcclusionBake(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("SUNUM_SETUP_OK");
    }

    static void Kur(Scene scene)
    {
        int dekorLayer = EnsureLayer(SunumSabitleri.DekorLayerAdi);

        int upgradedMats = UpgradeAllMaterialsToToon();
        ConfigureToonOutlines(scene, dekorLayer);

        foreach (GameObject r in scene.GetRootGameObjects())
        {
            if (r.name == SunumSabitleri.DekorKokAdi
                || r.name == SunumSabitleri.BitisAdi
                || r.name == SunumSabitleri.SistemlerAdi
                || r.name == SunumSabitleri.SandikAdi
                || r.name == SunumSabitleri.BinalarKokAdi
                || r.name == SunumSabitleri.YeniParkurKokAdi
                || r.name == SunumSabitleri.DuvarSusleriKokAdi)
            {
                Object.DestroyImmediate(r);
            }
        }

        GameObject[] roots = scene.GetRootGameObjects();

        GameObject ground = null;
        GameObject player = null;
        Camera mainCam = null;
        triggerproje trapTrigger = null;
        CinemachineFollow cmFollow = null;
        var allRenderers = new List<Renderer>();
        var projectiles = new List<flyatplayer>();
        int hiddenPlaceholders = 0;

        foreach (GameObject root in roots)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (ground == null && t.name == "ground") ground = t.gameObject;
                if (player == null && t.CompareTag("Player")) player = t.gameObject;
                if (mainCam == null && t.CompareTag("MainCamera")) mainCam = t.GetComponent<Camera>();
                if (trapTrigger == null) trapTrigger = t.GetComponent<triggerproje>();
                if (cmFollow == null) cmFollow = t.GetComponent<CinemachineFollow>();

                if (PlaceholderBackdropCubes.Contains(t.name))
                {
                    MeshRenderer mr = t.GetComponent<MeshRenderer>();
                    if (mr != null) mr.enabled = false;
                    Collider col = t.GetComponent<Collider>();
                    if (col != null) col.enabled = false;
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    hiddenPlaceholders++;
                }
            }
            allRenderers.AddRange(root.GetComponentsInChildren<Renderer>(true));
            projectiles.AddRange(root.GetComponentsInChildren<flyatplayer>(true));
        }

        if (ground == null || player == null || mainCam == null)
            throw new System.Exception("[Sunum] ground / Player / Main Camera bulunamadı.");
        Renderer groundRenderer = ground.GetComponent<Renderer>();
        if (groundRenderer == null) throw new System.Exception("[Sunum] ground üzerinde Renderer yok.");

        // Bitiş çizgisi tarafına (+Z) doğru zemini ~100 m uzat (200 m x 302 m).
        ground.transform.localPosition = new Vector3(0f, 0f, 50f);
        ground.transform.localScale = new Vector3(20f, 1f, 30.2f);
        Physics.SyncTransforms();

        Bounds groundBounds = groundRenderer.bounds;
        UpdateWallPrefabHeight();
        Material outerWallMat = LoadMaterial(GuidGri);
        Material innerWallMat = AssetDatabase.LoadAssetAtPath<Material>(InnerWallMatPath);
        Material wallTrimMat = AssetDatabase.LoadAssetAtPath<Material>(WallTrimMatPath);
        if (innerWallMat == null || wallTrimMat == null)
            throw new System.Exception("[Sunum] Duvar desen materyalleri oluşturulamadı.");

        GameObject trimRoot = new GameObject(SunumSabitleri.DuvarSusleriKokAdi);
        int decoratedWalls = 0;
        foreach (Renderer r in allRenderers)
        {
            if (r is MeshRenderer mr && IsGrayWall(mr, outerWallMat, innerWallMat, ground, player))
            {
                UpgradeAndDecorateWall(mr, groundBounds.max.y, outerWallMat, innerWallMat, wallTrimMat, trimRoot.transform);
                decoratedWalls++;
            }
        }
        Physics.SyncTransforms();

        Material redToon = LoadMaterial(GuidKirmizi);
        foreach (flyatplayer proj in projectiles)
        {
            Renderer pr = proj.GetComponent<Renderer>();
            if (pr != null) pr.sharedMaterial = redToon;
        }

        foreach (GameObject root in roots)
        {
            foreach (dropper existingDrop in root.GetComponentsInChildren<dropper>(true))
            {
                existingDrop.ConfigureProximity(13.5f);
                existingDrop.ConfigureTiming(0.55f, 9.0f, 12f);
                EditorUtility.SetDirty(existingDrop);
            }
        }

        RuntimeAnimatorController playerCtrl = BuildOrUpdatePlayerAnimator();
        SetupPlayerCharacter(player, playerCtrl);

        Vector3 start = player.transform.position;
        Bounds course = new Bounds(start, Vector3.zero);
        var hazards = new List<Renderer>();
        int staticCount = 0;

        foreach (Renderer r in allRenderers)
        {
            if (r == null || !r.enabled) continue;
            GameObject go = r.gameObject;
            if (go != ground && go.activeInHierarchy) course.Encapsulate(r.bounds);
            if (go.GetComponent<obejecthit>() != null) hazards.Add(r);
            if (IsStaticEnvironment(go, player))
            {
                StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go);
                flags |= StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
                GameObjectUtility.SetStaticEditorFlags(go, flags);
                staticCount++;
            }
        }
        course.Expand(new Vector3(16f, 0f, 16f));

        int newObstacleCount = CreateExtendedParkour(groundBounds.max.y, outerWallMat, innerWallMat, wallTrimMat, trimRoot.transform, ref staticCount, ref decoratedWalls, out Bounds newCourseBounds);
        course.Encapsulate(newCourseBounds);
        Physics.SyncTransforms();

        Vector3 finishPos = new Vector3(-10.0f, groundBounds.max.y, 152.0f);
        CreateFinish(finishPos);

        Vector3 chestPos = trapTrigger != null
            ? new Vector3(trapTrigger.transform.position.x, groundBounds.max.y, trapTrigger.transform.position.z + 0.85f)
            : new Vector3(2.27f, groundBounds.max.y, 0.85f);
        CreateChest(chestPos, trapTrigger);

        int buildingCount = CreateBackgroundBuildings(groundBounds.max.y, out List<Bounds> buildingBounds, ref staticCount);
        int treeCount = CreateDecor(groundBounds, course, finishPos, start, chestPos, buildingBounds, dekorLayer);

        GameObject systems = new GameObject(SunumSabitleri.SistemlerAdi);
        systems.AddComponent<GameManager>();
        systems.AddComponent<GameHUD>();
        systems.AddComponent<VisibilityCullingManager>();
        systems.AddComponent<LodDebugController>();

        mainCam.useOcclusionCulling = true;
        if (mainCam.GetComponent<CameraLayerCulling>() == null) mainCam.gameObject.AddComponent<CameraLayerCulling>();
        if (cmFollow != null && cmFollow.GetComponent<CameraOrbitController>() == null)
        {
            cmFollow.gameObject.AddComponent<CameraOrbitController>();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Sunum] Kurulum tamam. Toon materyal: " + upgradedMats
                  + ", Gizlenen küp: " + hiddenPlaceholders
                  + ", Dekorlu duvar: " + decoratedWalls
                  + ", Yeni engel: " + newObstacleCount
                  + ", Bina: " + buildingCount
                  + ", Statik nesne: " + staticCount
                  + ", LOD ağaç: " + treeCount
                  + ", Ground maxZ: " + groundBounds.max.z.ToString("0.0")
                  + ", Bitiş: " + finishPos
                  + ", Sandık: " + chestPos);
    }

    static int UpgradeAllMaterialsToToon()
    {
        string toonPath = AssetDatabase.GUIDToAssetPath(GuidToonShader);
        Shader toon = string.IsNullOrEmpty(toonPath) ? null : AssetDatabase.LoadAssetAtPath<Shader>(toonPath);
        if (toon == null) throw new System.Exception("[Sunum] Toon shader bulunamadı: " + GuidToonShader);

        int count = 0;
        // Blink FREE Low Poly Human materials
        ApplyToonStyle(LoadMaterial(GuidMatArmor), toon, Color.white, LoadTexture(GuidTexArmor), true); count++;
        ApplyToonStyle(LoadMaterial(GuidMatBody), toon, new Color(0.76f, 0.56f, 0.44f, 1f), null, false); count++;
        ApplyToonStyle(LoadMaterial(GuidMatEyes), toon, new Color(0.08f, 0.09f, 0.12f, 1f), null, true); count++;
        ApplyToonStyle(LoadMaterial(GuidMatHair), toon, new Color(0.22f, 0.17f, 0.28f, 1f), null, false); count++;
        ApplyToonStyle(LoadMaterial(GuidMatUnderwear), toon, new Color(0.52f, 0.37f, 0.24f, 1f), null, false); count++;

        // Building Apartment materials
        ApplyToonStyle(LoadMaterial(GuidMatBuilding10), toon, Color.white, LoadTexture(GuidTexBuilding10), false); count++;
        ApplyToonStyle(LoadMaterial(GuidMatBuilding14), toon, Color.white, LoadTexture(GuidTexBuilding13), false); count++;

        // Project materials
        string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/materyaller" });
        foreach (string g in matGuids)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
            if (mat == null || mat.name == "gri") continue;
            Color c = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
            bool isGold = mat.name == "sarı";
            ApplyToonStyle(mat, toon, c, null, isGold);
            count++;
        }

        // Real Materials vol.10 - Patterns wall materials
        count += ConfigureWallPatternMaterials(toon);

        return count;
    }

    static int ConfigureWallPatternMaterials(Shader toon)
    {
        EnsureFolder(WallGeneratedFolder);

        Material outerMat = LoadMaterial(GuidGri);
        ApplyPatternToonMaterial(
            outerMat, toon,
            new Color(0.86f, 0.88f, 0.92f, 1f),
            LoadTexture(GuidTexPattern08D),
            LoadTexture(GuidTexPattern08N),
            bumpScale: 1.15f, smoothness: 0.35f, metallic: 0.12f);

        Material innerMat = GetOrCreateMaterial(InnerWallMatPath, toon);
        ApplyPatternToonMaterial(
            innerMat, toon,
            new Color(0.80f, 0.84f, 0.90f, 1f),
            LoadTexture(GuidTexPattern01D),
            LoadTexture(GuidTexPattern01N),
            bumpScale: 1.15f, smoothness: 0.32f, metallic: 0.10f);

        Material trimMat = GetOrCreateMaterial(WallTrimMatPath, toon);
        ApplyPatternToonMaterial(
            trimMat, toon,
            new Color(0.36f, 0.39f, 0.45f, 1f),
            LoadTexture(GuidTexPattern06D),
            LoadTexture(GuidTexPattern06N),
            bumpScale: 1.0f, smoothness: 0.45f, metallic: 0.25f);

        return 3;
    }

    static Material GetOrCreateMaterial(string assetPath, Shader shader)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat != null) return mat;
        mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, assetPath);
        return mat;
    }

    static void ApplyPatternToonMaterial(Material mat, Shader toon, Color baseColor, Texture baseMap, Texture normalMap, float bumpScale, float smoothness, float metallic)
    {
        ApplyToonStyle(mat, toon, baseColor, baseMap, true);
        mat.SetTexture("_BumpMap", normalMap);
        mat.SetFloat("_BumpScale", bumpScale);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        mat.SetColor("_SpecularColor", new Color(0.75f, 0.78f, 0.85f, 1f));
        mat.SetColor("_MiddleTint", new Color(0.78f, 0.80f, 0.86f, 1f));
        mat.SetColor("_ShadowTint", new Color(0.45f, 0.48f, 0.56f, 1f));
        EditorUtility.SetDirty(mat);
    }

    static void ApplyToonStyle(Material mat, Shader toon, Color baseColor, Texture baseMap, bool glossy)
    {
        mat.shader = toon;
        mat.SetTexture("_BaseMap", baseMap);
        mat.SetTextureScale("_BaseMap", Vector2.one);
        mat.SetTextureOffset("_BaseMap", Vector2.zero);
        mat.SetTexture("_BumpMap", null);
        mat.SetFloat("_BumpScale", 1f);
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Surface", 0f);
        mat.SetFloat("_Cull", 2f);
        mat.SetFloat("_AlphaClip", 0f);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.SetFloat("_ReceiveShadows", 1f);
        mat.EnableKeyword("_RECEIVE_SHADOWS_ON");
        mat.SetFloat("_UseSecondThreshold", 1f);
        mat.EnableKeyword("_USE_SECOND_THRESHOLD");
        mat.SetVector("_DiffuseThresholds", new Vector4(-0.21f, -0.20f, 0.45f, 0.48f));
        mat.SetVector("_ShadowThresholds", new Vector4(0.10f, 0.13f, 0f, 0f));
        mat.SetColor("_LightTint", Color.white);
        mat.SetColor("_MiddleTint", new Color(0.76f, 0.78f, 0.85f, 1f));
        mat.SetColor("_ShadowTint", new Color(0.42f, 0.45f, 0.56f, 1f));
        mat.SetFloat("_GIStrength", 1f);
        mat.SetFloat("_Smoothness", glossy ? 0.5f : 0.05f);
        mat.SetFloat("_Metallic", 0f);
        mat.SetColor("_SpecularColor", glossy ? new Color(0.9f, 0.9f, 0.9f, 1f) : Color.black);
        mat.SetVector("_SpecularThresholds", new Vector4(0.01f, 0.03f, 0f, 0f));
        mat.SetColor("_RimColor", new Color(1f, 1f, 1f, 1f));
        mat.SetVector("_RimThresholds", new Vector4(0.72f, 0.76f, 0f, 0f));
        mat.SetFloat("_RimExtension", 0.25f);
        EditorUtility.SetDirty(mat);
    }

    static void ConfigureToonOutlines(Scene scene, int dekorLayer)
    {
        EnsureOutlineFeatureOnRenderer("Assets/Settings/PC_Renderer.asset");
        EnsureOutlineFeatureOnRenderer("Assets/Settings/Mobile_Renderer.asset");

        Volume globalVol = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Volume v in root.GetComponentsInChildren<Volume>(true))
            {
                if (v.name == "Global Volume" || v.isGlobal)
                {
                    globalVol = v;
                    break;
                }
            }
            if (globalVol != null) break;
        }
        if (globalVol == null || globalVol.sharedProfile == null)
        {
            Debug.LogWarning("[Sunum] Global Volume veya profile bulunamadı; outline override atlandı.");
            return;
        }

        VolumeProfile profile = globalVol.sharedProfile;
        if (!profile.TryGet(out OutlineSettings outline))
        {
            outline = profile.Add<OutlineSettings>(true);
            if (!AssetDatabase.Contains(outline))
            {
                AssetDatabase.AddObjectToAsset(outline, profile);
            }
        }

        outline.active = true;
        outline.renderPassEvent.Override(PostProcessRenderPassEvent.BeforeURPPostProcessing);
        outline.outlineType.Override(OutlineType.HighQualityObjectMaskOutlines);
        outline.outlineColor.Override(new Color(0.08f, 0.08f, 0.12f, 1f));
        outline.objectMask.Override((1 << 0) | (1 << dekorLayer));
        outline.lightModes.Override(new List<LightModeType>
        {
            LightModeType.UniversalForwardOnly,
            LightModeType.UniversalForward
        });
        outline.maskedOutlineThickness.Override(2);
        outline.maskedOutlineSmoothing.Override(1.8f);
        outline.outlineDrawSides.Override(DrawSides.Outside);
        outline.outlineFadeStart.Override(70f);
        outline.outlineFadeEnd.Override(115f);
        EditorUtility.SetDirty(outline);
        EditorUtility.SetDirty(profile);
    }

    static void EnsureOutlineFeatureOnRenderer(string rendererPath)
    {
        ScriptableRendererData rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendererPath);
        if (rendererData == null) return;

        foreach (ScriptableRendererFeature existing in rendererData.rendererFeatures)
        {
            if (existing is OutlineFeature)
            {
                existing.SetActive(true);
                EditorUtility.SetDirty(existing);
                EditorUtility.SetDirty(rendererData);
                return;
            }
        }

        OutlineFeature feature = ScriptableObject.CreateInstance<OutlineFeature>();
        feature.name = "Outlines";
        feature.SetActive(true);
        AssetDatabase.AddObjectToAsset(feature, rendererData);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId);

        SerializedObject so = new SerializedObject(rendererData);
        SerializedProperty featuresProp = so.FindProperty("m_RendererFeatures");
        SerializedProperty mapProp = so.FindProperty("m_RendererFeatureMap");
        int idx = featuresProp.arraySize;
        featuresProp.InsertArrayElementAtIndex(idx);
        featuresProp.GetArrayElementAtIndex(idx).objectReferenceValue = feature;
        mapProp.InsertArrayElementAtIndex(idx);
        mapProp.GetArrayElementAtIndex(idx).longValue = localId;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rendererData);
    }

    static RuntimeAnimatorController BuildOrUpdatePlayerAnimator()
    {
        EnsureFolder(GeneratedFolder);
        AnimationClip idleClip = LoadClip(GuidAnimIdle, "Idle");
        AnimationClip runClip = LoadClip(GuidAnimRun, "RunForward");
        AnimationClip deathClip = LoadClip(GuidAnimDeath, "Death");

        if (idleClip == null || runClip == null || deathClip == null)
            throw new System.Exception("[Sunum] Blink animasyon klipleri (Idle/RunForward/Death) yüklenemedi.");

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerAnimatorPath) != null)
        {
            AssetDatabase.DeleteAsset(PlayerAnimatorPath);
        }

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(PlayerAnimatorPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("IsDead", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle");
        idleState.motion = idleClip;
        sm.defaultState = idleState;

        AnimatorState runState = sm.AddState("Run");
        runState.motion = runClip;

        AnimatorState deathState = sm.AddState("Death");
        deathState.motion = deathClip;

        AnimatorStateTransition toRun = idleState.AddTransition(runState);
        toRun.hasExitTime = false;
        toRun.duration = 0.12f;
        toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        AnimatorStateTransition toIdle = runState.AddTransition(idleState);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.12f;
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        AnimatorStateTransition toDeath = sm.AddAnyStateTransition(deathState);
        toDeath.hasExitTime = false;
        toDeath.canTransitionToSelf = false;
        toDeath.duration = 0.1f;
        toDeath.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");

        AnimatorStateTransition revive = deathState.AddTransition(idleState);
        revive.hasExitTime = false;
        revive.duration = 0.05f;
        revive.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    static AnimationClip LoadClip(string fbxGuid, string clipName)
    {
        string path = AssetDatabase.GUIDToAssetPath(fbxGuid);
        if (string.IsNullOrEmpty(path)) return null;
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        AnimationClip fallback = null;
        foreach (Object obj in assets)
        {
            if (obj is AnimationClip clip)
            {
                if (clip.name == clipName) return clip;
                if (fallback == null && !clip.name.StartsWith("__preview__") && clip.name != "tpose")
                    fallback = clip;
            }
        }
        return fallback;
    }

    static void SetupPlayerCharacter(GameObject player, RuntimeAnimatorController ctrl)
    {
        Transform oldModel = player.transform.Find(SunumSabitleri.KarakterModelAdi);
        if (oldModel != null) Object.DestroyImmediate(oldModel.gameObject);

        MeshRenderer rootMr = player.GetComponent<MeshRenderer>();
        if (rootMr != null) rootMr.enabled = false;

        BoxCollider box = player.GetComponent<BoxCollider>();
        if (box != null)
        {
            box.center = new Vector3(0f, 0.45f, 0f);
            box.size = new Vector3(0.8f, 1.7f, 0.8f);
        }

        string prefabPath = AssetDatabase.GUIDToAssetPath(GuidHumanPrefab);
        GameObject humanPrefab = string.IsNullOrEmpty(prefabPath) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (humanPrefab == null) throw new System.Exception("[Sunum] HumanMale_Character_FREE prefab bulunamadı.");

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(humanPrefab, player.transform);
        model.name = SunumSabitleri.KarakterModelAdi;
        model.transform.localPosition = new Vector3(0f, -0.46f, 0f);
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        var enableParts = new HashSet<string> { "Starter_Chest", "Starter_Pants", "Starter_Boots" };
        var disableParts = new HashSet<string>
        {
            "Chest", "Legs", "Feet", "Underwear",
            "PlateSet1_Helmet", "PlateSet1_Chest", "PlateSet1_Shoulders",
            "PlateSet1_Gloves", "PlateSet1_Pants", "PlateSet1_Boots"
        };

        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
        {
            if (enableParts.Contains(t.name)) t.gameObject.SetActive(true);
            else if (disableParts.Contains(t.name)) t.gameObject.SetActive(false);
        }

        Animator anim = model.GetComponent<Animator>();
        if (anim == null) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        PlayerVisualController pvc = player.GetComponent<PlayerVisualController>();
        if (pvc == null) pvc = player.AddComponent<PlayerVisualController>();
        pvc.Configure(model.transform, anim);
    }

    static int CreateBackgroundBuildings(float groundY, out List<Bounds> buildingBounds, ref int staticCount)
    {
        buildingBounds = new List<Bounds>();

        GameObject apt10 = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(GuidBuilding10Prefab));
        GameObject apt13 = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(GuidBuilding13Prefab));
        if (apt10 == null || apt13 == null)
            throw new System.Exception("[Sunum] Building Apartment prefabları bulunamadı.");

        BuildingPlacement[] placements =
        {
            // South behind wall 3 (Z = -19.28)
            new BuildingPlacement(-14.0f, groundY, -28.5f,   0f, 1.45f, false),
            new BuildingPlacement(  1.0f, groundY, -28.5f, 180f, 1.50f, true),
            new BuildingPlacement( 15.0f, groundY, -28.5f,   0f, 1.40f, false),

            // West behind wall 4 (3) (X = -17.91)
            new BuildingPlacement(-27.5f, groundY, -12.0f,  90f, 1.45f, true),
            new BuildingPlacement(-27.5f, groundY,   4.0f,  90f, 1.40f, false),
            new BuildingPlacement(-27.5f, groundY,  22.0f, 270f, 1.50f, true),
            new BuildingPlacement(-27.5f, groundY,  38.0f,  90f, 1.40f, false),
            new BuildingPlacement(-27.5f, groundY,  54.0f,  90f, 1.45f, true),

            // East of north spinner corridor (wall 4 at X = -2.11)
            new BuildingPlacement(  8.5f, groundY,  28.0f, 270f, 1.45f, false),
            new BuildingPlacement(  8.5f, groundY,  43.0f, 270f, 1.50f, true),
            new BuildingPlacement(  8.5f, groundY,  57.0f, 270f, 1.40f, false),

            // Behind east start walls (X = 45.2, Z <= 12.0)
            new BuildingPlacement( 54.5f, groundY,  -4.0f, 270f, 1.45f, false),
            new BuildingPlacement( 54.5f, groundY,  10.0f, 270f, 1.50f, true),
            new BuildingPlacement( 34.0f, groundY,  22.0f, 180f, 1.40f, false),

            // West flanking extended parkour (X = -27.5)
            new BuildingPlacement(-27.5f, groundY,  76.0f,  90f, 1.45f, false),
            new BuildingPlacement(-27.5f, groundY, 108.0f, 270f, 1.50f, true),
            new BuildingPlacement(-27.5f, groundY, 140.0f,  90f, 1.45f, false),

            // East flanking extended parkour (X = 8.5)
            new BuildingPlacement(  8.5f, groundY,  76.0f, 270f, 1.50f, true),
            new BuildingPlacement(  8.5f, groundY, 108.0f, 270f, 1.45f, false),
            new BuildingPlacement(  8.5f, groundY, 140.0f, 270f, 1.50f, true),

            // North behind finish wall (Z = 169)
            new BuildingPlacement(-16.0f, groundY, 169.0f, 180f, 1.45f, false),
            new BuildingPlacement( -3.5f, groundY, 169.0f, 180f, 1.50f, true)
        };

        GameObject root = new GameObject(SunumSabitleri.BinalarKokAdi);
        int count = 0;

        foreach (BuildingPlacement pl in placements)
        {
            GameObject prefab = pl.Use13 ? apt13 : apt10;
            GameObject b = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            PrefabUtility.UnpackPrefabInstance(b, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            b.name = (pl.Use13 ? "Bina_Tip13_" : "Bina_Tip10_") + count.ToString("00");
            b.transform.position = pl.Pos;
            b.transform.rotation = Quaternion.Euler(0f, pl.RotY, 0f);
            b.transform.localScale = Vector3.one * pl.Scale;

            Animator anim = b.GetComponent<Animator>();
            if (anim != null) Object.DestroyImmediate(anim);

            bool hasBounds = false;
            Bounds combined = new Bounds(pl.Pos, Vector3.zero);
            foreach (Renderer r in b.GetComponentsInChildren<Renderer>(true))
            {
                StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
                flags |= StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags);
                staticCount++;

                if (!hasBounds) { combined = r.bounds; hasBounds = true; }
                else combined.Encapsulate(r.bounds);
            }

            if (hasBounds)
            {
                combined.Expand(new Vector3(4f, 20f, 4f));
                buildingBounds.Add(combined);
            }
            count++;
        }

        return count;
    }

    static int CreateExtendedParkour(float groundY, Material outerWallMat, Material innerWallMat, Material wallTrimMat, Transform trimRoot, ref int staticCount, ref int decoratedWalls, out Bounds newCourseBounds)
    {
        Material red = LoadMaterial(GuidKirmizi);
        Material purple = LoadMaterial(GuidMor);
        Material brown = LoadMaterial(GuidKahverengi);

        GameObject root = new GameObject(SunumSabitleri.YeniParkurKokAdi);
        int obstacles = 0;
        float wallCenterY = groundY + WallHeight * 0.5f;

        // Dış koridor uzatma duvarları (mevcut koridor X=-17.91 ve X=-2.11 devamı).
        CreateStaticWall(root.transform, "Koridor_Duvar_Sol", new Vector3(-17.91f, wallCenterY, 111.5f), new Vector3(1.04f, WallHeight, 94.0f), groundY, outerWallMat, innerWallMat, wallTrimMat, trimRoot, ref staticCount, ref decoratedWalls);
        CreateStaticWall(root.transform, "Koridor_Duvar_Sag", new Vector3(-2.11f, wallCenterY, 110.5f), new Vector3(1.04f, WallHeight, 96.0f), groundY, outerWallMat, innerWallMat, wallTrimMat, trimRoot, ref staticCount, ref decoratedWalls);
        CreateStaticWall(root.transform, "Koridor_Duvar_Kuzey", new Vector3(-10.0f, wallCenterY, 158.5f), new Vector3(16.8f, WallHeight, 1.04f), groundY, outerWallMat, innerWallMat, wallTrimMat, trimRoot, ref staticCount, ref decoratedWalls);

        // Etap A — Kayan Bariyer Geçidi (Z = 69, 75, 81)
        CreateMovingBlock(root.transform, "Kayan_Engel_1", new Vector3(-10.0f, 0.65f, 69.0f), new Vector3(6.0f, 1.3f, 0.85f), red, new Vector3(3.8f, 0f, 0f), 1.9f, 0f); obstacles++;
        CreateMovingBlock(root.transform, "Kayan_Engel_2", new Vector3(-10.0f, 0.65f, 75.0f), new Vector3(6.0f, 1.3f, 0.85f), red, new Vector3(3.8f, 0f, 0f), 2.1f, 3.14f); obstacles++;
        CreateMovingBlock(root.transform, "Kayan_Engel_3", new Vector3(-10.0f, 0.65f, 81.0f), new Vector3(6.0f, 1.3f, 0.85f), red, new Vector3(3.8f, 0f, 0f), 2.0f, 1.57f); obstacles++;

        // Etap B — Dar Slalom + Yakınlık Tetikli Düşen Bloklar (Z = 89..103)
        CreateStaticWall(root.transform, "Slalom_Duvar_1", new Vector3(-12.3f, wallCenterY, 89.0f), new Vector3(10.2f, WallHeight, 1.04f), groundY, outerWallMat, innerWallMat, wallTrimMat, trimRoot, ref staticCount, ref decoratedWalls); obstacles++;
        CreateStaticWall(root.transform, "Slalom_Duvar_2", new Vector3(-7.7f, wallCenterY, 96.0f), new Vector3(10.2f, WallHeight, 1.04f), groundY, outerWallMat, innerWallMat, wallTrimMat, trimRoot, ref staticCount, ref decoratedWalls); obstacles++;
        CreateStaticWall(root.transform, "Slalom_Ada", new Vector3(-10.0f, wallCenterY, 103.0f), new Vector3(6.4f, WallHeight, 1.8f), groundY, outerWallMat, innerWallMat, wallTrimMat, trimRoot, ref staticCount, ref decoratedWalls); obstacles++;

        CreateProximityDropper(root.transform, "Dusen_Tuzak_1", new Vector3(-5.0f, groundY + 9.0f, 92.5f), new Vector3(2.1f, 0.9f, 2.1f), purple, 13.5f); obstacles++;
        CreateProximityDropper(root.transform, "Dusen_Tuzak_2", new Vector3(-15.0f, groundY + 9.0f, 99.5f), new Vector3(2.1f, 0.9f, 2.1f), purple, 13.5f); obstacles++;

        // Etap C — Çift Dönen Pervane & Süpürücü (Z = 117, 125)
        CreateSpinnerBar(root.transform, "Donen_Pervane_Sol", new Vector3(-13.6f, 0.52f, 117.0f), new Vector3(6.6f, 1.0f, 0.72f), brown, 0f, 1.45f, 0f); obstacles++;
        CreateSpinnerBar(root.transform, "Donen_Pervane_Sag", new Vector3(-6.4f, 0.52f, 117.0f), new Vector3(6.6f, 1.0f, 0.72f), brown, 0f, -1.45f, 0f); obstacles++;
        CreateSpinnerBar(root.transform, "Donen_Supurucu", new Vector3(-10.0f, 0.52f, 125.0f), new Vector3(10.5f, 1.0f, 0.72f), brown, 0f, -1.6f, 0f); obstacles++;

        // Etap D — Son Kıskaç Kapıları (Z = 135, 142)
        CreateMovingBlock(root.transform, "Kiskac_1_Sol", new Vector3(-14.0f, 0.75f, 135.0f), new Vector3(3.4f, 1.5f, 1.1f), red, new Vector3(1.8f, 0f, 0f), 2.3f, 0f); obstacles++;
        CreateMovingBlock(root.transform, "Kiskac_1_Sag", new Vector3(-6.0f, 0.75f, 135.0f), new Vector3(3.4f, 1.5f, 1.1f), red, new Vector3(-1.8f, 0f, 0f), 2.3f, 0f); obstacles++;
        CreateMovingBlock(root.transform, "Kiskac_2_Sol", new Vector3(-14.0f, 0.75f, 142.0f), new Vector3(3.4f, 1.5f, 1.1f), red, new Vector3(1.8f, 0f, 0f), 2.5f, 3.14f); obstacles++;
        CreateMovingBlock(root.transform, "Kiskac_2_Sag", new Vector3(-6.0f, 0.75f, 142.0f), new Vector3(3.4f, 1.5f, 1.1f), red, new Vector3(-1.8f, 0f, 0f), 2.5f, 3.14f); obstacles++;

        newCourseBounds = new Bounds(new Vector3(-10.0f, 2.0f, 110.0f), new Vector3(30.0f, 10.0f, 112.0f));
        return obstacles;
    }

    static void CreateStaticWall(Transform parent, string name, Vector3 pos, Vector3 scale, float groundY, Material outerWallMat, Material innerWallMat, Material wallTrimMat, Transform trimRoot, ref int staticCount, ref int decoratedWalls)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.AddComponent<obejecthit>();
        StaticEditorFlags flags = StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
        GameObjectUtility.SetStaticEditorFlags(go, flags);
        staticCount++;

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        DecorateWallMeshAndTrim(mr, groundY, outerWallMat, innerWallMat, wallTrimMat, trimRoot);
        decoratedWalls++;
    }

    static void UpdateWallPrefabHeight()
    {
        string prefabPath = AssetDatabase.GUIDToAssetPath(GuidWallPrefab);
        if (string.IsNullOrEmpty(prefabPath)) return;

        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            Vector3 lp = prefabRoot.transform.localPosition;
            Vector3 ls = prefabRoot.transform.localScale;
            prefabRoot.transform.localPosition = new Vector3(lp.x, WallHeight * 0.5f, lp.z);
            prefabRoot.transform.localScale = new Vector3(ls.x, WallHeight, ls.z);
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    static bool IsGrayWall(MeshRenderer mr, Material outerWallMat, Material innerWallMat, GameObject ground, GameObject player)
    {
        if (mr == null || !mr.enabled) return false;
        Material shared = mr.sharedMaterial;
        if (shared != outerWallMat && shared != innerWallMat) return false;
        GameObject go = mr.gameObject;
        if (go == ground || go.transform.IsChildOf(player.transform)) return false;
        if (PlaceholderBackdropCubes.Contains(go.name)) return false;
        if (go.GetComponentInParent<Rigidbody>(true) != null) return false;
        if (go.GetComponentInParent<spinner>(true) != null) return false;
        if (go.GetComponentInParent<MovingObstacle>(true) != null) return false;
        if (go.GetComponentInParent<dropper>(true) != null) return false;
        if (go.GetComponentInParent<flyatplayer>(true) != null) return false;
        return true;
    }

    static void UpgradeAndDecorateWall(MeshRenderer mr, float groundY, Material outerWallMat, Material innerWallMat, Material wallTrimMat, Transform trimRoot)
    {
        Transform t = mr.transform;
        float parentScaleY = t.parent != null ? Mathf.Max(0.0001f, Mathf.Abs(t.parent.lossyScale.y)) : 1f;
        Vector3 ls = t.localScale;
        t.localScale = new Vector3(ls.x, WallHeight / parentScaleY, ls.z);
        Vector3 wp = t.position;
        t.position = new Vector3(wp.x, groundY + WallHeight * 0.5f, wp.z);

        DecorateWallMeshAndTrim(mr, groundY, outerWallMat, innerWallMat, wallTrimMat, trimRoot);

        if (PrefabUtility.IsPartOfPrefabInstance(t))
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            PrefabUtility.RecordPrefabInstancePropertyModifications(mr);
            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf != null) PrefabUtility.RecordPrefabInstancePropertyModifications(mf);
        }
        EditorUtility.SetDirty(t);
        EditorUtility.SetDirty(mr);
        EditorUtility.SetDirty(mr.gameObject);
    }

    static void DecorateWallMeshAndTrim(MeshRenderer mr, float groundY, Material outerWallMat, Material innerWallMat, Material wallTrimMat, Transform trimRoot)
    {
        Transform t = mr.transform;
        Vector3 worldSize = new Vector3(
            Mathf.Max(0.1f, Mathf.Abs(t.lossyScale.x)),
            WallHeight,
            Mathf.Max(0.1f, Mathf.Abs(t.lossyScale.z)));

        bool isOuterOrLong = Mathf.Max(worldSize.x, worldSize.z) >= 14f || mr.name.StartsWith("Koridor_Duvar");
        mr.sharedMaterial = isOuterOrLong ? outerWallMat : innerWallMat;

        MeshFilter mf = mr.GetComponent<MeshFilter>();
        if (mf != null)
        {
            mf.sharedMesh = GetOrCreateWallBoxMesh(worldSize, WallTileMeters, "Duvar_Box");
            EditorUtility.SetDirty(mf);
        }

        Vector3 trimSize = new Vector3(worldSize.x + WallTrimOverhang, WallTrimHeight, worldSize.z + WallTrimOverhang);
        GameObject trim = new GameObject(mr.name + "_Ust");
        trim.transform.SetParent(trimRoot, false);
        trim.transform.position = new Vector3(t.position.x, groundY + WallHeight + WallTrimHeight * 0.5f, t.position.z);
        trim.transform.rotation = t.rotation;
        trim.transform.localScale = trimSize;
        trim.AddComponent<MeshFilter>().sharedMesh = GetOrCreateWallBoxMesh(trimSize, 2.0f, "Duvar_Trim");
        MeshRenderer trimMr = trim.AddComponent<MeshRenderer>();
        trimMr.sharedMaterial = wallTrimMat;
        trimMr.shadowCastingMode = ShadowCastingMode.On;
        trimMr.receiveShadows = true;
        GameObjectUtility.SetStaticEditorFlags(trim, StaticEditorFlags.OccludeeStatic);
    }

    static Mesh GetOrCreateWallBoxMesh(Vector3 worldSize, float tileMeters, string prefix)
    {
        EnsureFolder(WallGeneratedFolder);
        int rx = Mathf.Max(1, Mathf.RoundToInt(worldSize.x * 10f));
        int ry = Mathf.Max(1, Mathf.RoundToInt(worldSize.y * 10f));
        int rz = Mathf.Max(1, Mathf.RoundToInt(worldSize.z * 10f));
        string name = prefix + "_" + rx + "_" + ry + "_" + rz;
        string path = WallGeneratedFolder + "/" + name + ".asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;

        Vector3 roundedSize = new Vector3(rx * 0.1f, ry * 0.1f, rz * 0.1f);
        Mesh mesh = BuildWallBoxMesh(roundedSize, tileMeters);
        mesh.name = name;
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static Mesh BuildWallBoxMesh(Vector3 worldSize, float tileMeters)
    {
        float ux = worldSize.x / tileMeters;
        float uy = worldSize.y / tileMeters;
        float uz = worldSize.z / tileMeters;

        var vertices = new List<Vector3>(24);
        var normals = new List<Vector3>(24);
        var uvs = new List<Vector2>(24);
        var triangles = new List<int>(36);

        void AddFace(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 n, float u, float v)
        {
            int idx = vertices.Count;
            vertices.Add(p0); vertices.Add(p1); vertices.Add(p2); vertices.Add(p3);
            normals.Add(n); normals.Add(n); normals.Add(n); normals.Add(n);
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(0f, v));
            uvs.Add(new Vector2(u, v));
            uvs.Add(new Vector2(u, 0f));
            triangles.Add(idx); triangles.Add(idx + 1); triangles.Add(idx + 2);
            triangles.Add(idx); triangles.Add(idx + 2); triangles.Add(idx + 3);
        }

        // Front (+Z) & Back (-Z)
        AddFace(new Vector3(0.5f, -0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-0.5f, -0.5f, 0.5f), Vector3.forward, ux, uy);
        AddFace(new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f), Vector3.back, ux, uy);

        // Right (+X) & Left (-X)
        AddFace(new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f), Vector3.right, uz, uy);
        AddFace(new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(-0.5f, -0.5f, -0.5f), Vector3.left, uz, uy);

        // Top (+Y) & Bottom (-Y)
        AddFace(new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0.5f, 0.5f, -0.5f), Vector3.up, ux, uz);
        AddFace(new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, 0.5f), Vector3.down, ux, uz);

        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    static void CreateMovingBlock(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 offset, float speed, float phase)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        go.AddComponent<obejecthit>();
        MovingObstacle mo = go.AddComponent<MovingObstacle>();
        mo.Configure(offset, speed, phase, true);
    }

    static void CreateProximityDropper(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, float triggerDist)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = 5f;
        rb.useGravity = false;
        go.AddComponent<obejecthit>();
        dropper dr = go.AddComponent<dropper>();
        dr.ConfigureProximity(triggerDist);
        dr.ConfigureTiming(0.55f, 9.0f, 12f);
    }

    static void CreateSpinnerBar(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, float xAngle, float yAngle, float zAngle)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        go.AddComponent<obejecthit>();
        spinner sp = go.AddComponent<spinner>();
        SerializedObject so = new SerializedObject(sp);
        so.FindProperty("xAngle").floatValue = xAngle;
        so.FindProperty("yAngle").floatValue = yAngle;
        so.FindProperty("zAngle").floatValue = zAngle;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static bool IsStaticEnvironment(GameObject go, GameObject player)
    {
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr == null || !mr.enabled) return false;
        if (go.transform.IsChildOf(player.transform)) return false;
        if (PlaceholderBackdropCubes.Contains(go.name)) return false;
        if (go.GetComponentInParent<Rigidbody>(true) != null) return false;
        if (go.GetComponentInParent<spinner>(true) != null) return false;
        if (go.GetComponentInParent<MovingObstacle>(true) != null) return false;
        if (go.GetComponentInParent<dropper>(true) != null) return false;
        if (go.GetComponentInParent<flyatplayer>(true) != null) return false;
        if (go.GetComponentInParent<triggerproje>(true) != null) return false;
        if (go.GetComponentInParent<FinishZone>(true) != null) return false;
        if (go.GetComponentInParent<ChestTrap>(true) != null) return false;
        if (go.GetComponentInParent<LODGroup>(true) != null) return false;
        return true;
    }

    static Vector3 ComputeFinishPosition(List<Renderer> hazards, Vector3 start, Bounds ground)
    {
        Vector3 far = start + Vector3.forward * 20f;
        float best = -1f;
        foreach (Renderer r in hazards)
        {
            Vector3 c = r.bounds.center;
            float d = FlatDistance(c, start);
            if (d > best) { best = d; far = c; }
        }
        Vector3 dir = far - start;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
        dir.Normalize();
        Vector3 pos = far + dir * 6f;
        pos.x = Mathf.Clamp(pos.x, ground.min.x + 4f, ground.max.x - 4f);
        pos.z = Mathf.Clamp(pos.z, ground.min.z + 4f, ground.max.z - 4f);
        pos.y = ground.max.y;
        return pos;
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    static void CreateFinish(Vector3 pos)
    {
        GameObject root = new GameObject(SunumSabitleri.BitisAdi);
        root.transform.position = pos;
        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.5f, 0f);
        trigger.size = new Vector3(5f, 3f, 5f);
        root.AddComponent<FinishZone>();

        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Zemin", new Vector3(0f, 0.05f, 0f), new Vector3(5f, 0.1f, 5f), LoadMaterial(GuidYesil));
        CreatePrimitivePart(root.transform, PrimitiveType.Cylinder, "Direk", new Vector3(2.3f, 2f, 2.3f), new Vector3(0.15f, 2f, 0.15f), LoadMaterial(GuidBeyaz));
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Bayrak", new Vector3(2.95f, 3.5f, 2.3f), new Vector3(1.2f, 0.7f, 0.05f), LoadMaterial(GuidKirmizi));
    }

    static void CreateChest(Vector3 pos, triggerproje trapTrigger)
    {
        Material wood = LoadMaterial(GuidKahverengi);
        Material gold = LoadMaterial(GuidSari);
        Material dark = LoadMaterial(GuidSiyah);
        Material ruby = LoadMaterial(GuidKirmizi);

        GameObject root = new GameObject(SunumSabitleri.SandikAdi);
        root.transform.position = pos;

        BoxCollider bodyCol = root.AddComponent<BoxCollider>();
        bodyCol.isTrigger = false;
        bodyCol.center = new Vector3(0f, 0.5f, 0f);
        bodyCol.size = new Vector3(1.5f, 1.0f, 0.96f);

        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "AltTaban", new Vector3(0f, 0.04f, 0f), new Vector3(1.56f, 0.08f, 1.00f), dark);
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Govde", new Vector3(0f, 0.34f, 0f), new Vector3(1.50f, 0.60f, 0.94f), wood);
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "AltKusak_Sol", new Vector3(-0.52f, 0.34f, 0f), new Vector3(0.14f, 0.62f, 0.98f), gold);
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "AltKusak_Sag", new Vector3(0.52f, 0.34f, 0f), new Vector3(0.14f, 0.62f, 0.98f), gold);
        CreatePrimitivePart(root.transform, PrimitiveType.Cylinder, "Hazine_Altin", new Vector3(0f, 0.62f, 0f), new Vector3(1.20f, 0.08f, 0.70f), gold);
        CreatePrimitivePart(root.transform, PrimitiveType.Sphere, "Hazine_Yakut", new Vector3(0f, 0.70f, -0.05f), new Vector3(0.28f, 0.22f, 0.28f), ruby);

        GameObject kapakPivot = new GameObject("KapakPivot");
        kapakPivot.transform.SetParent(root.transform, false);
        kapakPivot.transform.localPosition = new Vector3(0f, 0.64f, 0.45f);

        CreatePrimitivePart(kapakPivot.transform, PrimitiveType.Cube, "Kapak", new Vector3(0f, 0.14f, -0.45f), new Vector3(1.52f, 0.28f, 0.96f), wood);
        GameObject kapakUst = CreatePrimitivePartObj(kapakPivot.transform, PrimitiveType.Cylinder, "KapakUst", new Vector3(0f, 0.28f, -0.45f), new Vector3(0.34f, 0.75f, 0.94f), wood);
        kapakUst.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        CreatePrimitivePart(kapakPivot.transform, PrimitiveType.Cube, "KapakKusak_Sol", new Vector3(-0.52f, 0.20f, -0.45f), new Vector3(0.15f, 0.40f, 1.00f), gold);
        CreatePrimitivePart(kapakPivot.transform, PrimitiveType.Cube, "KapakKusak_Sag", new Vector3(0.52f, 0.20f, -0.45f), new Vector3(0.15f, 0.40f, 1.00f), gold);
        CreatePrimitivePart(kapakPivot.transform, PrimitiveType.Cube, "Kilit", new Vector3(0f, 0.02f, -0.95f), new Vector3(0.24f, 0.30f, 0.08f), gold);
        CreatePrimitivePart(kapakPivot.transform, PrimitiveType.Cube, "AnahtarDeligi", new Vector3(0f, 0.00f, -0.995f), new Vector3(0.07f, 0.12f, 0.02f), dark);

        GameObject lightGo = new GameObject("SandikIsigi");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.85f, -0.45f);
        Light pointLight = lightGo.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = new Color(1f, 0.85f, 0.35f);
        pointLight.intensity = 3.5f;
        pointLight.range = 8f;
        pointLight.shadows = LightShadows.None;

        ChestTrap ct = root.AddComponent<ChestTrap>();
        ct.Configure(kapakPivot.transform, trapTrigger);
    }

    static GameObject CreatePrimitivePartObj(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        Collider c = go.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static void CreatePrimitivePart(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material mat)
    {
        CreatePrimitivePartObj(parent, type, name, localPos, localScale, mat);
    }

    static int CreateDecor(Bounds ground, Bounds course, Vector3 finish, Vector3 start, Vector3 chest, List<Bounds> buildingBounds, int layer)
    {
        Mesh[] canopy =
        {
            GetOrCreateMesh("Agac_Tac_LOD0", () => BuildSphere(32, 24, CanopyRadius)),
            GetOrCreateMesh("Agac_Tac_LOD1", () => BuildSphere(14, 10, CanopyRadius)),
            GetOrCreateMesh("Agac_Tac_LOD2", () => BuildSphere(6, 4, CanopyRadius)),
        };
        Mesh[] trunk =
        {
            GetOrCreateMesh("Agac_Govde_LOD0", () => BuildCylinder(16, 0.25f, TrunkHeight)),
            GetOrCreateMesh("Agac_Govde_LOD1", () => BuildCylinder(8, 0.25f, TrunkHeight)),
            GetOrCreateMesh("Agac_Govde_LOD2", () => BuildCylinder(4, 0.25f, TrunkHeight)),
        };
        Material leaf = LoadMaterial(GuidYesil);
        Material bark = LoadMaterial(GuidKahverengi);

        GameObject root = new GameObject(SunumSabitleri.DekorKokAdi);
        root.layer = layer;
        var rng = new System.Random(20261221);
        const float inset = 4f;
        int count = 0;
        bool full = false;
        for (float x = ground.min.x + inset; x <= ground.max.x - inset && !full; x += TreeSpacing)
        {
            for (float z = ground.min.z + inset; z <= ground.max.z - inset; z += TreeSpacing)
            {
                float jx = (float)(rng.NextDouble() * 2.0 - 1.0) * TreeSpacing * 0.35f;
                float jz = (float)(rng.NextDouble() * 2.0 - 1.0) * TreeSpacing * 0.35f;
                float scale = Mathf.Lerp(0.8f, 1.4f, (float)rng.NextDouble());
                float yaw = (float)rng.NextDouble() * 360f;
                Vector3 p = new Vector3(x + jx, ground.max.y, z + jz);
                if (course.Contains(new Vector3(p.x, course.center.y, p.z))) continue;
                if (FlatDistance(p, finish) < 8f || FlatDistance(p, start) < 8f || FlatDistance(p, chest) < 8f) continue;

                bool hitsBuilding = false;
                foreach (Bounds b in buildingBounds)
                {
                    if (b.Contains(new Vector3(p.x, b.center.y, p.z)))
                    {
                        hitsBuilding = true;
                        break;
                    }
                }
                if (hitsBuilding) continue;

                CreateTree(root.transform, "Agac_" + count.ToString("000"), p, scale, yaw, canopy, trunk, leaf, bark, layer);
                count++;
                if (count >= MaxTrees) { full = true; break; }
            }
        }
        return count;
    }

    static void CreateTree(Transform parent, string name, Vector3 pos, float scale, float yaw, Mesh[] canopy, Mesh[] trunk, Material leaf, Material bark, int layer)
    {
        GameObject tree = new GameObject(name);
        tree.layer = layer;
        tree.transform.SetParent(parent, false);
        tree.transform.position = pos;
        tree.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        tree.transform.localScale = Vector3.one * scale;

        float[] heights = { 0.30f, 0.12f, 0.03f };
        var lods = new LOD[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject lodGo = new GameObject("LOD" + i);
            lodGo.layer = layer;
            lodGo.transform.SetParent(tree.transform, false);
            bool lowest = i == 2;
            Renderer t = CreateMeshPart(lodGo.transform, "Govde", trunk[i], bark, Vector3.zero, layer, lowest);
            Renderer c = CreateMeshPart(lodGo.transform, "Tac", canopy[i], leaf, new Vector3(0f, TrunkHeight + 1.1f, 0f), layer, lowest);
            lods[i] = new LOD(heights[i], new Renderer[] { t, c });
        }
        LODGroup group = tree.AddComponent<LODGroup>();
        group.fadeMode = LODFadeMode.CrossFade;
        group.animateCrossFading = true;
        group.SetLODs(lods);
        group.RecalculateBounds();
    }

    static Renderer CreateMeshPart(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, int layer, bool noShadows)
    {
        GameObject go = new GameObject(name);
        go.layer = layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = noShadows ? ShadowCastingMode.Off : ShadowCastingMode.On;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic);
        return mr;
    }

    static Material LoadMaterial(string guid)
    {
        string path = AssetDatabase.GUIDToAssetPath(guid);
        Material m = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) throw new System.Exception("[Sunum] Materyal bulunamadı: " + guid);
        return m;
    }

    static Texture LoadTexture(string guid)
    {
        string path = AssetDatabase.GUIDToAssetPath(guid);
        Texture t = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Texture>(path);
        if (t == null) throw new System.Exception("[Sunum] Texture bulunamadı: " + guid);
        return t;
    }

    static Mesh GetOrCreateMesh(string name, System.Func<Mesh> build)
    {
        EnsureFolder(MeshFolder);
        string path = MeshFolder + "/" + name + ".asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        Mesh mesh = build();
        mesh.name = name;
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Mesh BuildSphere(int lonSegments, int latSegments, float radius)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int lat = 0; lat <= latSegments; lat++)
        {
            float v = (float)lat / latSegments;
            float theta = v * Mathf.PI;
            float sinT = Mathf.Sin(theta);
            float cosT = Mathf.Cos(theta);
            for (int lon = 0; lon <= lonSegments; lon++)
            {
                float u = (float)lon / lonSegments;
                float phi = u * Mathf.PI * 2f;
                Vector3 n = new Vector3(sinT * Mathf.Cos(phi), cosT, sinT * Mathf.Sin(phi));
                vertices.Add(n * radius);
                normals.Add(n);
                uvs.Add(new Vector2(u, 1f - v));
            }
        }
        int stride = lonSegments + 1;
        for (int lat = 0; lat < latSegments; lat++)
        {
            for (int lon = 0; lon < lonSegments; lon++)
            {
                int a = lat * stride + lon;
                int d = a + 1;
                int b = a + stride;
                int c = b + 1;
                triangles.Add(a); triangles.Add(d); triangles.Add(c);
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
            }
        }
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh BuildCylinder(int sides, float radius, float height)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int i = 0; i <= sides; i++)
        {
            float u = (float)i / sides;
            float ang = u * Mathf.PI * 2f;
            Vector3 n = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            vertices.Add(n * radius); normals.Add(n); uvs.Add(new Vector2(u, 0f));
            vertices.Add(n * radius + Vector3.up * height); normals.Add(n); uvs.Add(new Vector2(u, 1f));
        }
        for (int i = 0; i < sides; i++)
        {
            int b0 = 2 * i, t0 = 2 * i + 1, b1 = 2 * i + 2, t1 = 2 * i + 3;
            triangles.Add(t0); triangles.Add(t1); triangles.Add(b1);
            triangles.Add(t0); triangles.Add(b1); triangles.Add(b0);
        }
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static int EnsureLayer(string layerName)
    {
        int existing = LayerMask.NameToLayer(layerName);
        if (existing >= 0) return existing;
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) throw new System.Exception("[Sunum] TagManager okunamadı.");
        var so = new SerializedObject(assets[0]);
        SerializedProperty layers = so.FindProperty("layers");
        for (int i = 6; i < layers.arraySize; i++)
        {
            SerializedProperty p = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(p.stringValue))
            {
                p.stringValue = layerName;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                return i;
            }
        }
        throw new System.Exception("[Sunum] Boş layer slotu yok.");
    }

    static void OcclusionBake(Scene scene)
    {
        StaticOcclusionCulling.smallestOccluder = 1f;
        StaticOcclusionCulling.smallestHole = 0.25f;
        StaticOcclusionCulling.backfaceThreshold = 100f;
        if (!StaticOcclusionCulling.Compute()) throw new System.Exception("[Sunum] Occlusion bake başarısız.");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Sunum] Occlusion culling bake tamam.");
    }
}
