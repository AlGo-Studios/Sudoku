using UnityEngine;
using UnityEngine.UI;

public class LevelPageEdgeArrows : MonoBehaviour
{
    [SerializeField] private WorldController world;
    [SerializeField] private Button topEdgeArrow;       // ÜST = PREV
    [SerializeField] private Button bottomEdgeArrow;    // ALT = NEXT

    void Awake()
    {
        if (topEdgeArrow)    topEdgeArrow.onClick.AddListener(() => world.NextWorld());
        if (bottomEdgeArrow) bottomEdgeArrow.onClick.AddListener(() => world.PrevWorld());
    }

    void OnEnable() => Refresh();

    public void Refresh()
    {
        if (!world) return;
        int i = world.worldIndex;
        int last = world.WorldCount - 1;

        // A’da üst ok yok; F’de alt ok yok
        if (topEdgeArrow)    topEdgeArrow.gameObject.SetActive(i < last);
        if (bottomEdgeArrow) bottomEdgeArrow.gameObject.SetActive(i > 0);
    }
}
