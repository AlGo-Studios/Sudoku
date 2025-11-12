using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class LevelPageNavigator : MonoBehaviour
{
    [Header("Bağlantılar")]
    public ScrollRect scrollRect;        // Scroll View'un ScrollRect'i
    public ThemeDatabase themeDatabase;  // Theme Database asset'i
    public float scrollSpeed = 3f;       // Kayma hızı (Lerp katsayısı)

    private int currentIndex = 0;

    // "A","B","C" gibi id ile git
    public void GoTo(string themeId)
    {
        if (themeDatabase == null || themeDatabase.themes == null || themeDatabase.themes.Length == 0)
        {
            Debug.LogWarning("ThemeDatabase boş.");
            return;
        }

        int index = themeDatabase.GetIndex(themeId);
        if (index < 0)
        {
            Debug.LogWarning("Theme bulunamadı: " + themeId);
            return;
        }

        currentIndex = index;

        //Vector2 target = themeDatabase.themes[index].scrollOffset; // ✨ burada themes dizisini kullanıyoruz
        //StopAllCoroutines();
        //StartCoroutine(SmoothScroll(target));
    }

    // İleri/geri kısayolları (gerekirse)
    public void GoNext()
    {
        if (themeDatabase == null) return;
        if (currentIndex < themeDatabase.themes.Length - 1)
        {
            var next = themeDatabase.themes[currentIndex + 1];
            if (next != null) GoTo(next.id);
        }
    }

    public void GoPrev()
    {
        if (themeDatabase == null) return;
        if (currentIndex > 0)
        {
            var prev = themeDatabase.themes[currentIndex - 1];
            if (prev != null) GoTo(prev.id);
        }
    }

    private IEnumerator SmoothScroll(Vector2 target)
    {
        if (scrollRect == null || scrollRect.content == null) yield break;

        RectTransform content = scrollRect.content;
        while (Vector2.Distance(content.anchoredPosition, target) > 0.1f)
        {
            content.anchoredPosition = Vector2.Lerp(
                content.anchoredPosition,
                target,
                Time.deltaTime * scrollSpeed
            );
            yield return null;
        }
        content.anchoredPosition = target;
    }
}
