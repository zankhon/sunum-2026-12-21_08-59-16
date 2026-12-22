using UnityEngine;
using UnityEngine.InputSystem;

public class mover : MonoBehaviour
{
    [SerializeField] float moveSpeed = 10f;
    Rigidbody rb;

    public Vector2 CurrentInput { get; private set; }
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
            return;
        }
        bool locked = GameManager.Instance != null && GameManager.Instance.IsMovementLocked;
        Vector2 input = locked ? Vector2.zero : ReadMoveInput();
        CurrentInput = input;
        rb.linearVelocity = new Vector3(input.x * moveSpeed, rb.linearVelocity.y, input.y * moveSpeed);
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
        Debug.Log("WASD / ok tuşları ile hareket et, dönen engellere dikkat et, yeşil bitiş alanına ulaş");
    }
}
