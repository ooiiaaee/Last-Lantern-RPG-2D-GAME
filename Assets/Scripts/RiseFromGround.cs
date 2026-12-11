using System.Collections;
using UnityEngine;

public class RiseFromGround : MonoBehaviour
{
    public float time = 0.6f;

    IEnumerator Start()
    {
        var ai = GetComponent<EnemyAI>();
        var sr = GetComponent<SpriteRenderer>();
        var cols = GetComponents<Collider2D>();
        if (ai != null) ai.enabled = false;
        foreach (var c in cols) c.enabled = false;
        Vector3 scale = transform.localScale;
        Color baseColor = sr != null ? sr.color : Color.white;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float k = t / time;
            transform.localScale = new Vector3(scale.x * Mathf.Lerp(0.6f, 1f, k), scale.y * k, scale.z);
            if (sr != null) sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * k);
            yield return null;
        }
        transform.localScale = scale;
        if (sr != null) sr.color = baseColor;
        foreach (var c in cols) if (c != null) c.enabled = true;
        if (ai != null) ai.enabled = true;
        Destroy(this);
    }
}
