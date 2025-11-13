using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

[Serializable] class LangKV { public string key; public string value; }
[Serializable]
class LanguagePayload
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
        LoadLanguage(PlayerPrefs.GetString(PREF_KEY, DEFAULT_LANG), silent: true);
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
        LoadLanguage(code, silent: false);
    }

    public string CurrentCode => PlayerPrefs.GetString(PREF_KEY, DEFAULT_LANG);

    private void LoadLanguage(string code, bool silent)
    {
        map.Clear();
        difficultyNames = Array.Empty<string>();

        // --- 1) JSON'u bul ---
        Debug.Log($"[Localization] Trying to load Languages/{code}.json");
        TextAsset ta = Resources.Load<TextAsset>($"Languages/{code}");
        if (!ta)
        {
            Debug.LogWarning($"[Localization] Languages/{code}.json bulunamadı, yedek dil yüklenecek.");
            ta = Resources.Load<TextAsset>($"Languages/{DEFAULT_LANG}");
            if (!ta)
            {
                Debug.LogError("[Localization] Hiç dil dosyası bulunamadı!");
                return;
            }
        }

        // --- 2) difficulty_names'i JsonUtility ile çek ---
        try
        {
            var data = JsonUtility.FromJson<LanguagePayload>(ta.text);
            if (data != null && data.difficulty_names != null)
                difficultyNames = data.difficulty_names;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Localization] difficulty_names parse hatası: {e.Message}");
        }

        // --- 3) Diğer tüm "key": "value" çiftlerini regex ile bul ve map'e doldur ---
        // Not: Sadece "key": "value" şeklindeki satırları alıyoruz; array içindeki
        // değerler (difficulty_names içindekiler) burada yakalanmıyor.
        var matches = Regex.Matches(ta.text, "\"([^\"]+)\"\\s*:\\s*\"([^\"]*)\"");
        foreach (Match m in matches)
        {
            string k = m.Groups[1].Value;
            string v = m.Groups[2].Value;

            if (k == "difficulty_names")
                continue; // bunu zaten yukarıda aldık

            map[k] = v;
        }

        Debug.Log($"[Localization] Loaded language '{code}'. Keys: {map.Count}, difficulties: {difficultyNames.Length}");

        if (!silent)
            OnLanguageChanged?.Invoke();
    }

    public string GetText(string key, string fallback = "")
        => (key != null && map.TryGetValue(key, out var v) && !string.IsNullOrEmpty(v)) ? v : fallback;

    public string GetDifficultyName(int worldIndex)
    {
        if (difficultyNames != null && worldIndex >= 0 && worldIndex < difficultyNames.Length)
            return difficultyNames[worldIndex];
        // Fallback
        string[] def = { "VERY EASY", "EASY", "MIDDLE", "DIFFICULT", "VERY DIFFICULT", "EXPERT" };
        return (worldIndex >= 0 && worldIndex < def.Length) ? def[worldIndex] : "";
    }
}
