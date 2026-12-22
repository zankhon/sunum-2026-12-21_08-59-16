using UnityEngine;
using UnityEngine.InputSystem;

public class mover : MonoBehaviour
{
    [SerializeField] float moveSpeed = 10f;
    Rigidbody rb;

    public Vector2 CurrentInput { get; private set; }
    public Vector3 CurrentWorldMoveDir { get; private set; }
    public float MoveSpeed => moveSpeed;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null) rb.sleepThreshold = 0f;
        PrintInstruction();
    }

    void FixedUpdate()
    {
        if (rb == null || rb.isKinematic)
        {
            CurrentInput = Vector2.zero;
            CurrentWorldMoveDir = Vector3.zero;
            return;
        }
        bool locked = GameManager.Instance != null && GameManager.Instance.IsMovementLocked;
        Vector2 input = locked ? Vector2.zero : ReadMoveInput();
        CurrentInput = input;

        Vector3 worldDir = ComputeCameraRelativeDirection(input);
        CurrentWorldMoveDir = worldDir;
        rb.linearVelocity = new Vector3(worldDir.x * moveSpeed, rb.linearVelocity.y, worldDir.z * moveSpeed);
    }

    static Vector3 ComputeCameraRelativeDirection(Vector2 input)
    {
        if (input.sqrMagnitude < 0.0001f) return Vector3.zero;
        Camera cam = Camera.main;

        Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
        fwd.y = 0f;
        fwd = fwd.sqrMagnitude > 0.001f ? fwd.normalized : Vector3.forward;

        Vector3 right = cam != null ? cam.transform.right : Vector3.right;
        right.y = 0f;
        right = right.sqrMagnitude > 0.001f ? right.normalized : Vector3.right;

        return Vector3.ClampMagnitude(fwd * input.y + right * input.x, 1f);
    }

    static Vector2 ReadMoveInput()
    {
        Vector2 v = Vector2.zero;
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1f;
        }
        Gamepad gp = Gamepad.current;
        if (gp != null)
        {
            Vector2 stick = gp.leftStick.ReadValue();
            if (stick.sqrMagnitude > v.sqrMagnitude) v = stick;
        }
        return Vector2.ClampMagnitude(v, 1f);
    }

    void PrintInstruction()
    {
        Debug.Log("Hoşgeldin");
        Debug.Log("WASD / ok tuşları ile hareket et, sağ tık ile kamerayı döndür");
    }
}
