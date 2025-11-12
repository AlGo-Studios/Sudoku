using UnityEngine;

[CreateAssetMenu(menuName = "Level Select/Theme Database")]
public class ThemeDatabase : ScriptableObject
{
    public ThemeSet[] themes;
    public ThemeSet Get(int i) => themes[Mathf.Clamp(i, 0, themes.Length - 1)];

    // ✨ YENİ: id → index
    public int GetIndex(string id)
    {
        for (int i = 0; i < themes.Length; i++)
            if (themes[i] != null && themes[i].id == id)
                return i;
        return -1;
    }

    // ✨ İstersen kolaylık olsun:
    public int Count => themes != null ? themes.Length : 0;
}
