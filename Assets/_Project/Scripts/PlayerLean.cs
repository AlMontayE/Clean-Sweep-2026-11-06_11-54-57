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

        if (keyboard.qKey.wasPressedThisFrame)
        {
            targetLean = targetLean == -1f ? 0f : -1f;
        }

        if (keyboard.eKey.wasPressedThisFrame)
        {
            targetLean = targetLean == 1f ? 0f : 1f;
        }

        currentLean = Mathf.MoveTowards(
            currentLean,
            targetLean,
            leanSpeed * Time.deltaTime
        );

        Vector3 position = transform.localPosition;
        position.x = currentLean * leanDistance;
        transform.localPosition = position;

        transform.localRotation = Quaternion.Euler(
            0f,
            0f,
            -currentLean * leanAngle
        );
    }
}
