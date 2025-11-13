// WorldController.cs
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class WorldController : MonoBehaviour
{
    [Header("Identity")]
    public int worldIndex = 0;          // 0=A, 1=B, ...
    public int startLevelIndex = 1;     // A:1, B:51, C:101, D:151, E:201, F:251

    [Header("Setup")]
    public ThemeDatabase themeDB;
    public Image backgroundImage;       // BlockViewport/BackgroundImage
    public Transform nodesParent;       // Content/NodesParent
    public GameObject levelNodePrefab;  // Prefabs/LevelNode.prefab
    public ScrollRect scrollRect;

    [Header("LongPath")]
    public Image longPathImage;         // Content/LongPath altındaki Image

    [Header("Star Sprites")]
    public Sprite starEmpty;
    public Sprite starFilled;

    [Header("Planets")]
    public PlanetAssigner planetAssigner;

    [Header("Difficulty Label")]
    [SerializeField] private TMP_Text difficultyText;

    private const int LEVELS_PER_WORLD = 50;

    ThemeSet theme;

    // WorldController.cs içinde
    void Awake()
    {
        // 1) Tema
        theme = themeDB.Get(worldIndex);
        if (backgroundImage) backgroundImage.sprite = theme.background;

        if (longPathImage) longPathImage.sprite = theme.longPath;

        // 2) JSON'u hazırla
        int totalLevels = LevelsDB.Count; // tetikler ve yükler

        // 3) Point'leri sırala
        var points = nodesParent.GetComponentsInChildren<RectTransform>(true)
                                .Where(t => t != (RectTransform)nodesParent)
                                .OrderBy(t => t.name)
                                .ToArray();

        int unlocked = SaveManager.GetUnlockedLevel();

        for (int i = 0; i < points.Length; i++)
        {
            int levelIndex = startLevelIndex + i; // 1..50, 51..100, ...

            // JSON sınırı dışında kalmasın
            if (levelIndex > totalLevels)
            {
                // Fazla point varsa gizleyebilirsin:
                points[i].gameObject.SetActive(false);
                continue;
            }

            var data = LevelsDB.GetByIndex(levelIndex); // kayıt (difficulty vs.)
                                                        // Instantiate
            var go = Instantiate(levelNodePrefab, points[i]);
            go.name = "Level_" + levelIndex;

            var view = go.GetComponent<LevelNodeView>();
            view.levelIndex = levelIndex;
            view.SetTheme(theme.button);
            view.SetLabel(levelIndex);         // Numara yine otomatik yazılıyor

            bool isUnlocked = levelIndex <= unlocked;
            int stars = SaveManager.GetStars(levelIndex);
            view.starEmpty = starEmpty;
            view.starFilled = starFilled;
            view.SetState(isUnlocked, stars);

            // (Opsiyonel) zorluk etkisi: zorluğa göre buton rengini biraz tintlemek
            // if (data != null) TintByDifficulty(view.buttonBG, data.difficulty);

            var btn = view.buttonBG.GetComponent<Button>();
            btn.onClick.AddListener(() => OnClickLevel(view.levelIndex));
        }

        ApplyWorld(worldIndex, true);
        StartCoroutine(RebuildPlanetsNextFrame());
    }

    public void ApplyWorld(int index, bool resetScroll = true, bool startAtBottom = false)
    {
        index = Mathf.Clamp(index, 0, themeDB.themes.Length - 1);
        worldIndex = index;

        var theme = themeDB.Get(worldIndex);
        if (backgroundImage && theme.background) backgroundImage.sprite = theme.background;
        if (longPathImage && theme.longPath) longPathImage.sprite = theme.longPath;

        RefreshNodes(theme);

        // ✨ Scroll başlangıcı: startAtBottom true ise en ALT, değilse en ÜST
        if (resetScroll && scrollRect && scrollRect.content)
        {
            scrollRect.StopMovement();
            scrollRect.content.anchoredPosition = Vector2.zero;
            scrollRect.verticalNormalizedPosition = startAtBottom ? 0f : 1f;
        }

        FindFirstObjectByType<LevelPageEdgeArrows>()?.Refresh();

        // ✨ Her dünya değişiminde gezegenleri yeniden oluştur
        if (planetAssigner)
        {
            planetAssigner.worldId = ((char)('A' + worldIndex)).ToString(); // A, B, C...
            planetAssigner.Rebuild();
        }

        RefreshDifficultyLabel();
    }

    private void RefreshNodes(ThemeSet theme)
    {
        if (!nodesParent || !levelNodePrefab) return;

        // Bu dünyanın global başlangıç id'si (A=0*50+1=1, B=1*50+1=51, ...)
        int baseId = worldIndex * LEVELS_PER_WORLD + 1;
        int total = LevelsDB.Count; // toplam level sayısı

        for (int i = 0; i < nodesParent.childCount; i++)
        {
            var holder = nodesParent.GetChild(i);

            // Çocuk yoksa instantiate et; varsa mevcutu kullan
            GameObject go = holder.childCount > 0
                ? holder.GetChild(0).gameObject
                : Instantiate(levelNodePrefab, holder);

            var view = go.GetComponent<LevelNodeView>();
            if (!view) continue;

            int indexInWorld = i + 1;                 // 1..50
            int globalLevelId = baseId + i;            // 51..100, 101..150, ...

            // Tema görselleri
            view.Bind(globalLevelId, indexInWorld, theme);   // buton BG/ikon
            view.levelIndex = globalLevelId;                 // ✨ önemli

            // Etiket: GLOBAL numarayı yaz (51, 52, ...)
            view.SetLabel(globalLevelId);

            // Kilit/yıldız: GLOBAL id'ye göre
            bool isUnlocked = globalLevelId <= SaveManager.GetUnlockedLevel();
            int stars = SaveManager.GetStars(globalLevelId);
            view.starEmpty = starEmpty;
            view.starFilled = starFilled;
            view.SetState(isUnlocked, stars);

            // JSON sınırı dışında kaldıysa bu noktayı sakince gizle (opsiyonel)
            bool withinDB = globalLevelId <= total;
            go.SetActive(withinDB);
            if (!withinDB) continue;

            // Buton click'i her yenilemede doğru levele bağla
            var btn = view.buttonBG ? view.buttonBG.GetComponent<Button>() : null;
            if (btn)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnClickLevel(view.levelIndex));
            }
        }
    }

    private IEnumerator RebuildPlanetsNextFrame()
    {
        // UI layout/Content yerleşsin diye 1-2 frame bekle
        yield return null;
        yield return new WaitForEndOfFrame();

        if (planetAssigner)
        {
            planetAssigner.worldId = ((char)('A' + worldIndex)).ToString(); // A,B,C...
            planetAssigner.Rebuild();
        }
    }

    public void NextWorld() => ApplyWorld(worldIndex + 1, true, true);   // ✨ üst oka tıklandığında: yeni dünya en ALTTAN
    public void PrevWorld() => ApplyWorld(worldIndex - 1, true, false);  // ✨ alt oka tıklandığında: yeni dünya en ÜSTTEN


    // ✨ EKLE — Kaç tema var?
    public int WorldCount => themeDB != null && themeDB.themes != null ? themeDB.themes.Length : 0;


    void OnClickLevel(int levelIndex)
    {
        bool isUnlocked = levelIndex <= SaveManager.GetUnlockedLevel();
        if (!isUnlocked)
        {
            Debug.Log("Kilitli level: " + levelIndex);
            return;
        }

        PlayerPrefs.SetInt("Level", levelIndex);
        PlayerPrefs.Save();
        SceneManager.LoadScene("Gameplay"); // sahne adın
    }

    // Dosya içine ekle (ör. fields’ın altında):
    private void OnEnable()
    {
        LocalizationManager.EnsureExists();
        LocalizationManager.OnLanguageChanged += RefreshDifficultyLabel;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshDifficultyLabel;
    }

    private void RefreshDifficultyLabel()
    {
        if (!difficultyText) return;
        var lm = LocalizationManager.Instance;
        if (lm == null) return;
        difficultyText.text = lm.GetDifficultyName(worldIndex);
    }
}
