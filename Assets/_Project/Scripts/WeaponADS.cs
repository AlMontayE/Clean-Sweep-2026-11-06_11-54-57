
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponADS : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;

    [Header("ADS Settings")]
    [SerializeField]
    private Vector3 adsPosition =
        new Vector3(0f, -0.155f, 0.3f);

    [SerializeField] private float adsFOV = 60f;
    [SerializeField] private float adsSpeed = 10f;

    private Vector3 hipPosition;
    private float hipFOV;

    void Start()
    {
        // Remember the rifle's original position
        hipPosition = transform.localPosition;

        if (playerCamera == null)
        {
            Debug.LogError("Assign the player camera to WeaponADS!");
            enabled = false;
            return;
        }

        // Remember the camera's original FOV
        hipFOV = playerCamera.fieldOfView;
    }

    void Update()
    {
        Mouse mouse = Mouse.current;

        // Check whether the player is aiming
        bool isAiming = mouse != null &&
            Cursor.lockState == CursorLockMode.Locked &&
            mouse.rightButton.isPressed;

        // Choose the weapon's target position
        Vector3 targetPosition = isAiming
            ? adsPosition
            : hipPosition;

        // Smoothly move the rifle
        transform.localPosition = Vector3.Lerp(
            transform.localPosition,
            targetPosition,
            adsSpeed * Time.deltaTime
        );

        // Smoothly adjust camera FOV
        float targetFOV = isAiming ? adsFOV : hipFOV;

        playerCamera.fieldOfView = Mathf.Lerp(
            playerCamera.fieldOfView,
            targetFOV,
            adsSpeed * Time.deltaTime
        );
    }
}
