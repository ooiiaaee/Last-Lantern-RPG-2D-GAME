using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Records
{
    public class Ach { public string id, name, how; public System.Func<GameState, bool> done; }

    public static readonly Ach[] All =
    {
        new Ach { id = "first_light", name = "First Light", how = "Relight the first shrine lantern.", done = s => s.HasItem("shrine_lantern_1") },
        new Ach { id = "bearer", name = "Lantern-bearer", how = "Lift the curse.", done = s => s.HasFlag("curse_lifted") },
        new Ach { id = "undying", name = "Undying", how = "Lift the curse with 3 deaths or fewer.", done = s => s.HasFlag("curse_lifted") && s.Stat("deaths") <= 3 },
        new Ach { id = "hunter", name = "Hunter", how = "Defeat 100 enemies.", done = s => s.Stat("kills") >= 100 },
        new Ach { id = "elite", name = "Elite Slayer", how = "Defeat 5 elite foes.", done = s => s.Stat("elites") >= 5 },
        new Ach { id = "dancer", name = "Perfect Form", how = "Pull off 10 perfect dodges.", done = s => s.Stat("dodges") >= 10 },
        new Ach { id = "wall", name = "Iron Wall", how = "Parry 10 attacks.", done = s => s.Stat("parries") >= 10 },
        new Ach { id = "angler", name = "Angler", how = "Catch 10 fish.", done = s => s.Stat("fish") >= 10 },
        new Ach { id = "koi", name = "Golden Catch", how = "Catch a Lantern Koi.", done = s => s.Stat("fish_koi") >= 1 },
        new Ach { id = "forged", name = "Fully Forged", how = "Max out your sword and armor at the forge.", done = s => Forge.SwordLevel(s) >= Forge.MaxSword && Forge.ArmorLevel(s) >= Forge.MaxArmor },
        new Ach { id = "charms", name = "Collector", how = "Own all six charms.", done = s => { foreach (var c in Charms.All) if (!s.HasItem(c)) return false; return true; } },
        new Ach { id = "shards", name = "Shard Seeker", how = "Find all four Lantern Shards.", done = s => s.HasFlag(LanternShards.CompleteFlag) },
        new Ach { id = "helper", name = "Helping Hand", how = "Finish all three villagers' requests.", done = s => Done(s, "sq_song") && Done(s, "sq_spiders") && Done(s, "sq_ore") },
        new Ach { id = "secrets", name = "Tomb Raider", how = "Break into both of the Crypt's hidden rooms.", done = s => s.HasFlag("secret_Crypt_0") && s.HasFlag("secret_Crypt_1") },
        new Ach { id = "bounties", name = "Bounty Hunter", how = "Claim 5 bounties from the village board.", done = s => s.Stat("bounties") >= 5 },
        new Ach { id = "rush", name = "Speed Runner", how = "Clear the Boss Rush in under 6 minutes.", done = s => PlayerPrefs.GetFloat("rush_best", 9999f) < 360f },
    };

    static bool Done(GameState s, string quest) { var q = s.GetQuest(quest); return q != null && q.done; }
    public static bool Unlocked(GameState s, Ach a) => s.HasFlag("ach_" + a.id) || (a.id == "rush" && a.done(s));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        EnemyHealth.AnyDied += e =>
        {
            if (!GameState.Exists || e == null) return;
            var s = GameState.Instance;
            s.AddStat("kills");
            if (e.GetComponent<EliteMob>() != null) s.AddStat("elites");
            s.AddStat("kill_" + MobName(e.name));
        };
        var go = new GameObject("Records");
        Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideInHierarchy;
        go.AddComponent<Watcher>();
    }

    public static string MobName(string n)
    {
        int cut = n.IndexOfAny(new[] { ' ', '(' });
        return cut > 0 ? n.Substring(0, cut) : n;
    }

    class Watcher : MonoBehaviour
    {
        float next;
        readonly Queue<Ach> toasts = new Queue<Ach>();
        GameObject toast;
        float toastUntil;

        void Update()
        {
            if (Time.unscaledTime >= next)
            {
                next = Time.unscaledTime + 0.5f;
                if (GameState.Exists && SceneManager.GetActiveScene().name != "MainMenu")
                {
                    var s = GameState.Instance;
                    foreach (var a in All)
                        if (!s.HasFlag("ach_" + a.id) && a.done(s)) { s.SetFlag("ach_" + a.id); toasts.Enqueue(a); }
                }
            }
            if (toast != null && Time.unscaledTime > toastUntil) { Destroy(toast); toast = null; }
            if (toast == null && toasts.Count > 0) Show(toasts.Dequeue());
            if (toast != null)
            {
                float t = toastUntil - Time.unscaledTime;
                var rt = (RectTransform)toast.transform.GetChild(0);
                float slide = Mathf.Clamp01((3.4f - t) / 0.25f) * Mathf.Clamp01(t / 0.25f);
                rt.anchoredPosition = new Vector2(Mathf.Round((1f - slide) * 520f) - 30f, -170f);
            }
        }

        void Show(Ach a)
        {
            AudioFx.Play("solve", 1.1f, 0.8f);
            toast = new GameObject("AchievementToast", typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(toast);
            var canvas = toast.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450;
            var sc = toast.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            panel.transform.SetParent(toast.transform, false);
            panel.sprite = PixelIcons.DialogPanel; panel.type = Image.Type.Sliced; panel.raycastTarget = false;
            ParchmentScope.On(toast.gameObject);
            var prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(1f, 1f);
            prt.sizeDelta = new Vector2(500f, 110f);
            var trophy = new GameObject("Trophy", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            trophy.transform.SetParent(panel.transform, false);
            trophy.sprite = TrophyIcon(); trophy.raycastTarget = false;
            trophy.rectTransform.anchorMin = trophy.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            trophy.rectTransform.anchoredPosition = new Vector2(60f, 0f);
            trophy.rectTransform.sizeDelta = new Vector2(60f, 60f);
            Label(panel.transform, "Achievement unlocked", new Vector2(110f, 20f), 24, new Color(0.88f, 0.69f, 0.31f));
            Label(panel.transform, a.name, new Vector2(110f, -16f), 34, new Color(0.95f, 0.92f, 0.84f));
            toastUntil = Time.unscaledTime + 3.4f;
        }

        void Label(Transform parent, string text, Vector2 pos, int size, Color c)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            go.AddComponent<PixelTextView>();
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text; t.fontSize = size; t.color = c; t.alignment = TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(380f, 40f);
        }
    }

    static Sprite trophy;
    public static Sprite TrophyIcon()
    {
        if (trophy != null) return trophy;
        string[] rows =
        {
            "OOOOOOOOOO",
            "OHYYYYYYDO",
            "OHYYYYYYDO",
            ".OYYYYYDO.",
            ".OYYYYYDO.",
            "..OYYYDO..",
            "...OYDO...",
            "....OO....",
            "...OYDO...",
            "..OOOOOO..",
            "..OYYYDO..",
            "..OOOOOO..",
        };
        var tex = new Texture2D(10, 12, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < 12; y++)
            for (int x = 0; x < 10; x++)
            {
                char c = rows[11 - y][x];
                tex.SetPixel(x, y, c == 'O' ? new Color32(70, 44, 20, 255) : c == 'Y' ? new Color32(240, 186, 70, 255) : c == 'H' ? new Color32(255, 236, 160, 255) : c == 'D' ? new Color32(186, 128, 40, 255) : new Color32(0, 0, 0, 0));
            }
        tex.Apply();
        return trophy = Sprite.Create(tex, new Rect(0, 0, 10, 12), new Vector2(0.5f, 0.5f), 16f);
    }

    public static string FormatTime(int seconds) => (seconds / 3600 > 0 ? (seconds / 3600) + "h " : "") + (seconds / 60 % 60) + "m " + (seconds % 60).ToString("00") + "s";

    public static string StatsText(GameState s)
    {
        var b = new StringBuilder();
        void Row(string label, string value) => b.Append("<color=#C9C2DA>").Append(label).Append("</color>   ").Append(value).Append('\n');
        Row("Play time", FormatTime(s.Stat("time")));
        Row("Enemies defeated", s.Stat("kills").ToString());
        Row("Elites defeated", s.Stat("elites").ToString());
        Row("Times you fell", s.Stat("deaths").ToString());
        Row("Perfect dodges", s.Stat("dodges").ToString());
        Row("Parries", s.Stat("parries").ToString());
        Row("Lantern powers used", s.Stat("powers").ToString());
        Row("Fish caught", s.Stat("fish").ToString());
        Row("Pots smashed", s.Stat("smashed").ToString());
        Row("Gold earned", s.Stat("gold_earned").ToString());
        Row("Bounties claimed", s.Stat("bounties").ToString());
        Row("Sword", Forge.SwordName(s));
        float best = PlayerPrefs.GetFloat("rush_best", 0f);
        if (best > 0f) Row("Best Boss Rush", BossRush.FormatTime(best));
        if (s.HasFlag("ngplus")) Row("New Game+", "round " + Mathf.Max(1, s.Stat("ng_round")));
        return b.ToString();
    }

    public static string AchievementsText(GameState s, out int got)
    {
        got = 0;
        var b = new StringBuilder();
        foreach (var a in All)
        {
            bool on = Unlocked(s, a);
            if (on) got++;
            b.Append(on ? "<color=#F2C462>■ " + a.name + "</color>" : "<color=#8E86A0>□ " + a.name + "</color>");
            b.Append("<color=#A8A0B8>  -  ").Append(a.how).Append("</color>\n");
        }
        return b.ToString();
    }
}
