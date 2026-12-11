using UnityEngine;

public class SwordShine : MonoBehaviour
{
    SpriteRenderer glow, item;
    readonly SpriteRenderer[] sparks = new SpriteRenderer[4];
    Vector3 home;
    float born;

    void OnEnable()
    {
        item = GetComponent<SpriteRenderer>();
        home = transform.position;
        born = Time.time;
        if (glow == null)
        {
            var g = new GameObject("Glow");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            g.transform.localScale = new Vector3(1.6f, 1.2f, 1f);
            glow = g.AddComponent<SpriteRenderer>();
            glow.sprite = PixelIcons.ExitGlow;
            glow.sortingOrder = 3;
            for (int i = 0; i < sparks.Length; i++)
            {
                var s = new GameObject("Sparkle");
                s.transform.SetParent(transform, false);
                sparks[i] = s.AddComponent<SpriteRenderer>();
                sparks[i].sprite = PixelIcons.Sparkle;
                sparks[i].sortingOrder = 9100;
            }
        }
        AudioFx.Play("pickup", 1.3f, 0.8f);
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.Flash(new Color(1f, 0.95f, 0.7f, 0.35f), 0.6f);
    }

    void Update()
    {
        float t = Time.time;
        transform.position = home + new Vector3(0f, Mathf.Sin(t * 3f) * 0.06f, 0f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4f);
        glow.color = new Color(1f, 0.85f, 0.4f, 0.35f + 0.4f * pulse);
        float flare = Mathf.Clamp01(1f - (t - born) / 0.8f);
        if (item != null) item.color = Color.Lerp(Color.white, new Color(1f, 1f, 0.75f), 0.35f * pulse + flare);
        for (int i = 0; i < sparks.Length; i++)
        {
            float phase = Mathf.Repeat(t * 1.3f + i * 0.25f, 1f);
            float a = Mathf.Sin(phase * Mathf.PI);
            float ang = i * 1.7f + Mathf.Floor(t * 1.3f + i * 0.25f) * 2.3f;
            sparks[i].transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.45f, 0.35f + Mathf.Sin(ang) * 0.35f, 0f);
            sparks[i].transform.localScale = Vector3.one * (0.5f + a * 0.6f);
            sparks[i].color = new Color(1f, 0.97f, 0.8f, a);
        }
    }
}
