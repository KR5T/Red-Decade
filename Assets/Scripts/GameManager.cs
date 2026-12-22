using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public void RestartLevelButton()
    {
        GameAudio.PlayUI("SFX_UI_Click", 0.8f);
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        GameAudio.SetBulletTimeAudio(false);
        PlayerHealth.ResetDeathFlag();
        int currentScene = SceneManager.GetActiveScene().buildIndex;
        SceneManager.LoadScene(currentScene);
    }

    public void MainMenuButton()
    {
        GameAudio.PlayUI("SFX_UI_Click", 0.8f);
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        GameAudio.SetBulletTimeAudio(false);
        PlayerHealth.ResetDeathFlag();
        PauseMenuController.ForceCloseIfOpen();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("MainMenu");
    }

    public void QuitButton()
    {
        MainMenuButton();
    }
}
