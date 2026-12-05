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

    [Header("Fire Mode Popup")]
    [SerializeField] private FireModePopupUI fireModePopup;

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

    [Header("Weapon Audio")]
    [Tooltip("2D AudioSource on WeaponHolder/WeaponAudio. Turn off Play On Awake.")]
    [SerializeField] private AudioSource weaponAudio;
    [Tooltip("Assign your three AR gunshot variations here.")]
    [SerializeField] private AudioClip[] arGunshots = new AudioClip[3];
    [SerializeField] private AudioClip equipClip;
    [SerializeField] private AudioClip aimClip;
    [SerializeField] private AudioClip reloadClip;
    [SerializeField] private AudioClip emptyReloadClip;
    [SerializeField] private AudioClip dryFireClip;
    [Range(0f, 1f)][SerializeField] private float gunshotVolume = 0.85f;
    [Range(0f, 1f)][SerializeField] private float handlingVolume = 0.75f;

    private int lastGunshotIndex = -1;
    private bool wasDrawing;

    void Start()
    {
        currentAmmo = magazineSize;
        UpdateAmmoCounter();
        playerLook = GetComponent<PlayerLook>();
        // Find the mission UI at runtime because the player prefab is shared across scenes.
        if (fireModePopup == null)
            fireModePopup = FindFirstObjectByType<FireModePopupUI>();

        if (playerCamera == null)
        {
            Debug.LogError(
                "WeaponController: FPS_GameplayCamera not assigned!"
            );
        }
    }

    void Update()
    {
        // Play the equip sound once per entry into the draw animation.
        bool isDrawingNow = IsDrawing();
        if (isDrawingNow && !wasDrawing)
            PlayWeaponSound(equipClip, handlingVolume);
        wasDrawing = isDrawingNow;

        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (mouse != null && mouse.rightButton.wasPressedThisFrame &&
            !isReloading && !isDrawingNow)
        {
            PlayWeaponSound(aimClip, handlingVolume);
        }

        if (keyboard != null && keyboard.bKey.wasPressedThisFrame)
        {
            automaticFire = !automaticFire;

            if (fireModePopup == null)
                fireModePopup = FindFirstObjectByType<FireModePopupUI>();

            if (fireModePopup != null)
                fireModePopup.ShowMode(automaticFire);
        }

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

        if (Time.time < nextShotTime)
            return;

        if (currentAmmo <= 0)
        {

            nextShotTime = Time.time + (60f / roundsPerMinute);
            PlayWeaponSound(dryFireClip, handlingVolume);
            Debug.Log("Magazine empty! Press R to reload.");
            return;
        }

        nextShotTime = Time.time + (60f / roundsPerMinute);

        currentAmmo--;
        UpdateAmmoCounter();
        PlayRandomGunshot();

        if (m4Animator != null)
        {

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

        GunshotNoise.Emit(transform.position, 20f);

        Debug.Log("Ammo: " + currentAmmo + "/" + reserveAmmo);

        if (playerCamera == null)
            return;

        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        if (Physics.Raycast(ray, out RaycastHit hit, weaponRange))
        {
            Debug.Log("Shot hit: " + hit.collider.gameObject.name);

            EnemyHealth enemy =
                hit.collider.GetComponentInParent<EnemyHealth>();

            if (enemy != null)
            {
                DamageHitbox hitbox =
                    hit.collider.GetComponent<DamageHitbox>();

                if (hitbox != null)
                {

                    EnemyRagdoll ragdoll =
                        enemy.GetComponent<EnemyRagdoll>();

                    if (ragdoll != null)
                    {
                        // Record impact before damage potentially activates the enemy ragdoll.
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

        if (playerLook != null)
        {
            playerLook.ApplyRecoil(verticalRecoil);
        }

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

        PlayWeaponSound(emptyMagazine && emptyReloadClip != null
            ? emptyReloadClip : reloadClip, handlingVolume);

        Debug.Log("Reloading...");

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

    private void PlayWeaponSound(AudioClip clip, float volume)
    {
        if (weaponAudio != null && clip != null)
            weaponAudio.PlayOneShot(clip, volume);
    }

    private void PlayRandomGunshot()
    {
        if (weaponAudio == null || arGunshots == null || arGunshots.Length == 0)
            return;

        int index = Random.Range(0, arGunshots.Length);
        // Avoid playing the same gunshot sample twice consecutively.
        if (arGunshots.Length > 1 && index == lastGunshotIndex)
            index = (index + Random.Range(1, arGunshots.Length)) % arGunshots.Length;

        lastGunshotIndex = index;
        PlayWeaponSound(arGunshots[index], gunshotVolume);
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
