using TMPro;
using UnityEngine;

public class DoorInteractionPrompt : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera interactionCamera;
    [SerializeField] private Canvas missionCanvas;
    [SerializeField] private RectTransform promptRoot;
    [SerializeField] private TMP_Text promptLabel;

    [Header("Prompt Position")]
    [SerializeField, Min(0.1f)] private float interactionDistance = 2.5f;
    [SerializeField] private Vector2 screenOffset = new Vector2(0f, 55f);

    private void Awake()
    {
        if (missionCanvas == null)
            missionCanvas = GetComponent<Canvas>();

        HidePrompt();
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f ||
            Cursor.lockState != CursorLockMode.Locked ||
            interactionCamera == null ||
            missionCanvas == null ||
            promptRoot == null ||
            promptLabel == null)
        {
            HidePrompt();
            return;
        }

        Ray ray = interactionCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        // Use the same raycast rules as PlayerInteraction so prompts match the F-key target.
        if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            HidePrompt();
            return;
        }

        DoorController door = hit.collider.GetComponentInParent<DoorController>();
        string prompt = door != null ? door.GetInteractionPrompt(hit.collider) : null;

        if (string.IsNullOrEmpty(prompt))
        {
            HidePrompt();
            return;
        }

        Vector3 screenPoint = interactionCamera.WorldToScreenPoint(hit.point);
        if (screenPoint.z <= 0f)
        {
            HidePrompt();
            return;
        }

        Camera canvasCamera = missionCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : missionCanvas.worldCamera;

        RectTransform canvasRect = (RectTransform)missionCanvas.transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screenPoint, canvasCamera, out Vector2 localPoint))
        {
            HidePrompt();
            return;
        }

        promptLabel.text = prompt;
        promptRoot.anchoredPosition = localPoint + screenOffset;
        if (!promptRoot.gameObject.activeSelf)
            promptRoot.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        HidePrompt();
    }

    private void HidePrompt()
    {
        if (promptRoot != null && promptRoot.gameObject.activeSelf)
            promptRoot.gameObject.SetActive(false);
    }
}
