

using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float crouchSpeed = 1.8f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Crouching")]
    [SerializeField] private Transform playerCamera;
    [SerializeField] private float standingHeight = 1.8f;
    [SerializeField] private float crouchingHeight = 1.1f;
    [SerializeField] private float crouchSmoothness = 4f;

    private CharacterController controller;
    private float verticalVelocity;

    void Start()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        // Movement input
        float horizontal = 0f;
        float vertical = 0f;

        if (keyboard.aKey.isPressed) horizontal -= 1f;
        if (keyboard.dKey.isPressed) horizontal += 1f;
        if (keyboard.wKey.isPressed) vertical += 1f;
        if (keyboard.sKey.isPressed) vertical -= 1f;

        Vector3 direction =
            transform.right * horizontal +
            transform.forward * vertical;

        direction = Vector3.ClampMagnitude(direction, 1f);

        // Crouching
        bool isCrouching = keyboard.leftCtrlKey.isPressed;

        float targetHeight = isCrouching
            ? crouchingHeight
            : standingHeight;

        controller.height = Mathf.MoveTowards(
            controller.height,
            targetHeight,
            crouchSmoothness * Time.deltaTime
        );

        controller.center = new Vector3(
            0f, controller.height / 2f, 0f
        );

        // Lower or raise the camera
        if (playerCamera != null)
        {
            Vector3 cameraPosition = playerCamera.localPosition;

            float targetCameraHeight = isCrouching ? 1.0f : 1.6f;

            cameraPosition.y = Mathf.MoveTowards(
                cameraPosition.y,
                targetCameraHeight,
                crouchSmoothness * Time.deltaTime
            );

            playerCamera.localPosition = cameraPosition;
        }

        // Gravity
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;

        float currentSpeed = isCrouching
            ? crouchSpeed
            : moveSpeed;

        Vector3 movement = direction * currentSpeed;
        movement.y = verticalVelocity;

        controller.Move(movement * Time.deltaTime);
    }
}
