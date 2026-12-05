using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Mission Scenes")]
    [SerializeField] private string[] missionScenes;

    [Header("Level Selection")]
    [SerializeField] private GameObject levelSelectPanel;
    [SerializeField] private Button[] levelButtons;
    [SerializeField] private GameObject controlsPanel;

    private const string ProgressKey = "HighestUnlockedMission";

    void Start()
    {
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (levelSelectPanel != null)
            levelSelectPanel.SetActive(false);

        UpdateLevelButtons();

        if (controlsPanel != null)
            controlsPanel.SetActive(false);
    }

    public void NewGame()
    {
        // New Game resets unlocked campaign progression.
        PlayerPrefs.SetInt(ProgressKey, 0);
        PlayerPrefs.Save();

        LoadMission(0);
    }

    public void ContinueGame()
    {
        int unlocked = PlayerPrefs.GetInt(ProgressKey, 0);
        LoadMission(Mathf.Clamp(
            unlocked, 0, missionScenes.Length - 1));
    }

    public void OpenLevelSelect()
    {
        UpdateLevelButtons();

        if (levelSelectPanel != null)
            levelSelectPanel.SetActive(true);
    }

    public void CloseLevelSelect()
    {
        if (levelSelectPanel != null)
            levelSelectPanel.SetActive(false);
    }

    public void SelectLevel(int index)
    {
        int unlocked = PlayerPrefs.GetInt(ProgressKey, 0);

        if (index <= unlocked)
            LoadMission(index);
    }

    public void OpenControls()
    {
        if (levelSelectPanel != null)
            levelSelectPanel.SetActive(false);

        if (controlsPanel != null)
            controlsPanel.SetActive(true);
    }

    public void CloseControls()
    {
        if (controlsPanel != null)
            controlsPanel.SetActive(false);
    }

    void UpdateLevelButtons()
    {
        int unlocked = PlayerPrefs.GetInt(ProgressKey, 0);

        for (int i = 0; i < levelButtons.Length; i++)
        {
            if (levelButtons[i] != null)
                levelButtons[i].interactable =
                    i <= unlocked && i < missionScenes.Length;
        }
    }

    void LoadMission(int index)
    {
        if (index < 0 || index >= missionScenes.Length)
        {
            Debug.LogError("Mission index not configured.");
            return;
        }

        if (string.IsNullOrEmpty(missionScenes[index]))
        {
            Debug.LogError("Mission scene name is empty.");
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(missionScenes[index]);
    }

    public void QuitGame()
    {
        Debug.Log("Quitting Clean Sweep");
        Application.Quit();
    }
}
