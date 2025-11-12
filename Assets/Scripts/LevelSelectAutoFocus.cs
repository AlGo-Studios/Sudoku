using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(50)] // WorldController(Start) sonrası çalışsın
public class LevelSelectAutoFocus : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private ScrollRect scrollRect;        // LevelSelect’teki ScrollRect
    [SerializeField] private Transform nodesParent;       // Level butonlarının parent’ı (Content/NodesParent)

    [Header("Kaynak (hangi levele odaklansın?)")]
    [SerializeField] private bool usePlayerPrefsLevel = true; // PlayerPrefs("Level") kullanılacak
    [SerializeField] private int overrideLevelIndex = -1;  // İstersen buraya elle 30 vs.

    private RectTransform Content => scrollRect ? scrollRect.content : null;
    private RectTransform Viewport => scrollRect ? scrollRect.viewport : null;

    private void OnEnable()
    {
        StartCoroutine(FocusRoutine());
    }

    private IEnumerator FocusRoutine()
    {
        if (!scrollRect || !nodesParent) yield break;

        // WorldController node’ları oluşturduktan SONRA bekle
        yield return null;
        Canvas.ForceUpdateCanvases();
        yield return new WaitForEndOfFrame();

        int targetLevel = GetTargetLevelIndex();

        var targetView = nodesParent.GetComponentsInChildren<LevelNodeView>(true)
                                    .FirstOrDefault(v => v.levelIndex == targetLevel);
        if (!targetView) yield break;

        // Bir frame daha: layout yerleşsin
        Canvas.ForceUpdateCanvases();
        yield return new WaitForEndOfFrame();

        CenterOn(targetView.GetComponent<RectTransform>());
    }

    private int GetTargetLevelIndex()
    {
        if (!usePlayerPrefsLevel && overrideLevelIndex > 0)
            return overrideLevelIndex;

        // Varsayılan: PlayerPrefs("Level") (yoksa en az 1 döner)
        int lv = PlayerPrefs.GetInt("Level", 1);
        return Mathf.Max(1, lv);
    }

    private void CenterOn(RectTransform target)
    {
        var content = Content;
        var viewport = Viewport;
        if (!content || !viewport || !target) return;

        // Viewport merkezi ve hedef merkezi (world-space)
        Vector3[] v = new Vector3[4];
        Vector3[] t = new Vector3[4];
        viewport.GetWorldCorners(v);
        target.GetWorldCorners(t);

        Vector3 vCenterW = (v[0] + v[2]) * 0.5f;
        Vector3 tCenterW = (t[0] + t[2]) * 0.5f;

        // Content uzayına çevir
        Vector2 vCenter = (Vector2)content.InverseTransformPoint(vCenterW);
        Vector2 tCenter = (Vector2)content.InverseTransformPoint(tCenterW);

        // Hangi eksen aktifse orada taşı
        Vector2 delta = tCenter - vCenter;
        if (!scrollRect.horizontal) delta.x = 0f;
        if (!scrollRect.vertical) delta.y = 0f;

        content.anchoredPosition -= delta;
    }

    // Dışarıdan çağırmak istersen:
    public void FocusToLevel(int levelIndex)
    {
        overrideLevelIndex = levelIndex;
        usePlayerPrefsLevel = false;
        StartCoroutine(FocusRoutine());
    }
}
