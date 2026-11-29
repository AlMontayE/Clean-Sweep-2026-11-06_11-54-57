using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemyVision))]
public class EnemyPatrol : MonoBehaviour
{
    [Header("Patrol Settings")]
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float waitTime = 1f;
    [SerializeField] private float rotationSpeed = 180f;

    private NavMeshAgent agent;
    private EnemyVision vision;

    private int currentPoint = 0;
    private float waitTimer;
    private bool isWaiting;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        vision = GetComponent<EnemyVision>();

        agent.updatePosition = true;
        agent.updateRotation = false;
    }

    void Start()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            Debug.LogWarning("No patrol points assigned!");
            enabled = false;
            return;
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("Enemy is not on the NavMesh!");
            enabled = false;
            return;
        }

        agent.SetDestination(patrolPoints[currentPoint].position);
    }

    void Update()
    {
        if (!agent.isOnNavMesh)
            return;

        // Stop moving while the player is visible
        if (vision.HasLineOfSight)
        {
            agent.isStopped = true;
            return;
        }

        // Wait briefly at each patrol point
        if (isWaiting)
        {
            waitTimer -= Time.deltaTime;

            if (waitTimer <= 0f)
            {
                isWaiting = false;

                currentPoint =
                    (currentPoint + 1) % patrolPoints.Length;

                agent.isStopped = false;
                agent.SetDestination(
                    patrolPoints[currentPoint].position
                );
            }

            return;
        }

        agent.isStopped = false;

        // Check whether the enemy reached its destination
        if (!agent.pathPending &&
            agent.remainingDistance <= agent.stoppingDistance + 0.1f &&
            (!agent.hasPath || agent.velocity.sqrMagnitude < 0.01f))
        {
            isWaiting = true;
            waitTimer = waitTime;
            agent.isStopped = true;
            return;
        }

        // Face the direction of movement
        Vector3 direction =
            agent.steeringTarget - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }
    }
}

