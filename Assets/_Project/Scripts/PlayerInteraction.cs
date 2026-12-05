using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 2.5f;

    [Header("References")]
    [SerializeField] private Camera interactionCamera;
    [SerializeField] private Transform playerRoot;

    void Awake()
    {

        if (playerRoot == null)
        {
            CharacterController controller =
                GetComponentInParent<CharacterController>();

            if (controller != null)
                playerRoot = controller.transform;
        }

        if (interactionCamera == null)
        {
            Debug.LogError(
                "PlayerInteraction: FPS_GameplayCamera not assigned!"
            );
        }
    }

    void Update()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.fKey.wasPressedThisFrame)
        {
            TryInteract();
        }
    }

    void TryInteract()
    {
        if (interactionCamera == null || playerRoot == null)
            return;
        // The center-screen raycast must match DoorInteractionPrompt.
        Ray ray = interactionCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        Debug.DrawRay(
            ray.origin,
            ray.direction * interactionDistance,
            Color.green,
            2f
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            Debug.Log(
                "Interaction hit: " + hit.collider.name
            );

            DoorController door =
                hit.collider.GetComponentInParent<DoorController>();

            if (door != null)
            {
                door.Interact(
                    hit.collider,
                    playerRoot.position
                );
            }
        }
    }
}
