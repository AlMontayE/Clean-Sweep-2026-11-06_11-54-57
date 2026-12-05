using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    [Header("Player Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth;

    [Header("Health HUD")]
    [SerializeField] private Image healthBarFill;
    [SerializeField] private TMP_Text healthCounterText;

    [Header("Damage Screen Effect")]
    [SerializeField] private DamageScreenEffect damageScreenEffect;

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
        UpdateHealthHUD();
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
            return;

        currentHealth = Mathf.Max(
            currentHealth - damage, 0
            );
        UpdateHealthHUD();

        if (damageScreenEffect != null)
        {
            damageScreenEffect.RegisterDamage(damage);
        }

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

        PlayerMovement movement =
            GetComponent<PlayerMovement>();

        if (movement != null)
            movement.enabled = false;

        PlayerLook look =
            GetComponentInChildren<PlayerLook>();

        if (look != null)
            look.enabled = false;

        WeaponController weapon =
            GetComponentInChildren<WeaponController>();

        if (weapon != null)
            weapon.enabled = false;

        PlayerLean lean =
            GetComponentInChildren<PlayerLean>();

        if (lean != null)
            lean.enabled = false;

        CharacterController controller =
            GetComponent<CharacterController>();

        if (controller != null)
            controller.enabled = false;

        if (playerDeathBodyPrefab != null)
        {
            EnemyRagdoll deathBody = Instantiate(
                playerDeathBodyPrefab,
                transform.position,
                transform.rotation
            );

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

            if (head != null && fpsGameplayCamera != null)
            {
                Transform cameraTransform =
                    fpsGameplayCamera.transform;

                Vector3 originalForward =
                    cameraTransform.forward;
                // Transfer the FPS camera to the ragdoll head without changing its view direction.
                cameraTransform.SetParent(head, true);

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

            if (firstPersonWeapon != null)
            {
                firstPersonWeapon.SetActive(false);
            }

            deathBody.ActivateRagdoll();
        }
        else
        {
            Debug.LogWarning(
                "PlayerHealth: PlayerDeathBody prefab not assigned!"
            );
        }

        PlayerInteraction interaction =
            GetComponentInChildren<PlayerInteraction>();

        if (interaction != null)
            interaction.enabled = false;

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

    private void UpdateHealthHUD()
    {
        float healthPercentage =
            (float)currentHealth / maxHealth;

        if (healthBarFill != null)
        {
            healthBarFill.fillAmount = healthPercentage;

            healthBarFill.color = Color.Lerp(
                Color.red,
                new Color(0.55f, 0.75f, 0.6f),
                healthPercentage
            );
        }

        if (healthCounterText != null)
        {
            healthCounterText.text =
                $"HEALTH {currentHealth} / {maxHealth}";
        }
    }

}
