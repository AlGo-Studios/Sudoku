using System;
using UnityEngine;

[Serializable]
public class LevelRecord {
    public int level;
    public int difficulty;
    public int blanks;
    public int givens;
    public string[] puzzle_rows;   // Oyun sahnesinde kullanırsın
    public string[] solution_rows; // Oyun sahnesinde kullanırsın
}

[Serializable]
public class LevelCollection {
    public LevelRecord[] levels;   // JSON kök alanı: "levels": [...]
}

public static class LevelsDB
{
    private static LevelCollection _data;

    public static bool IsLoaded => _data != null;
    public static int Count {
        get { EnsureLoaded(); return _data.levels?.Length ?? 0; }
    }

    public static LevelRecord GetByIndex(int oneBasedLevelIndex) {
        EnsureLoaded();
        // oneBasedLevelIndex: 1..N (biz LevelNode’larda 1 tabanlı gidiyoruz)
        int i = oneBasedLevelIndex - 1;
        if (_data.levels == null || i < 0 || i >= _data.levels.Length) {
            Debug.LogError($"LevelsDB: Level {oneBasedLevelIndex} bulunamadı.");
            return null;
        }
        return _data.levels[i];
    }

    private static void EnsureLoaded() {
        if (_data != null) return;
        TextAsset ta = Resources.Load<TextAsset>("levels");
        if (ta == null) {
            Debug.LogError("Resources/levels.json bulunamadı! Yol: Assets/Resources/levels.json olmalı.");
            _data = new LevelCollection { levels = Array.Empty<LevelRecord>() };
            return;
        }
        _data = JsonUtility.FromJson<LevelCollection>(ta.text);
        if (_data == null || _data.levels == null)
            _data = new LevelCollection { levels = Array.Empty<LevelRecord>() };
        // İstersen burada: Debug.Log($"Levels loaded: {Count}");
    }
}
