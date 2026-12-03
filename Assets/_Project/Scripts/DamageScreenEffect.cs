
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class DamageScreenEffect : MonoBehaviour
{
    [Header("Damage Intensity")]
    [SerializeField] private float opacityPerDamage = 0.006f;
    [SerializeField] private float maxRedOpacity = 0.55f;

    [Header("Recovery")]
    [SerializeField] private float recoveryDelay = 2f;
    [SerializeField] private float fadeDuration = 1.5f;

    private CanvasGroup canvasGroup;
    private float timeSinceLastHit = Mathf.Infinity;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private void Update()
    {
        if (timeSinceLastHit < recoveryDelay)
        {
            timeSinceLastHit += Time.deltaTime;
            return;
        }

        // Gradually remove the red tint.
        float fadeSpeed = maxRedOpacity /
            Mathf.Max(0.01f, fadeDuration);

        canvasGroup.alpha = Mathf.MoveTowards(
            canvasGroup.alpha,
            0f,
            fadeSpeed * Time.deltaTime
        );
    }

    public void RegisterDamage(int damage)
    {
        if (damage <= 0)
            return;

        // Every hit increases the redness.
        canvasGroup.alpha = Mathf.Min(
            maxRedOpacity,
            canvasGroup.alpha + damage * opacityPerDamage
        );

        // Restart the recovery timer.
        timeSinceLastHit = 0f;
    }
}
