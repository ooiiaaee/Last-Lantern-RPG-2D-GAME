using UnityEngine;

[DisallowMultipleComponent]
public class YSort : MonoBehaviour
{
    public int baseOrder = 5000;
    public int precision = 20;
    public float yOffset = 0f;

    SpriteRenderer main;
    SpriteRenderer[] all;
    int childCount = -1;

    void Awake() => Refresh();

    void Refresh()
    {
        main = GetComponent<SpriteRenderer>();
        all = GetComponentsInChildren<SpriteRenderer>(true);
        childCount = transform.childCount;
    }

    void LateUpdate()
    {
        if (transform.childCount != childCount) Refresh();
        int order = baseOrder - Mathf.RoundToInt((transform.position.y + yOffset) * precision);
        foreach (var r in all)
        {
            if (r == null) continue;
            r.sortingOrder = r == main ? order : order + 1;
        }
    }
}
