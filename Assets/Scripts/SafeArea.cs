using UnityEngine;

public class SafeArea : MonoBehaviour
{
    RectTransform rt;
    Rect last;
    Vector2Int lastSize;

    public static RectTransform Wrap(Transform canvasRoot, params Transform[] pieces)
    {
        var go = new GameObject("SafeArea", typeof(RectTransform));
        var area = (RectTransform)go.transform;
        area.SetParent(canvasRoot, false);
        area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
        area.offsetMin = area.offsetMax = Vector2.zero;
        int at = int.MaxValue;
        foreach (var p in pieces) if (p != null && p.parent == canvasRoot) at = Mathf.Min(at, p.GetSiblingIndex());
        if (at != int.MaxValue) area.SetSiblingIndex(at);
        foreach (var p in pieces) if (p != null) p.SetParent(area, false);
        go.AddComponent<SafeArea>().Apply();
        return area;
    }

    void Update()
    {
        if (Screen.safeArea != last || Screen.width != lastSize.x || Screen.height != lastSize.y) Apply();
    }

    void Apply()
    {
        if (rt == null) rt = (RectTransform)transform;
        last = Screen.safeArea;
        lastSize = new Vector2Int(Screen.width, Screen.height);
        float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);
        rt.anchorMin = new Vector2(last.xMin / w, last.yMin / h);
        rt.anchorMax = new Vector2(last.xMax / w, last.yMax / h);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
