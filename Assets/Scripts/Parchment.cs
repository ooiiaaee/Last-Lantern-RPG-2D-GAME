using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

public static class Parchment
{
    public static readonly Color Ink = new Color(0.23f, 0.157f, 0.1f, 1f);
    static readonly Color InkSoft = new Color(0.43f, 0.32f, 0.22f, 1f);
    static readonly Color InkRed = new Color(0.56f, 0.2f, 0.09f, 1f);
    static readonly Color InkGreen = new Color(0.17f, 0.4f, 0.12f, 1f);
    static readonly Color InkBlue = new Color(0.14f, 0.27f, 0.47f, 1f);
    static readonly Color InkCrimson = new Color(0.6f, 0.12f, 0.08f, 1f);

    static float Lum(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;

    public static Color MapText(Color c)
    {
        if (Lum(c) < 0.5f) return c;
        Color o;
        if (c.r > c.g + 0.25f && c.b < 0.6f) o = InkCrimson;
        else if (c.r >= c.g && c.g > c.b + 0.12f) o = InkRed;
        else if (c.g > c.r + 0.08f && c.g >= c.b) o = InkGreen;
        else if (c.b > c.r + 0.12f && c.b > c.g + 0.04f && c.b - Mathf.Min(c.r, c.g) > 0.2f) o = InkBlue;
        else o = Lum(c) > 0.8f ? Ink : InkSoft;
        o.a = c.a;
        return o;
    }

    static readonly Regex ColorTag = new Regex("<color=(#[0-9A-Fa-f]{6,8})>");

    public static string MapTags(string s)
    {
        if (string.IsNullOrEmpty(s) || s.IndexOf("<color", System.StringComparison.Ordinal) < 0) return s;
        return ColorTag.Replace(s, m =>
        {
            int at = m.Index + m.Length;
            if (string.CompareOrdinal(s, at, "<key>", 0, 5) == 0) return m.Value;
            if (!ColorUtility.TryParseHtmlString(m.Groups[1].Value, out var c)) return m.Value;
            return "<color=#" + ColorUtility.ToHtmlStringRGB(MapText(c)) + ">";
        });
    }

    public static Sprite MapSprite(Sprite s)
    {
        if (s == null) return null;
        if (s == PixelIcons.DialogPanel) return PixelIcons.ParchmentPanel;
        if (s == PixelIcons.Slot) return PixelIcons.ParchmentSlot;
        if (s == PixelIcons.SlotSelected) return PixelIcons.ParchmentSlotSelected;
        return null;
    }

    public static bool IsPaper(Sprite s) => s != null && (s == PixelIcons.ParchmentPanel || s == PixelIcons.ParchmentSlot || s == PixelIcons.ParchmentSlotSelected);

    public static Color MapPaperTint(Color c)
    {
        if (c.r > 0.97f && c.g > 0.97f && c.b > 0.97f) return c;
        float l = Lum(c);
        return new Color(Mathf.Min(1f, l * 1.05f), l, l * 0.88f, c.a);
    }

    public static bool MapBlock(Color c, out Color o)
    {
        o = c;
        float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
        bool lilac = c.b > c.r + 0.04f && c.b > c.g + 0.04f && max - min < 0.25f && c.a > 0.05f;
        if (!lilac) return false;
        o = Lum(c) < 0.5f ? new Color(0.76f, 0.64f, 0.45f, c.a) : new Color(0.47f, 0.31f, 0.17f, Mathf.Max(c.a, 0.5f));
        return true;
    }
}

public class ParchmentScope : MonoBehaviour
{
    readonly List<Image> images = new List<Image>();
    readonly Dictionary<Image, Color> lastSet = new Dictionary<Image, Color>();
    float refreshAt;

    void LateUpdate()
    {
        if (Time.unscaledTime >= refreshAt)
        {
            refreshAt = Time.unscaledTime + 0.3f;
            GetComponentsInChildren(true, images);
        }
        foreach (var img in images)
        {
            if (img == null) continue;
            var swap = Parchment.MapSprite(img.sprite);
            if (swap != null) img.sprite = swap;
            var c = img.color;
            if (lastSet.TryGetValue(img, out var mine) && mine == c) continue;
            Color o = c;
            if (Parchment.IsPaper(img.sprite)) o = Parchment.MapPaperTint(c);
            else if (img.sprite == null || img.sprite.name == "UISprite" || img.sprite.name == "Background") Parchment.MapBlock(c, out o);
            img.color = o;
            lastSet[img] = o;
        }
    }

    public static void On(GameObject root)
    {
        if (root != null && root.GetComponent<ParchmentScope>() == null) root.AddComponent<ParchmentScope>();
    }
}
