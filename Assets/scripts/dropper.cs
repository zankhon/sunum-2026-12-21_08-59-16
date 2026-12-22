using UnityEngine;

public class dropper : MonoBehaviour
{
    enum DropState { Idle, Warning, Dropped }

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] float TimeToWait = 2f;
    [SerializeField] float triggerDistance = 0f;
    [SerializeField] float warningDuration = 1.25f;
    [SerializeField] float warningHoverHeight = 6.2f;
    [SerializeField] float dropPunchSpeed = 4.5f;
    [SerializeField] bool eliminateOnHit = true;

    MeshRenderer myMeshrenderer;
    Rigidbody myRigidbody;
    Transform playerTransform;
    MaterialPropertyBlock block;

    DropState state = DropState.Idle;
    Vector3 startPos;
    Vector3 hoverPos;
    float warningElapsed;
    float dropElapsed;
    float footprintX = 2f;
    float footprintZ = 2f;

    GameObject warningRoot;
    Renderer outerWarnRenderer;
    Renderer innerWarnRenderer;
    Transform innerWarnTransform;
    Light warningLight;

    public bool IsWarning => state == DropState.Warning;
    public bool HasDropped => state == DropState.Dropped;
    public bool EliminateOnHit => eliminateOnHit;

    public void ConfigureProximity(float distance)
    {
        triggerDistance = distance;
    }

    void Start()
    {
        myMeshrenderer = GetComponent<MeshRenderer>();
        myRigidbody = GetComponent<Rigidbody>();
        block = new MaterialPropertyBlock();
        startPos = transform.position;
        footprintX = Mathf.Max(0.8f, Mathf.Abs(transform.lossyScale.x));
        footprintZ = Mathf.Max(0.8f, Mathf.Abs(transform.lossyScale.z));

        if (myMeshrenderer != null) myMeshrenderer.enabled = false;
        if (myRigidbody != null)
        {
            myRigidbody.useGravity = false;
            myRigidbody.isKinematic = true;
        }

        if (triggerDistance > 0f)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }
    }

    void Update()
    {
        if (state == DropState.Idle)
        {
            if (triggerDistance > 0f)
            {
                if (playerTransform == null)
                {
                    GameObject p = GameObject.FindWithTag("Player");
                    if (p != null) playerTransform = p.transform;
                }
                if (playerTransform == null) return;
                Vector3 a = playerTransform.position;
                Vector3 b = transform.position;
                a.y = 0f;
                b.y = 0f;
                if (Vector3.Distance(a, b) > triggerDistance) return;
            }
            else if (Time.timeSinceLevelLoad < TimeToWait)
            {
                return;
            }

            BeginWarning();
            return;
        }

        if (state == DropState.Warning)
        {
            warningElapsed += Time.deltaTime;
            float p = Mathf.Clamp01(warningElapsed / Mathf.Max(0.05f, warningDuration));

            float shake = 0.18f * (0.4f + 0.6f * p);
            float ox = Mathf.Sin(warningElapsed * 48f) * shake;
            float oz = Mathf.Cos(warningElapsed * 42f) * shake;
            transform.position = hoverPos + new Vector3(ox, 0f, oz);

            float flash = 0.5f + 0.5f * Mathf.Sin(warningElapsed * Mathf.Lerp(14f, 36f, p));
            Color warnYellow = new Color(1f, 0.92f, 0.12f, 1f);
            Color dangerRed = new Color(1f, 0.10f, 0.08f, 1f);
            Color blockColor = Color.Lerp(warnYellow, dangerRed, Mathf.Clamp01(p * 0.7f + flash * 0.35f));
            ApplyColor(myMeshrenderer, blockColor);

            if (innerWarnTransform != null)
            {
                float fill = Mathf.Lerp(0.15f, 1f, p);
                innerWarnTransform.localScale = new Vector3(footprintX * fill, 0.05f, footprintZ * fill);
                ApplyColor(innerWarnRenderer, Color.Lerp(warnYellow, dangerRed, p));
            }
            if (outerWarnRenderer != null)
            {
                ApplyColor(outerWarnRenderer, Color.Lerp(new Color(0.9f, 0.25f, 0.05f, 1f), dangerRed, flash));
            }
            if (warningLight != null)
            {
                warningLight.intensity = Mathf.Lerp(1.5f, 6.0f, p * 0.7f + flash * 0.3f);
            }

            if (warningElapsed >= warningDuration)
            {
                BeginDrop();
            }
            return;
        }

        if (state == DropState.Dropped && warningRoot != null)
        {
            dropElapsed += Time.deltaTime;
            if (dropElapsed >= 0.45f)
            {
                Destroy(warningRoot);
                warningRoot = null;
            }
        }
    }

    void BeginWarning()
    {
        state = DropState.Warning;
        warningElapsed = 0f;
        hoverPos = new Vector3(startPos.x, Mathf.Min(startPos.y, warningHoverHeight), startPos.z);
        transform.position = hoverPos;

        if (myMeshrenderer != null) myMeshrenderer.enabled = true;

        Material baseMat = myMeshrenderer != null ? myMeshrenderer.sharedMaterial : null;
        warningRoot = new GameObject(name + "_Uyari");
        warningRoot.transform.position = new Vector3(hoverPos.x, 0f, hoverPos.z);

        GameObject outer = CreateIndicatorPart("Uyari_Dis", warningRoot.transform, new Vector3(0f, 0.03f, 0f),
            new Vector3(footprintX + 0.35f, 0.04f, footprintZ + 0.35f), baseMat);
        outerWarnRenderer = outer.GetComponent<Renderer>();

        GameObject inner = CreateIndicatorPart("Uyari_Ic", warningRoot.transform, new Vector3(0f, 0.055f, 0f),
            new Vector3(footprintX * 0.15f, 0.05f, footprintZ * 0.15f), baseMat);
        innerWarnTransform = inner.transform;
        innerWarnRenderer = inner.GetComponent<Renderer>();

        GameObject lightGo = new GameObject("Uyari_Isik");
        lightGo.transform.SetParent(warningRoot.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.4f, 0f);
        warningLight = lightGo.AddComponent<Light>();
        warningLight.type = LightType.Point;
        warningLight.color = new Color(1f, 0.25f, 0.08f, 1f);
        warningLight.range = 7f;
        warningLight.intensity = 1.5f;
        warningLight.shadows = LightShadows.None;
    }

    static GameObject CreateIndicatorPart(string partName, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = partName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        Collider c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
        Renderer r = go.GetComponent<Renderer>();
        if (r != null)
        {
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return go;
    }

    void BeginDrop()
    {
        state = DropState.Dropped;
        dropElapsed = 0f;
        transform.position = hoverPos;
        ApplyColor(myMeshrenderer, new Color(1f, 0.08f, 0.06f, 1f));

        if (myRigidbody != null)
        {
            myRigidbody.isKinematic = false;
            myRigidbody.useGravity = true;
            myRigidbody.linearVelocity = Vector3.down * dropPunchSpeed;
        }
    }

    void ApplyColor(Renderer r, Color color)
    {
        if (r == null) return;
        if (block == null) block = new MaterialPropertyBlock();
        block.Clear();
        block.SetColor(BaseColorId, color);
        r.SetPropertyBlock(block);
    }

    void OnCollisionEnter(Collision other)
    {
        TryEliminate(other.gameObject);
    }

    void OnCollisionStay(Collision other)
    {
        TryEliminate(other.gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        TryEliminate(other.gameObject);
    }

    void TryEliminate(GameObject go)
    {
        if (!eliminateOnHit || state != DropState.Dropped || go == null || !go.CompareTag("Player")) return;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.Eliminate("Yukarıdan düşen nesne seni eledi!");
        }
    }

    void OnDestroy()
    {
        if (warningRoot != null) Destroy(warningRoot);
    }
}
