// LevelNodeView.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelNodeView : MonoBehaviour
{
    [Header("Main")]
    public Image buttonBG;          // LevelNode/ButtonBG (Image)
    public TMP_Text label;          // LevelNode/Label   (TMP_Text)
    public GameObject lockGO;       // LevelNode/Lock

    [Header("Stars (0-3)")]
    public Image[] starImages;      // Stars/Star01..03 (sırayla)
    public Sprite starEmpty;
    public Sprite starFilled;

    [Header("Optional Icon")]
    [SerializeField] private Image icon; // istersen ön ikon (boş kalabilir)

    [HideInInspector] public int levelIndex; // WorldController set ediyor

    // ---- Uygulama yardımcıları ----
    public void SetTheme(Sprite buttonSprite, Sprite iconSprite = null)
    {
        if (buttonBG && buttonSprite) buttonBG.sprite = buttonSprite;

        if (icon)
        {
            if (iconSprite) { icon.enabled = true; icon.sprite = iconSprite; icon.preserveAspect = true; }
            else            { icon.enabled = false; }
        }
    }

    public void SetLabel(int number)
    {
        if (label) label.text = number.ToString();
    }

    // unlocked=true → açık; stars: 0..3
    public void SetState(bool unlocked, int stars)
    {
        if (lockGO) lockGO.SetActive(!unlocked);

        if (buttonBG)
        {
            var c = buttonBG.color;
            c.a = unlocked ? 1f : 0.6f;
            buttonBG.color = c;
        }

        if (label) label.gameObject.SetActive(unlocked);

        if (starImages != null)
        {
            stars = Mathf.Clamp(stars, 0, starImages.Length);
            for (int i = 0; i < starImages.Length; i++)
            {
                var img = starImages[i];
                if (!img) continue;
                img.enabled = unlocked;
                if (unlocked) img.sprite = (i < stars) ? starFilled : starEmpty;
            }
        }
    }

    // Tema bazlı ek atamalar gerekiyorsa buradan çağrılır
    public void Bind(int globalId, int indexInWorld, ThemeSet theme)
    {
        // Temel PNG: butonBG (zorunlu), ikon (opsiyonel)
        SetTheme(theme.button /*buttonBG*/, null /*tema-ikonun varsa koy*/);
        // Label’ı dünya içi sıra ile yazmak istersen:
        // SetLabel(indexInWorld);
    }
}
