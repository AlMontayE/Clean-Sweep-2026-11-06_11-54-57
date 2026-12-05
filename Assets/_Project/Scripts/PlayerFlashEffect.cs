using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class PlayerFlashEffect : MonoBehaviour
{
    [Header("UI")]
    public Image flashOverlay;

    [Header("Settings")]
    public float flashDuration = 4f;
    public float fullWhiteDuration = 0.3f;

    private Coroutine flashCoroutine;

    public void Flash(float intensity)
    {
        if (flashOverlay == null)
            return;

        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);
        // Restart the flash effect if another flashbang detonates during the fade.
        flashCoroutine = StartCoroutine(
            FlashRoutine(Mathf.Clamp01(intensity))
        );
    }

    IEnumerator FlashRoutine(float intensity)
    {
        SetAlpha(intensity);

        yield return new WaitForSeconds(fullWhiteDuration);

        float elapsed = 0f;
        float fadeTime = Mathf.Max(0.01f, flashDuration - fullWhiteDuration);

        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;

            float alpha = Mathf.Lerp(
                intensity, 0f,
                elapsed / fadeTime
            );

            SetAlpha(alpha);
            yield return null;
        }

        SetAlpha(0f);
        flashCoroutine = null;
    }

    void SetAlpha(float alpha)
    {
        Color color = flashOverlay.color;
        color.a = alpha;
        flashOverlay.color = color;
    }

}
