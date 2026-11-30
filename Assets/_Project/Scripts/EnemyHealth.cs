
using UnityEngine;
using UnityEngine.AI;

public class EnemyHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;

    [Header("Ragdoll")]
    [SerializeField] private EnemyRagdoll enemyRagdoll;

    private int currentHealth;
    private bool isDead;

    public int CurrentHealth => currentHealth;
    public bool IsDead => isDead;

    void Awake()
    {
        currentHealth = maxHealth;

        if (enemyRagdoll == null)
            enemyRagdoll = GetComponent<EnemyRagdoll>();
    }

    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
            return;

        currentHealth = Mathf.Max(
            currentHealth - damage,
            0
        );

        Debug.Log(
            $"{gameObject.name} took {damage} damage. " +
            $"Health: {currentHealth}/{maxHealth}"
        );

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log($"{gameObject.name} eliminated!");

        // Stop the enemy's navigation.
        NavMeshAgent agent = GetComponent<NavMeshAgent>();

        if (agent != null)
            agent.enabled = false;

        // Stop patrol, vision, shooting, hearing,
        // tracking, and other root AI scripts.
        foreach (MonoBehaviour component in
                 GetComponents<MonoBehaviour>())
        {
            if (component == this ||
                component is EnemyRagdoll)
                continue;

            component.enabled = false;
        }

        // Disable the enemy's main physical collider,
        // but keep the ragdoll bone colliders.
        foreach (Collider col in GetComponents<Collider>())
        {
            col.enabled = false;
        }

        // Activate physics-based death.
        if (enemyRagdoll != null)
        {
            enemyRagdoll.ActivateRagdoll();
        }
        else
        {
            Debug.LogWarning(
                "EnemyRagdoll component is missing!"
            );
        }

        //
    }
}
