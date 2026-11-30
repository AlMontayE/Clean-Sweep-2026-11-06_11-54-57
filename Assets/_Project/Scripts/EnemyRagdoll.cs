
using System.Collections.Generic;
using UnityEngine;

public class EnemyRagdoll : MonoBehaviour
{
    [Header("Ragdoll Setup")]
    [SerializeField] private Transform hips;
    [SerializeField] private Animator enemyAnimator;


    [Header("Death Physics")]
    [SerializeField] private Rigidbody chestBody;
    [SerializeField] private float minDeathImpulse = 3f;
    [SerializeField] private float maxDeathImpulse = 6f;


    [Header("Bullet Impact Physics")]
    [SerializeField] private float bulletDeathImpulse = 2.5f;
    [SerializeField] private float bulletVariation = 0.2f;

    private bool hasBulletImpact;
    private Vector3 bulletHitPoint;
    private Vector3 bulletDirection;
    private Rigidbody bulletHitBody;



    private Rigidbody[] ragdollBodies;
    private Collider[] ragdollColliders;
    private bool ragdollActive;

    private void Awake()
    {
        if (hips == null)
        {
            Debug.LogError("EnemyRagdoll: Hips not assigned!");
            return;
        }

        ragdollBodies = hips.GetComponentsInChildren<Rigidbody>(true);

        List<Collider> colliders = new List<Collider>();

        foreach (Rigidbody rb in ragdollBodies)
        {
            rb.isKinematic = true;
            rb.detectCollisions = true;


            foreach (Collider col in rb.GetComponents<Collider>())
            {
                col.enabled = false;
                colliders.Add(col);
            }
        }

        ragdollColliders = colliders.ToArray();
    }
     public void RecordBulletImpact(
        Vector3 hitPoint,
        Vector3 shotDirection,
        Collider hitCollider)
    {
        if (ragdollActive)
            return;

        hasBulletImpact = true;

        bulletHitPoint = hitPoint;
        bulletDirection = shotDirection.normalized;

        // Find the ragdoll bone closest to the hitbox.
        Rigidbody candidate =
            hitCollider.GetComponentInParent<Rigidbody>();

        bulletHitBody = null;

        if (ragdollBodies != null)
        {
            foreach (Rigidbody rb in ragdollBodies)
            {
                if (rb == candidate)
                {
                    bulletHitBody = rb;
                    break;
                }
            }
        }
    }


    public void ActivateRagdoll()
    {
        if (ragdollActive || ragdollBodies == null)
            return;

        ragdollActive = true;

        if (enemyAnimator != null)
            enemyAnimator.enabled = false;

        foreach (Collider col in ragdollColliders)
        {
            col.enabled = true;
        }

        foreach (Rigidbody rb in ragdollBodies)
        {
            rb.isKinematic = false;
            rb.detectCollisions = true;
        }

        if (!hasBulletImpact && chestBody != null)
        {
            // Randomize the direction of the fall.
            Vector2 variation = Random.insideUnitCircle.normalized;

            Vector3 direction = (
                transform.right * variation.x +
                transform.forward * variation.y +
                Vector3.up * Random.Range(0.05f, 0.25f)
            ).normalized;

            // Offset the impact position to create rotation.
            Vector3 forcePoint =
                chestBody.worldCenterOfMass +
                transform.right * Random.Range(-0.15f, 0.15f) +
                transform.up * 0.12f;

            float impulse = Random.Range(
                minDeathImpulse,
                maxDeathImpulse
            );

            chestBody.AddForceAtPosition(
                direction * impulse,
                forcePoint,
                ForceMode.Impulse
            );
        }

        if (hasBulletImpact)
        {
            Rigidbody targetBody =
                bulletHitBody != null
                ? bulletHitBody
                : chestBody;

            if (targetBody != null)
            {
                Vector3 randomness =
                    Random.insideUnitSphere * bulletVariation;

                Vector3 pushDirection =
                    (bulletDirection + randomness).normalized;

                targetBody.AddForceAtPosition(
                    pushDirection * bulletDeathImpulse,
                    bulletHitPoint,
                    ForceMode.Impulse
                );
            }
        }

        IgnorePlayerCollisions();

    }

    private void IgnorePlayerCollisions()
    {
        PlayerHealth player =
            FindFirstObjectByType<PlayerHealth>();

        if (player == null)
            return;

        CharacterController playerController =
            player.GetComponent<CharacterController>();

        if (playerController == null)
            return;

        // Ignore collisions with every collider
        // belonging to this dead enemy.
        Collider[] corpseColliders =
            GetComponentsInChildren<Collider>(true);

        foreach (Collider col in corpseColliders)
        {
            if (col.enabled && col.gameObject.activeInHierarchy)
            {
                Physics.IgnoreCollision(
                    playerController,
                    col,
                    true
                );
            }
        }
    }

}
