
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Player Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth;

    public bool IsDead { get; private set; }

    void Awake()
    {
        currentHealth = maxHealth;
        IsDead = false;
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
            return;

        currentHealth = Mathf.Max(
            currentHealth - damage, 0
        );

        Debug.Log("Player Health: " + currentHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        IsDead = true;

        Debug.Log("Player died!");

        // Disable player movement
        PlayerMovement movement =
            GetComponent<PlayerMovement>();

        if (movement != null)
            movement.enabled = false;

        // Disable camera movement
        PlayerLook look =
            GetComponentInChildren<PlayerLook>();

        if (look != null)
            look.enabled = false;

        // Disable shooting
        WeaponController weapon =
            GetComponentInChildren<WeaponController>();

        if (weapon != null)
            weapon.enabled = false;

        // Disable leaning
        PlayerLean lean =
            GetComponentInChildren<PlayerLean>();

        if (lean != null)
            lean.enabled = false;

        // Release mouse cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Temporary testing methods
    [ContextMenu("Test: Take 25 Damage")]
    private void TestDamage()
    {
        if (Application.isPlaying)
            TakeDamage(25);
    }

    [ContextMenu("Test: Fatal Damage")]
    private void TestDeath()
    {
        if (Application.isPlaying)
            TakeDamage(currentHealth);
    }
}

