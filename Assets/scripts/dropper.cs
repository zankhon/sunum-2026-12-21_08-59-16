using UnityEngine;

public class dropper : MonoBehaviour
{
    [SerializeField] float TimeToWait = 2f;

    MeshRenderer myMeshrenderer;
    Rigidbody myRigidbody;
    void Start()
    {
        myMeshrenderer = GetComponent<MeshRenderer>();
        myRigidbody = GetComponent<Rigidbody>();

        myMeshrenderer.enabled = false;
        myRigidbody.useGravity = false;
    }

    
    void Update()
    {
        if (Time.time > 3)
        {
            myMeshrenderer.enabled = true;
            myRigidbody.useGravity = true;
        }
    }
}
