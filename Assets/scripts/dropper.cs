using UnityEngine;

public class dropper : MonoBehaviour
{
    [SerializeField] float TimeToWait = 2f;
    [SerializeField] float triggerDistance = 0f;

    MeshRenderer myMeshrenderer;
    Rigidbody myRigidbody;
    Transform playerTransform;
    bool dropped;

    public void ConfigureProximity(float distance)
    {
        triggerDistance = distance;
    }

    void Start()
    {
        myMeshrenderer = GetComponent<MeshRenderer>();
        myRigidbody = GetComponent<Rigidbody>();
        if (myMeshrenderer != null) myMeshrenderer.enabled = false;
        if (myRigidbody != null) myRigidbody.useGravity = false;

        if (triggerDistance > 0f)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }
    }

    void Update()
    {
        if (dropped) return;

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

        dropped = true;
        if (myMeshrenderer != null) myMeshrenderer.enabled = true;
        if (myRigidbody != null) myRigidbody.useGravity = true;
    }
}
