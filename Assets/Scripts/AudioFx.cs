using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioFx : MonoBehaviour
{
    const int Rate = 22050;
    public static float sfxVolume = 0.55f, musicVolume = 0.32f;

    static AudioFx instance;
    AudioSource music;
    readonly List<AudioSource> voices = new List<AudioSource>();
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    readonly Dictionary<string, AudioClip> songs = new Dictionary<string, AudioClip>();
    string currentSong, baseSong;
    bool story;
    bool eerieHold;
    string storyTheme = "story";
    float storyReleaseAt = -1f;
    Coroutine fading;

    static AudioFx I
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("AudioFx");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<AudioFx>();
            }
            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var _ = I;
        SetVolumes(PlayerPrefs.GetFloat("opt_music", 0.5f), PlayerPrefs.GetFloat("opt_sfx", 0.5f), false);
        SceneMusic();
    }

    public static float Music01 => Mathf.Clamp01(musicVolume / 0.64f);
    public static float Sfx01 => Mathf.Clamp01(sfxVolume / 1.1f);
    public static void SetVolumes(float music01, float sfx01, bool save)
    {
        musicVolume = Mathf.Clamp01(music01) * 0.64f;
        sfxVolume = Mathf.Clamp01(sfx01) * 1.1f;
        if (instance != null && instance.music != null) instance.music.volume = musicVolume;
        if (!save) return;
        PlayerPrefs.SetFloat("opt_music", Mathf.Clamp01(music01));
        PlayerPrefs.SetFloat("opt_sfx", Mathf.Clamp01(sfx01));
        PlayerPrefs.Save();
    }

    void Awake()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        for (int i = 0; i < 8; i++) { var v = gameObject.AddComponent<AudioSource>(); v.playOnAwake = false; voices.Add(v); }
        SceneManager.sceneLoaded += (s, m) => SceneMusic();
    }

    public static void Play(string name, float pitch = 1f, float volume = 1f)
    {
        var a = I;
        if (!a.clips.TryGetValue(name, out var clip)) { clip = a.MakeSfx(name); a.clips[name] = clip; }
        if (clip == null) return;
        AudioSource v = null;
        foreach (var s in a.voices) if (!s.isPlaying) { v = s; break; }
        if (v == null) v = a.voices[Random.Range(0, a.voices.Count)];
        v.pitch = pitch;
        v.volume = sfxVolume * volume;
        v.clip = clip;
        v.Play();
    }

    public static void PlayVaried(string name, float spread = 0.08f, float volume = 1f) => Play(name, 1f + Random.Range(-spread, spread), volume);

    public static void Music(string song)
    {
        var a = I;
        a.baseSong = song;
        if (a.eerieHold) { a.eerieHold = false; a.story = false; a.storyTheme = "story"; }
        if (!a.story) a.CrossTo(song);
    }

    public static void Eerie()
    {
        var a = I;
        a.eerieHold = true;
        a.storyTheme = "eerie";
        a.story = true;
        a.storyReleaseAt = -1f;
        a.CrossTo("eerie");
    }

    public static void Story(bool on)
    {
        var a = I;
        if (on) { a.story = true; a.storyReleaseAt = -1f; a.CrossTo(a.storyTheme); }
        else if (a.eerieHold) { }
        else if (a.story) a.storyReleaseAt = Time.unscaledTime + 0.9f;
    }

    void Update()
    {
        if (story && storyReleaseAt > 0f && Time.unscaledTime >= storyReleaseAt)
        {
            story = false;
            storyReleaseAt = -1f;
            CrossTo(baseSong ?? "village");
        }
    }

    void CrossTo(string song)
    {
        if (currentSong == song && music.isPlaying) return;
        currentSong = song;
        if (!songs.TryGetValue(song, out var clip)) { clip = MakeSong(song); songs[song] = clip; }
        if (fading != null) StopCoroutine(fading);
        fading = StartCoroutine(Fade(clip));
    }

    System.Collections.IEnumerator Fade(AudioClip next)
    {
        float from = music.volume;
        if (music.isPlaying)
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) { music.volume = Mathf.Lerp(from, 0f, t / 0.4f); yield return null; }
        music.clip = next;
        music.Play();
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime) { music.volume = Mathf.Lerp(0f, musicVolume, t / 0.6f); yield return null; }
        music.volume = musicVolume;
    }

    public static void SceneMusic()
    {
        var a = I;
        a.story = false;
        a.eerieHold = false;
        a.storyTheme = "story";
        a.storyReleaseAt = -1f;
        if (GameState.Exists && GameState.Instance.HasFlag("curse_lifted") && SceneManager.GetActiveScene().name != "Summit") { Music("home"); return; }
        switch (SceneManager.GetActiveScene().name)
        {
            case "MainMenu": Music("story"); break;
            case "House": Music("home"); break;
            case "ForestPath": Music("forest"); break;
            case "Village": Music("village"); break;
            case "CursedLand": Music("cursed"); break;
            case "Graveyard": Music("graveyard"); break;
            case "Crypt": Music("crypt"); break;
            case "SkyIslands": Music("sky"); break;
            case "Summit": Music("crypt"); break;
            default: Music("village"); break;
        }
    }

    static float Wave(int kind, float phase)
    {
        float p = phase - Mathf.Floor(phase);
        switch (kind)
        {
            case 0: return p < 0.5f ? 0.6f : -0.6f;
            case 1: return 1f - 4f * Mathf.Abs(p - 0.5f);
            case 2: return 2f * p - 1f;
            default: return Mathf.Sin(p * Mathf.PI * 2f);
        }
    }

    static void Tone(float[] buf, float start, float dur, float f0, float f1, int kind, float vol, float decay = 3f)
    {
        int s0 = (int)(start * Rate), n = (int)(dur * Rate);
        double phase = 0;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            float t = (float)i / n;
            float f = Mathf.Lerp(f0, f1, t);
            phase += f / Rate;
            float env = Mathf.Min(1f, i / (Rate * 0.004f)) * Mathf.Exp(-decay * t);
            buf[s0 + i] += Wave(kind, (float)phase) * vol * env;
        }
    }

    static void Noise(float[] buf, float start, float dur, float vol, float smooth, float decay = 4f, int seed = 1)
    {
        var rng = new System.Random(seed);
        int s0 = (int)(start * Rate), n = (int)(dur * Rate);
        float y = 0f;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            float t = (float)i / n;
            float x = (float)(rng.NextDouble() * 2 - 1);
            y += (x - y) * smooth;
            float env = Mathf.Min(1f, i / (Rate * 0.003f)) * Mathf.Exp(-decay * t);
            buf[s0 + i] += y * vol * env;
        }
    }

    static void Whoosh(float[] buf, float start, float dur, float vol, float smoothFrom, float smoothTo, int seed)
    {
        var rng = new System.Random(seed);
        int s0 = (int)(start * Rate), n = (int)(dur * Rate);
        float lo = 0f, low2 = 0f;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            float t = (float)i / n;
            float sm = Mathf.Lerp(smoothFrom, smoothTo, t);
            float x = (float)(rng.NextDouble() * 2 - 1);
            lo += (x - lo) * sm;
            low2 += (lo - low2) * sm * 0.15f;
            float env = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.6f));
            buf[s0 + i] += (lo - low2) * vol * env;
        }
    }

    static AudioClip Clip(string name, float[] buf)
    {
        float peak = 0.001f;
        foreach (var v in buf) peak = Mathf.Max(peak, Mathf.Abs(v));
        if (peak > 1f) for (int i = 0; i < buf.Length; i++) buf[i] /= peak;
        var c = AudioClip.Create(name, buf.Length, 1, Rate, false);
        c.SetData(buf, 0);
        return c;
    }

    AudioClip MakeSfx(string name)
    {
        float[] b;
        switch (name)
        {
            case "swing": b = new float[(int)(Rate * 0.16f)]; Noise(b, 0, 0.16f, 0.7f, 0.35f, 5f, 3); Tone(b, 0, 0.12f, 900, 300, 3, 0.15f); break;
            case "slash": b = new float[(int)(Rate * 0.24f)]; Whoosh(b, 0, 0.2f, 0.9f, 0.25f, 0.6f, 41); Tone(b, 0.03f, 0.14f, 2600, 2900, 3, 0.07f, 6f); Tone(b, 0.03f, 0.12f, 3900, 4300, 3, 0.04f, 7f); break;
            case "slash_heavy": b = new float[(int)(Rate * 0.4f)]; Whoosh(b, 0, 0.34f, 1f, 0.12f, 0.5f, 43); Tone(b, 0, 0.3f, 170, 80, 3, 0.25f, 4f); Tone(b, 0.06f, 0.22f, 2200, 2500, 3, 0.07f, 5f); break;
            case "sword_hit": b = new float[(int)(Rate * 0.22f)]; Tone(b, 0, 0.12f, 180, 55, 3, 0.7f, 6f); Noise(b, 0, 0.07f, 0.6f, 0.35f, 6f, 45); Tone(b, 0, 0.16f, 1850, 1800, 3, 0.12f, 9f); Tone(b, 0, 0.12f, 2780, 2760, 3, 0.06f, 10f); break;
            case "sword_hit_heavy": b = new float[(int)(Rate * 0.42f)]; Tone(b, 0, 0.3f, 140, 40, 3, 0.9f, 5f); Noise(b, 0, 0.15f, 0.8f, 0.25f, 5f, 47); Tone(b, 0, 0.25f, 1400, 1380, 3, 0.12f, 7f); Noise(b, 0.02f, 0.2f, 0.25f, 0.08f, 4f, 49); break;
            case "crit": b = new float[(int)(Rate * 0.4f)]; Tone(b, 0, 0.3f, 2093, 2093, 3, 0.25f, 5f); Tone(b, 0.05f, 0.3f, 3136, 3136, 3, 0.2f, 5f); break;
            case "charge_ready": b = new float[(int)(Rate * 0.32f)]; Tone(b, 0, 0.12f, 880, 1320, 1, 0.25f, 3f); Tone(b, 0.08f, 0.2f, 1320, 1760, 3, 0.25f, 4f); Tone(b, 0.08f, 0.2f, 2640, 2640, 3, 0.06f, 6f); break;
            case "dash": b = new float[(int)(Rate * 0.44f)]; Whoosh(b, 0, 0.4f, 1f, 0.08f, 0.45f, 51); Tone(b, 0, 0.35f, 110, 60, 3, 0.3f, 3f); break;
            case "knife": b = new float[(int)(Rate * 0.12f)]; Noise(b, 0, 0.1f, 0.5f, 0.6f, 6f, 5); Tone(b, 0, 0.1f, 1600, 900, 1, 0.25f); break;
            case "hit": b = new float[(int)(Rate * 0.16f)]; Tone(b, 0, 0.14f, 220, 70, 0, 0.6f, 5f); Noise(b, 0, 0.08f, 0.5f, 0.25f, 6f, 7); break;
            case "slam": b = new float[(int)(Rate * 0.45f)]; Tone(b, 0, 0.4f, 110, 40, 1, 0.9f, 4f); Noise(b, 0, 0.35f, 0.8f, 0.08f, 4f, 9); break;
            case "hurt": b = new float[(int)(Rate * 0.25f)]; Tone(b, 0, 0.22f, 520, 180, 0, 0.5f, 3f); break;
            case "coin": b = new float[(int)(Rate * 0.22f)]; Tone(b, 0, 0.06f, 988, 988, 0, 0.35f, 1f); Tone(b, 0.06f, 0.15f, 1319, 1319, 0, 0.35f, 3f); break;
            case "pickup": b = new float[(int)(Rate * 0.32f)]; { float[] f = { 523, 659, 784, 1047 }; for (int i = 0; i < 4; i++) Tone(b, i * 0.06f, 0.1f, f[i], f[i], 0, 0.3f, 2f); } break;
            case "chest": b = new float[(int)(Rate * 0.35f)]; Noise(b, 0, 0.3f, 0.6f, 0.05f, 3f, 11); Tone(b, 0, 0.25f, 150, 260, 2, 0.15f, 2f); break;
            case "door": b = new float[(int)(Rate * 0.4f)]; Noise(b, 0, 0.35f, 0.7f, 0.04f, 3f, 13); Tone(b, 0.25f, 0.12f, 90, 60, 1, 0.6f, 4f); break;
            case "break": b = new float[(int)(Rate * 0.3f)]; Noise(b, 0, 0.28f, 0.9f, 0.3f, 6f, 17); Tone(b, 0, 0.1f, 300, 120, 0, 0.3f, 5f); break;
            case "narrate": b = new float[(int)(Rate * 0.05f)]; Noise(b, 0, 0.03f, 0.5f, 0.55f, 6f, 31); Tone(b, 0, 0.045f, 330, 280, 0, 0.45f, 5f); break;
            case "blip": b = new float[(int)(Rate * 0.04f)]; Tone(b, 0, 0.035f, 620, 620, 0, 0.25f, 2f); break;
            case "menu": b = new float[(int)(Rate * 0.06f)]; Tone(b, 0, 0.05f, 880, 1100, 1, 0.35f, 3f); break;
            case "eat": b = new float[(int)(Rate * 0.3f)]; Noise(b, 0, 0.09f, 0.6f, 0.4f, 5f, 21); Noise(b, 0.14f, 0.09f, 0.6f, 0.4f, 5f, 22); Tone(b, 0.2f, 0.1f, 660, 880, 0, 0.2f, 3f); break;
            case "potion": b = new float[(int)(Rate * 0.4f)]; for (int i = 0; i < 5; i++) Tone(b, i * 0.06f, 0.08f, 400 + i * 120, 500 + i * 120, 3, 0.35f, 2f); break;
            case "enemy": b = new float[(int)(Rate * 0.14f)]; Tone(b, 0, 0.12f, 300, 520, 0, 0.3f, 2f); break;
            case "enemyhit": b = new float[(int)(Rate * 0.12f)]; Tone(b, 0, 0.1f, 340, 160, 1, 0.5f, 4f); Noise(b, 0, 0.06f, 0.3f, 0.3f, 6f, 25); break;
            case "enemydie": b = new float[(int)(Rate * 0.35f)]; Tone(b, 0, 0.3f, 500, 80, 0, 0.35f, 3f); Noise(b, 0.05f, 0.25f, 0.4f, 0.2f, 4f, 27); break;
            case "roar": b = new float[(int)(Rate * 0.9f)];
                { double ph = 0; for (int i = 0; i < b.Length; i++) { float t = (float)i / b.Length; float f = 85f + 12f * Mathf.Sin(t * 40f) - 30f * t; ph += f / Rate; b[i] = Wave(2, (float)ph) * 0.7f * Mathf.Min(1f, t * 12f) * (1f - t); } }
                Noise(b, 0, 0.9f, 0.35f, 0.06f, 2f, 29); break;
            case "seal": b = new float[(int)(Rate * 0.9f)]; for (int i = 0; i < 6; i++) Tone(b, i * 0.1f, 0.4f, 392 * Mathf.Pow(1.122f, i), 392 * Mathf.Pow(1.122f, i), 3, 0.22f, 2f); break;
            case "step": b = new float[(int)(Rate * 0.05f)]; Noise(b, 0, 0.05f, 0.25f, 0.1f, 8f, 31); break;
            case "stone": b = new float[(int)(Rate * 0.3f)]; Noise(b, 0, 0.28f, 0.8f, 0.05f, 2f, 33); Tone(b, 0, 0.25f, 70, 55, 1, 0.35f, 2f); break;
            case "click": b = new float[(int)(Rate * 0.2f)]; Tone(b, 0, 0.03f, 1400, 900, 0, 0.35f, 6f); Tone(b, 0.05f, 0.12f, 180, 120, 1, 0.5f, 5f); break;
            case "lever": b = new float[(int)(Rate * 0.35f)]; Noise(b, 0, 0.12f, 0.5f, 0.2f, 5f, 35); Tone(b, 0.1f, 0.2f, 140, 90, 0, 0.45f, 4f); Tone(b, 0.12f, 0.06f, 1200, 1200, 0, 0.2f, 6f); break;
            case "solve": b = new float[(int)(Rate * 0.7f)]; { float[] f = { 523, 659, 784, 1047, 1319 }; for (int i = 0; i < 5; i++) Tone(b, i * 0.08f, 0.3f, f[i], f[i], 3, 0.3f, 2f); } break;
            default: return null;
        }
        return Clip(name, b);
    }

    struct Song { public float bpm; public int[] chords; public bool minor; public int root; public float density; public int lead; }

    static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 }, Minor = { 0, 2, 3, 5, 7, 8, 10 };

    AudioClip MakeEerie()
    {
        const float len = 16f, tau = Mathf.PI * 2f;
        var buf = new float[(int)(len * Rate)];
        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / Rate;
            float swell = 0.5f - 0.5f * Mathf.Cos(t / len * tau * 2f);
            float v = Mathf.Sin(t * tau * 55f) * 0.30f
                    + Mathf.Sin(t * tau * 58.25f) * 0.22f * swell
                    + Mathf.Sin(t * tau * 77.75f) * 0.16f * (1f - swell)
                    + Mathf.Sin(t * tau * 110.125f) * 0.07f;
            buf[i] += v * (0.75f + 0.25f * Mathf.Sin(t * tau * 0.25f));
        }
        float[] bells = { 1244.5f, 880f, 932.3f, 1318.5f, 622.3f, 987.8f };
        float[] at = { 1f, 3.5f, 6.25f, 9f, 11f, 13.2f };
        for (int k = 0; k < bells.Length; k++)
        {
            Tone(buf, at[k], 2.4f, bells[k], bells[k] * 0.985f, 3, 0.10f, 3.5f);
            Tone(buf, at[k] + 0.02f, 1.6f, bells[k] * 2.01f, bells[k] * 2.01f, 3, 0.03f, 5f);
        }
        Noise(buf, 2f, 5f, 0.10f, 0.03f, 1.2f, 71);
        Noise(buf, 9.5f, 5f, 0.10f, 0.02f, 1.2f, 73);
        for (int k = 0; k < 4; k++)
        {
            Tone(buf, k * 4f, 0.25f, 60f, 38f, 3, 0.5f, 5f);
            Tone(buf, k * 4f + 0.35f, 0.25f, 55f, 36f, 3, 0.35f, 5f);
        }
        return Clip("song_eerie", buf);
    }

    AudioClip MakeSong(string name)
    {
        if (name == "eerie") return MakeEerie();
        Song s;
        switch (name)
        {
            case "home": s = new Song { bpm = 84, chords = new[] { 0, 3, 4, 0, 5, 3, 4, 4 }, minor = false, root = 60, density = 0.45f, lead = 3 }; break;
            case "forest": s = new Song { bpm = 92, chords = new[] { 0, 5, 2, 6, 0, 5, 3, 4 }, minor = true, root = 57, density = 0.55f, lead = 1 }; break;
            case "cursed": s = new Song { bpm = 104, chords = new[] { 0, 1, 0, 6, 0, 1, 3, 4 }, minor = true, root = 50, density = 0.6f, lead = 0 }; break;
            case "graveyard": s = new Song { bpm = 72, chords = new[] { 0, 5, 3, 4, 0, 5, 6, 4 }, minor = true, root = 52, density = 0.35f, lead = 1 }; break;
            case "crypt": s = new Song { bpm = 66, chords = new[] { 0, 0, 5, 5, 3, 3, 4, 4 }, minor = true, root = 45, density = 0.3f, lead = 3 }; break;
            case "boss_spore": s = new Song { bpm = 128, chords = new[] { 0, 1, 0, 4, 0, 1, 6, 4 }, minor = true, root = 50, density = 0.75f, lead = 1 }; break;
            case "boss_guardian": s = new Song { bpm = 112, chords = new[] { 0, 0, 3, 3, 4, 4, 5, 4 }, minor = true, root = 43, density = 0.7f, lead = 3 }; break;
            case "boss_warden": s = new Song { bpm = 160, chords = new[] { 0, 5, 6, 3, 0, 5, 4, 4 }, minor = true, root = 52, density = 0.92f, lead = 0 }; break;
            case "boss": s = new Song { bpm = 150, chords = new[] { 0, 5, 6, 4, 0, 5, 3, 4 }, minor = true, root = 57, density = 0.85f, lead = 0 }; break;
            case "story": s = new Song { bpm = 68, chords = new[] { 0, 5, 3, 4, 0, 5, 1, 4 }, minor = true, root = 57, density = 0.32f, lead = 3 }; break;
            case "ending": s = new Song { bpm = 56, chords = new[] { 0, 4, 5, 3, 0, 4, 3, 4 }, minor = false, root = 67, density = 0.4f, lead = 3 }; break;
            case "sky": s = new Song { bpm = 96, chords = new[] { 0, 4, 5, 3, 0, 4, 3, 4 }, minor = false, root = 62, density = 0.5f, lead = 1 }; break;
            default: s = new Song { bpm = 100, chords = new[] { 0, 5, 3, 4, 0, 5, 3, 4 }, minor = false, root = 60, density = 0.5f, lead = 0 }; break;
        }
        var scale = s.minor ? Minor : Major;
        float beat = 60f / s.bpm;
        int bars = s.chords.Length;
        var buf = new float[(int)(bars * 4 * beat * Rate)];
        var rng = new System.Random(name.GetHashCode());
        float Note(int degree, int octave) { int d = ((degree % 7) + 7) % 7; int o = octave + Mathf.FloorToInt(degree / 7f); return 440f * Mathf.Pow(2f, (s.root + scale[d] + 12 * o - 69) / 12f); }

        int melodyDeg = 4;
        for (int bar = 0; bar < bars; bar++)
        {
            int c = s.chords[bar];
            float t0 = bar * 4 * beat;
            Tone(buf, t0, beat * 1.8f, Note(c, -1), Note(c, -1), 1, 0.38f, 1.5f);
            Tone(buf, t0 + 2 * beat, beat * 1.8f, Note(c, -1), Note(c, -1), 1, 0.34f, 1.5f);
            if (s.density > 0.5f) { Tone(buf, t0 + 1.5f * beat, beat * 0.4f, Note(c + 4, -1), Note(c + 4, -1), 1, 0.25f, 3f); Tone(buf, t0 + 3.5f * beat, beat * 0.4f, Note(c + 4, -1), Note(c + 4, -1), 1, 0.25f, 3f); }
            for (int e = 0; e < 8; e++)
            {
                int deg = c + new[] { 0, 2, 4, 2, 0, 4, 2, 4 }[e];
                Tone(buf, t0 + e * beat * 0.5f, beat * 0.45f, Note(deg, 0), Note(deg, 0), 3, 0.11f, 4f);
            }
            for (int q = 0; q < 8; q++)
            {
                if (rng.NextDouble() > s.density) continue;
                melodyDeg += rng.Next(-2, 3);
                if (q % 4 == 0) melodyDeg = c + new[] { 0, 2, 4 }[rng.Next(3)] + 7;
                melodyDeg = Mathf.Clamp(melodyDeg, c + 3, c + 13);
                float len = beat * (rng.NextDouble() < 0.3 ? 1f : 0.5f);
                Tone(buf, t0 + q * beat * 0.5f, len * 0.95f, Note(melodyDeg, 0), Note(melodyDeg, 0), s.lead, 0.16f, 2.5f);
            }
            if (s.density >= 0.55f)
                for (int k = 0; k < 4; k++)
                {
                    Noise(buf, t0 + k * beat, 0.05f, k % 2 == 0 ? 0.25f : 0.12f, k % 2 == 0 ? 0.08f : 0.6f, 9f, bar * 4 + k);
                    if (s.density > 0.8f) Noise(buf, t0 + (k + 0.5f) * beat, 0.03f, 0.08f, 0.7f, 10f, bar * 9 + k);
                }
        }
        return Clip("song_" + name, buf);
    }
}
