using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Simple first-person walking camera for testing PMJWay navigation in Play Mode.
/// Uses Unity 6's Input System: WASD to walk, hold Right Mouse Button to look around.
/// </summary>
public class SimpleWalkerCamera : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Walking speed in meters per second.")]
    public float walkSpeed = 4.0f;

    [Tooltip("Sprint speed when holding Left Shift.")]
    public float sprintSpeed = 8.0f;

    [Tooltip("Mouse look sensitivity while holding Right Mouse Button.")]
    public float lookSensitivity = 0.2f;

    [Tooltip("Lock camera height to human eye level (e.g., 1.6m). Set 0 to allow free flying.")]
    public float fixedEyeHeight = 1.6f;

    private float yaw;
    private float pitch;

    private void Start()
    {
        Vector3 euler = transform.eulerAngles;
        yaw = euler.y;
        pitch = euler.x;
        if (pitch > 180f) pitch -= 360f;
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (kb == null) return;

        // Hold Right Mouse Button to look around
        if (mouse != null && mouse.rightButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue();
            yaw += delta.x * lookSensitivity;
            pitch -= delta.y * lookSensitivity;
            pitch = Mathf.Clamp(pitch, -80f, 80f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        // WASD movement along the horizontal ground plane
        Vector3 moveInput = Vector3.zero;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput += Vector3.forward;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput += Vector3.back;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput += Vector3.right;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput += Vector3.left;

        if (moveInput.sqrMagnitude > 0.01f)
        {
            Vector3 forwardFlat = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
            Vector3 rightFlat = new Vector3(transform.right.x, 0f, transform.right.z).normalized;

            Vector3 moveDir = (forwardFlat * moveInput.z + rightFlat * moveInput.x).normalized;
            float speed = kb.leftShiftKey.isPressed ? sprintSpeed : walkSpeed;

            transform.position += moveDir * (speed * Time.deltaTime);
        }

        // Keep at human eye height if fixedEyeHeight > 0
        if (fixedEyeHeight > 0f)
        {
            Vector3 pos = transform.position;
            pos.y = fixedEyeHeight;
            transform.position = pos;
        }
    }
}
