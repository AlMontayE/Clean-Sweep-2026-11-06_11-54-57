using UnityEngine;
using TMPro;

public class FlashbangThrower : MonoBehaviour
{
    [Header("Flashbang Settings")]
    public GameObject flashbangPrefab;
    public Transform throwPoint;

    public float throwSpeed = 8f;
    public float upwardSpeed = 1.5f;
    public int flashbangCount = 3;

    [Header("HUD")]
    public TMP_Text flashbangCounterText;

    void Start()
    {
        UpdateFlashbangCounter();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.G) && flashbangCount > 0)
        {
            ThrowFlashbang();
        }
    }

    void ThrowFlashbang()
    {
        if (flashbangPrefab == null || throwPoint == null)
            return;

        GameObject grenade = Instantiate(
            flashbangPrefab,
            throwPoint.position,
            throwPoint.rotation
        );

        Rigidbody rb = grenade.GetComponent<Rigidbody>();

        if (rb != null)
        {
            Vector3 throwVelocity =
                throwPoint.forward * throwSpeed +
                Vector3.up * upwardSpeed;

            rb.linearVelocity = throwVelocity;
            rb.angularVelocity =
                Random.insideUnitSphere * 3f;
        }

        flashbangCount--;
        UpdateFlashbangCounter();
    }

    void UpdateFlashbangCounter()
    {
        if (flashbangCounterText != null)
        {
            flashbangCounterText.text =
                "FLASHBANGS  " + flashbangCount;
        }
    }
}
