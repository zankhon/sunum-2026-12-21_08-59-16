using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class ChestTrap : MonoBehaviour
{
    public static ChestTrap Instance { get; private set; }

    [SerializeField] Transform lidPivot;
    [SerializeField] triggerproje trapTrigger;
    [SerializeField] float interactDistance = 3.6f;
    [SerializeField] float openDuration = 0.7f;
    [SerializeField] float trapFireDelay = 0.1f;
    [SerializeField] float maxLockDuration = 1.6f;
    [SerializeField] float openAngle = 75f;

    Transform playerTransform;
    float elapsed;
    bool trapFired;

    public bool IsPlayerInRange { get; private set; }
    public bool IsOpening { get; private set; }
    public bool IsOpened { get; private set; }
    public float OpenProgress { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; }

    public void Configure(Transform pivot, triggerproje trigger)
    {
        lidPivot = pivot;
        trapTrigger = trigger;
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        if (lidPivot == null)
        {
            Transform found = transform.Find("KapakPivot");
            if (found != null) lidPivot = found;
        }
        if (trapTrigger != null)
        {
            trapTrigger.SetInteractionOnly(true);
        }
    }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) playerTransform = p.transform;

        if (trapTrigger == null)
        {
            GameObject tGo = GameObject.Find("trigger");
            if (tGo != null) trapTrigger = tGo.GetComponent<triggerproje>();
        }
        if (trapTrigger != null)
        {
            trapTrigger.SetInteractionOnly(true);
        }
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        bool gameOver = gm != null && (gm.IsFinished || gm.IsEliminated);

        if (IsOpening)
        {
            IsPlayerInRange = false;
            elapsed += Time.deltaTime;
            OpenProgress = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, openDuration));
            if (lidPivot != null)
            {
                float eased = 1f - Mathf.Pow(1f - OpenProgress, 3f);
                lidPivot.localRotation = Quaternion.Euler(eased * openAngle, 0f, 0f);
            }

            if (!trapFired && elapsed >= trapFireDelay)
            {
                trapFired = true;
                if (trapTrigger != null) trapTrigger.Fire();
            }

            if (elapsed >= maxLockDuration)
            {
                IsOpening = false;
                IsOpened = true;
                if (gm != null && !gameOver) gm.SetInteracting(false);
            }
            return;
        }

        if (gameOver || IsOpened || playerTransform == null)
        {
            IsPlayerInRange = false;
            return;
        }

        Vector3 a = playerTransform.position;
        Vector3 b = transform.position;
        a.y = 0f;
        b.y = 0f;
        IsPlayerInRange = Vector3.Distance(a, b) <= interactDistance;

        if (IsPlayerInRange && WasInteractPressed())
        {
            BeginInteract();
        }
    }

    public void BeginInteract()
    {
        if (IsOpening || IsOpened) return;
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsFinished || gm.IsEliminated)) return;

        IsOpening = true;
        IsPlayerInRange = false;
        elapsed = 0f;
        OpenProgress = 0f;
        if (gm != null) gm.SetInteracting(true);
        Debug.Log("Sandık açılıyor... Tuzak tetiklendi!");
    }

    static bool WasInteractPressed()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.eKey.wasPressedThisFrame
                || kb.fKey.wasPressedThisFrame
                || kb.enterKey.wasPressedThisFrame
                || kb.numpadEnterKey.wasPressedThisFrame)
                return true;
        }
        Gamepad gp = Gamepad.current;
        if (gp != null)
        {
            if (gp.buttonWest.wasPressedThisFrame || gp.buttonSouth.wasPressedThisFrame)
                return true;
        }
        return false;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
