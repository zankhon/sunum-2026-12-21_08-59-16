using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CinemachineFollow))]
[DisallowMultipleComponent]
public class CameraOrbitController : MonoBehaviour
{
    [SerializeField] float sensitivityX = 0.28f;
    [SerializeField] float sensitivityY = 0.22f;
    [SerializeField] float minPitch = 15f;
    [SerializeField] float maxPitch = 70f;
    [SerializeField] float zoomSpeed = 0.015f;
    [SerializeField] float minDistance = 7f;
    [SerializeField] float maxDistance = 22f;
    [SerializeField] float gamepadTurnSpeed = 120f;

    CinemachineFollow follow;
    float yaw;
    float pitch = 35f;
    float distance = 12.2f;

    public bool IsReady => follow != null;
    public float CurrentYaw => yaw;
    public float CurrentPitch => pitch;

    void Awake()
    {
        follow = GetComponent<CinemachineFollow>();
        if (follow == null) return;

        Vector3 offset = follow.FollowOffset;
        if (offset.sqrMagnitude < 0.01f) offset = new Vector3(0f, 7f, -10f);
        distance = Mathf.Clamp(offset.magnitude, minDistance, maxDistance);

        Vector3 dir = offset / offset.magnitude;
        pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(dir.y, -0.99f, 0.99f)) * Mathf.Rad2Deg, minPitch, maxPitch);
        yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
        ApplyOffset();
    }

    void Update()
    {
        if (follow == null) return;

        bool changed = false;

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                if (delta.sqrMagnitude > 0.0001f)
                {
                    ApplyOrbitDelta(delta.x * sensitivityX, -delta.y * sensitivityY);
                    changed = true;
                }
            }

            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                distance = Mathf.Clamp(distance - scrollY * zoomSpeed, minDistance, maxDistance);
                changed = true;
            }
        }

        Gamepad gp = Gamepad.current;
        if (gp != null)
        {
            Vector2 stick = gp.rightStick.ReadValue();
            if (stick.sqrMagnitude > 0.04f)
            {
                ApplyOrbitDelta(stick.x * gamepadTurnSpeed * Time.deltaTime, -stick.y * gamepadTurnSpeed * 0.7f * Time.deltaTime);
                changed = true;
            }
        }

        if (changed) ApplyOffset();
    }

    public void ApplyOrbitDelta(float deltaYaw, float deltaPitch)
    {
        yaw += deltaYaw;
        pitch = Mathf.Clamp(pitch + deltaPitch, minPitch, maxPitch);
        ApplyOffset();
    }

    void ApplyOffset()
    {
        if (follow == null) return;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        follow.FollowOffset = rot * new Vector3(0f, 0f, -distance);
    }
}
