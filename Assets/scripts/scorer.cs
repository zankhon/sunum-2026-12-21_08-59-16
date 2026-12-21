using System.Collections.Generic;
using UnityEngine;

public class scorer : MonoBehaviour
{
    int hits = 0;
    readonly HashSet<GameObject> counted = new HashSet<GameObject>();

    private void OnCollisionEnter(Collision other)
    {
        GameObject go = other.gameObject;
        bool isSpinner = go.GetComponent<spinner>() != null;
        bool isProjectile = go.GetComponent<flyatplayer>() != null;
        bool isHazard = isSpinner
                        || isProjectile
                        || go.GetComponent<obejecthit>() != null
                        || go.GetComponent<dropper>() != null;
        if (!isHazard) return;

        if (!counted.Contains(go))
        {
            counted.Add(go);
            hits++;
            Debug.Log("bu şeye çok rastladın: " + hits);
            if (GameManager.Instance != null) GameManager.Instance.RegisterHit();
        }

        if (GameManager.Instance != null)
        {
            if (isSpinner)
                GameManager.Instance.Eliminate("Dönen engele çarptın!");
            else if (isProjectile)
                GameManager.Instance.Eliminate("Tuzak! Sandığı açarken yukarıdan gelen toplar seni eledi!");
        }
    }
}
