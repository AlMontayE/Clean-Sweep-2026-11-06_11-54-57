
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Player Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth;

    [Header("Death Ragdoll")]
    [SerializeField] private EnemyRagdoll playerDeathBodyPrefab;

    [Header("First Person Death Camera")]
    [SerializeField] private Camera fpsGameplayCamera;
    [SerializeField] private GameObject firstPersonWeapon;

    [SerializeField] private float deathCameraForwardOffset = 0.18f;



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

        // Disable the original player's physical collider.
        CharacterController controller =
            GetComponent<CharacterController>();

        if (controller != null)
            controller.enabled = false;

        // Spawn the full-body ragdoll at the player's position.

        if (playerDeathBodyPrefab != null)
        {
            EnemyRagdoll deathBody = Instantiate(
                playerDeathBodyPrefab,
                transform.position,
                transform.rotation
            );

            // Find the ragdoll's head bone.
            Transform head = null;

            foreach (Transform bone in
                     deathBody.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == "mixamorig:Head")
                {
                    head = bone;
                    break;
                }
            }

            // Attach the existing FPS camera to the head.
            if (head != null && fpsGameplayCamera != null)
            {
                Transform cameraTransform =
                    fpsGameplayCamera.transform;

                // Preserve the current viewing direction.
                Vector3 originalForward =
                    cameraTransform.forward;

                // Reparent only after the player dies.
                cameraTransform.SetParent(head, true);

                // Position the camera near the ragdoll's eyes.
                cameraTransform.position =
                    head.position +
                    originalForward * deathCameraForwardOffset;
            }
            else
            {
                Debug.LogWarning(
                    "Player death camera: head or camera not found!"
                );
            }

            // Hide the original first-person weapon and arms.
            if (firstPersonWeapon != null)
            {
                firstPersonWeapon.SetActive(false);
            }

            // Activate physical ragdoll movement.
            deathBody.ActivateRagdoll();
        }
        else
        {
            Debug.LogWarning(
                "PlayerHealth: PlayerDeathBody prefab not assigned!"
            );
        }




        // Stop door interactions after death.
        PlayerInteraction interaction =
            GetComponentInChildren<PlayerInteraction>();

        if (interaction != null)
            interaction.enabled = false;

        // Let MissionManager handle the death screen.
        MissionManager mission =
            FindFirstObjectByType<MissionManager>();

        if (mission != null)
        {
            mission.OnPlayerDied();
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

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

