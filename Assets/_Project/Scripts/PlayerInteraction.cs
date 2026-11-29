using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 2.5f;

    private Camera playerCamera;

    void Awake()
    {
        playerCamera = GetComponent<Camera>();
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        // Only interact while controlling the player
        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (keyboard.fKey.wasPressedThisFrame)
        {
            TryInteract();
        }
    }

    void TryInteract()
    {
        // Cast a ray through the center of the camera
        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            // Check if the object belongs to a door
            DoorController door =
                hit.collider.GetComponentInParent<DoorController>();

            if (door != null)
            {
                door.Interact(hit.collider, transform.position);
            }
        }
    }
}

