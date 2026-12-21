using UnityEngine;

public class flyatplayer : MonoBehaviour
{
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
    }

    void Update()
    {
        if (!hasTarget) return;
        MoveToPlayer();
        DestroyWhenReached();
    }

    void MoveToPlayer()
    {
        transform.position = Vector3.MoveTowards(transform.position, playerPosition, Time.deltaTime * speed);
    }

    void DestroyWhenReached()
    {
        if ((transform.position - playerPosition).sqrMagnitude < 0.0001f)
        {
            Destroy(gameObject);
        }
    }
}
