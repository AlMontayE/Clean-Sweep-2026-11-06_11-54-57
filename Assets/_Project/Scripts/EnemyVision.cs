

using UnityEngine;

public class EnemyVision : MonoBehaviour
{
    [Header("Vision Settings")]
    [SerializeField] private float viewDistance = 10f;
    [SerializeField] private float fieldOfView = 100f;
    [SerializeField] private float eyeHeight = 1.5f;

    private Transform player;

    public bool HasLineOfSight { get; private set; }
    public Transform Target => player;

    void Start()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject == null)
        {
            Debug.LogError("Player not found!");
            enabled = false;
            return;
        }

        player = playerObject.transform;
    }

    void Update()
    {
        HasLineOfSight = CanSeePlayer();
    }

    private bool CanSeePlayer()
    {
        if (player == null)
            return false;

        Vector3 eyePosition =
            transform.position + Vector3.up * eyeHeight;

        Vector3 playerTarget =
            player.position + Vector3.up * 0.8f;

        Vector3 direction = playerTarget - eyePosition;

        // Check distance
        if (direction.magnitude > viewDistance)
            return false;

        // Check field of view
        Vector3 flatDirection =
            player.position - transform.position;

        flatDirection.y = 0f;

        float angle = Vector3.Angle(
            transform.forward,
            flatDirection
        );

        if (angle > fieldOfView / 2f)
            return false;

        // Check line of sight
        if (Physics.Raycast(
            eyePosition,
            direction.normalized,
            out RaycastHit hit,
            direction.magnitude,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            return hit.collider.transform == player ||
                   hit.collider.transform.IsChildOf(player);
        }

        return false;
    }
}
