using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemyVision))]
[RequireComponent(typeof(EnemyHearing))]
public class EnemyPatrol : MonoBehaviour
{
    [Header("Guard Behavior")]
    [SerializeField] private bool holdPosition = false;

    [Header("Patrol Settings")]
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float waitTime = 1f;
    [SerializeField] private float rotationSpeed = 180f;
    [SerializeField] private float turnBeforeMoveAngle = 8f;

    [Header("Combat Turning")]
    [SerializeField] private float combatRotationSpeed = 240f;

    [Header("Patrol Turning Animations")]
    [SerializeField] private float minimumAnimatedTurnAngle = 35f;
    [SerializeField] private float turnAnimationDuration = 1.2f;

    [Header("Investigation Settings")]
    [SerializeField] private float investigationWaitTime = 3f;

    private NavMeshAgent agent;
    private EnemyVision vision;
    private EnemyHearing hearing;
    private EnemyDoorInteraction doorInteraction;
    private EnemyAnimationController animationController;

    private int currentPoint = 0;
    private float waitTimer;
    private bool isWaiting;

    private bool isInvestigating;
    private bool investigationWaiting;
    private float investigationTimer;
    private Vector3 lastSoundPosition;

    private bool needsPatrolTurnCheck = true;
    private bool isPatrolTurning;
    private float patrolTurnTimer;

    private Quaternion turnStartRotation;
    private Quaternion turnTargetRotation;
    private Quaternion holdFacingRotation;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        vision = GetComponent<EnemyVision>();
        hearing = GetComponent<EnemyHearing>();
        doorInteraction = GetComponent<EnemyDoorInteraction>();

        animationController =
            GetComponent<EnemyAnimationController>();
        // The agent handles movement while the script controls facing for turn animations.
        agent.updatePosition = true;
        agent.updateRotation = false;
    }

    void Start()
    {

        holdFacingRotation = transform.rotation;

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("Enemy is not on the NavMesh!");
            enabled = false;
            return;
        }

        agent.isStopped = true;

        if (holdPosition)
        {
            agent.ResetPath();
            return;
        }

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            Debug.LogWarning("No patrol points assigned!");
            enabled = false;
            return;
        }

        agent.SetDestination(patrolPoints[currentPoint].position);
    }

    void Update()
    {
        if (!agent.isOnNavMesh)
            return;

        if (vision.HasLineOfSight)
        {
            if (isPatrolTurning)
            {
                isPatrolTurning = false;
                needsPatrolTurnCheck = true;
            }

            agent.isStopped = true;
            FaceCombatTarget();
            return;
        }

        if (holdPosition)
        {
            agent.isStopped = true;
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                holdFacingRotation,
                rotationSpeed * Time.deltaTime
            );
            return;
        }

        if (doorInteraction != null &&
            doorInteraction.HandleDoor())
        {
            return;
        }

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

    void FaceCombatTarget()
    {
        Transform target = vision.Target;
        if (target == null)
            return;

        Vector3 direction = vision.VisibleTargetPoint - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            combatRotationSpeed * Time.deltaTime
        );
    }

    void StartInvestigation()
    {
        isPatrolTurning = false;

        lastSoundPosition = hearing.InvestigationPosition;

        if (!NavMesh.SamplePosition(
            lastSoundPosition,
            out NavMeshHit navHit,
            3.5f,
            NavMesh.AllAreas))
        {
            hearing.ClearInvestigation();
            return;
        }

        agent.isStopped = true;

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
        if (investigationWaiting)
        {
            investigationTimer -= Time.deltaTime;

            if (investigationTimer <= 0f)
                FinishInvestigation();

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

        agent.SetDestination(
            patrolPoints[currentPoint].position
        );

        needsPatrolTurnCheck = true;
    }

    void UpdatePatrol()
    {

        if (isWaiting)
        {
            agent.isStopped = true;
            waitTimer -= Time.deltaTime;

            if (waitTimer <= 0f)
            {
                isWaiting = false;

                currentPoint =
                    (currentPoint + 1) % patrolPoints.Length;

                agent.SetDestination(
                    patrolPoints[currentPoint].position
                );

                needsPatrolTurnCheck = true;
            }

            return;
        }

        if (isPatrolTurning)
        {
            UpdatePatrolTurn();
            return;
        }

        if (ReachedDestination())
        {
            isWaiting = true;
            waitTimer = waitTime;
            agent.isStopped = true;
            return;
        }

        if (needsPatrolTurnCheck)
        {
            agent.isStopped = true;

            if (agent.pathPending || !agent.hasPath)
                return;

            needsPatrolTurnCheck = false;

            Vector3 direction =
                agent.steeringTarget - transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude > 0.001f)
            {
                float signedAngle = Vector3.SignedAngle(
                    transform.forward,
                    direction.normalized,
                    Vector3.up
                );

                if (Mathf.Abs(signedAngle) >=
                    minimumAnimatedTurnAngle &&
                    animationController != null)
                {
                    BeginPatrolTurn(
                        signedAngle,
                        direction.normalized
                    );

                    return;
                }
            }
        }

        agent.isStopped = !FaceMovementDirection();
    }
    // Turn the character root in sync with the patrol turning animation.
    void BeginPatrolTurn(
        float signedAngle,
        Vector3 direction)
    {
        isPatrolTurning = true;
        patrolTurnTimer = 0f;

        agent.isStopped = true;

        turnStartRotation = transform.rotation;
        turnTargetRotation =
            Quaternion.LookRotation(direction);

        animationController.PlayPatrolTurn(signedAngle);
    }

    void UpdatePatrolTurn()
    {
        agent.isStopped = true;

        patrolTurnTimer += Time.deltaTime;

        float progress = Mathf.Clamp01(
            patrolTurnTimer /
            Mathf.Max(0.05f, turnAnimationDuration)
        );

        float smoothProgress =
            Mathf.SmoothStep(0f, 1f, progress);

        transform.rotation = Quaternion.Slerp(
            turnStartRotation,
            turnTargetRotation,
            smoothProgress
        );

        if (progress >= 1f)
        {
            isPatrolTurning = false;
        }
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
        if (agent.pathPending || !agent.hasPath)
            return false;

        Vector3 direction =
            agent.steeringTarget - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return true;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );

        float angle = Quaternion.Angle(
            transform.rotation,
            targetRotation
        );

        return angle <= turnBeforeMoveAngle;
    }
}
