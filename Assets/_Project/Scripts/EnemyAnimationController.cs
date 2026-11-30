
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAnimationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;

    [Header("Movement Animation")]
    [SerializeField] private float movementThreshold = 0.1f;

    private NavMeshAgent agent;
    private EnemyVision vision;

    private static readonly int IsMoving =
        Animator.StringToHash("IsMoving");

    private static readonly int IsEngaging =
        Animator.StringToHash("IsEngaging");


    private static readonly int Fire =
        Animator.StringToHash("Fire");


    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        vision = GetComponent<EnemyVision>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    void Update()
    {
        if (animator == null)
            return;

        // Check whether the enemy sees the player
        bool engaging =
            vision != null &&
            vision.isActiveAndEnabled &&
            vision.HasLineOfSight;

        animator.SetBool(IsEngaging, engaging);

        // Determine whether the enemy is moving
        bool moving =
            agent.isOnNavMesh &&
            !agent.isStopped &&
            agent.velocity.sqrMagnitude >
            movementThreshold * movementThreshold;

        animator.SetBool(IsMoving, moving);
    }


    public void PlayFireAnimation()
    {
        if (animator == null)
            return;

        animator.SetTrigger(Fire);
    }


    public bool IsReadyToShoot
    {
        get
        {
            if (animator == null ||
                !animator.isActiveAndEnabled)
                return false;

            if (animator.IsInTransition(0))
                return false;

            return animator.GetCurrentAnimatorStateInfo(0)
                .IsName("Enemy_AimIdle");
        }
    }


}

