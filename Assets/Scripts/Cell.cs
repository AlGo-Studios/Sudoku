using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[ExecuteAlways]
public class Cell : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Image bgImage;                // UI Image kullananlar için
    [SerializeField] private SpriteRenderer bgSprite;      // 2D Sprite kullananlar için
    [SerializeField] private TMP_Text valueText;
    [SerializeField] private RectTransform notesPanel;
    [SerializeField] private TMP_Text[] noteTexts = new TMP_Text[9];

    [Header("Visual Settings")]
    [SerializeField] private Color colNormalBG = new Color(1, 1, 1, 1);
    [SerializeField] private Color colNormalText = new Color(0.1f, 0.1f, 0.1f, 1);
    [SerializeField] private Color colHighlightBG = new Color(0.85f, 0.92f, 1f, 1);
    [SerializeField] private Color colSelectBG = new Color(0.65f, 0.85f, 1f, 1);
    [SerializeField] private Color colLockedText = new Color(0.05f, 0.05f, 0.05f, 1);
    [SerializeField] private Color colUserText = new Color(0.12f, 0.12f, 0.12f, 1);
    [SerializeField] private Color colIncorrectText = new Color(0.9f, 0.1f, 0.1f, 1);
    [SerializeField, Range(8, 60)] private int valueFontSize = 36;
    [SerializeField, Range(6, 30)] private int noteFontSize = 14;
    [SerializeField, Range(36, 120)] private float notesPanelPixels = 64;

    [Header("State (read)")]
    public int row;
    public int col;
    public int value { get; private set; } = 0;   // 0 = boş
    public bool isLocked { get; private set; } = false;
    public bool isIncorrect { get; set; } = false;
    public bool isSolutionMismatch { get; set; } = false;

    // NotesPanel’i editörde otomatik konumlandırmayı kapatmak için
    [SerializeField] private bool autoLayoutNotes = true;
#if UNITY_EDITOR
    [SerializeField] private bool applyNotesLayoutInEditor = false; // editörde ZORLA uygula? (default: false)
#endif

    // Notes
    private readonly HashSet<int> notes = new HashSet<int>(); // 1..9
    private bool _showAllCandidates = false;
    private HashSet<int> _lastAllowed = null;

    // Selection/digit highlight helpers
    private bool _isSelected = false;
    private bool _digitDimOn = false;
    private Color _savedBG;
    private Color _savedText;

    // ---------- Init & Layout ----------

    public void Init(int initialValue)
    {
        value = Mathf.Clamp(initialValue, 0, 9);
        isLocked = value != 0;
        notes.Clear();
        _isSelected = false;
        isIncorrect = false;
        isSolutionMismatch = false;

        CacheCurrentColors();
        ApplyNotesLayout();
        ApplyRaycastAndSizing(); // ✨ yazılar tıklamayı engellemesin, autosize kapalı

        RedrawValueOnly();
        RefreshNotesVisual(null);
        ResetVisual();
    }

    private void CacheCurrentColors()
    {
        _savedBG = GetBGColor();
        _savedText = valueText ? valueText.color : Color.black;
    }

    private void ApplyRaycastAndSizing()
    {
        if (valueText)
        {
            valueText.enableAutoSizing = false;   // ✨
            valueText.fontSize = valueFontSize;
            valueText.alignment = TextAlignmentOptions.Center;
            valueText.raycastTarget = false;      // ✨
        }

        if (noteTexts != null)
        {
            foreach (var t in noteTexts)
            {
                if (!t) continue;
                t.enableAutoSizing = false;       // ✨
                t.fontSize = noteFontSize;
                t.alignment = TextAlignmentOptions.Center;
                t.raycastTarget = false;          // ✨
            }
        }
    }

    private void ApplyNotesLayout()
    {
        if (!notesPanel) return;

        // Editörde override etme (isteyerek açmadıysan)
#if UNITY_EDITOR
        if (!Application.isPlaying && !applyNotesLayoutInEditor) return;
#endif
        if (!autoLayoutNotes) return;

        // Varsayılan otomatik konum (sadece yukarıdaki şartlar sağlanırsa çalışır)
        notesPanel.sizeDelta = new Vector2(notesPanelPixels, notesPanelPixels);
        notesPanel.anchorMin = Vector2.zero;      // (0,0)
        notesPanel.anchorMax = Vector2.one;       // (1,1)
        notesPanel.pivot = new Vector2(0.5f, 0.5f);
        notesPanel.anchoredPosition = Vector2.zero;
        notesPanel.sizeDelta = Vector2.zero;

    }


    // ---------- Value / Notes API ----------

    public int GetValue() => value;

    public void UpdateValue(int v)
    {
        if (isLocked) return;

        v = Mathf.Clamp(v, 0, 9);
        value = v;

        isIncorrect = false;
        isSolutionMismatch = false;

        if (value != 0) notes.Clear();

        RedrawValueOnly();
        UpdateNotesPanelActive();
    }

    public void ToggleNote(int n)
    {
        if (isLocked || value != 0) return;
        if (n < 1 || n > 9) return;

        if (notes.Contains(n)) notes.Remove(n);
        else notes.Add(n);

        RefreshNotesVisual(_lastAllowed);
    }

    public void RemoveNote(int n)
    {
        if (notes.Remove(n))
            RefreshNotesVisual(_lastAllowed); // ✨ allowed state’i koru
    }

    public void ClearNotes()
    {
        if (notes.Count == 0) return;
        notes.Clear();
        RefreshNotesVisual(_lastAllowed);
    }

    public void SetShowAllCandidates(bool on)
    {
        _showAllCandidates = on;
        RefreshNotesVisual(_lastAllowed);
    }

    // allowed: null ise sadece mevcut notları göster; dolu ise allowed’a göre gri/normal
    public void RefreshNotesVisual(HashSet<int> allowed)
    {
        _lastAllowed = allowed; // ✨ bir sonraki refresh’te kullan

        // panel görünürlüğü
        UpdateNotesPanelActive();

        if (noteTexts == null) return;

        // yazıları çiz
        for (int i = 0; i < 9; i++)
        {
            var t = noteTexts[i];
            if (!t) continue;

            int d = i + 1;
            bool has = notes.Contains(d) || (_showAllCandidates && value == 0);
            t.text = has ? d.ToString() : string.Empty;

            if (string.IsNullOrEmpty(t.text))
            {
                t.alpha = 1f;
                continue;
            }

            // allowed’a göre tonla
            if (allowed != null)
            {
                t.alpha = allowed.Contains(d) ? 1f : 0.35f;
            }
            else
            {
                t.alpha = 1f;
            }
        }
    }

    private void UpdateNotesPanelActive()
    {
        if (!notesPanel) return;

        bool shouldShow = (value == 0) && (_isSelected || notes.Count > 0 || _showAllCandidates);
        notesPanel.gameObject.SetActive(shouldShow);
    }

    public void RedrawValueOnly()
    {
        if (valueText)
        {
            if (value == 0) valueText.text = "";
            else valueText.text = value.ToString();

            if (isLocked) valueText.color = colLockedText;
            else if (isIncorrect || isSolutionMismatch) valueText.color = colIncorrectText;
            else valueText.color = colUserText;

            valueText.fontSize = valueFontSize; // autosize kapalı olduğundan bu geçerli
        }
    }

    // ---------- Selection / Highlight ----------

    public void Highlight()
    {
        if (_digitDimOn) return; // digit dim aktifken override etme
        SetBGColor(colHighlightBG);
    }

    public void Select()
    {
        _isSelected = true;
        if (_digitDimOn) return;
        SetBGColor(colSelectBG);
        UpdateNotesPanelActive();
    }

    public void ResetVisual()
    {
        _isSelected = false;
        if (_digitDimOn) return; // digit highlight dim aktifse onun kontrolüne bırak
        SetBGColor(colNormalBG);

        // text rengi durumu
        if (valueText)
        {
            if (value == 0) valueText.color = colUserText;
            else valueText.color = isLocked ? colLockedText : ((isIncorrect || isSolutionMismatch) ? colIncorrectText : colUserText);
        }

        UpdateNotesPanelActive();
    }

    // GameManager, seçim temizlerken kullanır (reset + not paneli çiz)
    public void Reset()
    {
        ResetVisual();
        RefreshNotesVisual(_lastAllowed);
    }

    public void UpdateWin()
    {
        // İstersen küçük bir animasyon rengi
        // Şimdilik sadece doğru metin rengini garantile.
        if (valueText) valueText.color = colUserText;
    }

    // ----- Digit highlight (board-wide) -----
    // on=false → digit dim kapat; on=true → match olanlar normal, olmayanlar dim
    public void SetDigitHighlight(bool on, bool match, float dimAlpha)
    {
        _digitDimOn = on;

        if (!on)
        {
            // Tamamen eski görünüme dön
            SetBGColor(colNormalBG);
            if (valueText)
            {
                // kilit / yanlış / kullanıcı rengi hiyerarşisini koru
                valueText.color = (value == 0)
                    ? colUserText
                    : (isLocked ? colLockedText : (isIncorrect ? colIncorrectText : colUserText));
            }
            return;
        }

        // *** YENİ MANTIĞIMIZ ***
        // Sadece eşleşen hücreyi koyulaştır, diğerlerini NORMAL bırak
        if (match)
        {
            // İstersen burada colSelectBG de kullanabilirsin
            SetBGColor(colHighlightBG);

            if (valueText)
            {
                var t = valueText.color; t.a = 1f;
                valueText.color = t;
            }
        }
        else
        {
            // Eşleşmeyen hücre: normal görünüm (DIM YOK!)
            SetBGColor(colNormalBG);

            if (valueText)
            {
                var t = valueText.color; t.a = 1f;
                valueText.color = t;
            }
        }
    }

    // ---------- Utils ----------

    private Color GetBGColor()
    {
        if (bgImage) return bgImage.color;
        if (bgSprite) return bgSprite.color;
        return Color.white;
    }

    private void SetBGColor(Color c)
    {
        if (bgImage) bgImage.color = c;
        if (bgSprite) bgSprite.color = c;
    }

#if UNITY_EDITOR
    // Editor konforu: çocuklardan otomatik doldur ve uyar
    private void OnValidate()
    {
        // value & note yazılarının UI güvenli ayarları
        ApplyRaycastAndSizing();
        //ApplyNotesLayout();

        // noteTexts yoksa/eksikse otomatik topla (isim sırasına göre)
        if (noteTexts == null || noteTexts.Length != 9)
            noteTexts = new TMP_Text[9];

        // Çocuklardan "Note_1..Note_9" isimli TMP_Text’leri bulmaya çalış
        var tmps = GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < 9; i++)
        {
            string want = $"Note_{i + 1}";
            foreach (var t in tmps)
            {
                if (t.name == want) { noteTexts[i] = t; break; }
            }
        }

        // Uyarılar
        for (int i = 0; i < 9; i++)
        {
            if (!noteTexts[i])
                Debug.LogWarning($"[Cell:{name}] noteTexts[{i}] atanmamış. (Note_{i + 1}) bekleniyor.", this);
        }
        if (!valueText) Debug.LogWarning($"[Cell:{name}] valueText atanmadı.", this);
        if (!bgImage && !bgSprite) Debug.LogWarning($"[Cell:{name}] bgImage/bgSprite atanmadı (arkaplan rengi verilemeyecek).", this);
    }
#endif
}
