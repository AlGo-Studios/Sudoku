using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable] class LangKV { public string key; public string value; }
[Serializable] class LanguagePayload
{
    public LangKV[] entries;            // opsiyonel, serbest key–value alanı (ileride kullanırsın)
    public string[] difficulty_names;   // A..F için 6’lı dizi
}

public class LocalizationManager : MonoBehaviour
{
    public static LocalizationManager Instance { get; private set; }
    public static event Action OnLanguageChanged;

    private Dictionary<string, string> map = new(StringComparer.OrdinalIgnoreCase);
    private string[] difficultyNames = Array.Empty<string>();

    const string PREF_KEY = "settings_language";
    const string DEFAULT_LANG = "en"; // istersen "tr" yap

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadLanguage(PlayerPrefs.GetString(PREF_KEY, DEFAULT_LANG), silent:true);
    }

    public static void EnsureExists()
    {
        if (Instance) return;
        var go = new GameObject("LocalizationManager");
        go.AddComponent<LocalizationManager>();
    }

    public void SetLanguage(string code)
    {
        PlayerPrefs.SetString(PREF_KEY, code);
        PlayerPrefs.Save();
        LoadLanguage(code, silent:false);
    }

    public string CurrentCode => PlayerPrefs.GetString(PREF_KEY, DEFAULT_LANG);

    void LoadLanguage(string code, bool silent)
    {
        map.Clear();
        difficultyNames = Array.Empty<string>();

        TextAsset ta = Resources.Load<TextAsset>($"Languages/{code}");
        if (!ta)
        {
            Debug.LogWarning($"[Localization] Languages/{code}.json bulunamadı. {DEFAULT_LANG} yüklenecek.");
            ta = Resources.Load<TextAsset>($"Languages/{DEFAULT_LANG}");
            if (!ta) { Debug.LogError("[Localization] Hiç dil dosyası yok."); return; }
        }

        var data = JsonUtility.FromJson<LanguagePayload>(ta.text);
        if (data != null)
        {
            if (data.entries != null)
                foreach (var kv in data.entries)
                    if (kv != null && !string.IsNullOrEmpty(kv.key))
                        map[kv.key] = kv.value ?? "";
            difficultyNames = data.difficulty_names ?? Array.Empty<string>();
        }

        if (!silent) OnLanguageChanged?.Invoke();
    }

    public string GetText(string key, string fallback = "")
        => (key != null && map.TryGetValue(key, out var v) && !string.IsNullOrEmpty(v)) ? v : fallback;

    public string GetDifficultyName(int worldIndex)
    {
        if (difficultyNames != null && worldIndex >= 0 && worldIndex < difficultyNames.Length)
            return difficultyNames[worldIndex];
        // Fallback
        string[] def = { "VERY EASY","EASY","MIDDLE","DIFFICULT","VERY DIFFICULT","EXPERT" };
        return (worldIndex >= 0 && worldIndex < def.Length) ? def[worldIndex] : "";
    }
}
