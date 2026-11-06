
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLook : MonoBehaviour
{
    [SerializeField] private float mouseSensitivity = 0.12f;
    [SerializeField] private Transform playerBody;

    private float verticalRotation = 0f;

    [Header("Recoil")]
    [SerializeField] private float recoilRecoverySpeed = 7f;
    [SerializeField, Range(0f, 1f)]
    private float recoilRecoveryAmount = 0.65f;

    private float pendingRecovery = 0f;


    void Update()
    {
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        if (mouse == null)
            return;

        // Release the cursor when Escape is pressed
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        // Click the Game window to capture the cursor
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (mouse.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            return;
        }

        Vector2 mouseDelta = mouse.delta.ReadValue();

        float mouseX = mouseDelta.x * mouseSensitivity;
        float mouseY = mouseDelta.y * mouseSensitivity;

        // Rotate camera vertically

        verticalRotation -= mouseY;

        // Gradually recover some recoil
        if (pendingRecovery > 0f)
        {
            float recovery = Mathf.Min(
                pendingRecovery,
                recoilRecoverySpeed * Time.deltaTime
            );

            verticalRotation += recovery;
            pendingRecovery -= recovery;
        }

        verticalRotation = Mathf.Clamp(
            verticalRotation, -85f, 85f
        );


        transform.localRotation = Quaternion.Euler(
            verticalRotation, 0f, 0f
        );

        // Rotate player horizontally
        playerBody.Rotate(Vector3.up * mouseX);
    }
    public void ApplyRecoil(float recoilStrength)
    {
        float previousRotation = verticalRotation;

        // Kick the camera upward
        verticalRotation = Mathf.Clamp(
            verticalRotation - recoilStrength,
            -85f,
            85f
        );

        // Store part of the recoil for gradual recovery
        float actualKick = previousRotation - verticalRotation;
        pendingRecovery += actualKick * recoilRecoveryAmount;
    }

}

