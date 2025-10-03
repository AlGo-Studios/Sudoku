// SaveManager.cs
using UnityEngine;

public static class SaveManager {
    const string KEY_UNLOCKED = "UnlockedLevel";
    const string KEY_STARS    = "Stars_"; // Stars_1, Stars_2...

    public static int GetUnlockedLevel() => PlayerPrefs.GetInt(KEY_UNLOCKED, 1);
    public static void SetUnlockedLevel(int level) {
        PlayerPrefs.SetInt(KEY_UNLOCKED, Mathf.Max(level, 1));
        PlayerPrefs.Save();
    }

    public static byte GetStars(int levelIndex) => (byte)PlayerPrefs.GetInt(KEY_STARS + levelIndex, 0);
    public static void SetStars(int levelIndex, byte stars) {
        PlayerPrefs.SetInt(KEY_STARS + levelIndex, Mathf.Clamp(stars, 0, 3));
        PlayerPrefs.Save();
    }
}
