using TMPro;
using UnityEngine;

public class Cell : MonoBehaviour
{
    [Header("İnformation")]
    [HideInInspector] public int value;                         // Hücredeki sayı
    [HideInInspector] public int row;                           // Satır indexi
    [HideInInspector] public int col;                           // Sütun indexi
    [HideInInspector] public bool isLocked;                     // Kilitli mi?
    [HideInInspector] public bool isIncorrect;                  // Yanlış değer var mı?

    [Header("Components")]
    [SerializeField] private SpriteRenderer bgSprite;           // Hücre arkaplanı
    [SerializeField] private TMP_Text valueText;                // Sayı yazısı

    [Header("Start")]
    [SerializeField] private Color startUnlockedCellColor;      // Boş/kilitsiz hücre arkaplan
    [SerializeField] private Color startUnlockedTextColor;      // Boş/kilitsiz yazı rengi
    [SerializeField] private Color startLockedCellColor;        // Dolu/kilitli hücre arkaplan
    [SerializeField] private Color startLockedTextColor;        // Dolu/kilitli yazı rengi

    [Header("Highlighted")]
    [SerializeField] private Color highlightLockedCellColor;    // Kilitli hücre seçildiğinde arkaplan rengi
    [SerializeField] private Color highlightLockedTextColor;    // Kilitli hücre seçildiğinde yazı rengi
    [SerializeField] private Color highlightUnlockedCellColor;  // Kilitsiz hücre seçildiğinde arkaplan rengi
    [SerializeField] private Color highlightUnlockedTextColor;  // Kilitsiz hücre seçildiğinde yazı rengi
    [SerializeField] private Color highlightWrongCellColor;     // Yanlış sayı varsa arkaplan rengi
    [SerializeField] private Color highlightWrongTextColor;     // Yanlış sayı varsa yazı rengi

    [Header("Selected")]
    [SerializeField] private Color selectedCellColor;           // Seçilen hücrenin arkaplan rengi
    [SerializeField] private Color selectedTextColor;           // Seçilen hücrenin yazı rengi
    [SerializeField] private Color selectedWrongCellColor;      // Seçilen hücrede yanlış varsa arkaplan rengi
    [SerializeField] private Color selectedWrongTextColor;      // Seçilen hücrede yanlış varsa yazı rengi

    [Header("Reset")]
    [SerializeField] private Color resetCellColor;              // Hücre normal hale dönünce arkaplan rengi
    [SerializeField] private Color resetTextColor;              // Hücre normal hale dönünce yazı rengi
    [SerializeField] private Color resetWrongCellColor;         // Yanlış hücre normale dönünce arkaplan rengi
    [SerializeField] private Color resetWrongTextColor;         // Yanlış hücre normale dönünce yazı rengi

    // Hücreyi başlatır (rate = 0 ise boş, =!0 ise dolu başlar)
    public void Init(int rate)
    {
        isIncorrect = false;
        value = rate;

        if (rate == 0)
        {
            // Hücre boş
            isLocked = false;
            bgSprite.color = startUnlockedCellColor;
            valueText.color = startUnlockedTextColor;
            valueText.text = "";
        }
        else
        {
            // Hücre dolu
            isLocked = true;
            bgSprite.color = startLockedCellColor;
            valueText.color = startLockedTextColor;
            valueText.text = value.ToString();
        }
    }

    // Hücreyi vurgulama (highlight) fonksiyonu
    public void Highlight()
    {
        if (isLocked)   // Hücre kilitliyse
        {
            bgSprite.color = highlightLockedCellColor;
            valueText.color = highlightLockedTextColor;
        }
        else
        {
            if (isIncorrect)    // Hücre yanlış değer içeriyorsa
            {
                bgSprite.color = highlightWrongCellColor;
                valueText.color = highlightWrongTextColor;
            }
            else                // Hücre doğru ve kilitsizse
            {
                bgSprite.color = highlightUnlockedCellColor;
                valueText.color = highlightUnlockedTextColor;
            }
        }
    }

    // Hücre seçildiğinde çalışır
    public void Select()
    {
        if (isIncorrect)    // Hücre yanlış değer içeriyorsa
        {
            bgSprite.color = selectedWrongCellColor;
            valueText.color = selectedWrongTextColor;
        }
        else
        {
            bgSprite.color = selectedCellColor;
            valueText.color = selectedTextColor;
        }
    }

    // Hücreyi başlangıç/normal durumuna döndürür
    public void Reset()
    {
        if (isLocked)   // Hücre kilitliyse
        {
            bgSprite.color = startLockedCellColor;
            valueText.color = startLockedTextColor;
        }
        else
        {
            if (isIncorrect)    // Hücre yanlış değer içeriyorsa
            {
                bgSprite.color = resetWrongCellColor;
                valueText.color = resetWrongTextColor;
            }
            else                // Hücre doğru ve kilitsizse
            {
                bgSprite.color = resetCellColor;
                valueText.color = resetTextColor;
            }
        }
    }

    // Hücredeki değeri günceller
    public void UpdateValue(int rate)
    {
        value = rate;
        valueText.text = value == 0 ? "" : value.ToString();    // 0 ise boş bırak, değilse sayıyı yaz
    }

    // Oyun kazanıldığında hücreyi kilitli gibi gösterir
    public void UpdateWin()
    {
        bgSprite.color = startLockedCellColor;
        valueText.color = startLockedTextColor;
    }
}
