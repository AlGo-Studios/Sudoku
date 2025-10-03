// LevelNodeView.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelNodeView : MonoBehaviour {
    [Header("Refs")]
    public Image buttonBG;
    public TMP_Text label;
    public GameObject lockGO;
    public Image[] starImages;           // 3 adet
    public Sprite starEmpty, starFilled; // Inspector’dan verilecek

    [HideInInspector] public int levelIndex;

    public void SetTheme(Sprite buttonSprite) {
        if (buttonBG) buttonBG.sprite = buttonSprite;
    }

    public void SetLabel(int number) {
        if (label) label.text = number.ToString();
    }

    public void SetState(bool unlocked, int stars) {
        if (lockGO) lockGO.SetActive(!unlocked);

        // Opaklık
        var c = buttonBG.color;
        c.a = unlocked ? 1f : 0.6f;
        buttonBG.color = c;
        if (label) label.gameObject.SetActive(unlocked);

        // Yıldızlar
        for (int i = 0; i < starImages.Length; i++) {
            var img = starImages[i];
            img.enabled = unlocked;              // kilitliyse gizle
            if (!unlocked) continue;
            img.sprite = (i < stars) ? starFilled : starEmpty;
        }
    }
}
