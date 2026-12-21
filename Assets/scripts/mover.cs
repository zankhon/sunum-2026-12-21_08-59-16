using UnityEngine;

public class mover : MonoBehaviour
{
    [SerializeField] float moveSpeed = 10f;
    Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        float xValue = Input.GetAxis("Horizontal") * moveSpeed;
        float zValue = Input.GetAxis("Vertical") * moveSpeed;

        rb.linearVelocity = new Vector3(xValue, rb.linearVelocity.y, zValue);
    }
    void PrintInstruction()
    {
        Debug.Log("Hoşgeldin");
        Debug.Log("wasd ile hareket et");


    }





}


