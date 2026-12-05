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

        NavMeshAgent agent = GetComponent<NavMeshAgent>();

        if (agent != null)
            agent.enabled = false;
        // Disable AI before enabling ragdoll physics.
        foreach (MonoBehaviour component in
                 GetComponents<MonoBehaviour>())
        {
            if (component == this ||
                component is EnemyRagdoll)
                continue;

            component.enabled = false;
        }

        foreach (Collider col in GetComponents<Collider>())
        {
            col.enabled = false;
        }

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

    }
}
