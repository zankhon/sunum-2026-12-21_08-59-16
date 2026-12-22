using UnityEngine;

public class MovingObstacle : MonoBehaviour
{
    [SerializeField] Vector3 moveOffset = new Vector3(3.5f, 0f, 0f);
    [SerializeField] float speed = 2.0f;
    [SerializeField] float phaseOffset = 0f;
    [SerializeField] bool isLethal = true;
    [SerializeField] string eliminationReason = "Hareketli engele çarptın!";

    Vector3 startPosition;

    public bool IsLethal => isLethal;

    public void Configure(Vector3 offset, float moveSpeed, float phase, bool lethal, string reason = "Hareketli engele çarptın!")
    {
        moveOffset = offset;
        speed = moveSpeed;
        phaseOffset = phase;
        isLethal = lethal;
        eliminationReason = reason;
    }

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        float t = Mathf.Sin(Time.timeSinceLevelLoad * speed + phaseOffset);
        transform.position = startPosition + moveOffset * t;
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
        if (!isLethal || go == null || !go.CompareTag("Player")) return;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.Eliminate(eliminationReason);
        }
    }
}
