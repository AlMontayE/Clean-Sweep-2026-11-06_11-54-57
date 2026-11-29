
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

    private static readonly int IsMoving =
        Animator.StringToHash("IsMoving");

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    void Update()
    {
        if (animator == null || !agent.isOnNavMesh)
            return;

        bool moving =
            !agent.isStopped &&
            agent.velocity.sqrMagnitude >
            movementThreshold * movementThreshold;

        animator.SetBool(IsMoving, moving);
    }
}
