using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class GameManager : MonoBehaviour
{
    [Header("Board")]
    [SerializeField] private Vector3 startPos;
    [SerializeField] private float offsetX = 1f;
    [SerializeField] private float offsetY = 1f;
    [SerializeField] private SubGrid subGridPrefab;
    [SerializeField] private TMP_Text levelText;

    [SerializeField] private Transform boardRoot;
    [SerializeField] private SpriteRenderer bgRenderer;

    [Header("UI")]
    [SerializeField] private Button[] digitButtons = new Button[9];

    [Header("Digit Highlight (only board taps)")]
    [SerializeField] private bool digitHighlightEnabled = true;
    [SerializeField, Range(0f, 1f)] private float digitDimAlpha = 0.35f;

    // ---- Stars (Gameplay üst şerit) ----
    [Header("Stars")]
    [SerializeField] private Image[] gameplayStars = new Image[3]; // GamePanel’deki 3 yıldız (soldan sağa)
    [SerializeField] private Sprite starEmpty;
    [SerializeField] private Sprite starFilled;

    // ---- Note Button Visual ----
    [Header("Note Button Visual")]
    [SerializeField] private Button noteButton;        // NoteButton (Button component)
    [SerializeField] private Image noteButtonImage;    // NoteButton üzerindeki Image (gezegen PNG)
    [SerializeField] private Image noteIconImage;      // (opsiyonel) ayrı bir kalem ikon Image varsa atarsın

    // Aktif/Pasif görünüm ayarları
    [SerializeField] private Color noteOnTint = new Color(1f, 1f, 1f, 1f);        // aktif: tam parlak
    [SerializeField] private Color noteOffTint = new Color(0.7f, 0.7f, 0.7f, 0.85f); // pasif: mat
    [SerializeField] private float noteOnScale = 1.1f; // aktifken hafif büyüt

    [SerializeField] private int maxMistakes = 3;
    private int mistakes = 0;

    [SerializeField] private int hintCost = 15;

    private bool extraStarUsed = false;

    private const int GRID_SIZE = 9;
    private const int SUBGRID_SIZE = 3;

    private Cell[,] cells;
    private Cell selectedCell;
    private int activeDigit = 0;       // (UI tarafında istersen kullan; akış değişmedi)
    private bool pencilMode = false;   // NOTE (candidate) modu
    private bool hasGameFinished = false;

    private int[,] solution;
    [SerializeField] int hintCredits = 3;

    // 0 = kapalı, 1..9 = vurgulanan rakam
    [SerializeField, HideInInspector] private int currentHighlightedDigit = 0;


    private void Start()
    {
        hasGameFinished = false;
        selectedCell = null;
        cells = new Cell[GRID_SIZE, GRID_SIZE];
        mistakes = 0;
        extraStarUsed = false;
        UpdateStarsUI();

        var db = LevelRepository.LoadFromResources();
        int level = Mathf.Clamp(PlayerPrefs.GetInt("Level", 1), 1, db.levels.Count);
        Debug.Log($"[GameManager] Selected Level = {level} / {db.levels.Count}");

        SpawnCells();

        ForEachCell(c =>
        {
            c.SetShowAllCandidates(false);
            c.RefreshNotesVisual(null);
        });

        RefreshDigitButtons();
        if (digitHighlightEnabled) ClearDigitHighlights();

        UpdateNoteButtonVisual(pencilMode);

        // Banner reklamı göster
        AdsManager.Instance?.ShowBanner(false);
    }

    private void Update()
    {
        if (IsInputLocked()) return;

        if (hasGameFinished || !Input.GetMouseButtonDown(0)) return;

        var cam = Camera.main; if (!cam) return;
        Vector3 mp = cam.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(mp.x, mp.y), Vector2.zero);

        if (!hit)
        {
            // ✅ UI ÜZERİNDEYKEN “boş alan” SAYMA → hiçbir temizleme yapma
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            // Gerçekten boş alansa digit highlight’ı kapat
            if (digitHighlightEnabled && currentHighlightedDigit != 0)
            {
                ClearDigitHighlights();
                currentHighlightedDigit = 0;
            }
            return;
        }

        if (!hit.collider.TryGetComponent(out Cell tapped)) return;

        // --- HÜCREYE BASINCA DIGIT-HIGHLIGHT DAVRANIŞI (butonla birebir aynı) ---
        if (digitHighlightEnabled)
        {
            int v = tapped.GetValue();

            if (v > 0)
            {
                // Farklı bir rakama bastıysan: tek tıkta geçiş (önce kapat, sonra aç)
                if (currentHighlightedDigit != v)
                {
                    ClearDigitHighlights();
                    HighlightDigit(v);
                    currentHighlightedDigit = v;
                }
                // Aynı rakamsa: hiçbir şey yapma (highlight aynı kalsın)
            }
            else
            {
                // Boş hücreye basınca digit highlight’ı kapat
                if (currentHighlightedDigit != 0)
                {
                    ClearDigitHighlights();
                    currentHighlightedDigit = 0;
                }
            }
        }

        // Kilitli hücre ise seçtirmeden çık
        if (tapped.isLocked) return;

        // Normal seçim
        OnCellClicked(tapped);
    }

    private bool IsPointerOverUI()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        return EventSystem.current && EventSystem.current.IsPointerOverGameObject();
#else
    if (EventSystem.current == null) return false;
    if (Input.touchCount == 0) return EventSystem.current.IsPointerOverGameObject();
    return EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
#endif
    }

    // Satır/sütun/kutu highlight'ını tamamen temizler (değer/not değişmez)
    private void ClearSelection()
    {
        selectedCell = null;
        ForEachCell(c => c.isIncorrect = !IsValid(c));
        ForEachCell(c => c.ResetVisual());
    }

    private void SpawnCells()
    {
        // --- Level verisi ---
        var db = LevelRepository.LoadFromResources();
        int level = Mathf.Clamp(PlayerPrefs.GetInt("Level", 1), 1, db.levels.Count);
        if (levelText) levelText.text = $"LEVEL {level}";

        int[,] puzzle = LevelRepository.Unflatten(db.levels[level - 1].puzzle);
        int[,] solution = LevelRepository.Unflatten(db.levels[level - 1].solution);
        this.solution = solution;

        // --- Kontroller ---
        if (!boardRoot || !bgRenderer)
        {
            Debug.LogError("GameManager → boardRoot veya bgRenderer atanmadı!");
            return;
        }

        // --- BG merkezine hizala ---
        Bounds bb = bgRenderer.bounds;
        boardRoot.position = new Vector3(bb.center.x, bb.center.y, boardRoot.position.z);

        // --- Ölçek ve boşluklar ---
        const float subGridScale = 30f; // alt-gridlerin büyüklüğü
        const float innerGap = 1f;  // alt-gridler arası boşluk (daha küçük)
        const float edgePad = 7f;  // dış kenarlardan boşluk (sol/sağ + üst/alt)

        // Prefabın ham eni -> tek alt-grid world eni
        float baseW = subGridPrefab.GetComponent<SpriteRenderer>().size.x; // ~9.48
        float subW = baseW * subGridScale;

        // TOPLAM kenar: 3 subgrid + 2 iç boşluk + 2 kenar boşluğu
        float total = 3f * subW + 2f * innerGap + 2f * edgePad;
        float step = subW + innerGap; // kolon/satır adımı

        // Sol-alt merkez (BoardRoot lokali) -> kenar boşluğunu ekleyerek tam ortala
        float left = -total * 0.5f + edgePad + subW * 0.5f;
        float bottom = -total * 0.5f + edgePad + subW * 0.5f;

        // --- Üret, ölçekle, konumla ---
        for (int s = 0; s < 9; s++)
        {
            int col = s % 3, row = s / 3;

            SubGrid sg = Instantiate(subGridPrefab, boardRoot);
            sg.transform.localScale = Vector3.one * subGridScale;
            sg.transform.localRotation = Quaternion.identity;

            float x = left + col * step;
            float y = bottom + row * step;
            sg.transform.localPosition = new Vector3(x, y, 0f);

            // Hücre bağlama
            int sr = (s / 3) * 3;
            int sc = (s % 3) * 3;
            for (int j = 0; j < 9; j++)
            {
                int r = sr + j / 3;
                int c = sc + j % 3;

                Cell cell = sg.cells[j];
                cell.row = r; cell.col = c;
                cell.Init(puzzle[r, c]);
                cells[r, c] = cell;

                // Metin görünürlüğü (önceden eklediğimiz yardımcıyı kullan)
                // FixCellTextVisibility(cell);
            }
        }
    }

    private void UpdateStarsUI()
    {
        if (gameplayStars == null) return;
        int lit = Mathf.Clamp(maxMistakes - mistakes, 0, 3); // kalan yıldız
        for (int i = 0; i < gameplayStars.Length; i++)
        {
            var img = gameplayStars[i];
            if (!img) continue;
            img.sprite = (i < lit) ? starFilled : starEmpty;
        }
    }

    private void RegisterMistake()
    {
        AudioManager.Instance?.PlayWrong();   // EKLE

        if (hasGameFinished) return;
        if (mistakes >= maxMistakes) return;

        mistakes++;
        UpdateStarsUI();

        if (mistakes >= maxMistakes)
        {
            hasGameFinished = true;

            var pc = PanelController.Instance;
            if (pc != null)
            {
                if (extraStarUsed) pc.OpenLost();
                else pc.OpenExtraStar();
            }
            else
            {
                Debug.LogError("[GameManager] PanelController yok. Kitlemeyi önlemek için oyunu pause etmiyorum.");
                hasGameFinished = false; // Oyun devam etsin (en azından kilitlenmesin)
            }
        }
    }

    public void OnCellClicked(Cell cell)
    {
        if (hasGameFinished) return;

        if (selectedCell != null) selectedCell.Reset();
        selectedCell = cell;

        HighlightSelection();
        selectedCell.RefreshNotesVisual(null);
    }

    public void OnDigitButton(int n)
    {
        if (IsInputLocked()) return;

        activeDigit = n;

        // TEK TIKTA GEÇİŞ: önce eskisini kapat, sonra bastığın rakamı aç
        if (digitHighlightEnabled)
        {
            ClearDigitHighlights();
            HighlightDigit(n);
            currentHighlightedDigit = n;
        }

        // --- 2) Seçili hücre yoksa burada DUR (highlight zaten açıldı) ---
        if (selectedCell == null) return;

        // --- 3) Kilitli hücrede yazma yok ---
        if (selectedCell.isLocked) return;

        // --- 4) NOTE (pencil) modu: sadece not ekle/çıkar ---
        if (pencilMode)
        {
            if (selectedCell.GetValue() == 0)
            {
                selectedCell.ToggleNote(n);
                selectedCell.RefreshNotesVisual(null);
            }
            return;
        }

        // --- 5) Yanlış hamle kontrolü (mevcut akışın aynısı) ---
        if (n != 0 && solution != null)
        {
            int row = selectedCell.row;
            int col = selectedCell.col;
            int prevValue = selectedCell.GetValue();
            if (n != prevValue)
            {
                int correct = solution[row, col];
                if (n != correct)
                {
                    RegisterMistake();
                }
                else
                {
                    AudioManager.Instance?.PlayCorrect();
                }
            }
        }

        // --- 6) Değeri uygula ve UI tazele ---
        UpdateCellValue(n);
        AfterPlaceValue_UpdateNotes(selectedCell, n);
        selectedCell.RefreshNotesVisual(AllowedForCell(selectedCell.row, selectedCell.col));
        RefreshDigitButtons();
    }

    private void UpdateNoteButtonVisual(bool on)
    {
        if (noteButtonImage) noteButtonImage.color = on ? noteOnTint : noteOffTint;

        // Ayrı bir ikon Image’ın varsa onu da renkle veya hafif scale ile destekleyebilirsin
        if (noteIconImage) noteIconImage.color = on ? Color.white : new Color(1f, 1f, 1f, 0.9f);

        if (noteButton) noteButton.transform.localScale = on ? Vector3.one * noteOnScale : Vector3.one;
    }

    public void OnNoteButtonClicked()
    {
        if (IsInputLocked()) return;
        SetPencilMode(!pencilMode);
    }

    private void SetPencilMode(bool on)
    {
        pencilMode = on;

        UpdateNoteButtonVisual(on);   // <<< EKLEDİK

        ForEachCell(c => c.SetShowAllCandidates(false));
        if (selectedCell != null) selectedCell.RefreshNotesVisual(null);
        RefreshDigitButtons(); // NOTE ON/OFF geçişinde butonları tazele
    }

    public void OnErasePressed()
    {
        if (IsInputLocked()) return;

        if (hasGameFinished || selectedCell == null) return;

        if (pencilMode)
        {
            // NOTE ON → notları temizle
            if (selectedCell.GetValue() == 0)
            {
                selectedCell.ClearNotes();
                selectedCell.RefreshNotesVisual(null);
            }
        }
        else
        {
            // NOTE OFF → değeri sil
            UpdateCellValue(0);
            RecomputeAllNotesVisual();
            RefreshDigitButtons();
        }

        // Her iki durumda da varsa digit highlight'ı kapat
        if (digitHighlightEnabled)
        {
            ClearDigitHighlights();
            currentHighlightedDigit = 0;
        }
    }

    public void OnHintButtonClicked()
    {
        if (IsInputLocked()) return;

        if (hasGameFinished) return;

        // 1) Yeterli coin var mı?
        if (SaveManager.GetCoins() < hintCost)   // hintCost = 15 (Inspector’dan da ayarlayabilirsin)
        {
            PanelController.Instance?.OpenCoinsShop();
            return;
        }

        // 2) Coin'i düş
        SaveManager.AddCoins(-hintCost);

        // 3) Hedef hücreyi bul: seçili ve boşsa onu, yoksa ilk boş hücreyi
        Cell target = (selectedCell != null && selectedCell.GetValue() == 0) ? selectedCell : FindBestEmptyCell();
        if (target == null) return;

        int r = target.row, c = target.col;
        int correct = solution[r, c];
        if (correct < 1 || correct > 9) return;

        if (selectedCell != null && selectedCell != target) selectedCell.Reset();
        selectedCell = target;

        // 4) Hücreyi doldur ve görselleri tazele
        UpdateCellValue(correct);
        AfterPlaceValue_UpdateNotes(selectedCell, correct);
        selectedCell.RefreshNotesVisual(AllowedForCell(r, c));
        RefreshDigitButtons();

        // 5) İstersen rakam vurgusu (digit highlight)
        if (digitHighlightEnabled)
        {
            ClearDigitHighlights();
            HighlightDigit(correct);
            currentHighlightedDigit = correct;
        }
    }

    public void OnHintPressed_Coins()
    {
        if (IsInputLocked()) return;

        if (SaveManager.GetCoins() < hintCost)
        {
            PanelController.Instance?.OpenCoinsShop_FromGame();
            return;
        }

        SaveManager.AddCoins(-hintCost);

        // --- Basit bir hint örneği (sende hali hazırda başka bir metot varsa onu çağır) ---
        // Önce selectedCell varsa ve boşsa onu doldur, yoksa ilk boş hücreyi doldur.
        Cell target = selectedCell && selectedCell.GetValue() == 0 ? selectedCell : null;
        if (!target)
        {
            for (int r = 0; r < GRID_SIZE && !target; r++)
                for (int c = 0; c < GRID_SIZE && !target; c++)
                    if (cells[r, c].GetValue() == 0) target = cells[r, c];
        }

        if (target)
        {
            int v = solution[target.row, target.col];
            activeDigit = v;
            UpdateCellValue(v);
            AfterPlaceValue_UpdateNotes(target, v);
            target.RefreshNotesVisual(AllowedForCell(target.row, target.col));
            RefreshDigitButtons();
            CheckWin(); // belki bitirmiş olur
        }
    }


    private void UpdateCellValue(int v)
    {
        if (selectedCell == null) return;

        selectedCell.UpdateValue(v);

        HighlightSelection();
        selectedCell.RefreshNotesVisual((v == 0) ? null : AllowedForCell(selectedCell.row, selectedCell.col));

        CheckWin();
    }

    private void CheckWin()
    {
        for (int r = 0; r < GRID_SIZE; r++)
            for (int c = 0; c < GRID_SIZE; c++)
                if (cells[r, c].GetValue() == 0
                    || cells[r, c].isIncorrect
                    || cells[r, c].isSolutionMismatch)   // ✨ yeni
                    return;


        hasGameFinished = true;
        ForEachCell(c => c.UpdateWin());

        int starsEarned = Mathf.Clamp(maxMistakes - mistakes, 0, 3);

        // --- level index ve önceki rekor ---
        var db = LevelRepository.LoadFromResources();
        int levelIndex = Mathf.Clamp(PlayerPrefs.GetInt("Level", 1), 1, db.levels.Count);
        int prevBest = SaveManager.GetStars(levelIndex);

        // --- coin farkı (sadece rekor artarsa eklenir) ---
        int CoinsFor(int s) => (s <= 0) ? 0 : (s == 1 ? 10 : (s == 2 ? 20 : 30));
        int rewardDelta = Mathf.Max(0, CoinsFor(starsEarned) - CoinsFor(prevBest));

        // --- rekor yıldızı kaydet ---
        int newBest = Mathf.Max(prevBest, starsEarned);
        if (newBest != prevBest)
            SaveManager.SetStars(levelIndex, (byte)newBest);

        // (opsiyonel) bir sonraki level aç
        if (levelIndex < db.levels.Count)
            SaveManager.SetUnlockedLevel(Mathf.Max(SaveManager.GetUnlockedLevel(), levelIndex + 1));

        // --- coin ekle ---
        if (rewardDelta > 0) SaveManager.AddCoins(rewardDelta);

        // --- Win panelini yıldız + kazanılan coin ile aç ---
        PanelController.Instance?.OpenWinWithStars(starsEarned, rewardDelta);

        // Play Games - Skor ve başarıları gönder
        if (PlayGamesManager.Instance != null)
        {
            // Leaderboard'a toplam yıldızı gönder
            PlayGamesManager.Instance.SendTotalStarsToLeaderboard();

            // İlk bölüm başarısı
            if (levelIndex == 1)
            {
                PlayGamesManager.Instance.CheckFirstLevelAchievement();
            }

            // Yıldız başarılarını kontrol et
            PlayGamesManager.Instance.CheckStarAchievements();
        }

        // Interstitial reklam (her 3 levelde bir)
        AdsManager.Instance?.OnLevelComplete();
    }


    private void SaveStarsForLevel(int stars)
    {
        var db = LevelRepository.LoadFromResources();
        int levelIndex = Mathf.Clamp(PlayerPrefs.GetInt("Level", 1), 1, db.levels.Count);

        byte prev = SaveManager.GetStars(levelIndex);
        byte best = (byte)Mathf.Max(prev, stars);
        if (best != prev)
            SaveManager.SetStars(levelIndex, best);

        // Bir sonraki level’ı da kilitten çıkar (isteğe bağlı ama yaygın davranış)
        if (levelIndex < db.levels.Count)
            SaveManager.SetUnlockedLevel(Mathf.Max(SaveManager.GetUnlockedLevel(), levelIndex + 1));
    }


    private void HighlightSelection()
    {
        // 1) Hata bayraklarını güncelle
        ForEachCell(c => c.isIncorrect = !IsValid(c));

        // 2) Görseli temizle
        ForEachCell(c => c.ResetVisual());

        if (selectedCell == null) return;

        // 3) Satır/Sütun/Kutu highlight
        int R = selectedCell.row, C = selectedCell.col;
        int sr = R - R % SUBGRID_SIZE, sc = C - C % SUBGRID_SIZE;

        for (int i = 0; i < GRID_SIZE; i++)
        {
            cells[R, i].Highlight();
            cells[i, C].Highlight();
            cells[sr + i / 3, sc + i % 3].Highlight();
        }
        selectedCell.Select();
    }

    // <<< FIX: Artık hücre değerini 0 yapmıyoruz; peer'larda aynı sayı var mı diye bakıyoruz >>>
    private bool IsValid(Cell cell)
    {
        int r = cell.row, c = cell.col, v = cell.GetValue();
        if (v == 0) return true;

        foreach (var p in Peers(r, c))
        {
            if (p.GetValue() == v) return false;
        }
        return true;
    }

    private HashSet<int> AllowedForCell(int r, int c)
    {
        var used = new HashSet<int>();
        for (int i = 0; i < GRID_SIZE; i++)
        {
            int rv = cells[r, i].GetValue(); if (rv != 0) used.Add(rv);
            int cv = cells[i, c].GetValue(); if (cv != 0) used.Add(cv);
        }
        int sr = r - r % SUBGRID_SIZE, sc = c - c % SUBGRID_SIZE;
        for (int rr = sr; rr < sr + SUBGRID_SIZE; rr++)
            for (int cc = sc; cc < sc + SUBGRID_SIZE; cc++)
            {
                int v = cells[rr, cc].GetValue();
                if (v != 0) used.Add(v);
            }

        var ok = new HashSet<int>();
        for (int n = 1; n <= GRID_SIZE; n++) if (!used.Contains(n)) ok.Add(n);
        return ok;
    }

    private IEnumerable<Cell> Peers(int r, int c)
    {
        for (int i = 0; i < GRID_SIZE; i++) if (i != c) yield return cells[r, i];
        for (int i = 0; i < GRID_SIZE; i++) if (i != r) yield return cells[i, c];

        int sr = r - r % SUBGRID_SIZE, sc = c - c % SUBGRID_SIZE;
        for (int rr = sr; rr < sr + SUBGRID_SIZE; rr++)
            for (int cc = sc; cc < sc + SUBGRID_SIZE; cc++)
                if (rr != r || cc != c) yield return cells[rr, cc];
    }

    private void AfterPlaceValue_UpdateNotes(Cell placed, int n)
    {
        foreach (var p in Peers(placed.row, placed.col))
        {
            if (p.GetValue() == 0)
            {
                p.RemoveNote(n);
                p.RefreshNotesVisual(null);
            }
        }
    }

    private void RecomputeAllNotesVisual()
    {
        ForEachCell(c => c.RefreshNotesVisual(null));
    }

    // ----- Digit button locking -----
    private int[] ComputeRemainingPerDigit()
    {
        var rem = new int[10];
        for (int r = 0; r < 9; r++)
            for (int c = 0; c < 9; c++)
            {
                int sol = solution[r, c];
                if (cells[r, c].GetValue() != sol) rem[sol]++;
            }
        return rem;
    }

    private void RefreshDigitButtons()
    {
        if (digitButtons == null || digitButtons.Length < 9) return;

        // NOTE ON: tüm butonlar aktif olmalı
        if (pencilMode)
        {
            for (int n = 1; n <= 9; n++)
            {
                var btn = digitButtons[n - 1]; if (!btn) continue;
                btn.interactable = true;

                var img = btn.GetComponent<Image>();
                if (img) img.color = Color.white;
            }
            return;
        }

        // NOTE OFF: çözüm tabanlı kilitleme
        int[] rem = ComputeRemainingPerDigit();
        for (int n = 1; n <= 9; n++)
        {
            var btn = digitButtons[n - 1]; if (!btn) continue;
            bool canUse = rem[n] > 0;
            btn.interactable = canUse;

            var img = btn.GetComponent<Image>();
            if (img) img.color = canUse ? new Color(1, 1, 1, 1) : new Color(1, 1, 1, 0.35f);
        }
    }

    private void HighlightDigit(int n)
    {
        ForEachCell(cell =>
        {
            bool match = cell.GetValue() == n;

            if (match)
            {
                // Sadece eşleşenleri koyu yap
                cell.SetDigitHighlight(true, true, digitDimAlpha);
            }
            else
            {
                // Diğerleri NORMAL kalsın (DIM kapalı = reset)
                cell.SetDigitHighlight(false, false, digitDimAlpha);
            }
        });
    }

    private void ClearDigitHighlights()
    {
        ForEachCell(cell => cell.SetDigitHighlight(false, false, digitDimAlpha));
    }

    // ----- Level / Scene -----
    public void OnNextLevelButton()
    {
        var db = LevelRepository.LoadFromResources();
        int level = Mathf.Clamp(PlayerPrefs.GetInt("Level", 1), 1, db.levels.Count);
        if (level < db.levels.Count) level++; else level = db.levels.Count;
        PlayerPrefs.SetInt("Level", level);
        RestartGame();
    }

    public void OnPrevLevelButton()
    {
        var db = LevelRepository.LoadFromResources();
        int level = Mathf.Clamp(PlayerPrefs.GetInt("Level", 1), 1, db.levels.Count);
        if (level > 1) level--; else level = 1;
        PlayerPrefs.SetInt("Level", level);
        RestartGame();
    }

    private void GoToNextLevel()
    {
        var db = LevelRepository.LoadFromResources();
        int level = Mathf.Clamp(PlayerPrefs.GetInt("Level", 1), 1, db.levels.Count);
        if (level < db.levels.Count) PlayerPrefs.SetInt("Level", level + 1);
        RestartGame();
    }

    public void RestartGame()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("Gameplay");
    }

    private void ForEachCell(System.Action<Cell> action)
    {
        for (int r = 0; r < GRID_SIZE; r++)
            for (int c = 0; c < GRID_SIZE; c++)
                action(cells[r, c]);
    }

    private Cell FindBestEmptyCell()
    {
        Cell best = null; int bestCount = 10;
        for (int r = 0; r < 9; r++)
            for (int c = 0; c < 9; c++)
                if (cells[r, c].GetValue() == 0)
                {
                    int cnt = AllowedForCell(r, c).Count;
                    if (cnt < bestCount) { bestCount = cnt; best = cells[r, c]; if (cnt <= 1) return best; }
                }
        return best;
    }

    public bool BuyExtraStar(int cost)
    {
        if (SaveManager.GetCoins() < cost) return false;   // para yetmiyor
        if (mistakes <= 0) return false;                   // zaten eksiltilecek hata yok
        if (hasGameFinished && !extraStarUsed)
        {
            // ExtraStar paneli açıkken çağrılır genelde, sorun değil
        }

        SaveManager.AddCoins(-cost);
        mistakes = Mathf.Max(0, mistakes - 1);             // +1 yıldız = bir hatayı geri al
        extraStarUsed = true;
        hasGameFinished = false;                            // devam etsin
        UpdateStarsUI();
        return true;
    }

    // GameManager.cs içinde, sınıfın içine ekle
    private bool IsInputLocked()
    {
        return PanelController.Instance && PanelController.Instance.IsAnyPanelOpen;
    }

}
