using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ThanksForPlayingController : MonoBehaviour
{
    [SerializeField] private float returnDelay = 8f;

    private bool returningToMenu = false;

    void Start()
    {
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        StartCoroutine(AutoReturnToMenu());
    }

    IEnumerator AutoReturnToMenu()
    {
        yield return new WaitForSecondsRealtime(returnDelay);

        ReturnToMainMenu();
    }

    public void ReturnToMainMenu()
    {
        if (returningToMenu)
            return;

        returningToMenu = true;

        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
