using UnityEngine;

public class scorer : MonoBehaviour
{

    int hits = 0;
    private void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.tag != "hit")
        {
            hits++;
            Debug.Log("bu şeye çok rastladın:" + hits);
        }
        
    }
}
