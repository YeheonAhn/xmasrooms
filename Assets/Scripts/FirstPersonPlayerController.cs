using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 3D first-person controller for the Map scene.
/// WASD moves on the horizontal plane and the mouse controls yaw/pitch.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed class FirstPersonPlayerController : MonoBehaviour
{
    [Header("3D Movement")]
    [SerializeField, Min(0f)] private float moveSpeed = 4f;
    [SerializeField, Min(0f)] private float gravity = 20f;
    [SerializeField, Min(0f)] private float eyeHeight = 1.65f;

    [Header("3D Look")]
    [SerializeField, Min(0f)] private float mouseSensitivity = 0.12f;
    [SerializeField] private float minPitch = -85f;
    [SerializeField] private float maxPitch = 85f;
    [SerializeField] private Camera firstPersonCamera;

    private CharacterController characterController;
    private float pitch;
    private float verticalVelocity;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (firstPersonCamera == null)
            firstPersonCamera = Camera.main;

        if (firstPersonCamera != null)
        {
            Vector3 initialAngles = firstPersonCamera.transform.eulerAngles;
            pitch = NormalizeAngle(initialAngles.x);
            transform.rotation = Quaternion.Euler(0f, initialAngles.y, 0f);
        }
    }

    private void OnEnable()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        Look();
        Move();
        PositionCamera();
    }

    private void Look()
    {
        if (Mouse.current == null || Cursor.lockState != CursorLockMode.Locked)
            return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        float yaw = mouseDelta.x * mouseSensitivity;
        float pitchDelta = mouseDelta.y * mouseSensitivity;

        transform.Rotate(Vector3.up, yaw, Space.World);
        pitch = Mathf.Clamp(pitch - pitchDelta, minPitch, maxPitch);
    }

    private void Move()
    {
        Vector2 input = Vector2.zero;
        if (Keyboard.current != null)
        {
            input = new Vector2(
                (Keyboard.current.dKey.isPressed ? 1f : 0f) - (Keyboard.current.aKey.isPressed ? 1f : 0f),
                (Keyboard.current.wKey.isPressed ? 1f : 0f) - (Keyboard.current.sKey.isPressed ? 1f : 0f));
        }

        input = Vector2.ClampMagnitude(input, 1f);
        Vector3 movement = (transform.right * input.x + transform.forward * input.y) * moveSpeed;

        if (characterController.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity -= gravity * Time.deltaTime;
        movement.y = verticalVelocity;

        characterController.Move(movement * Time.deltaTime);
    }

    private void PositionCamera()
    {
        if (firstPersonCamera == null)
            return;

        firstPersonCamera.transform.position = transform.position + Vector3.up * eyeHeight;
        firstPersonCamera.transform.rotation = Quaternion.Euler(pitch, transform.eulerAngles.y, 0f);
    }

    private static float NormalizeAngle(float angle)
    {
        angle %= 360f;
        if (angle > 180f) angle -= 360f;
        return angle;
    }
}
