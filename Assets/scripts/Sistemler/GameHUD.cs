using System.Collections.Generic;
using ToonShadersPro.URP;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class GameHUD : MonoBehaviour
{
    [SerializeField] bool showPerformancePanel = false;

    GUIStyle timerStyle;
    GUIStyle timerShadowStyle;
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

    public bool IsPerformancePanelVisible => showPerformancePanel;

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
        if (timerStyle != null) return;
        backgroundTexture = CreateSolidTexture(new Color(0f, 0f, 0f, 0.65f));
        barBackgroundTexture = CreateSolidTexture(new Color(0.15f, 0.15f, 0.15f, 0.9f));
        barFillTexture = CreateSolidTexture(new Color(1f, 0.78f, 0.18f, 1f));

        boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.normal.background = backgroundTexture;

        timerStyle = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
        timerStyle.normal.textColor = Color.white;
        timerShadowStyle = new GUIStyle(timerStyle);
        timerShadowStyle.normal.textColor = new Color(0f, 0f, 0f, 0.75f);

        smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Normal };
        smallStyle.normal.textColor = Color.white;
        centerStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        centerStyle.normal.textColor = Color.white;
        promptStyle = new GUIStyle(centerStyle) { fontSize = 24 };
        promptStyle.normal.textColor = new Color(1f, 0.88f, 0.35f);
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        titleStyle.normal.textColor = new Color(0.4f, 1f, 0.4f);
        eliminatedTitleStyle = new GUIStyle(titleStyle);
        eliminatedTitleStyle.normal.textColor = new Color(1f, 0.28f, 0.24f);
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold };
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
        bool finished = gm != null && gm.IsFinished;
        bool eliminated = gm != null && gm.IsEliminated;

        // Sadece süre: saydam arka plan, okunabilirlik için hafif koyu gölge.
        string timerText = "Süre: " + time.ToString("0.0") + " sn";
        GUI.Label(new Rect(26f, 22f, 320f, 44f), timerText, timerShadowStyle);
        GUI.Label(new Rect(24f, 20f, 320f, 44f), timerText, timerStyle);

        if (!finished && !eliminated)
        {
            ChestTrap chest = ChestTrap.Instance;
            if (chest != null && chest.IsOpening)
            {
                Rect r = new Rect(w * 0.5f - 180f, h - 120f, 360f, 70f);
                GUI.Box(r, GUIContent.none, boxStyle);
                GUI.Label(new Rect(r.x, r.y + 6f, r.width, 30f), "Sandık açılıyor...", promptStyle);
                Rect barBg = new Rect(r.x + 28f, r.y + 42f, r.width - 56f, 16f);
                GUI.DrawTexture(barBg, barBackgroundTexture);
                Rect barFill = new Rect(barBg.x, barBg.y, barBg.width * chest.OpenProgress, barBg.height);
                GUI.DrawTexture(barFill, barFillTexture);
            }
            else if (chest != null && chest.IsPlayerInRange)
            {
                Rect r = new Rect(w * 0.5f - 150f, h - 108f, 300f, 52f);
                GUI.Box(r, GUIContent.none, boxStyle);
                GUI.Label(r, "[E] Sandığı Aç", promptStyle);
            }
        }

        if (eliminated)
        {
            Rect r = new Rect(w * 0.5f - 280f, h * 0.5f - 120f, 560f, 240f);
            GUI.Box(r, GUIContent.none, boxStyle);
            GUI.Label(new Rect(r.x, r.y + 10f, r.width, 64f), "ELENDİN!", eliminatedTitleStyle);
            GUI.Label(new Rect(r.x + 24f, r.y + 76f, r.width - 48f, 52f), gm.EliminationReason, centerStyle);
            GUI.Label(new Rect(r.x, r.y + 130f, r.width, 34f), "Süre: " + gm.ElapsedTime.ToString("0.0") + " sn", centerStyle);
            if (GUI.Button(new Rect(r.x + r.width * 0.5f - 125f, r.y + 174f, 250f, 48f), "Tekrar Dene (R)", buttonStyle))
            {
                gm.Restart();
            }
        }
        else if (finished)
        {
            Rect r = new Rect(w * 0.5f - 270f, h * 0.5f - 115f, 540f, 230f);
            GUI.Box(r, GUIContent.none, boxStyle);
            GUI.Label(new Rect(r.x, r.y + 10f, r.width, 64f), "TEBRİKLER!", titleStyle);
            GUI.Label(new Rect(r.x, r.y + 84f, r.width, 46f), "Süre: " + gm.ElapsedTime.ToString("0.0") + " sn   |   Çarpma: " + gm.Hits, centerStyle);
            if (GUI.Button(new Rect(r.x + r.width * 0.5f - 125f, r.y + 150f, 250f, 48f), "Tekrar Oyna (R)", buttonStyle))
            {
                gm.Restart();
            }
        }

        if (showPerformancePanel) DrawPerformancePanel(w);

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
        lines.Add("Frustum: AÇIK  |  Occlusion: " + (cam != null && cam.useOcclusionCulling ? "AÇIK" : "KAPALI") + " (O)");
        if (layerCulling != null && layerCulling.IsApplied)
            lines.Add("Dekor mesafe culling: " + layerCulling.CullDistance.ToString("0") + " m");
        if (vc != null && vc.IsRunning)
        {
            lines.Add("CullingGroup: " + vc.VisibleCount + " / " + vc.TrackedCount + "  |  Spinner: " + vc.ActiveSpinnerCount + "/" + vc.SpinnerCount);
            int[] b = vc.BandCounts;
            if (b != null && b.Length >= 4)
                lines.Add("Y:" + b[0] + "  O:" + b[1] + "  U:" + b[2] + "  Dışı:" + b[3]);
        }
        if (lod != null)
            lines.Add("LOD: " + lod.LodGroupCount + "  Bias: " + QualitySettings.lodBias.ToString("0.0#") + " (L/B)");
        if (outlineSettings != null)
            lines.Add("Toon çizgi: " + (outlineSettings.active ? "AÇIK" : "KAPALI") + " (T)");
        lines.Add("E: Sandık  R: Tekrar  Esc: Çıkış  F1: Gizle");

        const float lineH = 21f;
        const float width = 380f;
        Rect box = new Rect(screenWidth - width - 20f, 20f, width, lines.Count * lineH + 16f);
        GUI.Box(box, GUIContent.none, boxStyle);
        for (int i = 0; i < lines.Count; i++)
            GUI.Label(new Rect(box.x + 12f, box.y + 8f + i * lineH, width - 24f, lineH), lines[i], smallStyle);
    }

    void OnDestroy()
    {
        if (backgroundTexture != null) Destroy(backgroundTexture);
        if (barBackgroundTexture != null) Destroy(barBackgroundTexture);
        if (barFillTexture != null) Destroy(barFillTexture);
    }
}
