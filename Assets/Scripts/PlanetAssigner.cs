// PlanetAssigner.cs
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class PlanetAssigner : MonoBehaviour
{
    [Header("Identity")]
    public string worldId = "A";         // A/B/C/...

    [Header("Setup")]
    public Transform anchorsParent;      // Content/PlanetAnchors
    public Sprite[] planetSprites;       // Bu dünyada kullanılacak gezegenler
    public int planetsToPlace = 12;
    public Vector2 scaleRange = new Vector2(0.8f, 1.4f);
    public bool raycastTarget = false;

    [Header("Advanced")]
    public bool clearExistingOnBuild = true;

    [Serializable] class SaveData { public int[] spriteIndexByAnchor; }
    string PrefsKey => $"PLANETS_{worldId}_v1";

    void Awake()
    {
        if (!anchorsParent || planetSprites == null || planetSprites.Length == 0) return;

        var anchors = anchorsParent.GetComponentsInChildren<RectTransform>(true)
                                   .Where(t => t != anchorsParent).ToArray();
        if (anchors.Length == 0) return;

        var data = LoadOrCreate(anchors.Length);

        if (clearExistingOnBuild)
        {
            foreach (var a in anchors)
                for (int i = a.childCount - 1; i >= 0; i--)
                    if (a.GetChild(i).name.StartsWith("Planet_", StringComparison.OrdinalIgnoreCase))
                        Destroy(a.GetChild(i).gameObject);
        }

        BuildPlanets(anchors, data);
        Save(data);
    }

    SaveData LoadOrCreate(int anchorCount)
    {
        var json = PlayerPrefs.GetString(PrefsKey, "");
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                var loaded = JsonUtility.FromJson<SaveData>(json);
                if (loaded?.spriteIndexByAnchor?.Length == anchorCount) return loaded;
            }
            catch { }
        }
        var data = new SaveData { spriteIndexByAnchor = Enumerable.Repeat(-1, anchorCount).ToArray() };
        int count = Mathf.Clamp(planetsToPlace, 0, anchorCount);
        var rng = new System.Random(worldId.GetHashCode()); // deterministik
        var idx = Enumerable.Range(0, anchorCount).ToList();
        for (int i = idx.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (idx[i], idx[j]) = (idx[j], idx[i]); }
        for (int k = 0; k < count; k++) data.spriteIndexByAnchor[idx[k]] = rng.Next(0, planetSprites.Length);
        return data;
    }

    void BuildPlanets(RectTransform[] anchors, SaveData data)
    {
        int seed = Animator.StringToHash(worldId) ^ unchecked((int)0x9E3779B9);
        var rng = new System.Random(seed);
        for (int i = 0; i < anchors.Length; i++)
        {
            int spriteIdx = data.spriteIndexByAnchor[i];
            if (spriteIdx < 0) continue;
            var go = new GameObject($"Planet_{i:D2}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(anchors[i], false);
            var img = go.GetComponent<Image>();
            img.sprite = planetSprites[spriteIdx];
            img.raycastTarget = raycastTarget;
            img.SetNativeSize();
            float s = Mathf.Lerp(scaleRange.x, scaleRange.y, (float)rng.NextDouble());
            (go.transform as RectTransform).localScale = Vector3.one * s;
        }
    }

    public void Rebuild()
    {
        if (!anchorsParent || planetSprites == null || planetSprites.Length == 0) return;

        // 1) Doğrudan anchor'ları sabit sırada al
        var anchors = anchorsParent.Cast<Transform>()
                                   .Where(t => t.parent == anchorsParent)
                                   .OrderBy(t => t.name)
                                   .Select(t => t as RectTransform)
                                   .ToArray();
        if (anchors.Length == 0) return;

        // 2) Her anchor'ın altındaki eski gezegenleri temizle
        foreach (var a in anchors)
        {
            for (int i = a.childCount - 1; i >= 0; i--)
            {
                var ch = a.GetChild(i);
                if (ch.name.StartsWith("Planet_", StringComparison.OrdinalIgnoreCase))
                    Destroy(ch.gameObject);
            }
        }

        // 3) Deterministik RNG (dünya başına sabit)
        int seed = Animator.StringToHash(worldId) ^ unchecked((int)0x9E3779B9);
        var rng = new System.Random(seed);

        int need = anchors.Length;            // örn. 12
        int avail = planetSprites.Length;      // atlas’tan gelen sprite sayısı

        // 4) Tekrarsız sıra üret: 0..avail-1'i Fisher-Yates ile karıştır
        var order = Enumerable.Range(0, avail).ToList();
        for (int i = avail - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }

        // 5) Yerleştir: avail >= need → hepsi farklı; aksi durumda kaçınılmaz tekrar
        for (int i = 0; i < need; i++)
        {
            int spriteIdx = (avail >= need) ? order[i] : order[i % avail];

            var go = new GameObject($"Planet_{i:D2}",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(anchors[i], false);

            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = planetSprites[spriteIdx];
            img.raycastTarget = raycastTarget;
            img.SetNativeSize();

            // deterministik scale
            float t = (float)rng.NextDouble();
            float s = Mathf.Lerp(scaleRange.x, scaleRange.y, t);
            (go.transform as RectTransform).localScale = Vector3.one * s;
        }

        // İsteğe bağlı: avail < need ise uyarı bırak
        if (avail < need)
            Debug.LogWarning($"[PlanetAssigner:{worldId}] planetSprites {avail}, anchor {need}. " +
                             $"Tümü benzersiz olamaz, bazıları tekrar eder.");
    }


    void Save(SaveData data)
    {
        PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    [ContextMenu("Reset & Rebuild Planets")]
    void ResetAndRebuild()
    {
        PlayerPrefs.DeleteKey(PrefsKey);
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
        Debug.Log($"[PlanetAssigner:{worldId}] Resetlendi. Play’de yeniden üretilecek.");
    }
}
