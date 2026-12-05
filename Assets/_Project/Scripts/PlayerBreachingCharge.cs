using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerBreachingCharge : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject chargePrefab;

    [Header("Placement")]
    [SerializeField, Min(0.5f)] private float placementRange = 2.5f;
    [SerializeField, Min(0f)] private float surfaceOffset = 0.025f;

    [Header("Charge Inventory")]
    [SerializeField, Min(1)] private int maxCharges = 3;
    [SerializeField] private TMP_Text chargeCounterText;

    [Header("Optional Detonation Effects")]
    [SerializeField] private AudioClip detonationSound;
    [SerializeField, Range(0f, 1f)] private float detonationVolume = 1f;
    [SerializeField] private GameObject explosionEffectPrefab;

    private int chargesRemaining;
    public int ChargesRemaining => chargesRemaining;

    private DoorController chargedDoor;
    private GameObject placedCharge;
    private Vector3 placementActorPosition;

    private void Awake()
    {
        chargesRemaining = Mathf.Max(1, maxCharges);

        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();
    }

    private void Start()
    {
        // The shared player prefab locates each mission's HUD counter at runtime.
        if (chargeCounterText == null)
        {
            GameObject counter = GameObject.Find("BreachingChargeCounterText");
            if (counter != null)
                chargeCounterText = counter.GetComponent<TMP_Text>();
        }

        UpdateChargeCounter();
    }

    private void UpdateChargeCounter()
    {
        if (chargeCounterText != null)
            chargeCounterText.text = $"BREACHING CHARGES: {chargesRemaining}";
    }

    private void Update()
    {
        if (Time.timeScale == 0f || Keyboard.current == null)
            return;

        if (Keyboard.current.vKey.wasPressedThisFrame)
            TryPlaceCharge();

        if (Keyboard.current.nKey.wasPressedThisFrame)
            DetonateCharge();
    }

    private void TryPlaceCharge()
    {
        if (chargesRemaining <= 0)
        {
            Debug.Log("No breaching charges remaining.");
            return;
        }

        if (placedCharge != null)
        {
            Debug.Log("A breaching charge is already placed. Press N to detonate it.");
            return;
        }

        if (playerCamera == null || chargePrefab == null)
        {
            Debug.LogWarning("PlayerBreachingCharge: Assign Player Camera and Charge Prefab.");
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (!Physics.Raycast(ray, out RaycastHit hit, placementRange,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return;

        DoorController door = hit.collider.GetComponentInParent<DoorController>();

        if (door == null || !door.CanPlaceBreachCharge(hit.collider))
            return;

        Vector3 position = hit.point + hit.normal * surfaceOffset;
        Quaternion rotation = Quaternion.LookRotation(hit.normal, Vector3.up);
        // Keep the charge attached if the door moves before detonation.
        placedCharge = Instantiate(chargePrefab, position, rotation, door.transform);
        chargedDoor = door;
        placementActorPosition = playerCamera.transform.position;

        chargesRemaining--;
        UpdateChargeCounter();

        Debug.Log("Breaching charge placed. Press N to detonate.");
    }

    private void DetonateCharge()
    {
        if (placedCharge == null || chargedDoor == null)
            return;

        Vector3 blastPosition = placedCharge.transform.position;

        if (detonationSound != null)
            AudioSource.PlayClipAtPoint(detonationSound, blastPosition, detonationVolume);

        if (explosionEffectPrefab != null)
        {
            GameObject effect = Instantiate(explosionEffectPrefab, blastPosition,
                                             placedCharge.transform.rotation);
            Destroy(effect, 3f);
        }

        Destroy(placedCharge);
        placedCharge = null;
        // Use the placement-side position so remote detonation opens consistently.
        chargedDoor.OpenForActor(placementActorPosition);
        chargedDoor = null;

        Debug.Log("Charge detonated: door breached.");
    }
}
