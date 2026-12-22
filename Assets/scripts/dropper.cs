using UnityEngine;
using UnityEngine.Rendering;

public class dropper : MonoBehaviour
{
    enum DropState { Idle, Warning, Dropped }

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] float TimeToWait = 2f;
    [SerializeField] float triggerDistance = 0f;
    [SerializeField] float warningDuration = 0.55f;
    [SerializeField] float startDropHeight = 10.5f;
    [SerializeField] float dropPunchSpeed = 9.0f;
    [SerializeField] float extraGravity = 12f;
    [SerializeField] bool eliminateOnHit = true;

    MeshRenderer myMeshrenderer;
    Rigidbody myRigidbody;
    Transform playerTransform;

    DropState state = DropState.Idle;
    Vector3 startPos;
    float releaseHeight;
    float groundContactY;
    float warningElapsed;
    float dropElapsed;
    float footprintX = 2f;
    float footprintZ = 2f;

    GameObject shadowGo;
    Material shadowMat;

    public bool IsWarning => state == DropState.Warning;
    public bool HasDropped => state == DropState.Dropped;
    public bool EliminateOnHit => eliminateOnHit;

    public void ConfigureProximity(float distance)
    {
        triggerDistance = distance;
    }

    public void ConfigureTiming(float warnSeconds, float punchSpeed, float extraGrav)
    {
        warningDuration = warnSeconds;
        dropPunchSpeed = punchSpeed;
        extraGravity = extraGrav;
    }

    void Start()
    {
        myMeshrenderer = GetComponent<MeshRenderer>();
        myRigidbody = GetComponent<Rigidbody>();
        startPos = transform.position;
        footprintX = Mathf.Max(0.8f, Mathf.Abs(transform.lossyScale.x));
        footprintZ = Mathf.Max(0.8f, Mathf.Abs(transform.lossyScale.z));
        groundContactY = Mathf.Max(0.25f, Mathf.Abs(transform.lossyScale.y) * 0.5f);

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

            float highY = Mathf.Max(startPos.y, startDropHeight);
            float y = Mathf.Lerp(highY, releaseHeight, p * p);
            transform.position = new Vector3(startPos.x, y, startPos.z);

            float scaleFactor = Mathf.Lerp(0.22f, 0.62f, p);
            float alpha = Mathf.Lerp(0.20f, 0.45f, p);
            UpdateShadow(scaleFactor, alpha);

            if (warningElapsed >= warningDuration)
            {
                BeginDrop();
            }
            return;
        }

        if (state == DropState.Dropped && shadowGo != null)
        {
            dropElapsed += Time.deltaTime;
            float h01 = Mathf.InverseLerp(releaseHeight, groundContactY, transform.position.y);
            float scaleFactor = Mathf.Lerp(0.62f, 1.05f, h01);
            float alpha = Mathf.Lerp(0.45f, 0.65f, h01);
            UpdateShadow(scaleFactor, alpha);

            if (transform.position.y <= groundContactY + 0.15f || dropElapsed >= 1.2f)
            {
                CleanupShadow();
            }
        }
    }

    void FixedUpdate()
    {
        if (state == DropState.Dropped
            && myRigidbody != null
            && !myRigidbody.isKinematic
            && transform.position.y > groundContactY + 0.1f)
        {
            myRigidbody.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);
        }
    }

    void BeginWarning()
    {
        state = DropState.Warning;
        warningElapsed = 0f;
        float highY = Mathf.Max(startPos.y, startDropHeight);
        releaseHeight = Mathf.Max(groundContactY + 2.0f, highY - 2.0f);
        transform.position = new Vector3(startPos.x, highY, startPos.z);

        if (myMeshrenderer != null) myMeshrenderer.enabled = true;

        CreateShadow();
        UpdateShadow(0.22f, 0.20f);
    }

    void CreateShadow()
    {
        CleanupShadow();

        shadowGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        shadowGo.name = name + "_Golge";
        // Layer 2 (Ignore Raycast): Toon OutlineFeature gölge diskine dış çizgi çizmesin.
        shadowGo.layer = 2;
        shadowGo.transform.position = new Vector3(startPos.x, 0.015f, startPos.z);

        Collider col = shadowGo.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer r = shadowGo.GetComponent<Renderer>();
        if (r != null)
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null)
            {
                shadowMat = new Material(unlit);
                shadowMat.SetFloat("_Surface", 1f);
                shadowMat.SetFloat("_Blend", 0f);
                shadowMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                shadowMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                shadowMat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                shadowMat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                shadowMat.SetFloat("_ZWrite", 0f);
                shadowMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                shadowMat.renderQueue = (int)RenderQueue.Transparent;
                shadowMat.SetColor(BaseColorId, new Color(0f, 0f, 0f, 0.20f));
                r.sharedMaterial = shadowMat;
            }
            else if (myMeshrenderer != null)
            {
                r.sharedMaterial = myMeshrenderer.sharedMaterial;
            }
        }
    }

    void UpdateShadow(float scaleFactor, float alpha)
    {
        if (shadowGo != null)
        {
            shadowGo.transform.localScale = new Vector3(footprintX * scaleFactor, 0.006f, footprintZ * scaleFactor);
        }
        if (shadowMat != null)
        {
            shadowMat.SetColor(BaseColorId, new Color(0f, 0f, 0f, alpha));
        }
    }

    void BeginDrop()
    {
        state = DropState.Dropped;
        dropElapsed = 0f;
        transform.position = new Vector3(startPos.x, releaseHeight, startPos.z);

        if (myRigidbody != null)
        {
            myRigidbody.isKinematic = false;
            myRigidbody.useGravity = true;
            myRigidbody.linearVelocity = Vector3.down * dropPunchSpeed;
        }
    }

    void CleanupShadow()
    {
        if (shadowGo != null)
        {
            Destroy(shadowGo);
            shadowGo = null;
        }
        if (shadowMat != null)
        {
            Destroy(shadowMat);
            shadowMat = null;
        }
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
        CleanupShadow();
    }
}
