using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class VisibilityCullingManager : MonoBehaviour
{
    public static VisibilityCullingManager Instance { get; private set; }

    [Tooltip("Mesafe bantları (metre): Yakın / Orta / Uzak. Son banttan ötesi menzil dışı.")]
    [SerializeField] float[] distanceBands = { 20f, 50f, 100f };
    [Tooltip("Kamerada görünmeyen dönen engellerin Update'ini kapatır (CPU tasarrufu).")]
    [SerializeField] bool disableHiddenSpinners = true;

    CullingGroup cullingGroup;
    BoundingSphere[] spheres;
    readonly List<Transform> targets = new List<Transform>();
    readonly List<Vector3> localCenters = new List<Vector3>();
    readonly List<float> radii = new List<float>();
    readonly List<spinner> spinnerTargets = new List<spinner>();

    public int TrackedCount { get; private set; }
    public int VisibleCount { get; private set; }
    public int SpinnerCount { get; private set; }
    public int ActiveSpinnerCount { get; private set; }
    public int[] BandCounts { get; private set; } = new int[0];
    public bool IsRunning => cullingGroup != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void Start()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        foreach (spinner s in spinner.All)
        {
            if (s == null) continue;
            Renderer r = s.GetComponent<Renderer>();
            float radius = r != null ? Mathf.Max(0.5f, r.bounds.extents.magnitude) : 1f;
            AddTarget(s.transform, Vector3.zero, radius, s);
        }

        GameObject decorRoot = GameObject.Find(SunumSabitleri.DekorKokAdi);
        if (decorRoot != null)
        {
            foreach (LODGroup lod in decorRoot.GetComponentsInChildren<LODGroup>())
            {
                Vector3 sc = lod.transform.lossyScale;
                float maxScale = Mathf.Max(Mathf.Abs(sc.x), Mathf.Max(Mathf.Abs(sc.y), Mathf.Abs(sc.z)));
                AddTarget(lod.transform, lod.localReferencePoint, Mathf.Max(0.5f, lod.size * 0.5f * maxScale), null);
            }
        }

        TrackedCount = targets.Count;
        BandCounts = new int[distanceBands.Length + 1];
        if (TrackedCount == 0) return;

        spheres = new BoundingSphere[TrackedCount];
        UpdateSpheres();

        cullingGroup = new CullingGroup();
        cullingGroup.targetCamera = cam;
        cullingGroup.SetBoundingSpheres(spheres);
        cullingGroup.SetBoundingSphereCount(TrackedCount);
        cullingGroup.SetBoundingDistances(distanceBands);
        cullingGroup.SetDistanceReferencePoint(cam.transform);
    }

    void AddTarget(Transform t, Vector3 localCenter, float radius, spinner s)
    {
        targets.Add(t);
        localCenters.Add(localCenter);
        radii.Add(radius);
        spinnerTargets.Add(s);
        if (s != null) SpinnerCount++;
    }

    void UpdateSpheres()
    {
        for (int i = 0; i < spheres.Length; i++)
        {
            Transform t = targets[i];
            if (t == null) continue;
            spheres[i].position = t.TransformPoint(localCenters[i]);
            spheres[i].radius = radii[i];
        }
    }

    void Update()
    {
        if (cullingGroup == null) return;
        UpdateSpheres();

        for (int b = 0; b < BandCounts.Length; b++) BandCounts[b] = 0;
        int visible = 0;
        for (int i = 0; i < TrackedCount; i++)
        {
            if (targets[i] == null) continue;
            if (cullingGroup.IsVisible(i)) visible++;
            int band = Mathf.Clamp(cullingGroup.GetDistance(i), 0, BandCounts.Length - 1);
            BandCounts[band]++;
        }
        VisibleCount = visible;

        // Fail-safe: grup hiçbir şey görünür raporlamıyorsa engelleri kapatma.
        bool groupReporting = visible > 0;
        int active = 0;
        for (int i = 0; i < TrackedCount; i++)
        {
            spinner s = spinnerTargets[i];
            if (s == null) continue;
            bool shouldRun = !disableHiddenSpinners || !groupReporting || cullingGroup.IsVisible(i);
            if (s.enabled != shouldRun) s.enabled = shouldRun;
            if (shouldRun) active++;
        }
        ActiveSpinnerCount = active;
    }

    void OnDisable()
    {
        foreach (spinner s in spinnerTargets)
            if (s != null) s.enabled = true;
    }

    void OnDestroy()
    {
        if (cullingGroup != null)
        {
            cullingGroup.Dispose();
            cullingGroup = null;
        }
        if (Instance == this) Instance = null;
    }
}
