using UnityEngine;

public class triggerproje : MonoBehaviour
{
    [SerializeField] GameObject projectile1;
    [SerializeField] GameObject projectile2;
    [SerializeField] GameObject projectile3;
    [SerializeField] GameObject projectile4;
    bool fired;

    private void OnTriggerEnter(Collider other)
    {
        if (fired || !other.CompareTag("Player")) return;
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
