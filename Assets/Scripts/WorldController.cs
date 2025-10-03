// WorldController.cs
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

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

    [Header("Star Sprites")]
    public Sprite starEmpty;
    public Sprite starFilled;

    ThemeSet theme;

    // WorldController.cs içinde
    void Awake()
    {
        // 1) Tema
        theme = themeDB.Get(worldIndex);
        if (backgroundImage) backgroundImage.sprite = theme.background;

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
            btn.onClick.AddListener(() => OnClickLevel(view.levelIndex, isUnlocked));
        }
    }

    void OnClickLevel(int levelIndex, bool isUnlocked)
{
    if (!isUnlocked) {
        Debug.Log("Kilitli level: " + levelIndex);
        return;
    }

    // 1) Seçilen level’i kaydet
    PlayerPrefs.SetInt("Level", levelIndex);
    PlayerPrefs.Save();

    // 2) Game sahnesini aç
    SceneManager.LoadScene("Gameplay"); // Sende sahnenin adı farklıysa onu yaz
}

}
