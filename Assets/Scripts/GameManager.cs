using System.Collections.Generic;
using TMPro;
using Unity.Burst.Intrinsics;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private Vector3 startPos;          // 3x3 subgrid matrisinin sol-alt (başlangıç) konumu
    [SerializeField] private float offsetX, offsetY;    // Subgrid'ler arası yatay/dikey mesafe
    [SerializeField] private SubGrid subGridPrefab;     // İçinde 9 Cell olan 3x3 subgrid prefabı
    [SerializeField] private TMP_Text levelText;        // Level yazısı

    private bool hasGameFinished;                       // Oyun bitti mi
    private Cell[,] cells;                              // Sahnedeki tüm hücreler (9x9)
    private Cell selectedCell;                          // Oyuncunun seçtiği hücre

    private const int GRID_SIZE = 9;                    // Sudoku boyutu (9x9)
    private const int SUBGRID_SIZE = 3;                 // Subgrid boyutu (3x3)

    // Dizileri hazırla, subgrid/hücreleri sahneye yerleştir
    private void Start()
    {
        hasGameFinished = false;
        cells = new Cell[GRID_SIZE, GRID_SIZE];
        selectedCell = null;
        SpawnCells();
    }

    // Bulmaca üretir; 9 subgrid'i 3x3 düzende spawn'lar; her Cell'i puzzle değerleriyle başlatır
    private void SpawnCells()
    {
        int[,] puzzleGrid = new int[GRID_SIZE, GRID_SIZE];
        int level = PlayerPrefs.GetInt("Level", 0);

        if (level == 0)
        {
            CreateAndStoreLevel(puzzleGrid, 1);
            level = 1;
        }
        else
        {
            GetCurrentLevel(puzzleGrid);
        }

        levelText.text = "LEVEL " + level.ToString();

        levelText.text = level.ToString();

        for (int i = 0; i < GRID_SIZE; i++)     // 0..8 → toplam 9 subgrid
        {
            // i%3: kolon (0,1,2) → sağa yerleşim; i/3: satır (0,1,2) → yukarı yerleşim
            Vector3 spawnPos = startPos + i % 3 * offsetX * Vector3.right + i / 3 * offsetY * Vector3.up;
            SubGrid subGrid = Instantiate(subGridPrefab, spawnPos, Quaternion.identity);
            List<Cell> subGridCells = subGrid.cells;

            // Bu subgrid’in global gridde başladığı satır/sütun (0,3,6)
            int startRow = (i / 3) * 3;
            int startCol = (i % 3) * 3;
            for (int j = 0; j < GRID_SIZE; j++)     // Subgrid içi 9 hücreyi işle (0..8)
            {
                // Subgrid içi (j/3, j%3)
                subGridCells[j].row = startRow + j / 3;
                subGridCells[j].col = startCol + j % 3;

                // Puzzle'daki değeri al ve hücreyi başlat (renk, text, kilit vb.)
                int cellValue = puzzleGrid[subGridCells[j].row, subGridCells[j].col];
                subGridCells[j].Init(cellValue);

                // Aynı Cell referansını global 9x9 dizide tut
                cells[subGridCells[j].row, subGridCells[j].col] = subGridCells[j];
            }
        }
    }

    // Yeni level için puzzle üretir, grid'e yazar ve PlayerPrefs'e kaydeder
    private void CreateAndStoreLevel(int[,] grid, int level)
    {
        // Zorluk: 0=EASY, 1=MEDIUM, 2=HARD ... (level/100 ile türetiliyor)
        int[,] tempGrid = Generator.GeneratePuzzle((Generator.DifficultyLevel)(level / 100));
        string arrayString = "";
        for (int i = 0; i < GRID_SIZE; i++)
        {
            for (int j = 0; j < GRID_SIZE; j++)
            {
                arrayString += tempGrid[i, j].ToString() + ","; // 9x9'u "v1,v2,..." biçiminde biriktir
                grid[i, j] = tempGrid[i, j];                    // Grid'e de yaz
            }
        }

        arrayString = arrayString.TrimEnd(',');           // Sondaki virgülü sil
        PlayerPrefs.SetInt("Level", level);               // Level'i kaydet
        PlayerPrefs.SetString("Grid", arrayString);       // Grid'i kaydet (string)
    }

    // PlayerPrefs'teki "Grid" string'ini 9x9 diziye geri yükler
    private void GetCurrentLevel(int[,] grid)
    {
        string arrayString = PlayerPrefs.GetString("Grid"); // "v1,v2,...,v81"
        string[] arrayValue = arrayString.Split(',');
        int index = 0;
        for (int i = 0; i < GRID_SIZE; i++)
        {
            for (int j = 0; j < GRID_SIZE; j++)
            {
                grid[i, j] = int.Parse(arrayValue[index]);  // String → int
                index++;
            }
        }
    }

    // Bir sonraki levele geç, yeni puzzle üret ve oyunu yeniden başlat
    private void GoToNextLevel()
    {
        int level = PlayerPrefs.GetInt("Level", 0);                 // Mevcut level (yoksa 0)
        CreateAndStoreLevel(new int[GRID_SIZE, GRID_SIZE], level + 1); // level+1 için yeni grid üret + kaydet
        RestartGame();                                              // Sahneyi/oyunu tazele
    }

    // Mouse tıklamalarını ve seçimleri kontrol eder
    private void Update()
    {
        if (hasGameFinished || !Input.GetMouseButton(0))
        {
            return;
        }

        // Mouse pozisyonunu dünya koordinatına çevir
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 mousePos2D = new Vector2(mousePos.x, mousePos.y);

        // Raycast ile mouse’un altındaki objeyi bul
        RaycastHit2D hit = Physics2D.Raycast(mousePos2D, Vector2.zero);
        Cell tempCell;

        // Eğer hücre yoksa, aynı hücre seçildiyse ya da hücre kilitliyse çık
        if (hit && hit.collider.gameObject.TryGetComponent(out tempCell) && tempCell != selectedCell && !tempCell.isLocked)
        {
            ResetGrid();                // Tüm grid'i sıfırla
            selectedCell = tempCell;    // Yeni seçilen hücreyi ata
            Highlight();                // İlgili satır, sütun ve subgrid'i vurgula
        }
    }

    // Bütün grid’i resetler
    private void ResetGrid()
    {
        for (int i = 0; i < GRID_SIZE; i++)
        {
            for (int j = 0; j < GRID_SIZE; j++)
            {
                cells[i, j].Reset();
            }
        }
    }

    // Seçilen hücreye yeni bir değer yazar
    public void UpdateCellValue(int rate)
    {
        if (hasGameFinished || selectedCell == null)    // Oyun bitmişse ya da seçili hücre yoksa çık
        {
            return;
        }

        selectedCell.UpdateValue(rate); // Hücreye yeni değer ata
        Highlight();                    // Grid’i güncelle ve yanlışları kontrol et
        CheckWin();                     // Oyun kazanıldı mı kontrol et
    }

    // Oyunun kazanılıp kazanılmadığını kontrol eder
    private void CheckWin()
    {
        // Tüm hücreleri kontrol et → boş mu ya da yanlış mı
        for (int i = 0; i < GRID_SIZE; i++)
        {
            for (int j = 0; j < GRID_SIZE; j++)
            {
                if (cells[i, j].isIncorrect || cells[i, j].value == 0)
                {
                    return;
                }
            }
        }

        hasGameFinished = true;

        // Tüm hücreleri kazanç (win) rengine geçir
        for (int i = 0; i < GRID_SIZE; i++)
        {
            for (int j = 0; j < GRID_SIZE; j++)
            {
                cells[i, j].UpdateWin();
            }
        }

        Invoke("GoToNextLevel", 2f);    // 2 saniye sonra sonraki levele geç
    }

    // Seçili hücreye göre ilgili satır, sütun ve subgrid’i vurgular
    private void Highlight()
    {
        // Önce tüm hücrelerin geçerli olup olmadığını kontrol et
        for (int i = 0; i < GRID_SIZE; i++)
        {
            for (int j = 0; j < GRID_SIZE; j++)
            {
                cells[i, j].isIncorrect = !IsValid(cells[i, j], cells);
            }
        }

        // Seçilen hücrenin satır/sütun/subgrid koordinatlarını al
        int currentRow = selectedCell.row;
        int currentCol = selectedCell.col;
        int subGridRow = currentRow - currentRow % SUBGRID_SIZE;
        int subGridCol = currentCol - currentCol % SUBGRID_SIZE;

        // Satır, sütun ve subgrid’i highlight et
        for (int i = 0; i < GRID_SIZE; i++)
        {
            cells[i, currentCol].Highlight();
            cells[currentRow, i].Highlight();
            cells[subGridRow + i % 3, subGridCol + i / 3].Highlight();
        }

        cells[currentRow, currentCol].Select();
    }

    // Hücre değeri sudoku kurallarına uygun mu kontrol eder
    private bool IsValid(Cell cell, Cell[,] cells)
    {
        int row = cell.row;
        int col = cell.col;
        int rate = cell.value;
        cell.value = 0; // Kendini kontrol etmesin diye geçici olarak sıfırla

        if (rate == 0)
        {
            return true;
        }

        // Satır ve sütunda aynı değer var mı
        for (int i = 0; i < GRID_SIZE; i++)
        {
            if (cells[row, i].value == rate || cells[i, col].value == rate)
            {
                cell.value = rate;
                return false;
            }
        }

        // Subgrid içinde aynı değer var mı
        int subGridRow = row - row % SUBGRID_SIZE;
        int subGridCol = col - col % SUBGRID_SIZE;

        for (int r = subGridRow; r < subGridRow + SUBGRID_SIZE; r++)
        {
            for (int c = subGridCol; c < subGridCol + SUBGRID_SIZE; c++)
            {
                if (cells[r, c].value == rate)
                {
                    cell.value = rate;
                    return false;
                }
            }
        }

        cell.value = rate;
        return true;
    }

    // Oyunu tekrar başlat
    public void RestartGame()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }
}
