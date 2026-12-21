using UnityEngine;

public class dropper : MonoBehaviour
{
    [SerializeField] float TimeToWait = 2f;

    MeshRenderer myMeshrenderer;
    Rigidbody myRigidbody;
    bool dropped;

    void Start()
    {
        myMeshrenderer = GetComponent<MeshRenderer>();
        myRigidbody = GetComponent<Rigidbody>();
        if (myMeshrenderer != null) myMeshrenderer.enabled = false;
        if (myRigidbody != null) myRigidbody.useGravity = false;
    }

    void Update()
    {
        if (dropped || Time.timeSinceLevelLoad < TimeToWait) return;
        dropped = true;
        if (myMeshrenderer != null) myMeshrenderer.enabled = true;
        if (myRigidbody != null) myRigidbody.useGravity = true;
    }
}
