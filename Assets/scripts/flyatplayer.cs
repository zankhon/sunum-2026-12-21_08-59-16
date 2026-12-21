using UnityEngine;

public class flyatplayer : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] float speed = 1.0f;
    [SerializeField] Transform player;
    Vector3 playerPosition;
    bool hasTarget;

    void Awake()
    {
        gameObject.SetActive(false);
    }

    void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }
        hasTarget = player != null;
        if (hasTarget) playerPosition = player.position;

        Renderer r = GetComponent<Renderer>();
        if (r != null)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, new Color(1f, 0.22f, 0.08f, 1f));
            r.SetPropertyBlock(block);
        }
    }

    void Update()
    {
        if (!hasTarget) return;
        if (player != null && (GameManager.Instance == null || !GameManager.Instance.IsEliminated))
        {
            playerPosition = player.position;
        }

        MoveToPlayer();

        if (player != null && (transform.position - player.position).sqrMagnitude <= 0.85f * 0.85f)
        {
            HitAndEliminate();
            return;
        }

        DestroyWhenReached();
    }

    void MoveToPlayer()
    {
        transform.position = Vector3.MoveTowards(transform.position, playerPosition, Time.deltaTime * speed);
    }

    void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            HitAndEliminate();
        }
    }

    void HitAndEliminate()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterHit();
            GameManager.Instance.Eliminate("Tuzak! Sandığı açarken yukarıdan gelen toplar seni eledi!");
        }
        Destroy(gameObject);
    }

    void DestroyWhenReached()
    {
        if ((transform.position - playerPosition).sqrMagnitude < 0.0001f)
        {
            Destroy(gameObject);
        }
    }
}
