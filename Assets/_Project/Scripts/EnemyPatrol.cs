using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemyVision))]
[RequireComponent(typeof(EnemyHearing))]
public class EnemyPatrol : MonoBehaviour
{
    [Header("Patrol Settings")]
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float waitTime = 1f;
    [SerializeField] private float rotationSpeed = 180f;
    [SerializeField] private float turnBeforeMoveAngle = 8f;


    [Header("Investigation Settings")]
    [SerializeField] private float investigationWaitTime = 3f;

    private NavMeshAgent agent;
    private EnemyVision vision;
    private EnemyHearing hearing;
    private EnemyDoorInteraction doorInteraction;

    private int currentPoint = 0;
    private float waitTimer;
    private bool isWaiting;

    private bool isInvestigating;
    private bool investigationWaiting;
    private float investigationTimer;
    private Vector3 lastSoundPosition;
    

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        vision = GetComponent<EnemyVision>();
        hearing = GetComponent<EnemyHearing>();
        doorInteraction = GetComponent<EnemyDoorInteraction>();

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

        agent.isStopped = true;

        agent.SetDestination(patrolPoints[currentPoint].position);
    }

    void Update()
    {
        if (!agent.isOnNavMesh)
            return;

        // Combat takes priority over movement
        if (vision.HasLineOfSight)
        {
            agent.isStopped = true;
            return;
        }


        // Stop and open doors before continuing navigation
        if (doorInteraction != null && doorInteraction.HandleDoor())
        {
            return;
        }


        // Check for a new gunshot
        if (hearing.HasSoundToInvestigate)
        {
            if (!isInvestigating ||
                Vector3.Distance(
                    lastSoundPosition,
                    hearing.InvestigationPosition) > 0.5f)
            {
                StartInvestigation();
            }
        }

        if (isInvestigating)
        {
            UpdateInvestigation();
            return;
        }

        UpdatePatrol();
    }

    void StartInvestigation()
    {
        lastSoundPosition = hearing.InvestigationPosition;

        // Find a walkable position near the gunshot
        if (!NavMesh.SamplePosition(
            lastSoundPosition,
            out NavMeshHit navHit,
            3.5f,
            NavMesh.AllAreas))
        {
            hearing.ClearInvestigation();
            return;
        }

        agent.isStopped = false;

        if (!agent.SetDestination(navHit.position))
        {
            hearing.ClearInvestigation();
            return;
        }

        isInvestigating = true;
        investigationWaiting = false;
        isWaiting = false;
    }

    void UpdateInvestigation()
    {
        // Search briefly after reaching the location
        if (investigationWaiting)
        {
            investigationTimer -= Time.deltaTime;

            if (investigationTimer <= 0f)
            {
                FinishInvestigation();
            }

            return;
        }

        if (ReachedDestination())
        {
            investigationWaiting = true;
            investigationTimer = investigationWaitTime;
            agent.isStopped = true;
            return;
        }

        agent.isStopped = !FaceMovementDirection();
    }

    void FinishInvestigation()
    {
        hearing.ClearInvestigation();

        isInvestigating = false;
        investigationWaiting = false;

        agent.isStopped = true;

        // Return to the previous patrol route
        agent.SetDestination(
            patrolPoints[currentPoint].position
        );
    }

    void UpdatePatrol()
    {
        if (isWaiting)
        {
            waitTimer -= Time.deltaTime;

            if (waitTimer <= 0f)
            {
                isWaiting = false;

                currentPoint =
                    (currentPoint + 1) % patrolPoints.Length;

                agent.isStopped = true;

                agent.SetDestination(
                    patrolPoints[currentPoint].position
                );
            }

            return;
        }

        agent.isStopped = false;

        if (ReachedDestination())
        {
            isWaiting = true;
            waitTimer = waitTime;
            agent.isStopped = true;
            return;
        }


        agent.isStopped = !FaceMovementDirection();

    }

    bool ReachedDestination()
    {
        return !agent.pathPending &&
            agent.remainingDistance <=
                agent.stoppingDistance + 0.1f &&
            (!agent.hasPath ||
                agent.velocity.sqrMagnitude < 0.01f);
    }


    bool FaceMovementDirection()
    {
        // Wait until Unity has calculated the path
        if (agent.pathPending || !agent.hasPath)
            return false;

        Vector3 direction =
            agent.steeringTarget - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return true;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        // Rotate toward the next point on the path
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );

        // Only allow movement when facing the path
        float angle = Quaternion.Angle(
            transform.rotation,
            targetRotation
        );

        return angle <= turnBeforeMoveAngle;
    }

}

