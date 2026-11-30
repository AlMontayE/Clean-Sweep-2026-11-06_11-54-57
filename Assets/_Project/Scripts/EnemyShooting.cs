
using UnityEngine;

[RequireComponent(typeof(EnemyVision))]
public class EnemyShooting : MonoBehaviour
{
    [Header("Combat Settings")]
    [SerializeField] private int damagePerShot = 35;
    [SerializeField] private float reactionTime = 0.7f;
    [SerializeField] private float fireInterval = 0.9f;
    [SerializeField] private float maxAimAngle = 12f;

    [Header("Shooting Position")]
    [SerializeField] private float eyeHeight = 1.5f;
    [SerializeField] private float muzzleOffset = 0.45f;

    private EnemyVision vision;
    private EnemyAnimationController animationController;

    private float visibleTimer;
    private float nextShotTime;

    void Awake()
    {
        vision = GetComponent<EnemyVision>();
        animationController =
            GetComponent<EnemyAnimationController>();
    }

    void Update()
    {
        Transform target = vision.Target;

        // Stop attacking if we cannot see the player
        if (!vision.HasLineOfSight || target == null)
        {
            visibleTimer = 0f;
            return;
        }

        PlayerHealth playerHealth =
            target.GetComponent<PlayerHealth>();

        if (playerHealth == null || playerHealth.IsDead)
            return;

        // Allow the enemy time to react
        visibleTimer += Time.deltaTime;

        if (visibleTimer < reactionTime)
            return;

        // Wait until the rifle is fully raised
        if (animationController == null ||
            !animationController.IsReadyToShoot)
            return;

        // Respect the weapon's rate of fire
        if (Time.time < nextShotTime)
            return;

        Vector3 origin = transform.position
            + Vector3.up * eyeHeight
            + transform.forward * muzzleOffset;

        Vector3 targetPoint =
            target.position + Vector3.up * 0.8f;

        Vector3 direction = targetPoint - origin;

        // Wait until the enemy faces the player
        Vector3 flatDirection = direction;
        flatDirection.y = 0f;

        if (Vector3.Angle(
            transform.forward, flatDirection) > maxAimAngle)
        {
            return;
        }

        // Fire the shot
        nextShotTime = Time.time + fireInterval;

        // Play firing animation even if the shot misses
        animationController.PlayFireAnimation();

        if (Physics.Raycast(
            origin,
            direction.normalized,
            out RaycastHit hit,
            direction.magnitude + 0.05f,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            PlayerHealth hitPlayer =
                hit.collider.GetComponentInParent<PlayerHealth>();

            if (hitPlayer != null)
            {
                hitPlayer.TakeDamage(damagePerShot);
            }
        }
    }
}

