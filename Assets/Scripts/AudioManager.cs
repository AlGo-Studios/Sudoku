using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Music")]
    [SerializeField] private AudioSource musicSource;     // loop
    [SerializeField] private AudioClip backgroundLoop;    // tek müzik

    [Header("SFX")]
    [SerializeField] private AudioSource sfxSource;       // one-shot
    [SerializeField] private AudioClip sfxUIClick;
    [SerializeField] private AudioClip sfxCellCorrect;
    [SerializeField] private AudioClip sfxCellWrong;

    [Header("Volumes")]
    [Range(0f, 1f)][SerializeField] float musicVolume = 0.35f;
    [Range(0f, 1f)][SerializeField] float sfxVolume = 0.90f;

    // SettingsController ile aynı anahtarlar
    private const string KEY_SOUND = "settings_sound_on";
    private const string KEY_MUSIC = "settings_music_on";

    private void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        EnsureAudioSources();
        RefreshFromPrefs();
        PlayBackgroundIfNeeded();
        SceneManager.sceneLoaded += (_, __) => PlayBackgroundIfNeeded();

        musicSource.volume = musicVolume;
        sfxSource.volume = sfxVolume;
    }

    private void EnsureAudioSources()
    {
        if (!musicSource)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
        }
        if (!sfxSource)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
        }
    }

    public void RefreshFromPrefs()
    {
        bool soundOn = PlayerPrefs.GetInt(KEY_SOUND, 1) == 1;
        bool musicOn = PlayerPrefs.GetInt(KEY_MUSIC, 1) == 1;

        if (sfxSource) sfxSource.mute = !soundOn;
        if (musicSource) musicSource.mute = !musicOn;
    }

    private void PlayBackgroundIfNeeded()
    {
        if (!musicSource || !backgroundLoop) return;
        if (!musicSource.isPlaying)
        {
            musicSource.clip = backgroundLoop;
            musicSource.Play();
        }
        RefreshFromPrefs();
    }

    // --- PUBLIC SFX ---
    public void PlayClick() { if (sfxSource && sfxUIClick) sfxSource.PlayOneShot(sfxUIClick); }
    public void PlayCorrect() { if (sfxSource && sfxCellCorrect) sfxSource.PlayOneShot(sfxCellCorrect); }
    public void PlayWrong() { if (sfxSource && sfxCellWrong) sfxSource.PlayOneShot(sfxCellWrong); }
}
