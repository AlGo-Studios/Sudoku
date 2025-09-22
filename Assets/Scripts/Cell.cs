using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Cell : MonoBehaviour
{
    [Header("İnformation")]
    [HideInInspector] public int value;    // Hücredeki sayı
    [HideInInspector] public int row;      // Satır indexi
    [HideInInspector] public int col;      // Sütun indexi
    [HideInInspector] public bool isLocked;
    [HideInInspector] public bool isIncorrect;

    [Header("Components")]
    [SerializeField] private SpriteRenderer bgSprite;
    [SerializeField] private TMP_Text valueText;

    // ---------- NOT PANELİ ----------
    [Header("Notes (Mini 3×3)")]
    [SerializeField] private RectTransform notesPanel;               // Top-left mini panel
    [SerializeField] private TMP_Text[] noteTexts = new TMP_Text[9]; // Note1..Note9
    [SerializeField] private Color noteOnColor    = new Color(0.07f, 0.11f, 0.07f); // siyah
    [SerializeField] private Color noteMaybeColor = new Color(0.42f, 0.45f, 0.50f); // gri
    [SerializeField] private Color noteOffColor   = new Color(0.90f, 0.20f, 0.20f); // kırmızı
    public HashSet<int> notes = new HashSet<int>();                  // kullanıcının koyduğu notlar

    [Header("Fonts & Layout")]
    [SerializeField] private float valueFontSize = 32f;  // büyük sayı
    [SerializeField] private float noteFontSize  = 12f;  // mini not
    [SerializeField] private float notesPanelPixels = 42f; // panel kutu boyutu (istersen kullan)

    [Header("Start")]
    [SerializeField] private Color startUnlockedCellColor;
    [SerializeField] private Color startUnlockedTextColor;
    [SerializeField] private Color startLockedCellColor;
    [SerializeField] private Color startLockedTextColor;

    [Header("Highlighted")]
    [SerializeField] private Color highlightLockedCellColor;
    [SerializeField] private Color highlightLockedTextColor;
    [SerializeField] private Color highlightUnlockedCellColor;
    [SerializeField] private Color highlightUnlockedTextColor;
    [SerializeField] private Color highlightWrongCellColor;
    [SerializeField] private Color highlightWrongTextColor;

    [Header("Selected")]
    [SerializeField] private Color selectedCellColor;
    [SerializeField] private Color selectedTextColor;
    [SerializeField] private Color selectedWrongCellColor;
    [SerializeField] private Color selectedWrongTextColor;

    [Header("Reset")]
    [SerializeField] private Color resetCellColor;
    [SerializeField] private Color resetTextColor;
    [SerializeField] private Color resetWrongCellColor;
    [SerializeField] private Color resetWrongTextColor;

    // --- İç durum ---
    private bool _isSelected = false;
    private bool _digitHighlightActive = false;
    private Color _savedBgColor, _savedTextColor;

    // NOTE görünürlüğü için
    private bool showAllCandidates = false;        // GameManager → Note butonu ON ise true
    private HashSet<int> _lastAllowed;             // son allowed seti (görseli tazelemek için)

    [SerializeField] private bool overrideTextSizes = false;

    // ======================== NOTES API ========================
    public void ToggleNote(int n)
    {
        if (isLocked || value != 0 || n < 1 || n > 9) return;
        if (notes.Contains(n)) notes.Remove(n);
        else notes.Add(n);
    }

    public void RemoveNote(int n)
    {
        if (notes.Remove(n)) RefreshNotesVisual(null);
    }

    public void ClearNotes()
    {
        notes.Clear();
        RefreshNotesVisual(null);
    }

    /// GameManager'dan çağrılır: Not modu AÇIK/KAPALI iken görünürlük biçimi
    public void SetShowAllCandidates(bool on)
    {
        showAllCandidates = on;
        UpdateNotesPanelActive();
        RefreshNotesVisual(_lastAllowed);
    }

    /// (Eski arayüzü korumak için) Paneli elle aç/kapatmak istersen
    public void SetNotesPanelActive(bool active)
    {
        if (notesPanel) notesPanel.gameObject.SetActive(active && value == 0);
    }
    // ===========================================================

    public void Init(int rate)
    {
        isIncorrect = false;
        value = rate;
        _digitHighlightActive = false;

        // Büyük sayı fontu garanti
        if (valueText)
        {
            valueText.enableAutoSizing = false;
            valueText.fontSize = valueFontSize;
        }

        if (rate == 0)
        {
            isLocked = false;
            bgSprite.color = startUnlockedCellColor;
            valueText.color = startUnlockedTextColor;
            valueText.text = "";
        }
        else
        {
            isLocked = true;
            bgSprite.color = startLockedCellColor;
            valueText.color = startLockedTextColor;
            valueText.text = value.ToString();
            notes.Clear();
        }

        ApplyNotesLayout();       // küçük font + sol-üst konum
        UpdateNotesPanelActive(); // sadece gerektiğinde görünür
        RefreshNotesVisual(null);
    }

    public void Highlight()
    {
        if (isLocked)
        {
            bgSprite.color = highlightLockedCellColor;
            valueText.color = highlightLockedTextColor;
        }
        else
        {
            if (isIncorrect)
            {
                bgSprite.color = highlightWrongCellColor;
                valueText.color = highlightWrongTextColor;
            }
            else
            {
                bgSprite.color = highlightUnlockedCellColor;
                valueText.color = highlightUnlockedTextColor;
            }
        }
        UpdateNotesPanelActive();
    }

    public void Select()
    {
        _isSelected = true;
        if (isIncorrect)
        {
            bgSprite.color = selectedWrongCellColor;
            valueText.color = selectedWrongTextColor;
        }
        else
        {
            bgSprite.color = selectedCellColor;
            valueText.color = selectedTextColor;
        }
        UpdateNotesPanelActive();
    }

    public void Reset()
    {
        _isSelected = false;

        if (isLocked)
        {
            bgSprite.color = startLockedCellColor;
            valueText.color = startLockedTextColor;
        }
        else
        {
            if (isIncorrect)
            {
                bgSprite.color = resetWrongCellColor;
                valueText.color = resetWrongTextColor;
            }
            else
            {
                bgSprite.color = resetCellColor;
                valueText.color = resetTextColor;
            }
        }

        if (_digitHighlightActive) _digitHighlightActive = false;
        UpdateNotesPanelActive();
        RefreshNotesVisual(null);
    }

    public void UpdateValue(int rate)
    {
        value = rate;
        valueText.text = value == 0 ? "" : value.ToString();

        if (value != 0) { notes.Clear(); }
        UpdateNotesPanelActive();
        RefreshNotesVisual(null);
    }

    public void UpdateWin()
    {
        bgSprite.color = startLockedCellColor;
        valueText.color = startLockedTextColor;
        if (notesPanel) notesPanel.gameObject.SetActive(false);
    }

    public int GetValue() => value;

    public void SetDigitHighlight(bool on, bool match, float dimAlpha)
    {
        if (!on)
        {
            if (_digitHighlightActive)
            {
                SetColors(_savedBgColor, _savedTextColor);
                _digitHighlightActive = false;
            }
            return;
        }

        if (_digitHighlightActive)
        {
            SetColors(_savedBgColor, _savedTextColor);
            _digitHighlightActive = false;
        }

        _savedBgColor = bgSprite.color;
        _savedTextColor = valueText.color;

        if (match)
        {
            if (isLocked) SetColors(highlightLockedCellColor, highlightLockedTextColor);
            else if (isIncorrect) SetColors(highlightWrongCellColor, highlightWrongTextColor);
            else SetColors(highlightUnlockedCellColor, highlightUnlockedTextColor);
        }
        else
        {
            var bg = _savedBgColor; bg.a = Mathf.Clamp01(dimAlpha);
            var tx = _savedTextColor; tx.a = Mathf.Clamp01(dimAlpha);
            SetColors(bg, tx);
        }

        _digitHighlightActive = true;
    }

    // ---------- Yardımcılar ----------
    private void SetColors(Color bg, Color tx)
    {
        bgSprite.color = bg;
        valueText.color = tx;
    }

    // Panelin görünür olup olmayacağını tek yerden kontrol et
    private void UpdateNotesPanelActive()
    {
        // Boş hücrede ve (seçiliyse veya kullanıcı notu varsa veya NOTE modu açıksa) göster
        bool show =
            value == 0 &&
            (_isSelected || notes.Count > 0 || showAllCandidates);

        if (notesPanel) notesPanel.gameObject.SetActive(show);
    }

    // Küçük font/konum ayarı
    private void ApplyNotesLayout()
    {
        if (notesPanel)
        {
            notesPanel.sizeDelta = new Vector2(notesPanelPixels, notesPanelPixels);
            notesPanel.pivot = new Vector2(0f, 1f);
            notesPanel.anchorMin = notesPanel.anchorMax = new Vector2(0f, 1f);
            notesPanel.anchoredPosition = new Vector2(6f, -6f);
        }
            if(overrideTextSizes)
            {

            if (noteTexts != null)
            {
                foreach (var t in noteTexts)
                {
                    if (!t) continue;
                    t.enableAutoSizing = false;
                    t.fontSize = noteFontSize;
                    t.alignment = TextAlignmentOptions.Center;
                    t.raycastTarget = false;
                }
            }
            if (valueText)
            {
                valueText.enableAutoSizing = false;
                valueText.fontSize = valueFontSize;
                valueText.alignment = TextAlignmentOptions.Center;
            }

        }
    }

    // Not görselleri: NOTE AÇIK/KAPALI davranışı
    public void RefreshNotesVisual(HashSet<int> allowed)
    {
        _lastAllowed = allowed;

        bool show = value == 0 && (_isSelected || notes.Count > 0 || showAllCandidates);
        if (notesPanel) notesPanel.gameObject.SetActive(show);
        if (!show || noteTexts == null || noteTexts.Length < 9) return;

        for (int i = 1; i <= 9; i++)
        {
            var t = noteTexts[i - 1];
            if (!t) continue;

            bool isAllowed = (allowed == null) || allowed.Contains(i);
            bool isOn = notes.Contains(i);

            if (!showAllCandidates)
            {
                // NOTE KAPALI: sadece kullanıcının eklediği notları göster
                if (isOn)
                {
                    t.text = i.ToString();
                    t.color = noteOnColor;
                    t.fontStyle = FontStyles.Normal;
                }
                else
                {
                    t.text = ""; // boş bırak
                }
                continue;
            }

            // NOTE AÇIK: tüm 1..9'u göster; yasaksa kırmızı+üstü çizili
            t.text = i.ToString();
            t.fontStyle = FontStyles.Normal;

            if (!isAllowed)
            {
                t.color = noteOffColor;
                t.fontStyle = FontStyles.Strikethrough;
            }
            else if (isOn)
            {
                t.color = noteOnColor;      // kullanıcı eklediyse siyah
            }
            else
            {
                t.color = noteMaybeColor;   // yalnız mümkün (gri)
            }
        }
    }
}
