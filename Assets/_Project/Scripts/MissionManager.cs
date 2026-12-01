using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;

public class MissionManager : MonoBehaviour
{
    [Header("Mission Status")]
    [SerializeField] private int enemiesRemaining;


    [Header("Mission UI")]
    [SerializeField] private TMP_Text hostilesCounterText;
    [SerializeField] private GameObject missionCompletePanel;

    [Header("Mission Failure")]
    [SerializeField] private GameObject missionFailedPanel;
    [SerializeField] private CanvasGroup deathFadeOverlay;

    [SerializeField] private float deathViewDuration = 0.8f;
    [SerializeField] private float fadeDuration = 1.2f;

    private bool deathSequenceStarted;




    private EnemyHealth[] enemies;
    private PlayerHealth playerHealth;
    private bool missionComplete = false;

    void Start()
    {

        if (missionCompletePanel != null)
        {
            missionCompletePanel.SetActive(false);
        }

        if (missionFailedPanel != null)
            missionFailedPanel.SetActive(false);

        if (deathFadeOverlay != null)
        {
            deathFadeOverlay.alpha = 0f;
            deathFadeOverlay.interactable = false;
            deathFadeOverlay.blocksRaycasts = false;
        }


        enemies = FindObjectsByType<EnemyHealth>(
            FindObjectsSortMode.None
        );

        playerHealth = FindFirstObjectByType<PlayerHealth>();

        enemiesRemaining = enemies.Length;
        UpdateHostilesCounter();

        if (enemiesRemaining == 0)
        {
            Debug.LogWarning("No enemies found in mission!");
        }
    }

    void Update()
    {
        if (missionComplete || enemies.Length == 0)
            return;

        // Do not complete the mission if the player died
        if (playerHealth == null || playerHealth.IsDead)
            return;

        int alive = 0;


        foreach (EnemyHealth enemy in enemies)
        {
            if (enemy != null &&
                enemy.gameObject.activeInHierarchy &&
                !enemy.IsDead)
            {
                alive++;
            }
        }


        enemiesRemaining = alive;
        UpdateHostilesCounter();

        if (enemiesRemaining == 0)
        {
            CompleteMission();
        }
    }




    void CompleteMission()
    {
        missionComplete = true;

        Debug.Log("MISSION COMPLETE! All hostiles eliminated.");

        // Stop mouse-look from locking the cursor again.
        PlayerLook playerLook =
            FindFirstObjectByType<PlayerLook>();

        if (playerLook != null)
        {
            playerLook.enabled = false;
        }

        // Display the mission completion screen.
        if (missionCompletePanel != null)
        {
            missionCompletePanel.SetActive(true);
        }

        // Unlock the mouse for UI interaction.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }





    private void UpdateHostilesCounter()
    {
        if (hostilesCounterText != null)
        {
            hostilesCounterText.text =
                $"HOSTILES REMAINING: {enemiesRemaining}";
        }
    }
    public void RestartMission()
    {
        // Restore normal game speed.
        Time.timeScale = 1f;

        // Lock the cursor for first-person gameplay.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Reload the current mission.
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }
    public void OnPlayerDied()
    {
        if (missionComplete || deathSequenceStarted)
            return;

        deathSequenceStarted = true;
        StartCoroutine(PlayDeathSequence());
    }

    private IEnumerator PlayDeathSequence()
    {
        // Briefly show the moment after death.
        yield return new WaitForSecondsRealtime(
            deathViewDuration
        );

        if (deathFadeOverlay != null)
        {
            // Display the fade above the gameplay HUD.
            deathFadeOverlay.transform.SetAsLastSibling();

            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                deathFadeOverlay.alpha = Mathf.Clamp01(
                    elapsed / Mathf.Max(0.01f, fadeDuration)
                );

                yield return null;
            }

            deathFadeOverlay.alpha = 1f;
        }

        // Display the failure screen above the black overlay.
        if (missionFailedPanel != null)
        {
            missionFailedPanel.SetActive(true);
            missionFailedPanel.transform.SetAsLastSibling();
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Pause gameplay while the retry menu is open.
        Time.timeScale = 0f;
    }



}

