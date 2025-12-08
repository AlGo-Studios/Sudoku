using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private string levelSelectSceneName = "LevelSelect";

    [Header("Menu Panels")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject marketPanel;

    [Header("Menu Buttons")]
    [SerializeField] private Button btnADS;
    [SerializeField] private Button btnPlay;
    [SerializeField] private Button btnHowToPlay;
    [SerializeField] private Button btnSettings;
    [SerializeField] private Button btnAchievements;
    [SerializeField] private Button btnLeaderboard;
    [SerializeField] private Button btnMarket;

    private GameObject[] allPanels;

    private void Start()
    {
        allPanels = new[] { menuPanel, howToPlayPanel, settingsPanel, marketPanel };

        ShowOnly(menuPanel);

        if (btnPlay) btnPlay.onClick.AddListener(() => SceneManager.LoadScene(levelSelectSceneName));
        if (btnHowToPlay) btnHowToPlay.onClick.AddListener(() => ShowOnly(howToPlayPanel));
        if (btnSettings) btnSettings.onClick.AddListener(() => ShowOnly(settingsPanel));
        if (btnMarket) btnMarket.onClick.AddListener(() => ShowOnly(marketPanel));

        if (btnAchievements) btnAchievements.onClick.AddListener(() => PlayGamesManager.Instance?.ShowAchievements());
        if (btnLeaderboard) btnLeaderboard.onClick.AddListener(() => PlayGamesManager.Instance?.ShowLeaderboard());

        // Banner reklamı göster
        AdsManager.Instance?.ShowBanner(true);
    }

    private void ShowOnly(GameObject target)
    {
        foreach (var p in allPanels)
        {
            if (!p) continue;
            p.SetActive(p == target);
        }
    }

    public void BacktoMenu() => ShowOnly(menuPanel);
}
