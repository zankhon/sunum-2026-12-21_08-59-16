using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class LodDebugController : MonoBehaviour
{
    public static LodDebugController Instance { get; private set; }

    [SerializeField] float lowLodBias = 0.4f;
    [SerializeField] Color[] lodColors = { new Color(0.2f, 1f, 0.2f), new Color(1f, 0.9f, 0.1f), new Color(1f, 0.25f, 0.2f) };

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    LODGroup[] groups = new LODGroup[0];
    MaterialPropertyBlock block;
    float originalLodBias;

    public bool ColorMode { get; private set; }
    public bool LowBias { get; private set; }
    public int LodGroupCount => groups.Length;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        block = new MaterialPropertyBlock();
        originalLodBias = QualitySettings.lodBias;
    }

    void Start()
    {
        GameObject root = GameObject.Find(SunumSabitleri.DekorKokAdi);
        if (root != null) groups = root.GetComponentsInChildren<LODGroup>();
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb.lKey.wasPressedThisFrame) SetColorMode(!ColorMode);
        if (kb.bKey.wasPressedThisFrame) SetLowBias(!LowBias);
    }

    public void SetColorMode(bool on)
    {
        ColorMode = on;
        foreach (LODGroup g in groups)
        {
            if (g == null) continue;
            LOD[] lods = g.GetLODs();
            for (int i = 0; i < lods.Length; i++)
            {
                Color c = lodColors.Length > 0 ? lodColors[Mathf.Min(i, lodColors.Length - 1)] : Color.white;
                foreach (Renderer r in lods[i].renderers)
                {
                    if (r == null) continue;
                    if (on)
                    {
                        block.Clear();
                        block.SetColor(BaseColorId, c);
                        r.SetPropertyBlock(block);
                    }
                    else
                    {
                        r.SetPropertyBlock(null);
                    }
                }
            }
        }
    }

    public void SetLowBias(bool on)
    {
        LowBias = on;
        QualitySettings.lodBias = on ? lowLodBias : originalLodBias;
    }

    void OnDestroy()
    {
        if (LowBias) QualitySettings.lodBias = originalLodBias;
        if (Instance == this) Instance = null;
    }
}
