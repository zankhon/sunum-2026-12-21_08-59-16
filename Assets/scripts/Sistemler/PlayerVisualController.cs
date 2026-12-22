using UnityEngine;

[DisallowMultipleComponent]
public class PlayerVisualController : MonoBehaviour
{
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int IsDeadHash = Animator.StringToHash("IsDead");
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] Transform modelRoot;
    [SerializeField] Animator animator;
    [SerializeField] float turnSpeed = 14f;

    mover playerMover;
    Rigidbody rb;
    Renderer[] modelRenderers = new Renderer[0];
    MaterialPropertyBlock block;

    public Animator CharacterAnimator => animator;
    public Transform ModelRoot => modelRoot;

    public void Configure(Transform model, Animator anim)
    {
        modelRoot = model;
        animator = anim;
    }

    void Awake()
    {
        playerMover = GetComponent<mover>();
        rb = GetComponent<Rigidbody>();
        block = new MaterialPropertyBlock();
        if (modelRoot == null)
        {
            Transform found = transform.Find(SunumSabitleri.KarakterModelAdi);
            if (found != null) modelRoot = found;
        }
        if (animator == null && modelRoot != null)
        {
            animator = modelRoot.GetComponentInChildren<Animator>();
        }
        if (modelRoot != null)
        {
            modelRenderers = modelRoot.GetComponentsInChildren<Renderer>(true);
        }
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        bool eliminated = gm != null && gm.IsEliminated;
        bool finished = gm != null && gm.IsFinished;

        if (animator != null)
        {
            animator.SetBool(IsDeadHash, eliminated);
        }

        if (eliminated) return;

        ChestTrap chest = ChestTrap.Instance;
        if (chest != null && chest.IsOpening)
        {
            if (animator != null) animator.SetFloat(SpeedHash, 0f);
            if (modelRoot != null)
            {
                Vector3 toChest = chest.transform.position - transform.position;
                toChest.y = 0f;
                if (toChest.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toChest.normalized, Vector3.up);
                    modelRoot.rotation = Quaternion.Slerp(modelRoot.rotation, targetRot, Time.deltaTime * turnSpeed);
                }
            }
            return;
        }

        Vector3 moveDir = Vector3.zero;
        float speed = 0f;
        if (!finished)
        {
            if (playerMover != null && playerMover.CurrentInput.sqrMagnitude > 0.001f)
            {
                Vector2 inp = playerMover.CurrentInput;
                moveDir = new Vector3(inp.x, 0f, inp.y);
                speed = inp.magnitude * playerMover.MoveSpeed;
            }
            else if (rb != null && !rb.isKinematic)
            {
                Vector3 v = rb.linearVelocity;
                v.y = 0f;
                moveDir = v;
                speed = v.magnitude;
            }
        }

        if (animator != null)
        {
            animator.SetFloat(SpeedHash, speed);
        }

        if (modelRoot != null && moveDir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir.normalized, Vector3.up);
            modelRoot.rotation = Quaternion.Slerp(modelRoot.rotation, targetRot, Time.deltaTime * turnSpeed);
        }
    }

    public void OnEliminated()
    {
        if (animator != null)
        {
            animator.SetFloat(SpeedHash, 0f);
            animator.SetBool(IsDeadHash, true);
        }
        if (block == null) block = new MaterialPropertyBlock();
        Color hitTint = new Color(1f, 0.32f, 0.32f, 1f);
        foreach (Renderer r in modelRenderers)
        {
            if (r == null) continue;
            block.Clear();
            block.SetColor(BaseColorId, hitTint);
            r.SetPropertyBlock(block);
        }
    }
}
