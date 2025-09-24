using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LevelEntry
{
    public int level;          // 1..N
    public int difficulty;     // 0..(kademeler)
    public int[] puzzle;       // 81 eleman (satır-major)
    public int[] solution;     // 81 eleman (satır-major)
    // Opsiyonel meta (varsa JSON’dan gelir)
    public int blanks;
    public int givens;
}

[Serializable]
public class LevelDatabase
{
    public List<LevelEntry> levels = new List<LevelEntry>();
}

// --- Yeni (yatay) şema için geçici veri tipleri ---
[Serializable]
public class LevelEntryRows
{
    public int level;
    public int difficulty;
    public string[] puzzle_rows;   // 9 satır "0 3 0 ..." şeklinde
    public string[] solution_rows; // 9 satır
    public int blanks;
    public int givens;
}

[Serializable]
public class LevelDatabaseRows
{
    public List<LevelEntryRows> levels = new List<LevelEntryRows>();
}

public static class LevelRepository
{
    private const int GRID = 9;
    private const int LEN  = GRID * GRID;

    /// <summary>
    /// Resources içinden levels JSON’u yükler.
    /// Eski şema (puzzle/solution int[81]) *veya* yeni şema (puzzle_rows/solution_rows) desteklenir.
    /// Arama sırası: "levels_6bands_snapped", "levels_6bands_horizontal", "levels", ilk bulunan kullanılır.
    /// </summary>
    public static LevelDatabase LoadFromResources()
    {
        // 1) Dosya adaylarını sırayla dene
        string[] candidates = {
            "levels_6bands_snapped",   // yeni "snap" edilmiş yatay şema
            "levels_6bands_horizontal",// yeni yatay şema
            "levels"                   // eski şema (düz dizi)
        };

        TextAsset ta = null;
        foreach (var name in candidates)
        {
            ta = Resources.Load<TextAsset>(name);
            if (ta != null) { Debug.Log($"[LevelRepository] Loaded Resources/{name}.json"); break; }
        }

        if (ta == null)
        {
            Debug.LogError("Resources altında levels JSON bulunamadı. 'Assets/Resources/levels*.json' ekleyin.");
            return new LevelDatabase();
        }

        // 2) Önce eski şemayı dene
        try
        {
            var db = JsonUtility.FromJson<LevelDatabase>(ta.text);
            if (db != null && db.levels != null && db.levels.Count > 0 && db.levels[0].puzzle != null)
            {
                Debug.Log($"[LevelRepository] Eski şema (int[81]) okundu: {db.levels.Count} level.");
                return db;
            }
        }
        catch { /* yoksay */ }

        // 3) Yeni şema: rows → int[81] dönüştür
        try
        {
            var dbRows = JsonUtility.FromJson<LevelDatabaseRows>(ta.text);
            if (dbRows != null && dbRows.levels != null && dbRows.levels.Count > 0 && dbRows.levels[0].puzzle_rows != null)
            {
                var db = new LevelDatabase();
                foreach (var r in dbRows.levels)
                {
                    var entry = new LevelEntry
                    {
                        level = r.level,
                        difficulty = r.difficulty,
                        puzzle = RowsToIntArray(r.puzzle_rows),
                        solution = RowsToIntArray(r.solution_rows),
                        blanks = r.blanks,
                        givens = r.givens
                    };
                    db.levels.Add(entry);
                }
                Debug.Log($"[LevelRepository] Yeni şema (rows) okundu ve dönüştürüldü: {db.levels.Count} level.");
                return db;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Yeni şema parse hatası: {e.Message}");
        }

        Debug.LogError("levels JSON şeması bekleneni karşılamıyor (ne eski ne yeni).");
        return new LevelDatabase();
    }

    /// <summary>9 satır string'i (\"0 3 0 ...\") 81 elemanlı int diziye çevirir.</summary>
    private static int[] RowsToIntArray(string[] rows)
    {
        var arr = new int[LEN];
        if (rows == null || rows.Length < GRID) return arr;

        int k = 0;
        for (int r = 0; r < GRID; r++)
        {
            // satırı whitespace'e göre böl
            var parts = rows[r].Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < GRID) parts = PadToNine(parts); // eksikse doldur
            for (int c = 0; c < GRID && k < LEN; c++, k++)
            {
                int v;
                if (!int.TryParse(parts[c], out v)) v = 0;
                arr[k] = v;
            }
        }
        return arr;
    }

    private static string[] PadToNine(string[] parts)
    {
        var list = new List<string>(parts);
        while (list.Count < GRID) list.Add("0");
        return list.ToArray();
    }

    /// 81 elemanlı düz diziyi 9×9 grid'e çevirir.
    public static int[,] Unflatten(int[] arr)
    {
        var g = new int[GRID, GRID];
        if (arr == null) return g;
        int n = Mathf.Min(arr.Length, LEN);
        for (int k = 0; k < n; k++)
            g[k / GRID, k % GRID] = arr[k];
        return g;
    }

    /// 9×9 grid'i 81 elemanlı düz diziye çevirir. (Editor/Export için)
    public static int[] Flatten(int[,] grid)
    {
        var arr = new int[LEN];
        int k = 0;
        for (int r = 0; r < GRID; r++)
            for (int c = 0; c < GRID; c++)
                arr[k++] = grid[r, c];
        return arr;
    }

    
}
