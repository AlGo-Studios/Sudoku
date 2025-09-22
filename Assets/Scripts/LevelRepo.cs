using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LevelEntry
{
    public int level;          // 1..N
    public int difficulty;     // 0..(kademeler) - etiket
    public int[] puzzle;       // 81 eleman (satır-major)
    public int[] solution;     // 81 eleman (satır-major)
}

[Serializable]
public class LevelDatabase
{
    public List<LevelEntry> levels = new List<LevelEntry>();
}

public static class LevelRepository
{
    private const int GRID = 9;
    private const int LEN  = GRID * GRID;

    
    /// Build'e gömülü JSON'u okur (Assets/Resources/levels.json).
    /// Runtime'da ÜRETİM YAPMAZ.
    
    public static LevelDatabase LoadFromResources()
    {
        TextAsset ta = Resources.Load<TextAsset>("levels"); // "levels.json" -> "levels"
        if (ta == null)
        {
            Debug.LogError("Resources/levels.json bulunamadı. Dosyayı 'Assets/Resources/levels.json' olarak ekleyin (adı: levels.json).");
            return new LevelDatabase();
        }

        try
        {
            var db = JsonUtility.FromJson<LevelDatabase>(ta.text);
            if (db == null || db.levels == null || db.levels.Count == 0)
                Debug.LogError("levels.json şeması boş veya hatalı (\"levels\": [...])");
            else
                Debug.Log($"[LevelRepository] Yüklendi: {db.levels.Count} level (Resources).");
            return db ?? new LevelDatabase();
        }
        catch (Exception e)
        {
            Debug.LogError($"levels.json parse hatası: {e.Message}");
            return new LevelDatabase();
        }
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

    /// 9×9 grid'i 81 elemanlı düz diziye çevirir. (Editor üretimi için)
    public static int[] Flatten(int[,] grid)
    {
        var arr = new int[LEN];
        int k = 0;
        for (int r = 0; r < GRID; r++)
            for (int c = 0; c < GRID; c++)
                arr[k++] = grid[r, c];
        return arr;
    }

    
    /// Level → zorluk eşleme (Editor üretimi için). 
    /// Şu anki Generator enum'un 3 kademeli olduğu projelerde güvenli seçim:
    /// 1–100 EASY, 101–200 MEDIUM, 201–300 DIFFICULT
    
    public static Generator.DifficultyLevel MapDifficulty(int level)
    {
        if (level <= 100) return Generator.DifficultyLevel.EASY;
        if (level <= 200) return Generator.DifficultyLevel.MEDIUM;
        return Generator.DifficultyLevel.DIFFICULT;

        // Eğer Generator enum’unu 6 kademeye genişletirsen:
        // int idx = Mathf.Clamp((level - 1) / 50, 0, 5); // 0..5
        // return (Generator.DifficultyLevel)idx;
    }
}
