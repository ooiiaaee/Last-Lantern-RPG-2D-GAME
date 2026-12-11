using System;
using System.Collections.Generic;
using UnityEngine;

public static class GameOptions
{
    public class Option
    {
        public string name;
        public Func<string> value;
        public Action<int> step;
        public string Label => name + ":  " + value();
    }

    static bool Phone => Application.isMobilePlatform;

    static readonly float[] ShakeLevels = { 1f, 0.4f, 0f };
    static readonly string[] ShakeNames = { "Full", "Low", "Off" };
    static readonly string[] FlashNames = { "Full", "Soft" };
    static readonly float[] TextDelays = { 1.7f, 1f, 0.45f, 0f };
    static readonly string[] TextNames = { "Slow", "Normal", "Fast", "Instant" };

    public static float Shake => ShakeLevels[Get("opt_shake", 0, ShakeLevels.Length)];
    public static float Flash => Get("opt_flash", 0, 2) == 0 ? 1f : 0.3f;
    public static float TextDelay => TextDelays[Get("opt_text", 1, TextDelays.Length)];

    static int Get(string key, int def, int count) => Mathf.Clamp(PlayerPrefs.GetInt(key, def), 0, count - 1);
    static void Set(string key, int v) { PlayerPrefs.SetInt(key, v); PlayerPrefs.Save(); }
    static Action<int> Cycle(string key, int def, int count, Action after = null) => d =>
    {
        Set(key, ((Get(key, def, count) + d) % count + count) % count);
        after?.Invoke();
    };

    public static List<Option> All()
    {
        var list = new List<Option>
        {
            new Option { name = "Screen Shake", value = () => ShakeNames[Get("opt_shake", 0, 3)], step = Cycle("opt_shake", 0, 3, () => { var c = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null; if (c != null) c.Shake(0.15f, 0.25f); }) },
            new Option { name = "Flashes", value = () => FlashNames[Get("opt_flash", 0, 2)], step = Cycle("opt_flash", 0, 2) },
            new Option { name = "Text Speed", value = () => TextNames[Get("opt_text", 1, 4)], step = Cycle("opt_text", 1, 4) },
        };
        if (Phone)
        {
            list.Add(new Option { name = "Frame Rate", value = () => Get("opt_fps_phone", 0, 2) == 0 ? "60" : "30 - battery saver", step = Cycle("opt_fps_phone", 0, 2, ApplyDisplay) });
        }
        else
        {
            list.Add(new Option { name = "Window", value = () => WindowNames[Get("opt_window", 0, 3)], step = Cycle("opt_window", 0, 3, ApplyDisplay) });
            list.Add(new Option { name = "Resolution", value = () => { var r = CurrentRes(); return r.x + " x " + r.y; }, step = StepResolution });
            list.Add(new Option { name = "VSync", value = () => Get("opt_vsync", 0, 2) == 0 ? "On" : "Off", step = Cycle("opt_vsync", 0, 2, ApplyDisplay) });
            list.Add(new Option { name = "Max FPS", value = () => FpsNames[Get("opt_fps", 0, 4)], step = Cycle("opt_fps", 0, 4, ApplyDisplay) });
        }
        return list;
    }

    static readonly string[] WindowNames = { "Fullscreen", "Borderless", "Windowed" };
    static readonly FullScreenMode[] WindowModes = { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };
    static readonly string[] FpsNames = { "60", "120", "144", "Unlimited" };
    static readonly int[] FpsValues = { 60, 120, 144, -1 };

    static List<Vector2Int> Resolutions()
    {
        var list = new List<Vector2Int>();
        foreach (var r in Screen.resolutions)
        {
            var v = new Vector2Int(r.width, r.height);
            if (v.x >= 960 && !list.Contains(v)) list.Add(v);
        }
        if (list.Count == 0) list.Add(new Vector2Int(Screen.width, Screen.height));
        return list;
    }

    static Vector2Int CurrentRes()
    {
        int w = PlayerPrefs.GetInt("opt_res_w", 0), h = PlayerPrefs.GetInt("opt_res_h", 0);
        return w > 0 && h > 0 ? new Vector2Int(w, h) : new Vector2Int(Screen.width, Screen.height);
    }

    static void StepResolution(int d)
    {
        var list = Resolutions();
        int i = list.IndexOf(CurrentRes());
        i = i < 0 ? list.Count - 1 : ((i + d) % list.Count + list.Count) % list.Count;
        PlayerPrefs.SetInt("opt_res_w", list[i].x);
        PlayerPrefs.SetInt("opt_res_h", list[i].y);
        PlayerPrefs.Save();
        ApplyDisplay();
    }

    static void ApplyDisplay()
    {
        if (Phone)
        {
            Application.targetFrameRate = Get("opt_fps_phone", 0, 2) == 0 ? 60 : 30;
            QualitySettings.vSyncCount = 0;
            return;
        }
        if (Application.isEditor) return;
        var mode = WindowModes[Get("opt_window", 0, 3)];
        var res = CurrentRes();
        if (PlayerPrefs.GetInt("opt_res_w", 0) > 0) Screen.SetResolution(res.x, res.y, mode);
        else Screen.fullScreenMode = mode;
        QualitySettings.vSyncCount = Get("opt_vsync", 0, 2) == 0 ? 1 : 0;
        Application.targetFrameRate = QualitySettings.vSyncCount > 0 ? -1 : FpsValues[Get("opt_fps", 0, 4)];
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void OnStart()
    {
        ApplyDisplay();
        if (!Phone) SetCursor();
    }

    static void SetCursor()
    {
        string[] rows =
        {
            "X...........",
            "XX..........",
            "XGX.........",
            "XGCX........",
            "XCCCX.......",
            "XCCCCX......",
            "XCCCCCX.....",
            "XCCCCCCX....",
            "XCCCCCCCX...",
            "XCCCCCXXXX..",
            "XCCXCCX.....",
            "XCX.XCCX....",
            "XX..XCCX....",
            "X....XCCX...",
            ".....XCCX...",
            "......XX....",
        };
        const int scale = 2;
        int w = 32, h = 32;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var clear = new Color32(0, 0, 0, 0);
        var px = new Color32[w * h];
        for (int i = 0; i < px.Length; i++) px[i] = clear;
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                char c = rows[y][x];
                if (c == '.') continue;
                var col = c == 'X' ? new Color32(24, 16, 12, 255) : c == 'G' ? new Color32(240, 186, 82, 255) : new Color32(240, 232, 210, 255);
                for (int a = 0; a < scale; a++)
                    for (int b = 0; b < scale; b++)
                    {
                        int tx = x * scale + b, ty = h - 1 - (y * scale + a);
                        if (tx < w && ty >= 0) px[ty * w + tx] = col;
                    }
            }
        tex.SetPixels32(px);
        tex.Apply();
        Cursor.SetCursor(tex, Vector2.zero, CursorMode.Auto);
    }
}
