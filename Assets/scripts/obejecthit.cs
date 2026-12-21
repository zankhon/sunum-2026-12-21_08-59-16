using UnityEngine;

public class obejecthit : MonoBehaviour
{
    [SerializeField] Color hitColor = Color.cyan;
    MeshRenderer meshRenderer;
    bool wasHit;

    void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
    }

    private void OnCollisionEnter(Collision other)
    {
        if (wasHit || !other.gameObject.CompareTag("Player")) return;
        wasHit = true;
        if (meshRenderer != null) meshRenderer.material.color = hitColor;
        gameObject.tag = "hit";
    }
}
