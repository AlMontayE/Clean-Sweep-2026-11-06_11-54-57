
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyDoorInteraction : MonoBehaviour
{
    [Header("Door Detection")]
    [SerializeField] private float detectionDistance = 1.5f;
    [SerializeField] private float detectionRadius = 0.15f;
    [SerializeField] private float detectionHeight = 1f;

    private NavMeshAgent agent;
    private DoorController activeDoor;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    public bool HandleDoor()
    {
        // Wait for the door we're currently opening
        if (activeDoor != null)
        {
            if (!activeDoor.IsPassableForAI)
            {
                agent.isStopped = true;
                return true;
            }

            // Door is now open enough to pass
            activeDoor = null;
            return false;
        }

        // Check whether the enemy has a path
        if (!agent.isOnNavMesh ||
            agent.pathPending ||
            !agent.hasPath)
        {
            return false;
        }

        // Look ahead along the navigation path
        Vector3 direction =
            agent.steeringTarget - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return false;

        direction.Normalize();

        Vector3 origin =
            transform.position +
            Vector3.up * detectionHeight;

        // Detect nearby doors along the route
        if (Physics.SphereCast(
            origin,
            detectionRadius,
            direction,
            out RaycastHit hit,
            detectionDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            DoorController door =
                hit.collider.GetComponentInParent<DoorController>();

            if (door == null || door.IsPassableForAI)
                return false;

            // Stop and open the door
            activeDoor = door;
            agent.isStopped = true;

            door.OpenForActor(transform.position);

            return true;
        }

        return false;
    }
}

