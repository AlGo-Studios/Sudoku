using System.Collections.Generic;
using UnityEngine;

public class Generator
{
    // Sudoku için zorluk seviyeleri
    public enum DifficultyLevel
    {
        EASY,
        MEDIUM,
        DIFFICULT
    }

    // Sabit değerler
    private const int GRID_SIZE = 9;                // Sudoku tahtası 9x9
    private const int SUBGRID_SIZE = 3;             // Alt kutucuklar 3x3
    private const int BOARD_SIZE = 9;               // 9 satır, 9 sütun
    private const int MIN_SQUARES_REMOVED = 10;     // Minimum boş bırakılacak hücre
    private const int MAX_SQUARES_REMOVED = 50;     // Maksimum boş bırakılacak hücre

    // Zorluk seviyesine göre hücreler silinmiş ve tek çözümlü Sudoku bulmacası üretir
    public static int[,] GeneratePuzzle(DifficultyLevel difficultyLevel)
    {
        var grid = new int[GRID_SIZE, GRID_SIZE];   // 9x9 boş tablo
        int squaresToRemove = 0;                    // Kaç hücre silinecek?

        switch (difficultyLevel)
        {
            case DifficultyLevel.EASY:
                squaresToRemove = Random.Range(MIN_SQUARES_REMOVED, MIN_SQUARES_REMOVED + 5);
                break;
            case DifficultyLevel.MEDIUM:
                squaresToRemove = Random.Range(MIN_SQUARES_REMOVED + 5, MIN_SQUARES_REMOVED + 10);
                break;
            case DifficultyLevel.DIFFICULT:
                squaresToRemove = Random.Range(MIN_SQUARES_REMOVED + 10, MAX_SQUARES_REMOVED);
                break;
            default:
                break;
        }

        InitializeGrid(grid);   // Önce tabloyu tamamen doldur (geçerli çözüm üret)

        // Hücre silme döngüsü: her silmede tek çözüm koşulunu koru
        while (squaresToRemove > 0)
        {
            int randRow = Random.Range(0, BOARD_SIZE);
            int randCol = Random.Range(0, BOARD_SIZE);

            if (grid[randRow, randCol] != 0)
            {
                // Geçici olarak sakla ve hücreyi sil
                int temp = grid[randRow, randCol];
                grid[randRow, randCol] = 0;

                // İkinci bir çözüm yoksa silmeden bir eksilt, var ise geçici olarak sakladığını geri al
                if (Solver.HasUniqueSolution(grid))
                {
                    squaresToRemove--;
                }
                else
                {
                    grid[randRow, randCol] = temp;
                }
            }
        }

        return grid;
    }

    // Sudoku tahtasını başlatır: ilk satırı doldurup kalanını backtracking ile tamamlar
    private static void InitializeGrid(int[,] grid)
    {
        List<int> numbers = new List<int>() { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        Shuffle(numbers);
        for (int i = 0; i < GRID_SIZE; i++)
        {
            grid[0, i] = numbers[i];
        }
        FillGrid(1, 0, grid);
    }

    // Backtracking ile tabloyu hücre hücre doldurur, uygun değilse geri döner
    private static bool FillGrid(int r, int c, int[,] grid)
    {
        if (r == GRID_SIZE)     // Tüm satırlar tamamlandı
        {
            return true;
        }

        if (c == GRID_SIZE)     // Sütun bitti, bir sonraki satıra geç
        {
            return FillGrid(r + 1, 0, grid);
        }

        List<int> numbers = new List<int>() { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        Shuffle(numbers);
        foreach (var num in numbers)
        {
            if (IsValid(num, r, c, grid))       // Hücreye sayı konabilir mi
            {
                grid[r, c] = num;

                if (FillGrid(r, c + 1, grid))   // Sağdaki hücreye ilerle
                {
                    return true;
                }
            }
        }

        grid[r, c] = 0;
        return false;
    }

    // Belirtilen değerin satır, sütun ve alt kutucukta geçerli olup olmadığını kontrol eder
    private static bool IsValid(int val, int row, int col, int[,] board)
    {
        // Satırda aynı değer var mı kontrol et
        for (int i = 0; i < BOARD_SIZE; i++)
        {
            if (board[row, i] == val)
            {
                return false;
            }
        }

        // Sütunda aynı değer var mı kontrol et
        for (int i = 0; i < BOARD_SIZE; i++)
        {
            if (board[i, col] == val)
            {
                return false;
            }
        }

        // Hücrenin bulunduğu 3x3 alt kutucuğun başlangıç koordinatlarını bul
        int subGridRow = row / SUBGRID_SIZE * SUBGRID_SIZE;
        int subGridCol = col / SUBGRID_SIZE * SUBGRID_SIZE;

        // 3x3 alt kutucuk içinde aynı değer var mı kontrol et
        for (int r = subGridRow; r < subGridRow + SUBGRID_SIZE; r++)
        {
            for (int c = subGridCol; c < subGridCol + SUBGRID_SIZE; c++)
            {
                if (board[r, c] == val)
                {
                    return false;
                }
            }
        }

        return true;
    }

    // Listeyi rastgele karıştırma
    private static void Shuffle<T>(List<T> list)
    {
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = Random.Range(0, n);
            T temp = list[k];
            list[k] = list[n];
            list[n] = temp;
        }
    }
}
