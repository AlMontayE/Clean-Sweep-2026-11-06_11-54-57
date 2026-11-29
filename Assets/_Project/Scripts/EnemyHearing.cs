
using UnityEngine;

public class EnemyHearing : MonoBehaviour
{
    [Header("Hearing Settings")]
    [SerializeField] private float hearingMultiplier = 1f;

    [Header("Hearing State")]
    [SerializeField] private bool heardGunshot;
    [SerializeField] private Vector3 lastHeardPosition;

    public bool HasSoundToInvestigate => heardGunshot;
    public Vector3 InvestigationPosition => lastHeardPosition;

    void OnEnable()
    {
        heardGunshot = false;
        GunshotNoise.OnGunshot += HandleGunshot;
    }

    void OnDisable()
    {
        GunshotNoise.OnGunshot -= HandleGunshot;
    }

    private void HandleGunshot(Vector3 position, float radius)
    {
        float distance = Vector3.Distance(
            transform.position,
            position
        );

        // Ignore gunshots outside hearing range
        if (distance > radius * hearingMultiplier)
            return;

        // Remember where the gunshot occurred
        lastHeardPosition = position;
        heardGunshot = true;
    }

    public void ClearInvestigation()
    {
        heardGunshot = false;
    }
}

