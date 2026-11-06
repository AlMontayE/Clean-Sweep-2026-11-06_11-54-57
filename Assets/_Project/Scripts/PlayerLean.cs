
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLean : MonoBehaviour
{
    [Header("Leaning")]
    [SerializeField] private float leanDistance = 0.3f;
    [SerializeField] private float leanAngle = 12f;
    [SerializeField] private float leanSpeed = 8f;

    private float currentLean = 0f;
    private float targetLean = 0f;

    void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        // Toggle leaning left
        if (keyboard.qKey.wasPressedThisFrame)
        {
            targetLean = targetLean == -1f ? 0f : -1f;
        }

        // Toggle leaning right
        if (keyboard.eKey.wasPressedThisFrame)
        {
            targetLean = targetLean == 1f ? 0f : 1f;
        }

        // Smoothly move toward the target
        currentLean = Mathf.MoveTowards(
            currentLean,
            targetLean,
            leanSpeed * Time.deltaTime
        );

        // Move camera sideways
        Vector3 position = transform.localPosition;
        position.x = currentLean * leanDistance;
        transform.localPosition = position;

        // Tilt camera
        transform.localRotation = Quaternion.Euler(
            0f,
            0f,
            -currentLean * leanAngle
        );
    }
}
