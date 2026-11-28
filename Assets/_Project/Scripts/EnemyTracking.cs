using UnityEngine;

[RequireComponent(typeof(EnemyVision))]
public class EnemyTracking : MonoBehaviour
{
    [Header("Tracking Settings")]
    [SerializeField] private float rotationSpeed = 180f;

    private EnemyVision vision;

    void Awake()
    {
        vision = GetComponent<EnemyVision>();
    }

    void Update()
    {
        // Only track the player when visible
        if (!vision.HasLineOfSight || vision.Target == null)
            return;

        Vector3 direction =
            vision.Target.position - transform.position;

        // Prevent the enemy from tilting up or down
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        // Rotate smoothly toward the player
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }
}

