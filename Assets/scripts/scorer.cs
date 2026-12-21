using System.Collections.Generic;
using UnityEngine;

public class scorer : MonoBehaviour
{
    int hits = 0;
    readonly HashSet<GameObject> counted = new HashSet<GameObject>();

    private void OnCollisionEnter(Collision other)
    {
        GameObject go = other.gameObject;
        bool isHazard = go.GetComponent<obejecthit>() != null
                        || go.GetComponent<flyatplayer>() != null
                        || go.GetComponent<dropper>() != null;
        if (!isHazard || counted.Contains(go)) return;

        counted.Add(go);
        hits++;
        Debug.Log("bu şeye çok rastladın: " + hits);
        if (GameManager.Instance != null) GameManager.Instance.RegisterHit();
    }
}
