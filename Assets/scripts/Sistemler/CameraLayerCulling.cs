using UnityEngine;

[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public class CameraLayerCulling : MonoBehaviour
{
    [SerializeField] string layerName = SunumSabitleri.DekorLayerAdi;
    [SerializeField] float cullDistance = 120f;
    [SerializeField] bool spherical = true;

    public float CullDistance => cullDistance;
    public bool IsApplied { get; private set; }

    void OnEnable() { Apply(); }

    void OnDisable()
    {
        Camera cam = GetComponent<Camera>();
        if (cam != null) cam.layerCullDistances = new float[32];
        IsApplied = false;
    }

    void OnValidate()
    {
        if (Application.isPlaying && isActiveAndEnabled) Apply();
    }

    void Apply()
    {
        Camera cam = GetComponent<Camera>();
        int layer = LayerMask.NameToLayer(layerName);
        if (cam == null || layer < 0) { IsApplied = false; return; }
        float[] distances = new float[32];
        distances[layer] = Mathf.Max(0f, cullDistance);
        cam.layerCullDistances = distances;
        cam.layerCullSpherical = spherical;
        IsApplied = true;
    }
}
