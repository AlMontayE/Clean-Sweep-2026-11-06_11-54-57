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
        // Store the hip-fire transform as the ADS return position.
        hipPosition = transform.localPosition;

        if (playerCamera == null)
        {
            Debug.LogError("Assign the player camera to WeaponADS!");
            enabled = false;
            return;
        }

        hipFOV = playerCamera.fieldOfView;
    }

    void Update()
    {
        Mouse mouse = Mouse.current;

        bool isAiming = mouse != null &&
            Cursor.lockState == CursorLockMode.Locked &&
            mouse.rightButton.isPressed;

        Vector3 targetPosition = isAiming
            ? adsPosition
            : hipPosition;

        transform.localPosition = Vector3.Lerp(
            transform.localPosition,
            targetPosition,
            adsSpeed * Time.deltaTime
        );

        float targetFOV = isAiming ? adsFOV : hipFOV;

        playerCamera.fieldOfView = Mathf.Lerp(
            playerCamera.fieldOfView,
            targetFOV,
            adsSpeed * Time.deltaTime
        );
    }
}
