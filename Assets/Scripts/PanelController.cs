using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

[DefaultExecutionOrder(-10)]
public class PanelController : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;

    // === Canvas (her zaman üstte) ===
    [Header("Canvas")]
    [SerializeField] private Canvas panelCanvas;          // PanelCanvas
    [SerializeField] private int sortingOrder = 5000;     // en üstte
    [SerializeField] private Image dimOverlay;            // opsiyonel: siyah şeffaf Image

    // === Paneller ===
    [Header("Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject extraStarPanel;
    [SerializeField] private GameObject lostPanel;
    [SerializeField] private GameObject coinsShopPanel;

    // === Sahne adları ===
    [Header("Scenes")]
    [SerializeField] private string levelSelectScene = "LevelSelect";
    [SerializeField] private string mainMenuScene = "MainMenu";   // ✅ YENİ

    [Header("Win Stars UI")]
    [SerializeField] private Image[] winStars = new Image[3];
    [SerializeField] private Sprite winStarEmpty;
    [SerializeField] private Sprite winStarFilled;

    [Header("Win Coins UI")]
    [SerializeField] private TMP_Text winCoinsLabel;

    [Header("Extra Star Ad Button")]
    [SerializeField] private Button btnWatchAdForStar;

    // === Durum ===
    public static PanelController Instance { get; private set; }
    private bool anyPanelOpen = false;

    // === Fiyatlar ===
    [Header("Costs")]
    [SerializeField] private int extraStarCost = 25;

    private enum CoinShopReturn { None, ResumeGame, ReturnToExtraStar }
    private CoinShopReturn coinShopReturn = CoinShopReturn.None;

    public bool IsAnyPanelOpen => anyPanelOpen;

    private void Awake()
    {
        Instance = this;

        if (panelCanvas)
        {
            panelCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            panelCanvas.overrideSorting = true;
            panelCanvas.sortingOrder = sortingOrder;
        }

        if (btnWatchAdForStar) btnWatchAdForStar.onClick.AddListener(OnWatchAdForStarClicked);

        CloseAll();
        SetDim(false);
        Time.timeScale = 1f;
    }

    // ---------- çekirdek ----------
    private void Open(GameObject go)
    {
        CloseAll();
        if (go) go.SetActive(true);
        SetDim(true);
        anyPanelOpen = true;
        Time.timeScale = 0f;
    }

    private void CloseCurrent()
    {
        CloseAll();
        SetDim(false);
        anyPanelOpen = false;
        Time.timeScale = 1f;
    }

    private void CloseAll()
    {
        if (pausePanel) pausePanel.SetActive(false);
        if (winPanel) winPanel.SetActive(false);
        if (extraStarPanel) extraStarPanel.SetActive(false);
        if (coinsShopPanel) coinsShopPanel.SetActive(false);
        if (lostPanel) lostPanel.SetActive(false);
    }

    private void SetDim(bool on)
    {
        if (dimOverlay) dimOverlay.gameObject.SetActive(on);
    }

    private bool IsActive(GameObject go) => go && go.activeInHierarchy;

    // ---------- Public API (butonlarda kullan) ----------
    // Pause
    public void OpenPause() => Open(pausePanel);
    public void ClosePause() => CloseCurrent();

    // Win
    public void OpenWin() => Open(winPanel);

    // Lose akışı
    public void OpenExtraStar() => Open(extraStarPanel); // 3 yanlış olunca
    public void CloseExtraStarOpenLost() => Open(lostPanel);      // X → LostPanel

    // LevelSelect'e dön
    public void GoToLevelSelect()
    {
        Time.timeScale = 1f;
        SetDim(false);
        SceneManager.LoadScene(levelSelectScene);
    }

    // ✅ YENİ: Play Again (mevcut leveli yeniden yükle)
    public void PlayAgain()
    {
        Time.timeScale = 1f;
        SetDim(false);
        var active = SceneManager.GetActiveScene();
        SceneManager.LoadScene(active.buildIndex);
    }

    // ✅ YENİ: Main Menu'ye dön
    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SetDim(false);
        SceneManager.LoadScene(mainMenuScene);
    }

    private void SetWinStars(int stars)
    {
        if (winStars == null) return;
        for (int i = 0; i < winStars.Length; i++)
        {
            var img = winStars[i]; if (!img) continue;
            img.sprite = (i < stars) ? winStarFilled : winStarEmpty;
        }
    }

    public void OpenWinWithStars(int stars, int coinReward)
    {
        if (winCoinsLabel) winCoinsLabel.text = coinReward.ToString();
        SetWinStars(Mathf.Clamp(stars, 0, 3));
        Open(winPanel);
    }

    public void ClaimStarWithCoins()
    {
        var gm = gameManager;
        if (!gm) return;

        if (SaveManager.GetCoins() >= extraStarCost)
        {
            bool ok = gm.BuyExtraStar(extraStarCost);
            if (ok)
            {
                // Paneli kapat ve oyuna devam et
                ResumeGame();
            }
            else
            {
                // Her ihtimale karşı (mistakes==0 vb.) panel kapatıp devam
                ResumeGame();
            }
        }
        else
        {
            OpenCoinsShop_FromExtraStar();
        }
    }

    private void OnWatchAdForStarClicked()
    {
        if (AdsManager.Instance == null) return;

        AdsManager.Instance.ShowRewardedExtraStar(() =>
        {
            // Reklam izlendi, yıldız kazan
            if (gameManager != null)
            {
                gameManager.BuyExtraStar(0); // 0 coin ile (bedava)
            }
            ResumeGame();
        });
    }

    public void OpenCoinsShop()
    {
        if (coinsShopPanel) Open(coinsShopPanel);
    }

    // Oyun içinden (ipucu vb.) açılırsa, X'e basınca oyuna devam etsin
    public void OpenCoinsShop_FromGame()
    {
        coinShopReturn = CoinShopReturn.ResumeGame;
        Open(coinsShopPanel);
    }

    // Kaybettikten sonra "Earn Extra Stars" akışından açılırsa, X'e basınca haritaya dönsün
    public void OpenCoinsShop_FromLost()
    {
        coinShopReturn = CoinShopReturn.ReturnToExtraStar;
        Open(coinsShopPanel);
    }

    // Lost → ExtraStar akışından açılır → X: ExtraStar'a dön
    public void OpenCoinsShop_FromExtraStar()
    {
        coinShopReturn = CoinShopReturn.ReturnToExtraStar;
        Open(coinsShopPanel);
    }

    public void CloseCoinsShop()
    {
        CloseCurrent();

        if (coinShopReturn == CoinShopReturn.ReturnToExtraStar)
        {
            if (extraStarPanel != null)
                Open(extraStarPanel); // ⭐ geri dönmesi burası!
        }

        coinShopReturn = CoinShopReturn.None;
    }

    // Lost paneli doğrudan açabilmek için:
    public void OpenLost() => Open(lostPanel);

    // Paneli kapatıp oyuna devam etmek için:
    public void ResumeGame() => CloseCurrent();


    // Android geri tuşu / ESC: sadece Pause'ı aç-kapat
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsActive(pausePanel)) ClosePause();
            else if (!anyPanelOpen) OpenPause();
            // Win / ExtraStar / Lost açıkken ESC'e dokunmuyoruz.
        }
    }
}
