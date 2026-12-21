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
        if (!IsFinished) ElapsedTime += Time.deltaTime;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb.rKey.wasPressedThisFrame) Restart();
        if (kb.escapeKey.wasPressedThisFrame) Quit();
    }

    public void RegisterHit()
    {
        if (!IsFinished) Hits++;
    }

    public void Finish()
    {
        if (IsFinished) return;
        IsFinished = true;
        Debug.Log("Bitiş! Süre: " + ElapsedTime.ToString("0.0") + " sn, Çarpma: " + Hits);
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
