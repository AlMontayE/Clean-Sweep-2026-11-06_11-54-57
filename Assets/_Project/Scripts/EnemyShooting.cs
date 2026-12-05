using System;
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

    [Header("Enemy Gunshot Audio")]
    [Tooltip("Assign the 3D Audio Source from the EnemyWeaponAudio child.")]
    [SerializeField] private AudioSource gunshotAudioSource;

    [Tooltip("Assign your three AR gunshot variations here.")]
    [SerializeField] private AudioClip[] gunshotClips;

    [Range(0f, 1f)]
    [SerializeField] private float gunshotVolume = 1f;

    private int lastGunshotIndex = -1;

    private EnemyVision vision;
    private EnemyAnimationController animationController;

    private float visibleTimer;
    private float nextShotTime;

    void Awake()
    {
        vision = GetComponent<EnemyVision>();
        animationController = GetComponent<EnemyAnimationController>();
    }

    void Update()
    {
        Transform target = vision.Target;

        if (!vision.HasLineOfSight || target == null)
        {
            visibleTimer = 0f;
            return;
        }

        PlayerHealth playerHealth = target.GetComponent<PlayerHealth>();
        if (playerHealth == null || playerHealth.IsDead)
        {
            visibleTimer = 0f;
            return;
        }

        visibleTimer += Time.deltaTime;
        if (visibleTimer < reactionTime)
            return;

        if (animationController == null || !animationController.IsReadyToShoot)
            return;

        if (Time.time < nextShotTime)
            return;

        Vector3 origin = transform.position +
                         Vector3.up * eyeHeight +
                         transform.forward * muzzleOffset;

        Vector3 targetPoint = vision.VisibleTargetPoint;
        Vector3 direction = targetPoint - origin;
        float distance = direction.magnitude;
        if (distance < 0.01f)
            return;

        Vector3 flatDirection = Vector3.ProjectOnPlane(direction, Vector3.up);
        if (Vector3.Angle(transform.forward, flatDirection) > maxAimAngle)
            return;

        nextShotTime = Time.time + fireInterval;
        animationController.PlayFireAnimation();
        PlayGunshotAudio();
        // Evaluate hits nearest-first so intervening geometry blocks shots.
        RaycastHit[] hits = Physics.RaycastAll(
            origin, direction.normalized, distance + 0.02f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform))
                continue;

            PlayerHealth hitPlayer = hit.collider.GetComponentInParent<PlayerHealth>();
            if (hitPlayer == playerHealth)
                playerHealth.TakeDamage(damagePerShot);

            return;
        }
        // An exposed leaning viewpoint has no collider, so a clear ray counts as a hit.
        if (vision.IsViewpointTarget)
            playerHealth.TakeDamage(damagePerShot);
    }

    private void PlayGunshotAudio()
    {
        if (gunshotAudioSource == null || !gunshotAudioSource.isActiveAndEnabled ||
            gunshotClips == null || gunshotClips.Length == 0)
            return;

        int index;
        if (gunshotClips.Length == 1)
        {
            index = 0;
        }
        else
        {

            index = UnityEngine.Random.Range(0, gunshotClips.Length - 1);
            if (index >= lastGunshotIndex && lastGunshotIndex >= 0)
                index++;
        }

        AudioClip clip = gunshotClips[index];
        if (clip == null)
            return;

        lastGunshotIndex = index;
        gunshotAudioSource.PlayOneShot(clip, gunshotVolume);
    }
}
