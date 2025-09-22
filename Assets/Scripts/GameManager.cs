using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    // ====================== CONFIG / FIELDS ======================
    [Header("Board")]
    [SerializeField] private Vector3 startPos;
    [SerializeField] private float offsetX = 1f;
    [SerializeField] private float offsetY = 1f;
    [SerializeField] private SubGrid subGridPrefab;
    [SerializeField] private TMP_Text levelText;

    private const int GRID_SIZE = 9;
    private const int SUBGRID_SIZE = 3;

    // Runtime state
    private Cell[,] cells;           // 9x9 board
    private Cell selectedCell;       // kullanıcı seçimi
    private int activeDigit = 0;     // 0 = yok; 1..9
    private bool pencilMode = false; // Note (kalem) modu
    private bool hasGameFinished = false;

    // ====================== UNITY LIFECYCLE ======================
    private void Start()
    {
        hasGameFinished = false;
        selectedCell = null;
        cells = new Cell[GRID_SIZE, GRID_SIZE];

        SpawnCells();

        // Başlangıçta otomatik aday gösterimi tamamen kapalı
        ForEachCell(c =>
        {
            c.SetShowAllCandidates(false);
            c.RefreshNotesVisual(null); // ipucu yok
        });
    }

    private void Update()
    {
        if (hasGameFinished || !Input.GetMouseButtonDown(0)) return;

        var cam = Camera.main;
        if (!cam) return;

        Vector3 mp = cam.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(mp.x, mp.y), Vector2.zero);
        if (!hit) return;

        if (!hit.collider.gameObject.TryGetComponent(out Cell tapped)) return;

        // Kilitli hücreye tıklandıysa yok say
        if (tapped.isLocked) return;

        OnCellClicked(tapped);
    }

    // ====================== BOARD SETUP ======================
    private void SpawnCells()
    {
        var db = LevelRepository.LoadFromResources();
        int level = Mathf.Clamp(PlayerPrefs.GetInt("Level", 1), 1, db.levels.Count);
        if (levelText) levelText.text = $"LEVEL {level}";

        int[,] puzzle = LevelRepository.Unflatten(db.levels[level - 1].puzzle);

        for (int s = 0; s < GRID_SIZE; s++)
        {
            Vector3 pos = startPos + (s % 3) * offsetX * Vector3.right + (s / 3) * offsetY * Vector3.up;
            SubGrid sg = Instantiate(subGridPrefab, pos, Quaternion.identity);

            int sr = (s / 3) * 3; // subgrid row start
            int sc = (s % 3) * 3; // subgrid col start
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

    // ====================== INPUT HANDLERS ======================
    // Hücreye tıklama: sadece SEÇ (not/değer yazma yok)
    public void OnCellClicked(Cell cell)
    {
        if (hasGameFinished) return;

        if (selectedCell != null) selectedCell.Reset();
        selectedCell = cell;

        HighlightSelection();                 // satır/sütun/kutu + yanlışlık
        selectedCell.RefreshNotesVisual(null); // ipucu yok, sadece kendi notları
    }

    // Rakam butonu (1–9): Akış 2'nin merkezi
    public void OnDigitButton(int n)
    {
        activeDigit = n; // (toggle istemiyorsan sabit ata; gerekirse (activeDigit==n)?0:n kullan)

        if (selectedCell == null) return;

        if (pencilMode) // NOTE ON → seçili boş hücreye notu hemen ekle/çıkar
        {
            if (selectedCell.GetValue() == 0)
            {
                selectedCell.ToggleNote(n);          // çoklu not (1,4,6,7...) mümkün
                selectedCell.RefreshNotesVisual(null);
            }
            return;
        }

        // NOTE OFF → değeri yaz
        UpdateCellValue(n);
        AfterPlaceValue_UpdateNotes(selectedCell, n);
        selectedCell.RefreshNotesVisual(AllowedForCell(selectedCell.row, selectedCell.col));
    }

    public void OnNoteButtonClicked() => SetPencilMode(!pencilMode);

    private void SetPencilMode(bool on)
    {
        pencilMode = on;

        // Otomatik adayları ASLA açmıyoruz
        ForEachCell(c => c.SetShowAllCandidates(false));

        if (selectedCell != null)
            selectedCell.RefreshNotesVisual(null);
    }

    public void OnErasePressed()
    {
        if (hasGameFinished || selectedCell == null) return;

        if (pencilMode) // Note ON → tüm notları temizle
        {
            selectedCell.ClearNotes();
            selectedCell.RefreshNotesVisual(null);
        }
        else            // Note OFF → hücre değerini sil (notlar durur)
        {
            UpdateCellValue(0);
            RecomputeAllNotesVisual();
        }
    }

    // ====================== CORE OPERATIONS ======================
    private void UpdateCellValue(int v)
    {
        if (selectedCell == null) return;

        selectedCell.UpdateValue(v);
        HighlightSelection(); // yanlış/Doğru işaretleri güncelle

        // Seçili hücrenin mini panelini güncel tut
        selectedCell.RefreshNotesVisual(
            (v == 0) ? null : AllowedForCell(selectedCell.row, selectedCell.col)
        );

        CheckWin();
    }

    private void CheckWin()
    {
        for (int r = 0; r < GRID_SIZE; r++)
            for (int c = 0; c < GRID_SIZE; c++)
                if (cells[r, c].value == 0 || cells[r, c].isIncorrect)
                    return;

        hasGameFinished = true;
        ForEachCell(c => c.UpdateWin());
        Invoke(nameof(GoToNextLevel), 2f);
    }

    // ====================== HIGHLIGHT & VALIDATION ======================
    private void HighlightSelection()
    {
        // Tüm hücrelerde "yanlış" bayrağını güncelle
        ForEachCell(c => c.isIncorrect = !IsValid(c));

        if (selectedCell == null) return;

        int R = selectedCell.row;
        int C = selectedCell.col;
        int sr = R - R % SUBGRID_SIZE;
        int sc = C - C % SUBGRID_SIZE;

        for (int i = 0; i < GRID_SIZE; i++)
        {
            cells[R, i].Highlight();
            cells[i, C].Highlight();
            cells[sr + i / 3, sc + i % 3].Highlight();
        }
        selectedCell.Select();
    }

    private bool IsValid(Cell cell)
    {
        int r = cell.row, c = cell.col, v = cell.value;
        if (v == 0) return true;

        cell.value = 0; // kendini dışla
        for (int i = 0; i < GRID_SIZE; i++)
            if (cells[r, i].value == v || cells[i, c].value == v)
            { cell.value = v; return false; }

        int sr = r - r % SUBGRID_SIZE, sc = c - c % SUBGRID_SIZE;
        for (int rr = sr; rr < sr + SUBGRID_SIZE; rr++)
            for (int cc = sc; cc < sc + SUBGRID_SIZE; cc++)
                if (cells[rr, cc].value == v)
                { cell.value = v; return false; }

        cell.value = v;
        return true;
    }

    // ====================== NOTES HELPERS ======================
    private HashSet<int> AllowedForCell(int r, int c)
    {
        var used = new HashSet<int>();

        // satır & sütun
        for (int i = 0; i < GRID_SIZE; i++)
        {
            int rv = cells[r, i].value; if (rv != 0) used.Add(rv);
            int cv = cells[i, c].value; if (cv != 0) used.Add(cv);
        }

        // 3x3 kutu
        int sr = r - r % SUBGRID_SIZE, sc = c - c % SUBGRID_SIZE;
        for (int rr = sr; rr < sr + SUBGRID_SIZE; rr++)
            for (int cc = sc; cc < sc + SUBGRID_SIZE; cc++)
            {
                int v = cells[rr, cc].value;
                if (v != 0) used.Add(v);
            }

        var ok = new HashSet<int>();
        for (int n = 1; n <= GRID_SIZE; n++) if (!used.Contains(n)) ok.Add(n);
        return ok;
    }

    private IEnumerable<Cell> Peers(int r, int c)
    {
        for (int i = 0; i < GRID_SIZE; i++) if (i != c) yield return cells[r, i]; // satır
        for (int i = 0; i < GRID_SIZE; i++) if (i != r) yield return cells[i, c]; // sütun

        int sr = r - r % SUBGRID_SIZE, sc = c - c % SUBGRID_SIZE;
        for (int rr = sr; rr < sr + SUBGRID_SIZE; rr++)
            for (int cc = sc; cc < sc + SUBGRID_SIZE; cc++)
                if (rr != r || cc != c) yield return cells[rr, cc];               // kutu
    }

    private void AfterPlaceValue_UpdateNotes(Cell placed, int n)
    {
        foreach (var p in Peers(placed.row, placed.col))
        {
            if (p.value == 0)
            {
                p.RemoveNote(n); // aynı rakamı notlardan sil
                p.RefreshNotesVisual(null); // ipucu yok
            }
        }
    }

    private void RecomputeAllNotesVisual()
    {
        ForEachCell(c => c.RefreshNotesVisual(null)); // ipucu yok
    }

    // ====================== LEVEL / SCENE ======================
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
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }

    // ====================== UTILITIES ======================
    private void ForEachCell(System.Action<Cell> action)
    {
        for (int r = 0; r < GRID_SIZE; r++)
            for (int c = 0; c < GRID_SIZE; c++)
                action(cells[r, c]);
    }
}
