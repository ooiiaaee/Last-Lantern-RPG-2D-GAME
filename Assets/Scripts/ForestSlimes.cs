using UnityEngine;
using UnityEngine.SceneManagement;

public static class ForestSlimes
{
    static readonly Vector2[] Spots = { new Vector2(-3.5f, 39.5f), new Vector2(3.5f, 43f), new Vector2(2.5f, 38f), new Vector2(-2f, 44.5f) };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Spawn();
        Spawn();
    }

    static void Spawn()
    {
        if (SceneManager.GetActiveScene().name != "ForestPath" || !GameState.Exists || !GameState.Instance.HasFlag("prologue_done")) return;
        if (GameObject.Find("ForestSlimes") != null) return;
        var prefab = Resources.Load<GameObject>("Enemies/Slime");
        if (prefab == null) return;
        var parent = new GameObject("ForestSlimes");
        foreach (var spot in Spots)
        {
            var at = FreeNear(spot);
            if (at == null) continue;
            var e = Object.Instantiate(prefab, at.Value, Quaternion.identity, parent.transform);
            e.name = "Slime";
        }
    }

    static Vector2? FreeNear(Vector2 p)
    {
        for (float r = 0f; r <= 2.5f; r += 0.5f)
            for (int a = 0; a < (r == 0f ? 1 : 8); a++)
            {
                var q = p + (r == 0f ? Vector2.zero : new Vector2(Mathf.Cos(a * Mathf.PI / 4f), Mathf.Sin(a * Mathf.PI / 4f)) * r);
                bool blocked = false;
                foreach (var c in Physics2D.OverlapCircleAll(q, 0.4f)) if (!c.isTrigger) { blocked = true; break; }
                if (!blocked) return q;
            }
        return null;
    }
}
