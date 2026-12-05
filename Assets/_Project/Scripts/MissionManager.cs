using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;

public class MissionManager : MonoBehaviour
{
    [Header("Mission Status")]
    [SerializeField] private int enemiesRemaining;

    [Header("Campaign Progress")]
    [Tooltip("Mission 1 = 0, Mission 2 = 1, Mission 3 = 2. Set per scene.")]
    [SerializeField, Min(0)] private int missionIndex = 0;
    [SerializeField, Min(1)] private int totalMissions = 3;
    [Tooltip("Exact name of the next mission scene. Leave empty for the final mission.")]
    [SerializeField] private string nextMissionSceneName;
    // Use the same save key as MainMenuController.
    private const string ProgressKey = "HighestUnlockedMission";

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
        // Persist the unlock before showing the completion menu.
        UnlockNextMission();

        Debug.Log("MISSION COMPLETE! All hostiles eliminated.");

        PlayerLook playerLook =
            FindFirstObjectByType<PlayerLook>();

        if (playerLook != null)
        {
            playerLook.enabled = false;
        }

        if (missionCompletePanel != null)
        {
            missionCompletePanel.SetActive(true);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void UnlockNextMission()
    {

        int lastMissionIndex = totalMissions - 1;
        if (missionIndex >= lastMissionIndex)
        {
            Debug.Log("Final mission completed. Campaign progress retained.");
            return;
        }
        // Replaying earlier missions must not overwrite newer unlocks.
        int unlocked = PlayerPrefs.GetInt(ProgressKey, 0);
        int nextIndex = missionIndex + 1;

        if (nextIndex > unlocked)
        {
            PlayerPrefs.SetInt(ProgressKey, nextIndex);
            PlayerPrefs.Save();
            Debug.Log($"Campaign saved: Mission {nextIndex + 1} unlocked.");
        }
    }

    public void PlayNextMission()
    {
        if (!missionComplete)
            return;

        if (missionIndex >= totalMissions - 1)
        {
            ReturnToMainMenu();
            return;
        }

        if (string.IsNullOrWhiteSpace(nextMissionSceneName))
        {
            Debug.LogError("MissionManager: Next Mission Scene Name is empty.");
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(nextMissionSceneName);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("MainMenu");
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

        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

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

        yield return new WaitForSecondsRealtime(
            deathViewDuration
        );

        if (deathFadeOverlay != null)
        {
            // Render the death fade over the gameplay HUD.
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

        if (missionFailedPanel != null)
        {
            missionFailedPanel.SetActive(true);
            // The failure menu must appear above the black fade.
            missionFailedPanel.transform.SetAsLastSibling();
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Time.timeScale = 0f;
    }

    public void FinishCampaign()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("ThanksForPlaying");
    }

}
