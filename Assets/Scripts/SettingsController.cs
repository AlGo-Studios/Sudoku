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

    [Header("Selected Language Row (Open Dropdown)")]
    [SerializeField] private UnityEngine.UI.Image selectedFlag;   // SelectedLanguage/SelectedFlag
    [SerializeField] private LocalizedText selectedText;          // SelectedLanguage/SelectedText

    [Header("Selected Language (Closed Button)")]
    [SerializeField] private UnityEngine.UI.Image closedSelectedFlag;   // Language/LanguageButton/ClosedSelectedFlag
    [SerializeField] private LocalizedText closedSelectedText;

    [Header("Language Flags")]
    [SerializeField] private Sprite flagTR;
    [SerializeField] private Sprite flagEN;
    [SerializeField] private Sprite flagDE;
    [SerializeField] private Sprite flagFR;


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

    private void OnEnable()
    {
        string code = PlayerPrefs.GetString("settings_language", "en"); // istersen "tr" yap
        ApplySelectedLanguageUI(code);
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
        // 1) Kaydet
        PlayerPrefs.SetString("settings_language", code);
        PlayerPrefs.Save();

        // 2) Localization sistemine bildir
        LocalizationManager.EnsureExists();
        LocalizationManager.Instance.SetLanguage(code);

        // 3) Üstteki seçili dil satırını da güncelle
        ApplySelectedLanguageUI(code);

        // 4) Dropdown'ı kapa
        CloseAllDropdowns();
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

    private void ApplySelectedLanguageUI(string code)
    {
        // --- 1) Hangi sprite? ---
        Sprite flagSprite = null;
        switch (code)
        {
            case "tr": flagSprite = flagTR; break;
            case "en": flagSprite = flagEN; break;
            case "de": flagSprite = flagDE; break;
            case "fr": flagSprite = flagFR; break;
        }

        // --- 2) Hangi language key? ---
        string langKey = "english";
        switch (code)
        {
            case "tr": langKey = "turkish"; break;
            case "en": langKey = "english"; break;
            case "de": langKey = "german"; break;
            case "fr": langKey = "french"; break;
        }

        // --- 3) Açık dropdown içindeki satır (SelectedLanguage) ---
        if (selectedFlag != null && flagSprite != null)
            selectedFlag.sprite = flagSprite;

        if (selectedText != null)
            selectedText.SetKey(langKey);

        // --- 4) Kapalı buton içindeki satır (LanguageButton/Closed...) ---
        if (closedSelectedFlag != null && flagSprite != null)
            closedSelectedFlag.sprite = flagSprite;

        if (closedSelectedText != null)
            closedSelectedText.SetKey(langKey);
    }
}
