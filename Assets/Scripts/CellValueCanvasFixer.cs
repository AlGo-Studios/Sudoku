using UnityEngine;
using UnityEngine.UI;     // Canvas, GraphicRaycaster
#if UNITY_EDITOR
using UnityEditor;
#endif

// Cell içindeki küçük Canvas'a koyulur (ValueCanvas gibi)
[ExecuteAlways]
[DisallowMultipleComponent]
public class CellValueCanvasFixer : MonoBehaviour
{
    [Header("Sorting")]
    [SerializeField] private string sortingLayerName = "Cell Value"; // senin layer adın (BoardTop da olur)
    [SerializeField] private int orderInLayer = 10;

    [Header("Options")]
    [SerializeField] private bool disableRaycaster = true;   // bu UI ile etkileşim yoksa kapat
    [SerializeField] private bool removeCanvasScaler = true; // küçük world canvas'ta gereksiz

    private Canvas cv;

    private void OnEnable()  { Apply(); }
    private void OnValidate(){ Apply(); }

    private void Apply()
    {
        if (!cv) cv = GetComponent<Canvas>();
        if (!cv) return;

        // World-space + sıralamayı biz yönetiyoruz
        cv.renderMode      = RenderMode.WorldSpace;
        cv.overrideSorting = true;
        cv.sortingLayerID  = SortingLayer.NameToID(sortingLayerName);
        cv.sortingOrder    = orderInLayer;

        // Bu küçük Canvas'ta event'e ihtiyacın yoksa raycaster'ı kapat
        var ray = GetComponent<GraphicRaycaster>();
        if (ray && disableRaycaster) ray.enabled = false;

        // CanvasScaler uyarısını/yan etkisini kaldır
        var scaler = GetComponent<CanvasScaler>();
        if (scaler && removeCanvasScaler)
        {
#if UNITY_EDITOR
            DestroyImmediate(scaler);
#else
            Destroy(scaler);
#endif
        }

        // World-space uyarısını susturmak istersen:
        // cv.worldCamera = Camera.main; // (gerekli değil; sadece etkileşimli UI'da gerekli)
    }
}
