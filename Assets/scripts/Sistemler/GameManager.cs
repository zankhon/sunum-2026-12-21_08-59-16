using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public int Hits { get; private set; }
    public float ElapsedTime { get; private set; }
    public bool IsFinished { get; private set; }
    public bool IsEliminated { get; private set; }
    public bool IsInteracting { get; private set; }
    public string EliminationReason { get; private set; } = "";

    public bool IsMovementLocked => IsFinished || IsEliminated || IsInteracting;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (!IsFinished && !IsEliminated) ElapsedTime += Time.deltaTime;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb.rKey.wasPressedThisFrame) Restart();
        if (kb.escapeKey.wasPressedThisFrame) Quit();
    }

    public void SetInteracting(bool value)
    {
        if (IsFinished || IsEliminated)
        {
            IsInteracting = false;
            return;
        }
        IsInteracting = value;
    }

    public void RegisterHit()
    {
        if (!IsFinished && !IsEliminated) Hits++;
    }

    public void Finish()
    {
        if (IsFinished || IsEliminated) return;
        IsFinished = true;
        IsInteracting = false;
        Debug.Log("Bitiş! Süre: " + ElapsedTime.ToString("0.0") + " sn, Çarpma: " + Hits);
    }

    public void Eliminate(string reason)
    {
        if (IsFinished || IsEliminated) return;
        IsEliminated = true;
        IsInteracting = false;
        EliminationReason = string.IsNullOrEmpty(reason) ? "Elendin!" : reason;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            Rigidbody rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
            }
            PlayerVisualController pvc = player.GetComponent<PlayerVisualController>();
            if (pvc != null)
            {
                pvc.OnEliminated();
            }
            else
            {
                MeshRenderer mr = player.GetComponent<MeshRenderer>();
                if (mr != null && mr.enabled) mr.material.color = new Color(1f, 0.15f, 0.15f);
            }
        }

        Debug.Log("ELENDİN! " + EliminationReason + " (Süre: " + ElapsedTime.ToString("0.0") + " sn)");
    }

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
