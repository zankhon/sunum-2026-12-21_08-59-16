using UnityEngine;

public class obejecthit : MonoBehaviour
{
    private void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.tag == "Player")
        {
            GetComponent<MeshRenderer>().material.color = Color.cyan;
            gameObject.tag = "hit";
        }
        

    }
}
