using System.Collections.Generic;
using ToonShadersPro.URP;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class GameHUD : MonoBehaviour
{
    [SerializeField] float introDuration = 6f;
    [SerializeField] bool showPerformancePanel = true;

    GUIStyle labelStyle;
    GUIStyle smallStyle;
    GUIStyle centerStyle;
    GUIStyle promptStyle;
    GUIStyle titleStyle;
    GUIStyle eliminatedTitleStyle;
    GUIStyle buttonStyle;
    GUIStyle boxStyle;
    Texture2D backgroundTexture;
    Texture2D barBackgroundTexture;
    Texture2D barFillTexture;
    readonly List<string> lines = new List<string>();

    float fps;
    float fpsTimer;
    int fpsFrames;
    OutlineSettings outlineSettings;

    void Start()
    {
        GameObject volGo = GameObject.Find("Global Volume");
        if (volGo != null)
        {
            Volume vol = volGo.GetComponent<Volume>();
            if (vol != null && vol.profile != null)
            {
                vol.profile.TryGet(out outlineSettings);
            }
        }
    }

    void Update()
    {
        fpsFrames++;
        fpsTimer += Time.unscaledDeltaTime;
        if (fpsTimer >= 0.5f)
        {
            fps = fpsFrames / fpsTimer;
            fpsFrames = 0;
            fpsTimer = 0f;
        }

        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb.f1Key.wasPressedThisFrame) showPerformancePanel = !showPerformancePanel;
        if (kb.oKey.wasPressedThisFrame)
        {
            Camera cam = Camera.main;
            if (cam != null) cam.useOcclusionCulling = !cam.useOcclusionCulling;
        }
        if (kb.tKey.wasPressedThisFrame && outlineSettings != null)
        {
            outlineSettings.active = !outlineSettings.active;
        }
    }

    void EnsureStyles()
    {
        if (labelStyle != null) return;
        backgroundTexture = CreateSolidTexture(new Color(0f, 0f, 0f, 0.65f));
        barBackgroundTexture = CreateSolidTexture(new Color(0.15f, 0.15f, 0.15f, 0.9f));
        barFillTexture = CreateSolidTexture(new Color(1f, 0.78f, 0.18f, 1f));

        boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.normal.background = backgroundTexture;

        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
        labelStyle.normal.textColor = Color.white;
        smallStyle = new GUIStyle(labelStyle) { fontSize = 18, fontStyle = FontStyle.Normal };
        centerStyle = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
        promptStyle = new GUIStyle(centerStyle) { fontSize = 28 };
        promptStyle.normal.textColor = new Color(1f, 0.88f, 0.35f);
        titleStyle = new GUIStyle(labelStyle) { fontSize = 56, alignment = TextAnchor.MiddleCenter };
        titleStyle.normal.textColor = new Color(0.4f, 1f, 0.4f);
        eliminatedTitleStyle = new GUIStyle(titleStyle);
        eliminatedTitleStyle.normal.textColor = new Color(1f, 0.28f, 0.24f);
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 24, fontStyle = FontStyle.Bold };
    }

    static Texture2D CreateSolidTexture(Color color)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }

    void OnGUI()
    {
        EnsureStyles();
        float scale = Mathf.Max(0.5f, Screen.height / 1080f);
        Matrix4x4 oldMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float w = Screen.width / scale;
        float h = Screen.height / scale;

        GameManager gm = GameManager.Instance;
        float time = gm != null ? gm.ElapsedTime : Time.timeSinceLevelLoad;
        int hits = gm != null ? gm.Hits : 0;
        bool finished = gm != null && gm.IsFinished;
        bool eliminated = gm != null && gm.IsEliminated;

        GUI.Box(new Rect(20f, 20f, 300f, 96f), GUIContent.none, boxStyle);
        GUI.Label(new Rect(36f, 28f, 280f, 40f), "Süre: " + time.ToString("0.0") + " sn", labelStyle);
        GUI.Label(new Rect(36f, 68f, 280f, 40f), "Çarpma: " + hits, labelStyle);

        if (!finished && !eliminated)
        {
            ChestTrap chest = ChestTrap.Instance;
            if (chest != null && chest.IsOpening)
            {
                Rect r = new Rect(w * 0.5f - 280f, h - 180f, 560f, 96f);
                GUI.Box(r, GUIContent.none, boxStyle);
                GUI.Label(new Rect(r.x, r.y + 10f, r.width, 36f), "Sandık açılıyor...", promptStyle);
                Rect barBg = new Rect(r.x + 40f, r.y + 56f, r.width - 80f, 22f);
                GUI.DrawTexture(barBg, barBackgroundTexture);
                Rect barFill = new Rect(barBg.x, barBg.y, barBg.width * chest.OpenProgress, barBg.height);
                GUI.DrawTexture(barFill, barFillTexture);
            }
            else if (chest != null && chest.IsPlayerInRange)
            {
                Rect r = new Rect(w * 0.5f - 240f, h - 160f, 480f, 74f);
                GUI.Box(r, GUIContent.none, boxStyle);
                GUI.Label(r, "[E] Sandığı Aç", promptStyle);
            }
            else if (Time.timeSinceLevelLoad < introDuration)
            {
                Rect r = new Rect(w * 0.5f - 480f, h - 140f, 960f, 80f);
                GUI.Box(r, GUIContent.none, boxStyle);
                GUI.Label(r, "WASD / Oklar: Hareket  |  E: Sandığı aç  |  Dönen engellerden kaç!", centerStyle);
            }
        }

        if (eliminated)
        {
            Rect r = new Rect(w * 0.5f - 440f, h * 0.5f - 170f, 880f, 340f);
            GUI.Box(r, GUIContent.none, boxStyle);
            GUI.Label(new Rect(r.x, r.y + 14f, r.width, 96f), "ELENDİN!", eliminatedTitleStyle);
            GUI.Label(new Rect(r.x + 30f, r.y + 114f, r.width - 60f, 64f), gm.EliminationReason, centerStyle);
            GUI.Label(new Rect(r.x, r.y + 184f, r.width, 46f), "Süre: " + gm.ElapsedTime.ToString("0.0") + " sn   |   Çarpma: " + gm.Hits, centerStyle);
            if (GUI.Button(new Rect(r.x + r.width * 0.5f - 160f, r.y + 248f, 320f, 60f), "Tekrar Dene (R)", buttonStyle))
            {
                gm.Restart();
            }
        }
        else if (finished)
        {
            Rect r = new Rect(w * 0.5f - 420f, h * 0.5f - 130f, 840f, 260f);
            GUI.Box(r, GUIContent.none, boxStyle);
            GUI.Label(new Rect(r.x, r.y + 10f, r.width, 100f), "TEBRİKLER!", titleStyle);
            GUI.Label(new Rect(r.x, r.y + 120f, r.width, 50f), "Süre: " + gm.ElapsedTime.ToString("0.0") + " sn   |   Çarpma: " + gm.Hits, centerStyle);
            GUI.Label(new Rect(r.x, r.y + 180f, r.width, 50f), "Tekrar oynamak için R", centerStyle);
        }

        if (showPerformancePanel) DrawPerformancePanel(w);
        else GUI.Label(new Rect(w - 280f, 20f, 260f, 30f), "F1: Performans paneli", smallStyle);

        GUI.matrix = oldMatrix;
    }

    void DrawPerformancePanel(float screenWidth)
    {
        Camera cam = Camera.main;
        VisibilityCullingManager vc = VisibilityCullingManager.Instance;
        LodDebugController lod = LodDebugController.Instance;
        CameraLayerCulling layerCulling = cam != null ? cam.GetComponent<CameraLayerCulling>() : null;

        lines.Clear();
        lines.Add("FPS: " + fps.ToString("0"));
        lines.Add("--- CULLING ---");
        lines.Add("Frustum: AÇIK   Occlusion: " + (cam != null && cam.useOcclusionCulling ? "AÇIK" : "KAPALI") + " (O)");
        if (layerCulling != null && layerCulling.IsApplied)
            lines.Add("Katman mesafe culling (Dekor): " + layerCulling.CullDistance.ToString("0") + " m");
        if (vc != null && vc.IsRunning)
        {
            lines.Add("CullingGroup görünür: " + vc.VisibleCount + " / " + vc.TrackedCount);
            int[] b = vc.BandCounts;
            if (b != null && b.Length >= 4)
                lines.Add("Yakın: " + b[0] + "  Orta: " + b[1] + "  Uzak: " + b[2] + "  Menzil dışı: " + b[3]);
            lines.Add("Aktif dönen engel: " + vc.ActiveSpinnerCount + " / " + vc.SpinnerCount);
        }
        else
        {
            lines.Add("CullingGroup: pasif");
        }
        lines.Add("--- LOD / TOON ---");
        if (lod != null)
        {
            lines.Add("LOD grupları: " + lod.LodGroupCount + "   LOD Bias: " + QualitySettings.lodBias.ToString("0.0#"));
            lines.Add("L: LOD renkleri " + (lod.ColorMode ? "AÇIK" : "KAPALI") + "   B: Düşük bias " + (lod.LowBias ? "AÇIK" : "KAPALI"));
        }
        if (outlineSettings != null)
        {
            lines.Add("T: Toon çizgi " + (outlineSettings.active ? "AÇIK" : "KAPALI"));
        }
        lines.Add("E: Etkileşim   R: Yeniden başlat   Esc: Çıkış   F1: Gizle");

        const float lineH = 26f;
        const float width = 500f;
        Rect box = new Rect(screenWidth - width - 20f, 20f, width, lines.Count * lineH + 20f);
        GUI.Box(box, GUIContent.none, boxStyle);
        for (int i = 0; i < lines.Count; i++)
            GUI.Label(new Rect(box.x + 14f, box.y + 10f + i * lineH, width - 28f, lineH), lines[i], smallStyle);
    }

    void OnDestroy()
    {
        if (backgroundTexture != null) Destroy(backgroundTexture);
        if (barBackgroundTexture != null) Destroy(barBackgroundTexture);
        if (barFillTexture != null) Destroy(barFillTexture);
    }
}
