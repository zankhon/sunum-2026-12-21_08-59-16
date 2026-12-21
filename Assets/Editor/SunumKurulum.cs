using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class SunumKurulum
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string MeshFolder = "Assets/Generated/LOD";
    const string GuidYesil = "5421b5ab3c6ccb64384778b97e0bae1f";
    const string GuidKahverengi = "2db720f3e808bc243ba988b579a2f624";
    const string GuidBeyaz = "6b124161caf92364e99a6ceda6e6d416";
    const string GuidKirmizi = "9b7bf68c0ff5e544ba00fe46d6d4f43e";
    const string GuidSari = "08f011e7e30a3fc48a691f7d800519ac";
    const string GuidSiyah = "43a0f55b9d386a047bd3f313a45697af";
    const float TrunkHeight = 2.2f;
    const float CanopyRadius = 1.6f;
    const int MaxTrees = 120;
    const float TreeSpacing = 15f;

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

        foreach (GameObject r in scene.GetRootGameObjects())
        {
            if (r.name == SunumSabitleri.DekorKokAdi
                || r.name == SunumSabitleri.BitisAdi
                || r.name == SunumSabitleri.SistemlerAdi
                || r.name == SunumSabitleri.SandikAdi)
                Object.DestroyImmediate(r);
        }
        GameObject[] roots = scene.GetRootGameObjects();

        GameObject ground = null;
        GameObject player = null;
        Camera mainCam = null;
        triggerproje trapTrigger = null;
        var allRenderers = new List<Renderer>();
        foreach (GameObject root in roots)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (ground == null && t.name == "ground") ground = t.gameObject;
                if (player == null && t.CompareTag("Player")) player = t.gameObject;
                if (mainCam == null && t.CompareTag("MainCamera")) mainCam = t.GetComponent<Camera>();
                if (trapTrigger == null) trapTrigger = t.GetComponent<triggerproje>();
            }
            allRenderers.AddRange(root.GetComponentsInChildren<Renderer>(true));
        }
        if (ground == null || player == null || mainCam == null)
            throw new System.Exception("[Sunum] ground / Player / Main Camera bulunamadı.");
        Renderer groundRenderer = ground.GetComponent<Renderer>();
        if (groundRenderer == null) throw new System.Exception("[Sunum] ground üzerinde Renderer yok.");

        Bounds groundBounds = groundRenderer.bounds;
        Vector3 start = player.transform.position;
        Bounds course = new Bounds(start, Vector3.zero);
        var hazards = new List<Renderer>();
        int staticCount = 0;

        foreach (Renderer r in allRenderers)
        {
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

        Vector3 finishPos = ComputeFinishPosition(hazards, start, groundBounds);
        CreateFinish(finishPos);

        Vector3 chestPos = trapTrigger != null
            ? new Vector3(trapTrigger.transform.position.x, groundBounds.max.y, trapTrigger.transform.position.z + 0.85f)
            : new Vector3(2.27f, groundBounds.max.y, 0.85f);
        CreateChest(chestPos, trapTrigger);

        int treeCount = CreateDecor(groundBounds, course, finishPos, start, chestPos, dekorLayer);

        GameObject systems = new GameObject(SunumSabitleri.SistemlerAdi);
        systems.AddComponent<GameManager>();
        systems.AddComponent<GameHUD>();
        systems.AddComponent<VisibilityCullingManager>();
        systems.AddComponent<LodDebugController>();

        mainCam.useOcclusionCulling = true;
        if (mainCam.GetComponent<CameraLayerCulling>() == null) mainCam.gameObject.AddComponent<CameraLayerCulling>();

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Sunum] Kurulum tamam. Statik nesne: " + staticCount + ", LOD ağaç: " + treeCount + ", Bitiş konumu: " + finishPos + ", Sandık konumu: " + chestPos);
    }

    static bool IsStaticEnvironment(GameObject go, GameObject player)
    {
        if (go.GetComponent<MeshRenderer>() == null) return false;
        if (go.transform.IsChildOf(player.transform)) return false;
        if (go.GetComponentInParent<Rigidbody>(true) != null) return false;
        if (go.GetComponentInParent<spinner>(true) != null) return false;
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

    static int CreateDecor(Bounds ground, Bounds course, Vector3 finish, Vector3 start, Vector3 chest, int layer)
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
