using UnityEngine;

[CreateAssetMenu(menuName = "Level Select/Theme Database")]
public class ThemeDatabase : ScriptableObject
{
    public ThemeSet[] themes;
    public ThemeSet Get(int i) => themes[Mathf.Clamp(i, 0, themes.Length - 1)];
}
