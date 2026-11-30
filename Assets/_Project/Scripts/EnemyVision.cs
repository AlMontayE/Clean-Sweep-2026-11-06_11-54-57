
using UnityEngine;
using System;

public class EnemyVision : MonoBehaviour
{
    [Header("Vision Settings")]
    [SerializeField] private Transform player;
    [SerializeField] private float viewDistance = 10f;
    [SerializeField] private float fieldOfView = 100f;
    [SerializeField] private float eyeHeight = 1.5f;

    public bool HasLineOfSight { get; private set; }
    public Transform Target => player;

    void Start()
    {
        if (player == null)
        {
            PlayerHealth playerHealth =
                FindFirstObjectByType<PlayerHealth>();

            if (playerHealth != null)
                player = playerHealth.transform;
        }
    }

    void Update()
    {
        HasLineOfSight = false;

        if (player == null)
            return;

        Vector3 eyePosition =
            transform.position + Vector3.up * eyeHeight;

        Vector3 targetPosition =
            player.position + Vector3.up * 0.8f;

        Vector3 direction = targetPosition - eyePosition;
        float distance = direction.magnitude;

        if (distance > viewDistance || distance < 0.01f)
            return;

        Vector3 flatDirection =
            Vector3.ProjectOnPlane(direction, Vector3.up);

        Vector3 flatForward =
            Vector3.ProjectOnPlane(transform.forward, Vector3.up);

        if (Vector3.Angle(flatForward, flatDirection) >
            fieldOfView * 0.5f)
            return;

        // Detect everything between the enemy and player.
        RaycastHit[] hits = Physics.RaycastAll(
            eyePosition,
            direction.normalized,
            distance + 0.1f,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        // RaycastAll does not guarantee hit order.
        Array.Sort(
            hits,
            (a, b) => a.distance.CompareTo(b.distance)
        );

        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform = hit.collider.transform;

            // Ignore all colliders belonging to this enemy.
            if (hitTransform.IsChildOf(transform))
                continue;

            // The nearest non-self hit determines visibility.
            HasLineOfSight =
                hitTransform == player ||
                hitTransform.IsChildOf(player);

            break;
        }
    }
}
