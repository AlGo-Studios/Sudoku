using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [Header("Board")]
    [SerializeField] private Vector3 startPos;
    [SerializeField] private float offsetX = 1f;
    [SerializeField] private float offsetY = 1f;
    [SerializeField] private SubGrid subGridPrefab;
    [SerializeField] private TMP_Text levelText;

    [Header("UI")]
    [SerializeField] private Button[] digitButtons = new Button[9];

    [Header("Digit Highlight (only board taps)")]
    [SerializeField] private bool digitHighlightEnabled = true;
    [SerializeField, Range(0f, 1f)] private float digitDimAlpha = 0.35f;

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
    }

    private void Update()
    {
        if (hasGameFinished || !Input.GetMouseButtonDown(0)) return;

        var cam = Camera.main; if (!cam) return;
        Vector3 mp = cam.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(mp.x, mp.y), Vector2.zero);
        if (!hit) return;
        if (!hit.collider.TryGetComponent(out Cell tapped)) return;

        // ---- SADECE TAHTA TIKLAMASI İÇİN DIGIT-HIGHLIGHT AKIŞI
        if (digitHighlightEnabled)
        {
            int val = tapped.GetValue();

            if (val > 0) // DOLU HÜCRE
            {
                if (tapped.isLocked)
                {
                    // Başlangıç sayısı → satır/sütun/kutu highlight'ını temizle, sadece digit highlight göster
                    ClearSelection();

                    if (currentHighlightedDigit == 0)
                    {
                        ClearDigitHighlights();
                        HighlightDigit(val);
                        currentHighlightedDigit = val;
                    }
                    else
                    {
                        ClearDigitHighlights();
                        currentHighlightedDigit = 0;
                    }
                    return; // kilitli hücrede seçim yok
                }
                else
                {
                    // Oyuncunun yazdığı dolu hücre → digit highlight toggle, ardından seçim yapılacak
                    if (currentHighlightedDigit == 0)
                    {
                        ClearDigitHighlights();
                        HighlightDigit(val);
                        currentHighlightedDigit = val;
                    }
                    else
                    {
                        ClearDigitHighlights();
                        currentHighlightedDigit = 0;
                    }
                    // return etme → aşağıda seçim yapılacak
                }
            }
            // BOŞ HÜCRE: digit highlight olduğu gibi kalsın
        }

        // Kilitli hücre ise seçtirmeden çık
        if (tapped.isLocked) return;

        // Normal seçim
        OnCellClicked(tapped);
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
        var db = LevelRepository.LoadFromResources();
        int level = Mathf.Clamp(PlayerPrefs.GetInt("Level", 1), 1, db.levels.Count);
        if (levelText) levelText.text = $"LEVEL {level}";

        int[,] puzzle = LevelRepository.Unflatten(db.levels[level - 1].puzzle);
        int[,] solution = LevelRepository.Unflatten(db.levels[level - 1].solution);
        this.solution = solution;

        for (int s = 0; s < GRID_SIZE; s++)
        {
            Vector3 pos = startPos + (s % 3) * offsetX * Vector3.right + (s / 3) * offsetY * Vector3.up;
            SubGrid sg = Instantiate(subGridPrefab, pos, Quaternion.identity);

            int sr = (s / 3) * 3;
            int sc = (s % 3) * 3;
            for (int j = 0; j < GRID_SIZE; j++)
            {
                int r = sr + j / 3;
                int c = sc + j % 3;

                Cell cell = sg.cells[j];
                cell.row = r;
                cell.col = c;
                cell.Init(puzzle[r, c]);

                cells[r, c] = cell;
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
        activeDigit = n;
        if (selectedCell == null) return;

        if (pencilMode)
        {
            if (selectedCell.GetValue() == 0)
            {
                selectedCell.ToggleNote(n);
                selectedCell.RefreshNotesVisual(null);
            }
            return;
        }

        UpdateCellValue(n);
        AfterPlaceValue_UpdateNotes(selectedCell, n);
        selectedCell.RefreshNotesVisual(AllowedForCell(selectedCell.row, selectedCell.col));
        RefreshDigitButtons();
    }

    public void OnNoteButtonClicked() => SetPencilMode(!pencilMode);

    private void SetPencilMode(bool on)
    {
        pencilMode = on;
        ForEachCell(c => c.SetShowAllCandidates(false));
        if (selectedCell != null) selectedCell.RefreshNotesVisual(null);
        RefreshDigitButtons(); // NOTE ON/OFF geçişinde butonları tazele
    }

    public void OnErasePressed()
    {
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
        if (hasGameFinished) return;
        if (hintCredits == 0) return;

        Cell target = (selectedCell != null && selectedCell.GetValue() == 0) ? selectedCell : FindBestEmptyCell();
        if (target == null) return;

        int r = target.row, c = target.col;
        int correct = solution[r, c];
        if (correct < 1 || correct > 9) return;

        if (selectedCell != null && selectedCell != target) selectedCell.Reset();
        selectedCell = target;

        UpdateCellValue(correct);
        AfterPlaceValue_UpdateNotes(selectedCell, correct);
        selectedCell.RefreshNotesVisual(AllowedForCell(r, c));

        if (hintCredits > 0) hintCredits--;
        RefreshDigitButtons();

        if (digitHighlightEnabled)
        {
            ClearDigitHighlights();
            HighlightDigit(correct);
            currentHighlightedDigit = correct;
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
                if (cells[r, c].GetValue() == 0 || cells[r, c].isIncorrect)
                    return;

        hasGameFinished = true;
        ForEachCell(c => c.UpdateWin());
        Invoke(nameof(GoToNextLevel), 2f);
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

    // ----- Digit highlight helpers -----
    private void HighlightDigit(int n)
    {
        ForEachCell(cell =>
        {
            bool match = cell.GetValue() == n;
            cell.SetDigitHighlight(true, match, digitDimAlpha);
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
}
