using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class FireModePopupUI : MonoBehaviour
{
    [SerializeField] private TMP_Text modeText;
    [SerializeField] private float visibleDuration = 1.2f;
    [SerializeField] private float fadeDuration = 0.3f;

    private CanvasGroup canvasGroup;
    private Coroutine popupRoutine;

    void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    public void ShowMode(bool isAutomatic)
    {
        if (modeText == null)
            return;

        modeText.text = isAutomatic
            ? "FIRE MODE: AUTOMATIC"
            : "FIRE MODE: SEMI-AUTO";

        if (popupRoutine != null)
            StopCoroutine(popupRoutine);

        popupRoutine = StartCoroutine(ShowPopup());
    }

    private IEnumerator ShowPopup()
    {
        canvasGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(visibleDuration);

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, fadeDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        popupRoutine = null;
    }
}
