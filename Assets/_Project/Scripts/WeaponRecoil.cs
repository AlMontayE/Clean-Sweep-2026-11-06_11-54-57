
using UnityEngine;

public class WeaponRecoil : MonoBehaviour
{
    [Header("Visual Recoil")]
    [SerializeField] private float kickDistance = 0.05f;
    [SerializeField] private float kickAngle = 4f;

    [Header("Recovery")]
    [SerializeField] private float positionRecoverySpeed = 0.3f;
    [SerializeField] private float rotationRecoverySpeed = 25f;

    private Vector3 originalPosition;
    private Quaternion originalRotation;

    private float currentKick = 0f;
    private float currentAngle = 0f;

    void Start()
    {
        originalPosition = transform.localPosition;
        originalRotation = transform.localRotation;
    }

    void LateUpdate()
    {
        // Gradually recover from recoil
        currentKick = Mathf.MoveTowards(
            currentKick,
            0f,
            positionRecoverySpeed * Time.deltaTime
        );

        currentAngle = Mathf.MoveTowards(
            currentAngle,
            0f,
            rotationRecoverySpeed * Time.deltaTime
        );

        // Move the rifle backward
        transform.localPosition = originalPosition +
            new Vector3(0f, 0f, -currentKick);

        // Tilt the barrel upward
        transform.localRotation = originalRotation *
            Quaternion.Euler(-currentAngle, 0f, 0f);
    }

    public void PlayRecoil()
    {
        currentKick = Mathf.Min(
            currentKick + kickDistance,
            kickDistance * 2f
        );

        currentAngle = Mathf.Min(
            currentAngle + kickAngle,
            kickAngle * 2f
        );
    }
}

