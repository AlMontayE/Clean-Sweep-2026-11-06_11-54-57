using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class EnemyStunnable : MonoBehaviour
{
    [Header("References")]
    public Animator animator;
    public NavMeshAgent agent;
    public MonoBehaviour enemyPatrol;
    public MonoBehaviour enemyVision;
    public MonoBehaviour enemyHearing;
    public MonoBehaviour enemyShooting;

    [Header("Settings")]
    public float stunDuration = 4f;

    private Coroutine stunCoroutine;
    private bool isStunned;

    private MonoBehaviour[] behaviours;
    private bool[] previousStates;
    private bool wasAgentStopped;

    public void Stun()
    {
        if (!isActiveAndEnabled) return;

        if (stunCoroutine != null)
            StopCoroutine(stunCoroutine);

        stunCoroutine = StartCoroutine(StunRoutine());
    }

    IEnumerator StunRoutine()
    {
        if (!isStunned)
        {
            isStunned = true;

            behaviours = new MonoBehaviour[]
            {
                enemyPatrol,
                enemyVision,
                enemyHearing,
                enemyShooting
            };

            previousStates = new bool[behaviours.Length];

            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] == null) continue;

                previousStates[i] = behaviours[i].enabled;
                behaviours[i].enabled = false;
            }

            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                wasAgentStopped = agent.isStopped;
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
        }

        if (animator != null)
            animator.SetBool("IsStunned", true);

        yield return new WaitForSeconds(stunDuration);

        if (animator != null)
            animator.SetBool("IsStunned", false);

        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] != null)
                behaviours[i].enabled = previousStates[i];
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
            agent.isStopped = wasAgentStopped;

        isStunned = false;
        stunCoroutine = null;
    }

    void OnDisable()
    {
        if (stunCoroutine != null)
            StopCoroutine(stunCoroutine);

        stunCoroutine = null;
        isStunned = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
            Stun();
    }
}
