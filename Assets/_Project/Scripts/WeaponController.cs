using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;

public class WeaponController : MonoBehaviour
{
    [Header("Weapon Settings")]
    [SerializeField] private float weaponRange = 100f;

    [Header("Recoil")]
    [SerializeField] private float verticalRecoil = 1.2f;

    private PlayerLook playerLook;
    [SerializeField] private WeaponRecoil weaponRecoil;


    [Header("Weapon Animations")]
    [SerializeField] private Animator m4Animator;

    [SerializeField] private float emptyReloadTime = 2.8f;



    [Header("Fire Mode")]
    [SerializeField] private float roundsPerMinute = 600f;
    [SerializeField] private bool automaticFire = false;

    private float nextShotTime = 0f;


    [Header("Ammunition")]
    [SerializeField] private int magazineSize = 30;
    [SerializeField] private int reserveAmmo = 90;
    [SerializeField] private float reloadTime = 2f;

    private int currentAmmo;
    private bool isReloading = false;

    [Header("Camera Reference")]
    [SerializeField] private Camera playerCamera;

    [Header("Ammo HUD")]
    [SerializeField] private TMP_Text ammoCounterText;

    void Start()
    {
        currentAmmo = magazineSize;
        UpdateAmmoCounter();
        playerLook = GetComponent<PlayerLook>();

        if (playerCamera == null)
        {
            Debug.LogError(
                "WeaponController: FPS_GameplayCamera not assigned!"
            );
        }
    }

    void Update()
    {
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;


        // Switch firing mode using B
        if (keyboard != null && keyboard.bKey.wasPressedThisFrame)
        {
            automaticFire = !automaticFire;

            Debug.Log("Fire mode: " +
                (automaticFire ? "Automatic" : "Semi-Automatic"));
        }

        // Shooting
        if (mouse != null)
        {
            bool wantsToFire = automaticFire
                ? mouse.leftButton.isPressed
                : mouse.leftButton.wasPressedThisFrame;

            if (wantsToFire)
            {
                Shoot();
            }
        }

        // Reloading
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            StartReload();
        }
    }

    void Shoot()
    {
        if (isReloading)
            return;

        if (IsDrawing())
            return;

        // Prevent firing faster than the weapon allows
        if (Time.time < nextShotTime)
            return;

        if (currentAmmo <= 0)
        {
            Debug.Log("Magazine empty! Press R to reload.");
            return;
        }


        // Calculate when the next shot is allowed
        nextShotTime = Time.time + (60f / roundsPerMinute);

        // Use one bullet
        currentAmmo--;
        UpdateAmmoCounter();


        if (m4Animator != null)
        {
            // Restart the firing animation during automatic fire
            if (m4Animator.GetCurrentAnimatorStateInfo(0)
                .IsName("Fire"))
            {
                m4Animator.Play("Fire", 0, 0f);
            }
            else
            {
                m4Animator.SetTrigger("Fire");
            }
        }


        // Notify nearby enemies of the gunshot
        GunshotNoise.Emit(transform.position, 20f);


        Debug.Log("Ammo: " + currentAmmo + "/" + reserveAmmo);


        if (playerCamera == null)
            return;

        // Shoot through the center of the active gameplay camera
        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

       


        if (Physics.Raycast(ray, out RaycastHit hit, weaponRange))
        {
            Debug.Log("Shot hit: " + hit.collider.gameObject.name);


            // Check if we hit an enemy

            EnemyHealth enemy =
                hit.collider.GetComponentInParent<EnemyHealth>();

            if (enemy != null)
            {
                DamageHitbox hitbox =
                    hit.collider.GetComponent<DamageHitbox>();


                if (hitbox != null)
                {
                    // Record the bullet impact before damage is applied.
                    EnemyRagdoll ragdoll =
                        enemy.GetComponent<EnemyRagdoll>();

                    if (ragdoll != null)
                    {
                        ragdoll.RecordBulletImpact(
                            hit.point,
                            ray.direction,
                            hit.collider
                        );
                    }

                    enemy.TakeDamage(hitbox.Damage);

                    Debug.Log(
                        $"Hit: {hitbox.gameObject.name} " +
                        $"for {hitbox.Damage} damage"
                    );
                }

            }


        }
        else
        {
            Debug.Log("Shot missed!");
        }

        // Apply recoil after firing
        if (playerLook != null)
        {
            playerLook.ApplyRecoil(verticalRecoil);
        }

        // Animate the rifle's visual recoil
        if (weaponRecoil != null)
        {
            weaponRecoil.PlayRecoil();
        }
    }


    void StartReload()
    {
        if (isReloading ||
            currentAmmo == magazineSize ||
            reserveAmmo <= 0 ||
            IsDrawing())
            return;

        bool emptyMagazine = currentAmmo == 0;

        StartCoroutine(Reload(emptyMagazine));
    }


    IEnumerator Reload(bool emptyMagazine)
    {
        isReloading = true;


        if (m4Animator != null)
        {
            m4Animator.SetTrigger(
                emptyMagazine ? "ReloadEmpty" : "Reload"
            );
        }


        Debug.Log("Reloading...");

        // Wait for the reload to finish
        yield return new WaitForSeconds(emptyMagazine ? emptyReloadTime : reloadTime);

        int ammoNeeded = magazineSize - currentAmmo;
        int ammoToLoad = Mathf.Min(ammoNeeded, reserveAmmo);

        currentAmmo += ammoToLoad;
        reserveAmmo -= ammoToLoad;
        UpdateAmmoCounter();

        isReloading = false;

        Debug.Log("Reload complete! Ammo: " +
                  currentAmmo + "/" + reserveAmmo);
    }


    private bool IsDrawing()
    {
        if (m4Animator == null)
            return false;

        if (m4Animator.GetCurrentAnimatorStateInfo(0)
            .IsName("Draw"))
            return true;

        if (m4Animator.IsInTransition(0) &&
            m4Animator.GetNextAnimatorStateInfo(0)
            .IsName("Draw"))
            return true;

        return false;
    }


    private void UpdateAmmoCounter()
    {
        if (ammoCounterText != null)
        {
            ammoCounterText.text =
                $"{currentAmmo:00} / {reserveAmmo:00}";
        }
    }


}
