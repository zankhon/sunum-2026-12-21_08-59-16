using System.Collections.Generic;
using UnityEngine;

public class spinner : MonoBehaviour
{
    public static readonly List<spinner> All = new List<spinner>();

    [SerializeField] float xAngle = 0f;
    [SerializeField] float yAngle = 0f;
    [SerializeField] float zAngle = 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { All.Clear(); }

    void Awake() { if (!All.Contains(this)) All.Add(this); }

    void OnDestroy() { All.Remove(this); }

    void Update()
    {
        transform.Rotate(new Vector3(xAngle, yAngle, zAngle) * (Time.deltaTime * 60f));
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

    static void TryEliminate(GameObject go)
    {
        if (go == null || !go.CompareTag("Player")) return;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.Eliminate("Dönen engele çarptın!");
        }
    }
}
