using System;
using UnityEngine;

public class EnemyVision : MonoBehaviour
{
    [Header("Vision Settings")]
    [SerializeField] private Transform player;
    [SerializeField] private float viewDistance = 10f;
    [SerializeField] private float fieldOfView = 100f;
    [SerializeField] private float eyeHeight = 1.5f;

    [Header("Lean Detection")]
    [Tooltip("Assign Player > LeanPivot > Main Camera > FPS_GameplayCamera. The player field must still be the Player root.")]
    [SerializeField] private Transform playerViewpoint;
    [SerializeField] private float bodyTargetHeight = 0.8f;

    public bool HasLineOfSight { get; private set; }
    public Transform Target => player;
    // The patrol and shooting systems share the same visible target position.
    public Vector3 VisibleTargetPoint { get; private set; }
    public bool IsViewpointTarget { get; private set; }

    void Start()
    {
        if (player == null)
        {
            PlayerHealth playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerHealth != null)
                player = playerHealth.transform;
        }

        if (player != null && playerViewpoint == null)
        {
            Camera[] cameras = player.GetComponentsInChildren<Camera>(true);
            foreach (Camera camera in cameras)
            {
                if (camera.name == "FPS_GameplayCamera")
                {
                    playerViewpoint = camera.transform;
                    break;
                }
            }
        }
    }

    void Update()
    {
        HasLineOfSight = false;
        IsViewpointTarget = false;

        if (player == null)
            return;

        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 bodyPoint = player.position + Vector3.up * bodyTargetHeight;

        if (CanSeePoint(eye, bodyPoint, false))
        {
            HasLineOfSight = true;
            VisibleTargetPoint = bodyPoint;
            return;
        }

        if (playerViewpoint != null &&
            CanSeePoint(eye, playerViewpoint.position, true))
        {
            HasLineOfSight = true;
            IsViewpointTarget = true;
            VisibleTargetPoint = playerViewpoint.position;
        }
    }

    bool CanSeePoint(Vector3 origin, Vector3 point, bool mustReachPoint)
    {
        Vector3 direction = point - origin;
        float distance = direction.magnitude;
        if (distance < 0.01f || distance > viewDistance)
            return false;

        Vector3 flatDirection = Vector3.ProjectOnPlane(direction, Vector3.up);
        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);

        if (flatDirection.sqrMagnitude < 0.0001f ||
            Vector3.Angle(flatForward, flatDirection) > fieldOfView * 0.5f)
            return false;
        // Ignore self-colliders without allowing vision through walls.
        RaycastHit[] hits = Physics.RaycastAll(
            origin, direction.normalized, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform = hit.collider.transform;
            if (hitTransform.IsChildOf(transform))
                continue;

            bool belongsToPlayer = hitTransform == player || hitTransform.IsChildOf(player);
            if (belongsToPlayer)
            {

                if (!mustReachPoint)
                    return true;

                continue;
            }

            if (hit.distance < distance - 0.02f)
                return false;
        }

        return true;
    }
}
