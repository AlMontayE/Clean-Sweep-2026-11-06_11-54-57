using UnityEngine;
using System.Collections.Generic;

public class FlashbangGrenade : MonoBehaviour
{
    [Header("Flashbang Settings")]
    public float fuseTime = 2f;
    public float stunRadius = 12f;

    [Header("Effects")]
    public AudioClip detonationSound;
    public GameObject flashEffect;

    [Header("Visibility")]
    public LayerMask obstacleMask;

    private float timer;
    private bool detonated;

    void Update()
    {
        timer += Time.deltaTime;

        if (!detonated && timer >= fuseTime)
            Detonate();
    }

    void Detonate()
    {
        detonated = true;

        if (detonationSound != null)
            AudioSource.PlayClipAtPoint(
                detonationSound, transform.position);

        if (flashEffect != null)
        {
            GameObject effect = Instantiate(
                flashEffect, transform.position,
                Quaternion.identity);

            Destroy(effect, 1f);
        }

        Collider[] hits = Physics.OverlapSphere(
            transform.position, stunRadius);

        HashSet<EnemyStunnable> processed = new();

        foreach (Collider hit in hits)
        {
            EnemyStunnable enemy =
                hit.GetComponentInParent<EnemyStunnable>();

            if (enemy == null || !processed.Add(enemy))
                continue;

            Vector3 target = enemy.transform.position
                + Vector3.up * 1.4f;

            Vector3 direction = target - transform.position;

            if (Physics.Linecast(
                transform.position,
                target,
                out RaycastHit obstruction,
                ~0,
                QueryTriggerInteraction.Ignore))
            {
                if (obstruction.collider
                    .GetComponentInParent<EnemyStunnable>()
                    != enemy)
                    continue;
            }

            enemy.Stun();
        }

        FlashPlayer();

        Destroy(gameObject);
    }

    void FlashPlayer()
    {
        PlayerFlashEffect playerFlash =
            FindFirstObjectByType<PlayerFlashEffect>();

        Camera playerCamera = Camera.main;

        if (playerFlash == null || playerCamera == null)
            return;

        Vector3 cameraPosition = playerCamera.transform.position;
        Vector3 toFlash = transform.position - cameraPosition;

        float distance = toFlash.magnitude;

        if (distance > stunRadius || distance < 0.01f)
            return;
        // Only obstacleMask layers block the screen-flash effect.
        if (Physics.Raycast(
            cameraPosition,
            toFlash.normalized,
            distance,
            obstacleMask,
            QueryTriggerInteraction.Ignore))
        {
            return;
        }

        float facing = Vector3.Dot(
            playerCamera.transform.forward,
            toFlash.normalized
        );

        float facingMultiplier = Mathf.Lerp(
            0.2f, 1f,
            Mathf.InverseLerp(-1f, 1f, facing)
        );

        float distanceMultiplier =
            1f - (distance / stunRadius);

        float intensity = Mathf.Clamp01(
            distanceMultiplier * facingMultiplier * 2f
        );

        playerFlash.Flash(intensity);
    }

}
