#if UNITY_EDITOR
using System;

public class Solver
{
    private const int BOARD_SIZE = 9;   // Sudoku Boyutu (9x9)
    private const int SUBGRID_SIZE = 3; // Alt kutucuk boyutu (3x3)
    private const int EMPTY_CELL = 0;   // Boş hücreyi temsil eden sayı

    // Sudoku çözümünü başlatır, tabloyu kopyalar ve çözüm algoritmasını çağırır
    public static int[,] SolveSudoku(int[,] unsolvedPuzzle)
    {
        int[,] solvedPuzzle = new int[BOARD_SIZE, BOARD_SIZE];
        Array.Copy(unsolvedPuzzle, solvedPuzzle, unsolvedPuzzle.Length);
        BackTrack(solvedPuzzle, 0, 0);
        return solvedPuzzle;
    }

    // Sudoku’yu geri izleme (backtracking) yöntemiyle çözer
    private static bool BackTrack(int[,] puzzle, int row, int col)
    {
        // Satır 9 olduysa -> Tüm tabloyu gezdik
        if (row == BOARD_SIZE)
        {
            return true;
        }

        // Sütun 9 olduysa -> Yeni satıra geçiyoruz
        if (col == BOARD_SIZE)
        {
            return BackTrack(puzzle, row + 1, 0);
        }

        // Hücre boş değilse -> Sonraki hücreye geçiyoruz
        if (puzzle[row, col] != 0)
        {
            return BackTrack(puzzle, row, col+1);
        }

        // Bu hücreye 1–9 arasındaki sayıları dene
        for (int i = 1; i <= BOARD_SIZE; i++)
        {
            if (IsValid(puzzle, row, col, i))
            {
                puzzle[row, col] = i;
                if (BackTrack(puzzle, row, col + 1))
                {
                    return true;
                }
                puzzle[row, col] = 0; // Olmazsa geri al
            }
        }

        return false;
    }

    // Sudoku’nun tek çözümü olup olmadığını kontrol eder
    public static bool HasUniqueSolution(int[,] board)
    {
        int solutionCount = 0;
        int row = -1;
        int col = -1;

        // İlk boş hücreyi bul
        for (int r = 0; r < BOARD_SIZE; r++)
        {
            for (int c = 0; c < BOARD_SIZE; c++)
            {
                if (board[r, c] == EMPTY_CELL)
                {
                    row = r;
                    col = c;
                    break;
                }
            }

            if (row != -1)
            {
                break;
            }
        }

        if (row == -1)
        {
            return true;
        }

        // Boş hücreye tüm değerleri sırayla dene
        for (int value = 1; value <= BOARD_SIZE; value++)
        {
            if (IsValid(board, row, col, value))
            {
                board[row, col] = value;
                if (HasUniqueSolution(board))
                {
                    solutionCount++;
                }
                if (solutionCount > 1)
                {
                    return false;
                }
                board[row, col] = EMPTY_CELL;
            }
        }

        return solutionCount == 1;
    }

    // Belirtilen değerin satır, sütun ve alt kutucukta geçerli olup olmadığını kontrol eder
    private static bool IsValid(int[,] board, int row, int col, int val)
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
}
# endif
