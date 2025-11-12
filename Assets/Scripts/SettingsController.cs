using UnityEngine;
using UnityEngine.UI;

public class SettingsController : MonoBehaviour
{
    [Header("Bridge")]
    [SerializeField] private MainMenuManager main;

    [Header("Roots (children of SettingsPanel)")]
    [SerializeField] private GameObject settingsLanding;
    [SerializeField] private GameObject privacyPanel;
    [SerializeField] private GameObject infoPanel;

    [Header("Row Buttons (Landing)")]
    [SerializeField] private Button privacyRowButton;
    [SerializeField] private Button infoRowButton;
    [SerializeField] private Button languageRowButton;
    [SerializeField] private Button playGamesRowButton;

    [Header("Language Dropdown")]
    [SerializeField] private GameObject languageDropdown;
    [SerializeField] private GameObject languageRowClosedRoot;
    [SerializeField] private Button languageOutsideBlocker;
    [SerializeField] private Button languageHeaderCloseButton;

    [Header("Sound & Music")]
    [SerializeField] private Button soundButton;
    [SerializeField] private Button musicButton;
    [SerializeField] private Sprite onSprite;
    [SerializeField] private Sprite offSprite;

    [Header("Back Buttons")]
    [SerializeField] private Button settingsBackButton;
    [SerializeField] private Button privacyBackButton;
    [SerializeField] private Button infoBackButton;

    private Image soundImg;
    private Image musicImg;
    private bool soundOn;
    private bool musicOn;


    private const string KEY_SOUND = "settings_sound_on";
    private const string KEY_MUSIC = "settings_music_on";

    private GameObject[] local;

    private void Awake()
    {
        local = new[] { settingsLanding, privacyPanel, infoPanel };
        ShowOnly(settingsLanding);

        // Language init
        SetLanguageOpen(false);

        if (languageRowButton) languageRowButton.onClick.AddListener(ToggleLanguage);
        if (languageOutsideBlocker) languageOutsideBlocker.onClick.AddListener(CloseAllDropdowns);
        if (languageHeaderCloseButton) languageHeaderCloseButton.onClick.AddListener(CloseAllDropdowns);

        // Rows
        if (privacyRowButton) privacyRowButton.onClick.AddListener(() => ShowOnly(privacyPanel));
        if (infoRowButton) infoRowButton.onClick.AddListener(() => ShowOnly(infoPanel));

        // Backs
        if (settingsBackButton) settingsBackButton.onClick.AddListener(() => main?.BacktoMenu());
        if (privacyBackButton) privacyBackButton.onClick.AddListener(() => ShowOnly(settingsLanding));
        if (infoBackButton) infoBackButton.onClick.AddListener(() => ShowOnly(settingsLanding));

        if (playGamesRowButton) playGamesRowButton.interactable = false;

        soundOn = PlayerPrefs.GetInt(KEY_SOUND, 1) == 1;
        musicOn = PlayerPrefs.GetInt(KEY_MUSIC, 1) == 1;

        if (soundButton) soundImg = soundButton.GetComponent<Image>();
        if (musicButton) musicImg = musicButton.GetComponent<Image>();

        if (soundButton) soundButton.onClick.AddListener(ToggleSound);
        if (musicButton) musicButton.onClick.AddListener(ToggleMusic);

        RefreshSoundUI();
        RefreshMusicUI();

    }

    private void ShowOnly(GameObject target)
    {
        foreach (var p in local) if (p) p.SetActive(p == target);
        if (target != settingsLanding) CloseAllDropdowns(); // landing dışına çıkınca kapat
    }

    private void SetLanguageOpen(bool open)
    {
        if (languageRowClosedRoot) languageRowClosedRoot.SetActive(!open);
        if (languageDropdown) languageDropdown.SetActive(open);
        if (languageOutsideBlocker) languageOutsideBlocker.gameObject.SetActive(open);
        if (languageHeaderCloseButton) languageHeaderCloseButton.gameObject.SetActive(open);
    }

    private void CloseAllDropdowns()
    {
        SetLanguageOpen(false);
    }

    private void ToggleLanguage()
    {
        bool isOpen = languageDropdown && languageDropdown.activeSelf;
        SetLanguageOpen(!isOpen);
    }

    private void OpenLanguage()
    {
        SetLanguageOpen(true);
    }

    private void CloseLanguage()
    {
        SetLanguageOpen(false);
    }

    public void SelectLanguage(string code)
    {
        PlayerPrefs.SetString("settings_language", code);
        CloseAllDropdowns();
        // Localization hazır olunca UI refresh burada yapılır.
    }

    private void ToggleSound()
    {
        soundOn = !soundOn;
        PlayerPrefs.SetInt(KEY_SOUND, soundOn ? 1 : 0);
        RefreshSoundUI();

        AudioManager.Instance?.RefreshFromPrefs();   // EKLE
    }

    private void RefreshSoundUI()
    {
        if (!soundImg) return;
        if (onSprite && offSprite) soundImg.sprite = soundOn ? onSprite : offSprite;
        else soundImg.color = soundOn ? Color.white : new Color(1, 1, 1, 0.6f);
    }

    private void ToggleMusic()
    {
        musicOn = !musicOn;
        PlayerPrefs.SetInt(KEY_MUSIC, musicOn ? 1 : 0);
        RefreshMusicUI();

        AudioManager.Instance?.RefreshFromPrefs();   // EKLE
    }

    private void RefreshMusicUI()
    {
        if (!musicImg) return;
        if (onSprite && offSprite) musicImg.sprite = musicOn ? onSprite : offSprite;
        else musicImg.color = musicOn ? Color.white : new Color(1, 1, 1, 0.6f);
    }
}
