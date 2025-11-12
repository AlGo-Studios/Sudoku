using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelSelectController : MonoBehaviour
{
    [SerializeField] private string mainMenuScene = "MainMenu"; // Build Settings’teki ad

    // Back butonu OnClick burayı çağıracak
    public void OnBackButton()
    {
        Time.timeScale = 1f;       // olası pause durumlarını temizle
        LoadMainMenu();
    }

    // Android geri tuşu desteği
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            OnBackButton();
    }

    private void LoadMainMenu()
    {
        if (!string.IsNullOrEmpty(mainMenuScene))
            SceneManager.LoadScene(mainMenuScene);
        else
            SceneManager.LoadScene(Mathf.Max(0, SceneManager.GetActiveScene().buildIndex - 1));
    }
}
