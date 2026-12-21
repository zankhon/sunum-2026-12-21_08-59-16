using UnityEngine;

public class triggerproje : MonoBehaviour
{
    [SerializeField] GameObject projectile1;
    [SerializeField] GameObject projectile2;
    [SerializeField] GameObject projectile3;
    [SerializeField] GameObject projectile4;
    bool fired;
    bool interactionOnly;

    public bool HasFired => fired;

    public void SetInteractionOnly(bool value)
    {
        interactionOnly = value;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (interactionOnly || fired || !other.CompareTag("Player")) return;
        Fire();
    }

    public void Fire()
    {
        if (fired) return;
        fired = true;
        Activate(projectile1);
        Activate(projectile2);
        Activate(projectile3);
        Activate(projectile4);
    }

    static void Activate(GameObject go)
    {
        if (go != null) go.SetActive(true);
    }
}
