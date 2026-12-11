using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PrologueHUD : MonoBehaviour
{
    public static PrologueHUD Instance { get; private set; }

    [Header("Movement tutorial (Scene P1)")]
    public bool showMovementTutorial = true;
    public string movementText = "WASD / Arrows to move.";
    public string runHint = "Hold Shift to run.";

    [Header("Scene start")]
    public float fadeInTime = 0.8f;
    public bool showHealthOnStart = false;
    public string startCaption = "";
    public Color screenTint = new Color(0f, 0f, 0f, 0f);

    static readonly Color Gold = new Color(0.88f, 0.69f, 0.31f, 1f);

    Font font;
    Image fade, flash;
    Text tutorial, prompt, caption, speakerName, body, hint;
    GameObject dialoguePanel;
    Image portrait;
    RectTransform namePlate, nextArrow;
    CanvasGroup dialogueGroup;
    RectTransform bodyRect;
    Vector2 bodyHome;

    GameObject healthRoot;
    Outline healthOutline;
    readonly List<Image> healthCells = new List<Image>();
    bool highlightHealth;

    GameObject enemyRoot;
    Text enemyName;
    RectTransform enemyFill;

    Text timer, endCard, choices;

    Coroutine captionRoutine;
    PlayerCombat boundPlayer;

    public bool DialogueOpen { get; private set; }
    public bool EnemyBarVisible => enemyRoot != null && enemyRoot.activeSelf;
    public bool StepVisible => tutorial != null && tutorial.gameObject.activeSelf;
    public bool PromptVisible => prompt != null && (prompt.gameObject.activeSelf || promptWanted);

    void Awake()
    {
        Instance = this;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildUI();
    }

    void Start()
    {
        StartCoroutine(FadeTo(fade, 0f, fadeInTime, null));
        bool taught = GameState.Exists && (GameState.Instance.HasFlag("prologue_done") || GameState.Instance.HasFlag(HouseTutorial.DoneFlag));
        if (showMovementTutorial && !taught) StartCoroutine(MovementTutorial());
        if (showHealthOnStart) SetHealthVisible(true);
        if (!string.IsNullOrEmpty(startCaption))
        {
            string place = System.Text.RegularExpressions.Regex.Replace(startCaption, @"^\s*Chapter\s+\w+\s*[:\-]\s*", "");
            string line = null;
            int dot = place.IndexOf(". ");
            if (dot > 0 && dot <= 20) { line = place.Substring(dot + 2).Trim(); place = place.Substring(0, dot); }
            string seen = "seen_area_" + SceneManager.GetActiveScene().name;
            if (GameState.Exists && !GameState.Instance.HasFlag(seen))
            {
                GameState.Instance.SetFlag(seen);
                if (line == null && SceneManager.GetActiveScene().name == "Village" && !GameState.Instance.HasFlag("lantern_quest"))
                    line = "That mark in the forest... the Elder will know what it means.";
                StartCoroutine(AreaCard(place, line));
            }
            else ShowCaption(line != null ? place + ". " + line : place, line != null ? 3.5f : 2.5f);
        }
        var p = GameObject.FindWithTag("Player");
        if (p != null && p.TryGetComponent(out PlayerCombat combat))
        {
            boundPlayer = combat;
            combat.OnHealthChanged += UpdateHealth;
            UpdateHealth(combat.Health, combat.maxHealth);
        }
    }

    void OnDestroy()
    {
        if (boundPlayer != null) boundPlayer.OnHealthChanged -= UpdateHealth;
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (tutorial != null && tutorial.gameObject.activeSelf) PlaceStep();
        if (tutorial != null)
        {
            bool cut = InCutscene() || ChestUI.IsOpen || GameMenuUI.MenuOpen;
            tutorial.enabled = !cut;
            if (stepPanel != null) stepPanel.enabled = !cut;
            if (stepGem != null) stepGem.enabled = !cut;
            prompt.enabled = !cut;
        }
        UpdateInteractPill();
        if (caption != null && caption.gameObject.activeSelf)
            ((RectTransform)caption.transform).anchoredPosition = new Vector2(0f, DialogueOpen ? CaptionHigh : CaptionLow);
        UpdateEnemyTrail();
        if (hurtEdge != null)
        {
            float low = shownHealth == 1 && healthRoot.activeSelf ? 0.22f + 0.14f * Mathf.Sin(Time.unscaledTime * 3.2f) : 0f;
            hurtFlash = Mathf.MoveTowards(hurtFlash, 0f, Time.unscaledDeltaTime * 1.8f);
            hurtEdge.color = new Color(0.85f, 0.08f, 0.1f, Mathf.Max(low, hurtFlash) * GameOptions.Flash);
        }
        if (shownHealth == 1 && healthCells.Count > 0 && healthRoot.activeSelf)
        {
            float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.2f)), 6f);
            healthCells[0].transform.localScale = Vector3.one * (1f + 0.18f * beat);
        }
        if (healthOutline != null)
        {
            float a = highlightHealth ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f) : 0f;
            healthOutline.effectColor = new Color(1f, 0.9f, 0.4f, a);
        }
    }

    PlayerCombat cutscenePlayer;

    public bool InCutscene()
    {
        if (barTop != null && ((RectTransform)barTop.transform).sizeDelta.y > 1f) return true;
        if (fade != null && fade.gameObject.activeSelf && fade.color.a > 0.4f) return true;
        if (DialogueOpen) return false;
        if (cutscenePlayer == null)
        {
            var p = GameObject.FindWithTag("Player");
            cutscenePlayer = p != null ? p.GetComponent<PlayerCombat>() : null;
        }
        return cutscenePlayer != null && cutscenePlayer.InputLocked && cutscenePlayer.Health > 0;
    }

    bool promptWanted;
    public void ShowPrompt(string text)
    {
        prompt.text = text;
        if (interactPill != null) SetPill(interactPill, TouchControls.Enabled ? "!" : "E", PromptLabel(text));
        promptWanted = true;
        prompt.gameObject.SetActive(!tutorial.gameObject.activeSelf);
    }
    public void HidePrompt() { promptWanted = false; prompt.gameObject.SetActive(false); }

    Image stepPanel;
    float stepOut;

    float stepShownAt;
    string stepText = "", pendingStep;
    bool pendingHide;
    Coroutine stepWait;

    static float ReadTime(string text)
    {
        int letters = System.Text.RegularExpressions.Regex.Replace(text ?? "", "<.*?>", "").Length;
        return Mathf.Clamp(1.4f + letters * 0.055f, 3f, 5f);
    }
    bool StepStillBeingRead => completeRoutine != null || (tutorial.gameObject.activeSelf && Time.unscaledTime - stepShownAt < ReadTime(stepText));

    public string StepText => tutorial.gameObject.activeSelf ? stepText : null;
    public bool Completing => completeRoutine != null;
    Coroutine completeRoutine;

    public void CompleteStep(bool quick = false)
    {
        if (!tutorial.gameObject.activeSelf || completeRoutine != null) return;
        pendingHide = false;
        completeRoutine = StartCoroutine(CompleteRoutine(quick));
    }

    IEnumerator CompleteRoutine(bool quick)
    {
        AudioFx.Play("coin", 1.3f, 0.55f);
        var o = stepPanel != null ? stepPanel.GetComponent<Outline>() : null;
        var oldEdge = o != null ? o.effectColor : Color.clear;
        if (o != null) o.effectColor = new Color(0.55f, 0.86f, 0.45f, 1f);
        tutorial.color = TipDone;
        tutorial.text = "<color=#8FE07A>✓</color>  " + tutorial.text;
        if (stepGem != null) stepGem.sprite = PixelIcons.TipGemDone;
        if (stepPanel != null) ((RectTransform)stepPanel.transform).sizeDelta = StepPanelSize();
        float until = quick ? Time.unscaledTime + 0.7f : Mathf.Max(stepShownAt + ReadTime(stepText), Time.unscaledTime + 1.3f);
        while (Time.unscaledTime < until) yield return null;
        var tc = tutorial.color;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.22f)
        {
            stepOut = Mathf.Round(18f * t / 2f) * 2f;
            tutorial.color = new Color(tc.r, tc.g, tc.b, 1f - t);
            if (stepPanel != null) stepPanel.color = new Color(1f, 1f, 1f, 1f - t);
            if (stepGem != null) stepGem.color = new Color(1f, 1f, 1f, 1f - t);
            yield return null;
        }
        HideStepNow();
        stepOut = 0f;
        if (stepPanel != null) stepPanel.color = Color.white;
        if (stepGem != null) { stepGem.color = Color.white; stepGem.sprite = PixelIcons.TipGem; }
        if (o != null) o.effectColor = oldEdge;
        yield return new WaitForSecondsRealtime(0.5f);
        completeRoutine = null;
    }

    public void ShowStep(string text)
    {
        if (text == stepText && tutorial.gameObject.activeSelf) { pendingHide = false; pendingStep = null; return; }
        if (StepStillBeingRead) { pendingStep = text; pendingHide = false; if (stepWait == null) stepWait = StartCoroutine(StepWait()); return; }
        ShowStepNow(text);
    }

    public void HideStep()
    {
        if (pendingStep != null || completeRoutine != null) return;
        if (StepStillBeingRead) { pendingHide = true; if (stepWait == null) stepWait = StartCoroutine(StepWait()); return; }
        HideStepNow();
    }

    IEnumerator StepWait()
    {
        while (StepStillBeingRead) yield return null;
        stepWait = null;
        if (pendingStep != null) { var t = pendingStep; pendingStep = null; pendingHide = false; ShowStepNow(t); }
        else if (pendingHide) { pendingHide = false; HideStepNow(); }
    }

    void ShowStepNow(string text)
    {
        stepShownAt = Time.unscaledTime;
        stepText = text;
        tutorial.text = Keycaps(TouchControls.Adapt(text));
        stepOut = 0f;
        tutorial.color = TipInk;
        var tsh = tutorial.GetComponent<Shadow>(); if (tsh != null) tsh.enabled = false;
        tutorial.gameObject.SetActive(true);
        prompt.gameObject.SetActive(false);
        if (stepPanel == null)
        {
            stepPanel = MakeImage(tutorial.transform.parent, "TutorialPanel", Color.white);
            stepPanel.sprite = PixelIcons.TipPanel; stepPanel.type = Image.Type.Sliced;
            var o = stepPanel.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0f); o.effectDistance = new Vector2(4, 4); o.useGraphicAlpha = false;
            stepPanel.transform.SetSiblingIndex(tutorial.transform.GetSiblingIndex());
            stepGem = MakeImage(stepPanel.transform, "Gem", Color.white);
            stepGem.sprite = PixelIcons.TipGem;
            var grt = (RectTransform)stepGem.transform;
            grt.anchorMin = grt.anchorMax = new Vector2(0f, 0.5f);
            grt.sizeDelta = new Vector2(36f, 36f);
            grt.anchoredPosition = new Vector2(40f, 0f);
        }
        stepGem.sprite = PixelIcons.TipGem;
        stepGem.color = Color.white;
        var trt = (RectTransform)tutorial.transform;
        var prt = (RectTransform)stepPanel.transform;
        prt.anchorMin = prt.anchorMax = trt.anchorMin;
        PlaceStep();
        prt.sizeDelta = StepPanelSize();
        stepPanel.gameObject.SetActive(true);
    }
    void PlaceStep()
    {
        if (stepPanel == null) return;
        float e = Mathf.Clamp01((Time.unscaledTime - stepShownAt) / 0.2f);
        float rise = Mathf.Round(-16f * (1f - e) * (1f - e) / 4f) * 4f - stepOut;
        var pos = new Vector2(0f, (DialogueOpen ? 432f : 330f) + rise);
        ((RectTransform)tutorial.transform).anchoredPosition = pos + new Vector2(GemRoom * 0.5f, 0f);
        ((RectTransform)stepPanel.transform).anchoredPosition = pos;
        if (stepGem != null && completeRoutine == null)
            ((RectTransform)stepGem.transform).anchoredPosition = new Vector2(40f, Mathf.Round(Mathf.Sin(Time.unscaledTime * 3f) * 1.5f) * 4f / 2f);
    }

    Vector2 StepPanelSize()
    {
        var m = PixelTextView.Measure(tutorial, tutorial.text);
        return new Vector2(Mathf.Min(1600f, m.x + 96f + GemRoom), Mathf.Max(92f, m.y + 48f));
    }

    void HideStepNow()
    {
        tutorial.gameObject.SetActive(false);
        if (stepPanel != null) stepPanel.gameObject.SetActive(false);
        if (promptWanted && !DialogueOpen) prompt.gameObject.SetActive(true);
    }

    const float CaptionLow = 178f, CaptionHigh = 362f;

    public void ShowCaption(string text, float seconds = 3f)
    {
        if (captionRoutine != null) StopCoroutine(captionRoutine);
        captionRoutine = StartCoroutine(CaptionRoutine(Keycaps(TouchControls.Adapt(text)), seconds));
    }

    public void FadeThrough(float halfTime, Action atBlack)
    {
        StartCoroutine(FadeTo(fade, 1f, halfTime, () =>
        {
            atBlack?.Invoke();
            StartCoroutine(FadeTo(fade, 0f, halfTime, null));
        }));
    }

    public void FadeOutAndLoad(string sceneName, float time = 0.8f)
    {
        StartCoroutine(FadeTo(fade, 1f, time, () => SceneManager.LoadScene(sceneName)));
    }

    public void Flash(Color color, float fadeTime)
    {
        color.a *= GameOptions.Flash;
        flash.color = color;
        flash.gameObject.SetActive(true);
        StartCoroutine(FadeTo(flash, 0f, fadeTime, null));
    }

    public void PlayDialogue(string speaker, Sprite face, string[] lines, Action onDone, bool stutter = false)
    {
        StartCoroutine(DialogueRoutine(speaker, face, lines, onDone, stutter));
    }

    public void PlayChoice(string speaker, Sprite face, string question, string[] options, Action<int> onChosen)
    {
        StartCoroutine(ChoiceRoutine(speaker, face, question, options, onChosen));
    }

    public void SetHealthVisible(bool visible) => healthRoot.SetActive(visible);
    public void HighlightHealth(bool on) => highlightHealth = on;

    public void ShowEnemyBar(string name)
    {
        enemyName.text = name;
        enemyShown = trailValue = 1f;
        SetEnemyBar(1f);
        enemyRoot.SetActive(true);
    }
    public void SetEnemyBar(float fraction)
    {
        fraction = Mathf.Clamp01(fraction);
        if (fraction < enemyShown) trailWaitUntil = Time.unscaledTime + 0.45f;
        else trailValue = Mathf.Max(trailValue, fraction);
        enemyShown = fraction;
        enemyFill.anchorMax = new Vector2(fraction, 1f);
    }
    RectTransform enemyTrail;
    float enemyShown = 1f, trailValue = 1f, trailWaitUntil;

    void UpdateEnemyTrail()
    {
        if (enemyTrail == null || !enemyRoot.activeSelf) return;
        if (Time.unscaledTime >= trailWaitUntil) trailValue = Mathf.MoveTowards(trailValue, enemyShown, Time.unscaledDeltaTime * 0.6f);
        enemyTrail.anchorMax = new Vector2(Mathf.Max(trailValue, enemyShown), 1f);
    }
    public void HideEnemyBar() => enemyRoot.SetActive(false);

    public void SetTimer(string text) { timer.text = text; timer.gameObject.SetActive(true); }
    public void HideTimer() => timer.gameObject.SetActive(false);

    public void FadeOutToCard(string title, float time = 1.5f)
    {
        StartCoroutine(FadeTo(fade, 1f, time, () =>
        {
            endCard.text = title;
            endCard.gameObject.SetActive(true);
        }));
    }

    Image barTop, barBottom;

    public void Letterbox(bool on, float time = 0.8f) => StartCoroutine(LetterboxRoutine(on, time));

    IEnumerator LetterboxRoutine(bool on, float time)
    {
        if (barTop == null) { barTop = Bar(true); barBottom = Bar(false); }
        float from = ((RectTransform)barTop.transform).sizeDelta.y, to = on ? 140f : 0f;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            float h = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / time));
            ((RectTransform)barTop.transform).sizeDelta = new Vector2(0f, h);
            ((RectTransform)barBottom.transform).sizeDelta = new Vector2(0f, h);
            yield return null;
        }
        ((RectTransform)barTop.transform).sizeDelta = new Vector2(0f, to);
        ((RectTransform)barBottom.transform).sizeDelta = new Vector2(0f, to);
    }

    Image Bar(bool top)
    {
        var img = MakeImage(fade.transform.parent, top ? "LetterboxTop" : "LetterboxBottom", Color.black);
        var rt = (RectTransform)img.transform;
        rt.anchorMin = new Vector2(0f, top ? 1f : 0f);
        rt.anchorMax = new Vector2(1f, top ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
        rt.sizeDelta = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;
        img.transform.SetSiblingIndex(flash.transform.GetSiblingIndex());
        return img;
    }

    public static bool AutoPlay;
    public static int AutoChoice;

    static bool SkipPressed => AutoPlay || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Pad.Confirm ||
                               Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);

    public IEnumerator StoryEnding(string[] lines, string title, string subtitle, bool titleDrop = false, string cutscene = null)
    {
        HidePrompt();
        HideStep();
        HideEnemyBar();
        caption.gameObject.SetActive(false);
        AudioFx.Music("ending");
        yield return FadeTo(fade, 1f, 1.6f, null);
        var root = fade.transform.parent;

        var cut = CutscenePanels.Create(root, fade.transform.GetSiblingIndex() + 1, cutscene);
        var narr = cut != null
            ? MakeText(root, "Narration", new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(1560, 150), 38, TextAnchor.MiddleCenter)
            : MakeText(root, "Narration", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 400), 46, TextAnchor.MiddleCenter);
        narr.supportRichText = true;
        narr.lineSpacing = 1.25f;
        var ink = new Color(0.93f, 0.9f, 0.82f, 1f);
        for (int li = 0; li < lines.Length; li++)
        {
            var line = lines[li];
            if (cut != null) yield return cut.Show(li);
            narr.color = ink;
            yield return new WaitForSecondsRealtime(0.35f);
            for (int i = 1; i <= line.Length; i++)
            {
                if (SkipPressed) { i = line.Length; }
                narr.text = line.Substring(0, i) + "<color=#00000000>" + line.Substring(i) + "</color>";
                char ch = line[i - 1];
                if (i < line.Length && i % 2 == 0 && ch != ' ' && !SkipPressed) AudioFx.Play("narrate", 0.94f + (i * 7 % 5) * 0.03f, 0.75f);
                yield return new WaitForSecondsRealtime(ch == '.' || ch == ',' || ch == '-' ? 0.18f : 0.035f);
            }
            if (cut != null) cut.LineTyped(li);
            float hold = 2.6f;
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime)
            {
                if (t > 0.3f && SkipPressed) break;
                yield return null;
            }
            yield return FadeText(narr, 0.8f);
            narr.text = "";
        }
        Destroy(narr.gameObject);
        if (cut != null) yield return cut.Close();

        yield return TitleCard(titleDrop ? GameTitle : title, titleDrop ? null : subtitle);
    }

    public const string GameTitle = "The Last Lantern";

    IEnumerator TitleCard(string big, string small)
    {
        var root = fade.transform.parent;
        var cardGo = new GameObject("TitleCard", typeof(RectTransform), typeof(CanvasGroup));
        cardGo.transform.SetParent(root, false);
        var card = (RectTransform)cardGo.transform;
        Stretch(card);
        var group = cardGo.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        Color cream = new Color(0.93f, 0.9f, 0.82f, 1f), dim = new Color(0.66f, 0.63f, 0.58f, 1f);

        Image Pic(string name, Sprite sprite, Vector2 pos, Vector2 size, Color color)
        {
            var img = MakeImage(card, name, color);
            img.sprite = sprite;
            var rt = (RectTransform)img.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return img;
        }

        var canvasRt = (RectTransform)root;
        float cover = Mathf.Ceil(Mathf.Max(canvasRt.rect.width / BackW, canvasRt.rect.height / BackH) * 1.04f);
        var backdrop = Pic("Backdrop", TitleBackdrop(), Vector2.zero, new Vector2(BackW * cover, BackH * cover), Color.white);
        var backRt = (RectTransform)backdrop.transform;
        Vector2 ToScreen(Vector2Int p) => new Vector2((p.x + 0.5f - BackW / 2f) * cover, (p.y + 0.5f - BackH / 2f) * cover);
        var stars = new List<(Image img, float phase, float rate)>();
        foreach (var st in titleStars)
        {
            var dot = Pic("Star", null, ToScreen(st), new Vector2(cover, cover), new Color(0.92f, 0.9f, 0.82f, 1f));
            dot.transform.SetParent(backRt, true);
            stars.Add((dot, UnityEngine.Random.value * 6.3f, UnityEngine.Random.Range(0.6f, 2f)));
        }
        var flame = Pic("Flame", null, ToScreen(BackLantern), new Vector2(cover, cover * 2f), new Color(1f, 0.94f, 0.75f, 1f));
        flame.transform.SetParent(backRt, true);
        float drift = cover * 4f;
        void Animate(float now, float k)
        {
            backRt.anchoredPosition = new Vector2(0f, Mathf.Round(Mathf.Lerp(-drift, drift, k) / cover) * cover);
            foreach (var st in stars)
            {
                float a = Mathf.Round(Mathf.Clamp01(0.45f + 0.6f * Mathf.Sin(now * st.rate + st.phase)) * 3f) / 3f;
                st.img.color = new Color(0.92f, 0.9f, 0.82f, a);
            }
            float f = 0.75f + 0.25f * Mathf.Sin(now * 11f) * Mathf.Sin(now * 4.3f);
            flame.color = new Color(1f, 0.85f + 0.12f * f, 0.55f + 0.3f * f, 1f);
        }
        float cardStart = Time.unscaledTime, cardLength = 7.5f;

        var titleSprite = PixelFont.Render(big, 4);
        float scale = Mathf.Max(4f, Mathf.Floor(Mathf.Min(11f, 1500f / titleSprite.rect.width)));
        float th = titleSprite.rect.height * scale;
        var lantern = Pic("Lantern", LanternEmblem(), new Vector2(0f, th * 0.5f + 70f), new Vector2(13 * 5, 18 * 5), Color.white);
        var titleImg = Pic("Title", titleSprite, Vector2.zero, new Vector2(titleSprite.rect.width * scale, th), cream);
        var rule = Pic("Rule", null, new Vector2(0f, -th * 0.5f - 34f), new Vector2(0f, 4f), new Color(cream.r, cream.g, cream.b, 0.55f));
        Image sub = null;
        if (!string.IsNullOrEmpty(small))
        {
            var subSprite = PixelFont.Render(small, 3);
            sub = Pic("Subtitle", subSprite, new Vector2(0f, -th * 0.5f - 84f), new Vector2(subSprite.rect.width * 4f, subSprite.rect.height * 4f), new Color(dim.r, dim.g, dim.b, 0f));
        }
        float ruleW = Mathf.Min(900f, titleSprite.rect.width * scale * 0.6f);

        for (float t = 0f; t < 1.2f; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 1.2f);
            group.alpha = k;
            ((RectTransform)titleImg.transform).anchoredPosition = new Vector2(0f, Mathf.Round((1f - k) * -12f));
            Animate(Time.unscaledTime, (Time.unscaledTime - cardStart) / cardLength);
            yield return null;
        }
        ((RectTransform)titleImg.transform).anchoredPosition = Vector2.zero;
        for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.7f);
            ((RectTransform)rule.transform).sizeDelta = new Vector2(Mathf.Round(ruleW * k / 4f) * 4f, 4f);
            if (sub != null) sub.color = new Color(dim.r, dim.g, dim.b, k);
            Animate(Time.unscaledTime, (Time.unscaledTime - cardStart) / cardLength);
            yield return null;
        }
        AudioFx.Play("seal", 0.9f, 0.5f);
        for (float t = 0f; t < 4f; t += Time.unscaledDeltaTime)
        {
            if (t > 0.6f && SkipPressed) break;
            lantern.color = new Color(1f, 1f, 1f, 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f));
            Animate(Time.unscaledTime, Mathf.Clamp01((Time.unscaledTime - cardStart) / cardLength));
            yield return null;
        }
        for (float t = 0f; t < 1.1f; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / 1.1f;
            Animate(Time.unscaledTime, Mathf.Clamp01((Time.unscaledTime - cardStart) / cardLength));
            yield return null;
        }
        Destroy(cardGo);
    }

    public IEnumerator BossNameCard(string bossName, string epithet, float hold = 2.2f)
    {
        var root = fade.transform.parent;
        var go = new GameObject("BossName", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(root, false);
        var card = (RectTransform)go.transform;
        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
        card.anchoredPosition = new Vector2(0f, -190f); card.sizeDelta = new Vector2(1600f, 260f);
        var group = go.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        var style = PixelFont.StyleFor(bossName);

        Image Pic(string n, Sprite sp, float px, Vector2 at, Color col)
        {
            var img = MakeImage(card, n, col);
            img.sprite = sp;
            var rt = (RectTransform)img.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at;
            rt.sizeDelta = new Vector2(sp.rect.width * px, sp.rect.height * px);
            return img;
        }

        var nameSprite = PixelFont.RenderBoss(bossName);
        float scale = Mathf.Max(3f, Mathf.Floor(Mathf.Min(8f, 1300f / nameSprite.rect.width)));
        var nameImg = Pic("Name", nameSprite, scale, Vector2.zero, Color.white);
        var nrt = (RectTransform)nameImg.transform;
        Image ep = null;
        if (!string.IsNullOrEmpty(epithet))
        {
            var epSprite = PixelFont.Render(epithet, 4);
            ep = Pic("Epithet", epSprite, 4f, new Vector2(0f, nrt.sizeDelta.y * 0.5f + 34f), style.epithet);
        }
        var rule = MakeImage(card, "Rule", style.accent);
        var rrt = (RectTransform)rule.transform;
        rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0.5f);
        rrt.anchoredPosition = new Vector2(0f, -nrt.sizeDelta.y * 0.5f - 20f);
        float ruleW = nrt.sizeDelta.x * 0.9f;

        for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / 0.7f);
            float e = 1f - (1f - k) * (1f - k);
            group.alpha = e;
            nrt.anchoredPosition = new Vector2(0f, Mathf.Round(Mathf.Lerp(-16f, 0f, e)));
            rrt.sizeDelta = new Vector2(Mathf.Round(ruleW * e / 4f) * 4f, 4f);
            yield return null;
        }
        nrt.anchoredPosition = Vector2.zero;
        rrt.sizeDelta = new Vector2(ruleW, 4f);
        AudioFx.Play("slam", 0.7f, 0.6f);
        for (float t = 0f; t < hold; t += Time.unscaledDeltaTime) yield return null;
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / 0.6f;
            yield return null;
        }
        Destroy(go);
    }

    public bool AreaCardShowing { get; private set; }

    IEnumerator AreaCard(string place, string line = null)
    {
        AreaCardShowing = true;
        yield return new WaitForSecondsRealtime(fadeInTime + 0.3f);
        var root = fade.transform.parent;
        var go = new GameObject("AreaCard", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(root, false);
        var card = (RectTransform)go.transform;
        card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
        card.anchoredPosition = new Vector2(0f, -210f);
        card.sizeDelta = new Vector2(1400f, 160f);
        var group = go.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        var sp = PixelFont.Render(place, 4);
        var img = MakeImage(card, "Name", new Color(0.95f, 0.91f, 0.82f, 1f));
        img.sprite = sp;
        var nrt = (RectTransform)img.transform;
        nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0.5f);
        float k = Mathf.Clamp(Mathf.Floor(1100f / Mathf.Max(1f, sp.rect.width)), 2f, 7f);
        nrt.sizeDelta = new Vector2(sp.rect.width * k, sp.rect.height * k);
        nrt.anchoredPosition = new Vector2(0f, 14f);
        var rule = MakeImage(card, "Rule", new Color(0.95f, 0.91f, 0.82f, 0.7f));
        var rrt = (RectTransform)rule.transform;
        rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0.5f);
        rrt.anchoredPosition = new Vector2(0f, -32f);
        float w = nrt.sizeDelta.x * 0.7f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime)
        {
            float e = 1f - (1f - t) * (1f - t);
            group.alpha = e;
            rrt.sizeDelta = new Vector2(Mathf.Round(w * e / 4f) * 4f, 3f);
            yield return null;
        }
        group.alpha = 1f; rrt.sizeDelta = new Vector2(w, 3f);
        yield return new WaitForSecondsRealtime(2.4f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { group.alpha = 1f - t; yield return null; }
        Destroy(go);
        if (!string.IsNullOrEmpty(line)) { ShowCaption(line, 3.5f); yield return new WaitForSecondsRealtime(3.5f); }
        AreaCardShowing = false;
    }

    GameObject savingIcon;

    public void ShowSaving()
    {
        if (savingIcon != null) Destroy(savingIcon);
        StartCoroutine(SavingRoutine());
    }

    IEnumerator SavingRoutine()
    {
        var root = fade.transform.parent;
        var go = new GameObject("Saving", typeof(RectTransform), typeof(CanvasGroup));
        savingIcon = go;
        go.transform.SetParent(safeRoot != null ? safeRoot : root, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-36f, 36f);
        rt.sizeDelta = new Vector2(300f, 90f);
        var group = go.GetComponent<CanvasGroup>();
        var lantern = MakeImage(rt, "Lantern", Color.white);
        lantern.sprite = LanternEmblem();
        var lrt = (RectTransform)lantern.transform;
        lrt.anchorMin = lrt.anchorMax = new Vector2(1f, 0.5f);
        lrt.pivot = new Vector2(1f, 0.5f);
        lrt.sizeDelta = new Vector2(13 * 4, 18 * 4);
        var sp = PixelFont.Render("Saving", 4);
        var label = MakeImage(rt, "Label", new Color(0.95f, 0.91f, 0.82f, 1f));
        label.sprite = sp;
        var tr = (RectTransform)label.transform;
        tr.anchorMin = tr.anchorMax = new Vector2(1f, 0.5f);
        tr.pivot = new Vector2(1f, 0.5f);
        tr.anchoredPosition = new Vector2(-70f, 0f);
        tr.sizeDelta = new Vector2(sp.rect.width * 3f, sp.rect.height * 3f);
        for (float t = 0f; t < 1.8f; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Min(1f, t * 4f) * Mathf.Clamp01((1.8f - t) * 3f);
            lantern.color = new Color(1f, 1f, 1f, 0.75f + 0.25f * Mathf.Sin(t * 14f));
            yield return null;
        }
        Destroy(go);
    }

    RectTransform Diamond(Transform parent, Vector2 at, float size, Color color)
    {
        var d = MakeImage(parent, "Diamond", color);
        var rt = (RectTransform)d.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = at;
        rt.sizeDelta = new Vector2(size, size);
        rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var inner = MakeImage(rt, "Core", new Color(1f, 0.95f, 0.75f, 1f));
        var irt = (RectTransform)inner.transform;
        irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
        irt.sizeDelta = new Vector2(size * 0.4f, size * 0.4f);
        return rt;
    }

    static Sprite vignette, lanternEmblem;

    const int BackW = 320, BackH = 180;
    static Sprite titleBackdrop;
    static readonly List<Vector2Int> titleStars = new List<Vector2Int>();
    static Vector2Int BackLantern;

    static Sprite TitleBackdrop()
    {
        if (titleBackdrop != null) return titleBackdrop;
        Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);
        var px = new Color32[BackW * BackH];
        void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < BackW && y < BackH) px[y * BackW + x] = c; }
        Color32 Get(int x, int y) => px[Mathf.Clamp(y, 0, BackH - 1) * BackW + Mathf.Clamp(x, 0, BackW - 1)];
        var rng = new System.Random(11);

        Color32[] sky = { C(12, 12, 28), C(16, 16, 36), C(21, 20, 45), C(28, 26, 55), C(38, 33, 65), C(52, 42, 76) };
        for (int y = 0; y < BackH; y++)
            for (int x = 0; x < BackW; x++)
            {
                float f = Mathf.Clamp01((BackH - 1 - y) / (float)(BackH - 46)) * 5.999f;
                int i = (int)f;
                if (f - i > 0.55f && ((x + y) & 1) == 0) i = Mathf.Min(5, i + 1);
                Set(x, y, sky[i]);
            }
        const int mx = 250, my = 142;
        for (int y = my - 10; y <= my + 10; y++)
            for (int x = mx - 10; x <= mx + 10; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(mx, my));
                float cut = Vector2.Distance(new Vector2(x, y), new Vector2(mx + 4, my + 3));
                if (d <= 9f && cut > 8f) Set(x, y, d > 8f ? C(196, 190, 170) : C(236, 230, 206));
            }
        titleStars.Clear();
        for (int i = 0; i < 60; i++)
        {
            int x = rng.Next(2, BackW - 2), y = rng.Next(78, BackH - 3);
            if (Mathf.Abs(x - mx) < 16 && Mathf.Abs(y - my) < 16) continue;
            if (i % 3 == 0) titleStars.Add(new Vector2Int(x, y));
            else Set(x, y, i % 5 == 0 ? C(150, 146, 170) : C(98, 94, 128));
        }

        int Far(int x) => Mathf.RoundToInt(64 + 7f * Mathf.Sin(x * 0.031f) + 4f * Mathf.Sin(x * 0.083f + 1.3f));
        int Near(int x) => Mathf.RoundToInt(38 + 9f * Mathf.Sin(x * 0.021f + 2.1f) + 4f * Mathf.Sin(x * 0.067f));
        for (int x = 0; x < BackW; x++) for (int y = 0; y <= Far(x); y++) Set(x, y, C(36, 33, 62));
        for (int x = 6; x < BackW; x += rng.Next(9, 20))
        {
            int b = Far(x), h = rng.Next(4, 8);
            for (int k = 0; k < h; k++) { int half = (h - k) / 3; for (int dx = -half; dx <= half; dx++) Set(x + dx, b + k, C(36, 33, 62)); }
        }
        for (int x = 0; x < BackW; x++)
            for (int y = Far(x) - 7; y <= Far(x) + 1; y++)
                if ((x + 2 * y) % 3 == 0) Set(x, y, C(66, 58, 92));

        for (int x = 0; x < BackW; x++) for (int y = 0; y <= Near(x); y++) Set(x, y, C(18, 16, 33));
        foreach (int x in new[] { 14, 22, 31, 140, 151, 158, 205, 214, 268, 279, 290, 304 })
        {
            int b = Near(x), h = 9 + (x * 7) % 8;
            Set(x, b + 1, C(18, 16, 33)); Set(x, b + 2, C(18, 16, 33));
            for (int k = 0; k < h; k++) { int half = (h - k) / 3; for (int dx = -half; dx <= half; dx++) Set(x + dx, b + 2 + k, C(14, 12, 26)); }
        }

        const int lx = 96;
        int g = Near(lx);
        for (int dy = -6; dy <= 6; dy++)
            for (int dx = -9; dx <= 9; dx++)
            {
                int x = lx + dx, y = g + dy;
                if (y <= Near(x) && y > Near(x) - 3 && dx * dx + dy * dy * 2 < 70 && ((x + y) & 1) == 0) Set(x, y, C(70, 46, 48));
            }
        for (int y = g + 1; y <= g + 13; y++) Set(lx, y, C(10, 9, 20));
        for (int x = lx; x <= lx + 4; x++) Set(x, g + 13, C(10, 9, 20));
        for (int y = g + 7; y <= g + 12; y++) { Set(lx + 3, y, C(10, 9, 20)); Set(lx + 5, y, C(10, 9, 20)); }
        Set(lx + 4, g + 12, C(10, 9, 20)); Set(lx + 4, g + 7, C(10, 9, 20));
        for (int y = g + 8; y <= g + 11; y++) Set(lx + 4, y, C(255, 186, 86));
        BackLantern = new Vector2Int(lx + 4, g + 9);
        for (int dy = -5; dy <= 5; dy++)
            for (int dx = -5; dx <= 5; dx++)
            {
                int x = lx + 4 + dx, y = g + 10 + dy;
                if (dx * dx + dy * dy > 4 && dx * dx + dy * dy < 22 && ((x + y) & 1) == 0 && y > Near(x)) Set(x, y, C(86, 58, 64));
            }

        var tex = new Texture2D(BackW, BackH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        return titleBackdrop = Sprite.Create(tex, new Rect(0, 0, BackW, BackH), new Vector2(0.5f, 0.5f), 16f);
    }

    Image hurtEdge;
    float hurtFlash;
    static Sprite edgeGlow;

    static Sprite EdgeGlow()
    {
        if (edgeGlow != null) return edgeGlow;
        const int w = 64, h = 36;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f);
                float d = Mathf.Clamp01(Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * 0.6f + Mathf.Sqrt(dx * dx + dy * dy) * 0.4f);
                float a = Mathf.Clamp01((d - 0.62f) / 0.38f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        return edgeGlow = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
    }

    static Sprite Vignette()
    {
        if (vignette != null) return vignette;
        const int w = 64, h = 36;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f);
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                tex.SetPixel(x, y, Color.Lerp(new Color(0.12f, 0.08f, 0.06f, 1f), new Color(0.02f, 0.02f, 0.03f, 1f), d * d));
            }
        tex.Apply();
        return vignette = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
    }

    static Sprite LanternEmblem()
    {
        if (lanternEmblem != null) return lanternEmblem;
        string[] rows =
        {
            ".....XXX.....",
            "....X...X....",
            ".....XXX.....",
            "...XXXXXXX...",
            "..XGGGGGGGX..",
            "...XXXXXXX...",
            "...XG...GX...",
            "...XGFFFGX...",
            "...XFFWFFX...",
            "...XFWWWFX...",
            "...XFWWWFX...",
            "...XGFWFGX...",
            "...XGFFFGX...",
            "...XG...GX...",
            "..XXXXXXXXX..",
            "..XGGGGGGGX..",
            "...XXXXXXX...",
            ".............",
        };
        int h = rows.Length, w = rows[0].Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char c = rows[h - 1 - y][x];
                Color col = c == 'X' ? new Color(0.14f, 0.08f, 0.04f) : c == 'G' ? new Color(0.92f, 0.7f, 0.3f) : c == 'F' ? new Color(1f, 0.55f, 0.2f) : c == 'W' ? new Color(1f, 0.95f, 0.7f) : new Color(0, 0, 0, 0);
                tex.SetPixel(x, y, col);
            }
        tex.Apply();
        return lanternEmblem = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
    }

    public IEnumerator RollCredits(string title, string madeByLabel, string[] team, string thanks)
    {
        HidePrompt(); HideStep(); HideEnemyBar();
        yield return FadeTo(fade, 1f, 2f, null);
        var root = fade.transform.parent;
        var cream = new Color(0.95f, 0.92f, 0.84f, 1f);

        var c1 = CreditCard(root, "CreditsTitle");
        var em = MakeImage(c1, "Lantern", Color.white);
        em.sprite = LanternEmblem();
        var ert = (RectTransform)em.transform;
        ert.sizeDelta = new Vector2(em.sprite.rect.width, em.sprite.rect.height) * 9f;
        ert.anchoredPosition = new Vector2(0f, 120f);
        var tt = MakeText(c1, "Title", new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(1500, 140), 84, TextAnchor.MiddleCenter);
        tt.text = title; tt.color = Gold;
        yield return ShowCard(c1, 4.2f);

        var c2 = CreditCard(root, "CreditsTeam");
        float top = 60f + team.Length * 42f;
        var lab = MakeText(c2, "Label", new Vector2(0.5f, 0.5f), new Vector2(0f, top), new Vector2(1200, 70), 34, TextAnchor.MiddleCenter);
        lab.text = madeByLabel; lab.color = Gold;
        var line = MakeImage(c2, "Divider", new Color(Gold.r, Gold.g, Gold.b, 0.75f));
        var lrt = (RectTransform)line.transform;
        lrt.sizeDelta = new Vector2(260f, 3f);
        lrt.anchoredPosition = new Vector2(0f, top - 52f);
        for (int i = 0; i < team.Length; i++)
        {
            var n = MakeText(c2, "Name", new Vector2(0.5f, 0.5f), new Vector2(0f, top - 120f - i * 84f), new Vector2(1500, 80), 52, TextAnchor.MiddleCenter);
            n.text = team[i]; n.color = cream;
        }
        yield return ShowCard(c2, 3.2f + team.Length * 0.9f);

        var c3 = CreditCard(root, "CreditsThanks");
        var th = MakeText(c3, "Thanks", new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1500, 100), 52, TextAnchor.MiddleCenter);
        th.text = thanks; th.color = cream;
        var em2 = MakeImage(c3, "Lantern", new Color(1f, 1f, 1f, 0.8f));
        em2.sprite = LanternEmblem();
        var e2 = (RectTransform)em2.transform;
        e2.sizeDelta = new Vector2(em2.sprite.rect.width, em2.sprite.rect.height) * 4f;
        e2.anchoredPosition = new Vector2(0f, -90f);
        yield return ShowCard(c3, 3.4f);

        endCard.text = "The End";
        endCard.gameObject.SetActive(true);
    }

    RectTransform CreditCard(Transform root, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(root, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.zero;
        go.GetComponent<CanvasGroup>().alpha = 0f;
        return rt;
    }

    IEnumerator ShowCard(RectTransform card, float hold)
    {
        var g = card.GetComponent<CanvasGroup>();
        Vector2 basePos = new Vector2(0f, -14f);
        float total = 1.2f + hold + 1.1f, t = 0f;
        bool hurry = false;
        while (t < total)
        {
            if (!hurry && t > 1.2f + 0.8f && Input.anyKeyDown) { hurry = true; t = Mathf.Max(t, 1.2f + hold); }
            t += Time.unscaledDeltaTime;
            float a = t < 1.2f ? t / 1.2f : t > 1.2f + hold ? 1f - (t - 1.2f - hold) / 1.1f : 1f;
            g.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(a));
            card.anchoredPosition = basePos + new Vector2(0f, 28f * Mathf.Clamp01(t / total));
            yield return null;
        }
        Destroy(card.gameObject);
        yield return new WaitForSecondsRealtime(0.35f);
    }

    IEnumerator MovementTutorial()
    {
        yield return new WaitForSecondsRealtime(fadeInTime);
        var player = GameObject.FindWithTag("Player");
        ShowStep(movementText);
        Vector3 start = player != null ? player.transform.position : Vector3.zero;
        while (player != null && Vector3.Distance(player.transform.position, start) < 1f) yield return null;
        yield return FadeText(tutorial, 0.5f);
        HideStep();
        if (!string.IsNullOrEmpty(runHint))
        {
            ShowStep(runHint);
            yield return new WaitForSecondsRealtime(2.5f);
            yield return FadeText(tutorial, 0.5f);
            HideStep();
        }
    }

    IEnumerator CaptionRoutine(string text, float seconds)
    {
        caption.text = text;
        caption.color = Color.white;
        caption.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(seconds);
        yield return FadeText(caption, 0.6f);
        caption.gameObject.SetActive(false);
    }

    Image dialogueImg, plateImg, portraitBackdrop, portraitFrameImg;

    struct Voice { public Color panel, name, backdrop; public float pitch, volume; }

    static Voice VoiceFor(string speaker)
    {
        string s = (speaker ?? "").ToLowerInvariant();
        if (s.Contains("sporeling") || s.Contains("guardian") || s.Contains("warden"))
            return new Voice { panel = Color.white, name = new Color(0.55f, 0.12f, 0.09f), backdrop = new Color(0.42f, 0.2f, 0.2f), pitch = s.Contains("guardian") ? 0.5f : s.Contains("warden") ? 0.62f : 0.72f, volume = 0.55f };
        if (s.Contains("ghost"))
            return new Voice { panel = Color.white, name = new Color(0.14f, 0.28f, 0.47f), backdrop = new Color(0.2f, 0.3f, 0.44f), pitch = 1.3f, volume = 0.32f };
        if (s.Contains("stone") || s.Contains("journal") || s.Contains("note") || s.Contains("altar") || s.Contains("lever") || s.Contains("sign") || s.Contains("pedestal") || s.Contains("crow") || s.Contains("chest"))
            return new Voice { panel = Color.white, name = new Color(0.35f, 0.27f, 0.18f), backdrop = new Color(0.78f, 0.7f, 0.56f), pitch = 1.05f, volume = 0.22f };
        int h = 0; foreach (char c in s) h = h * 31 + c;
        float pitch = s.Contains("elder") ? 0.78f : 0.9f + (Mathf.Abs(h) % 6) * 0.06f;
        Color[] tints = { new Color(0.55f, 0.66f, 0.5f), new Color(0.5f, 0.6f, 0.72f), new Color(0.74f, 0.6f, 0.46f), new Color(0.66f, 0.54f, 0.68f), new Color(0.72f, 0.68f, 0.46f) };
        var back = s.Contains("elder") ? new Color(0.6f, 0.5f, 0.38f) : tints[Mathf.Abs(h) % tints.Length];
        return new Voice { panel = Color.white, name = new Color(0.29f, 0.18f, 0.1f), backdrop = back, pitch = pitch, volume = 0.45f };
    }

    Voice voice;

    static readonly Dictionary<Sprite, Sprite> closeUps = new Dictionary<Sprite, Sprite>();

    static Sprite CloseUp(Sprite s)
    {
        if (s == null) return null;
        if (closeUps.TryGetValue(s, out var done) && done != null) return done;
        Sprite result = s;
        var tr = s.rect;
        int w = Mathf.RoundToInt(tr.width), h = Mathf.RoundToInt(tr.height);
        var alpha = s.packed ? null : ReadAlpha(s.texture, Mathf.RoundToInt(tr.x), Mathf.RoundToInt(tr.y), w, h);
        if (alpha != null)
        {
            bool A(int x, int y) => x >= 0 && x < w && y >= 0 && y < h && alpha[(h - 1 - y) * w + x];
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                if (A(x, y)) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            int bw = x1 - x0 + 1, bh = y1 - y0 + 1;
            if (x1 >= 0 && bw >= 4 && bh >= 4)
            {
                float cx = (x0 + x1 + 1) * 0.5f, top; int side;
                if (bh > bw * 1.15f || bh >= 20)
                {
                    int ye = Mathf.RoundToInt(y0 + bh * 0.6f), best = int.MinValue;
                    for (int c2 = 2 * x0; c2 <= 2 * (x1 + 1); c2++)
                    {
                        int sc = 0;
                        for (int y = y0; y <= ye; y++) for (int x = x0; x <= x1; x++)
                            if (A(x, y)) sc += A(c2 - 1 - x, y) ? 1 : -1;
                        if (sc > best) { best = sc; cx = c2 * 0.5f; }
                    }
                    side = Mathf.RoundToInt(bh * 0.55f); top = y0 - 1;
                }
                else { side = Mathf.Max(bw, bh); top = (y0 + y1 + 1) * 0.5f - side * 0.5f; }
                int lim = Mathf.Min(w, h);
                side = Mathf.Min(side, lim);
                bool whole = Mathf.Approximately(cx % 1f, 0f);
                if ((side % 2 == 0) != whole) side += side < lim ? 1 : -1;
                int rx = Mathf.RoundToInt(Mathf.Clamp(cx - side * 0.5f, 0, w - side));
                int ry = Mathf.RoundToInt(Mathf.Clamp(top, 0, h - side));
                result = Sprite.Create(s.texture, new Rect(tr.x + rx, tr.y + (h - ry - side), side, side),
                    new Vector2(0.5f, 0.5f), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                result.name = s.name + "_closeup";
            }
        }
        closeUps[s] = result;
        return result;
    }

    static Sprite PortraitFor(Sprite face)
    {
        if (face == null) return null;
        string tex = face.texture != null ? face.texture.name : face.name;
        if (tex.StartsWith("npc_"))
        {
            var bust = PixelIcons.Art("portrait_" + tex.Substring(4));
            if (bust != null) return bust;
        }
        return CloseUp(face);
    }

    static readonly Dictionary<Texture2D, Color32[]> texPixels = new Dictionary<Texture2D, Color32[]>();

    static bool[] ReadAlpha(Texture2D tex, int rx, int ry, int w, int h)
    {
        if (tex == null || w <= 0 || h <= 0) return null;
        if (!texPixels.TryGetValue(tex, out var px))
        {
            try
            {
                if (tex.isReadable) px = tex.GetPixels32();
                else
                {
                    var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    var prev = RenderTexture.active;
                    Graphics.Blit(tex, rt);
                    RenderTexture.active = rt;
                    var copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                    copy.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                    copy.Apply();
                    RenderTexture.active = prev;
                    RenderTexture.ReleaseTemporary(rt);
                    px = copy.GetPixels32();
                    UnityEngine.Object.Destroy(copy);
                }
            }
            catch { px = null; }
            texPixels[tex] = px;
        }
        if (px == null) return null;
        var a = new bool[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            int tx = rx + x, ty = ry + y;
            if (tx < tex.width && ty < tex.height) a[y * w + x] = px[ty * tex.width + tx].a > 10;
        }
        return a;
    }

    const string GoldHex = "#A8381E";
    static readonly System.Text.RegularExpressions.Regex KeyWords = new System.Text.RegularExpressions.Regex(
        @"\b(Cursed Land|Old Graveyard|Flying Islands|Shrine Lanterns?(?: I{1,3}\b)?|three lanterns|Lantern Warden|waystone|crypt)\b");

    static string Highlight(string line)
    {
        if (string.IsNullOrEmpty(line) || line.Contains("<")) return line;
        return KeyWords.Replace(line, m => "<color=" + GoldHex + ">" + m.Value + "</color>");
    }

    static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s ?? "", "<.*?>", "");

    static string Reveal(string rich, int n)
    {
        var sb = new System.Text.StringBuilder();
        int shown = 0, open = 0;
        for (int i = 0; i < rich.Length; i++)
        {
            if (rich[i] == '<')
            {
                int end = rich.IndexOf('>', i);
                if (end > i)
                {
                    string tag = rich.Substring(i, end - i + 1);
                    if (tag.StartsWith("<color")) { if (shown >= n) break; open++; }
                    else if (tag == "</color>") open--;
                    sb.Append(tag); i = end; continue;
                }
            }
            if (shown >= n) break;
            sb.Append(rich[i]); shown++;
        }
        for (; open > 0; open--) sb.Append("</color>");
        return sb.ToString();
    }

    const string KeyNames = @"[A-Z0-9]|TAB|Tab|SHIFT|Shift|SPACE|Space|CTRL|Ctrl|ESC|Esc|ENTER|Enter|ATTACK|USE|ROLL|LIGHT|BLOCK|RUN|BAG";

    public static string Keycaps(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        string Caps(string keys)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char k in keys.Replace(" ", "")) { if (sb.Length > 0) sb.Append(' '); sb.Append("<color=#F2C462><key>").Append(k).Append("</key></color>"); }
            return sb.ToString();
        }
        s = System.Text.RegularExpressions.Regex.Replace(s, @"<color=#?[0-9A-Fa-f]{6}>((?:[A-Z0-9] )+[A-Z0-9])</color>", m => Caps(m.Groups[1].Value));
        s = System.Text.RegularExpressions.Regex.Replace(s, @"\bWASD\b", m => Caps("WASD"));
        s = System.Text.RegularExpressions.Regex.Replace(s, @"<color=#?[0-9A-Fa-f]{6}>(" + KeyNames + @")</color>", "<color=#F2C462><key>$1</key></color>");
        s = System.Text.RegularExpressions.Regex.Replace(s, @"\b(Press|press|Hold|hold|Tap|tap)\s+(" + KeyNames + @")\b", "$1 <color=#F2C462><key>$2</key></color>");
        return s;
    }

    void OpenBox(string speaker, Sprite face)
    {
        voice = VoiceFor(speaker);
        if (dialogueImg != null) dialogueImg.color = voice.panel;
        if (plateImg != null) plateImg.color = voice.panel;
        if (portraitFrameImg != null) portraitFrameImg.color = voice.panel;
        if (portraitBackdrop != null) portraitBackdrop.color = voice.backdrop;
        speakerName.color = PixelIcons.Art("frame_tag") != null ? new Color(0.98f, 0.93f, 0.81f, 1f) : voice.name;
        bool named = !string.IsNullOrEmpty(speaker);
        speakerName.text = speaker;
        namePlate.gameObject.SetActive(named);
        if (named) namePlate.sizeDelta = new Vector2(Mathf.Max(220f, PixelTextView.Measure(speakerName).x + 84f), 68f);
        portrait.sprite = PortraitFor(face);
        portrait.transform.parent.gameObject.SetActive(face != null);
        bodyRect.anchoredPosition = face != null ? bodyHome : new Vector2(64, bodyHome.y);
        bodyRect.sizeDelta = new Vector2(face != null ? 1190f : 1430f, bodyRect.sizeDelta.y);
        namePlate.anchoredPosition = new Vector2(face != null ? 286f : 54f, 0f);
        if (!dialoguePanel.activeSelf) StartCoroutine(PopIn());
    }

    IEnumerator PopIn()
    {
        var rt = (RectTransform)dialoguePanel.transform;
        var home = new Vector2(0f, 36f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.16f)
        {
            float e = 1f - (1f - t) * (1f - t);
            dialogueGroup.alpha = e;
            rt.anchoredPosition = home + new Vector2(0f, Mathf.Round(-28f * (1f - e) / 4f) * 4f);
            rt.localScale = new Vector3(0.97f + 0.03f * e, 0.9f + 0.1f * e, 1f);
            yield return null;
        }
        dialogueGroup.alpha = 1f;
        rt.anchoredPosition = home;
        rt.localScale = Vector3.one;
    }

    void BobArrow() => nextArrow.anchoredPosition = new Vector2(-46f, 34f + Mathf.Round(Mathf.Sin(Time.unscaledTime * 7f) * 5f));

    IEnumerator DialogueRoutine(string speaker, Sprite face, string[] lines, Action onDone, bool stutter)
    {
        DialogueOpen = true;
        AudioFx.Story(true);
        OpenBox(speaker, face);
        Vector2 home = bodyRect.anchoredPosition;
        dialoguePanel.SetActive(true);

        var talker = (RectTransform)portrait.transform;
        foreach (var raw in lines)
        {
            string line = Highlight(TouchControls.Adapt(raw));
            string plain = StripTags(line);
            body.text = "";
            hint.gameObject.SetActive(false);
            yield return null;
            for (int i = 1; i <= plain.Length; i++)
            {
                body.text = Reveal(line, i);
                char ch = plain[i - 1];
                if (i % 2 == 0 && ch != ' ') AudioFx.Play("blip", voice.pitch * UnityEngine.Random.Range(0.96f, 1.04f), voice.volume);
                talker.anchoredPosition = new Vector2(0f, (i / 3) % 2 == 0 ? 4f : 0f);
                if (stutter) bodyRect.anchoredPosition = home + UnityEngine.Random.insideUnitCircle * 5f;
                if (AdvancePressed() || FastForward || GameOptions.TextDelay <= 0f) { body.text = line; break; }
                float wait = 0.03f;
                bool more = i < plain.Length;
                bool ellipsis = ch == '.' && i >= 3 && plain[i - 2] == '.' && plain[i - 3] == '.' && (!more || plain[i] != '.');
                if (stutter && (ch == '-' || ch == '.')) wait = 0.12f;
                else if (more && ellipsis) wait = 0.42f;
                else if (more && ch == '.' && plain[i] == '.') wait = 0.06f;
                else if (more && ch == '-' && i >= 2 && plain[i - 2] == ' ') wait = 0.22f;
                else if (more && (ch == '.' || ch == '!' || ch == '?')) wait = 0.24f;
                else if (more && (ch == ',' || ch == ';' || ch == ':')) wait = 0.1f;
                yield return new WaitForSecondsRealtime(wait * GameOptions.TextDelay);
            }
            talker.anchoredPosition = Vector2.zero;
            hint.gameObject.SetActive(true);
            yield return null;
            float shownAt = Time.unscaledTime;
            while (!AdvancePressed() && !(FastForward && Time.unscaledTime - shownAt > 0.12f))
            {
                BobArrow();
                if (stutter) bodyRect.anchoredPosition = home + UnityEngine.Random.insideUnitCircle * 3f;
                yield return null;
            }
            bodyRect.anchoredPosition = home;
        }

        dialoguePanel.SetActive(false);
        DialogueOpen = false;
        DialogueClosedFrame = Time.frameCount;
        AudioFx.Story(false);
        onDone?.Invoke();
    }

    IEnumerator ChoiceRoutine(string speaker, Sprite face, string question, string[] options, Action<int> onChosen)
    {
        DialogueOpen = true;
        AudioFx.Story(true);
        OpenBox(speaker, face);
        body.text = Highlight(TouchControls.Adapt(question));
        hint.gameObject.SetActive(false);
        choices.gameObject.SetActive(false);
        dialoguePanel.SetActive(true);

        int n = options.Length, sel = 0;
        var root = dialoguePanel.transform.parent;
        var pills = new List<Pill>();
        var homes = new List<Vector2>();
        for (int i = 0; i < n; i++)
        {
            var p = MakePill(root, "Choice" + (i + 1));
            p.rt.anchorMin = p.rt.anchorMax = new Vector2(0.5f, 0f);
            SetPill(p, (i + 1).ToString(), options[i]);
            p.shownAt = Time.unscaledTime + i * 0.05f;
            pills.Add(p);
            homes.Add(new Vector2(230f, 400f + (n - 1 - i) * 86f));
        }
        Vector3 lastMouse = Input.mousePosition;
        var cursorImg = MakeImage(root, "ChoiceCursor", Color.white);
        cursorImg.sprite = PixelIcons.NextArrow;
        var cursor = (RectTransform)cursorImg.transform;
        cursor.sizeDelta = new Vector2(36, 24);
        cursor.localRotation = Quaternion.Euler(0f, 0f, 90f);
        yield return null;
        while (true)
        {
            cursor.SetParent(pills[sel].rt, false);
            cursor.anchorMin = cursor.anchorMax = new Vector2(0f, 0.5f);
            cursor.anchoredPosition = new Vector2(-30f + Mathf.Round(Mathf.Sin(Time.unscaledTime * 8f) * 4f), 0f);
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Pad.NavY < 0) sel = (sel - 1 + n) % n;
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow) || Pad.NavY > 0) sel = (sel + 1) % n;
            bool picked = false;
            for (int i = 0; i < Mathf.Min(n, 9); i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { sel = i; picked = true; }
            bool moved = (Input.mousePosition - lastMouse).sqrMagnitude > 1f;
            lastMouse = Input.mousePosition;
            for (int i = 0; i < n; i++)
                if (Over(pills[i]))
                {
                    if (moved && sel != i) { sel = i; AudioFx.Play("menu", 1.3f, 0.35f); }
                    if (Input.GetMouseButtonDown(0)) { sel = i; picked = true; }
                }
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Pad.Confirm) picked = true;
            if (AutoPlay) { sel = Mathf.Clamp(AutoChoice, 0, n - 1); picked = true; }
            for (int i = 0; i < n; i++) StylePill(pills[i], homes[i], i == sel);

            if (picked) break;
            yield return null;
        }

        AudioFx.Play("menu");
        foreach (var p in pills) Destroy(p.rt.gameObject);
        dialoguePanel.SetActive(false);
        DialogueOpen = false;
        DialogueClosedFrame = Time.frameCount;
        AudioFx.Story(false);
        yield return null;
        onChosen?.Invoke(sel);
    }

    public static int DialogueClosedFrame = -10;

    static bool FastForward => AutoPlay || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) || Pad.FastForwardHeld;

    static bool AdvancePressed() =>
        Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0) || Pad.Confirm;

    IEnumerator FadeTo(Image img, float target, float time, Action done)
    {
        img.gameObject.SetActive(true);
        Color c = img.color;
        float start = c.a;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            img.color = new Color(c.r, c.g, c.b, Mathf.Lerp(start, target, t / time));
            yield return null;
        }
        img.color = new Color(c.r, c.g, c.b, target);
        if (target <= 0f) img.gameObject.SetActive(false);
        done?.Invoke();
    }

    IEnumerator FadeText(Text t, float time)
    {
        Color c = t.color;
        for (float k = 0f; k < time; k += Time.unscaledDeltaTime)
        {
            t.color = new Color(c.r, c.g, c.b, Mathf.Lerp(c.a, 0f, k / time));
            yield return null;
        }
        t.color = new Color(c.r, c.g, c.b, 1f);
    }

    int shownHealth = -1;

    void UpdateHealth(int health, int max)
    {
        while (healthCells.Count < max)
        {
            var cell = new GameObject("Heart", typeof(RectTransform), typeof(Image), typeof(Shadow));
            cell.transform.SetParent(healthRoot.transform, false);
            var rt = (RectTransform)cell.transform;
            rt.sizeDelta = new Vector2(56, 52);
            var sh = cell.GetComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
            sh.effectDistance = new Vector2(3, -4);
            var img = cell.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            healthCells.Add(img);
        }
        for (int i = 0; i < healthCells.Count; i++)
        {
            healthCells[i].gameObject.SetActive(i < max);
            healthCells[i].sprite = i < health ? PixelIcons.HeartFull : PixelIcons.HeartEmpty;
            healthCells[i].color = Color.white;
        }
        if (shownHealth >= 0 && health < shownHealth) hurtFlash = 0.55f;
        if (shownHealth >= 0)
        {
            for (int i = health; i < Mathf.Min(shownHealth, healthCells.Count); i++) StartCoroutine(HeartPop(healthCells[i], true));
            for (int i = shownHealth; i < Mathf.Min(health, healthCells.Count); i++) StartCoroutine(HeartPop(healthCells[i], false));
        }
        shownHealth = health;
    }

    IEnumerator HeartPop(Image heart, bool lost)
    {
        var rt = (RectTransform)heart.transform;
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.35f;
            rt.localScale = Vector3.one * (1f + (lost ? 0.45f : 0.3f) * (1f - k));
            heart.color = lost ? Color.Lerp(new Color(1f, 1f, 1f, 1f) * 2f, Color.white, k) : Color.white;
            if (lost) rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * 30f) * 12f * (1f - k));
            yield return null;
        }
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        heart.color = Color.white;
    }

    void BuildUI()
    {
        var canvasGo = new GameObject("PrologueCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var root = canvasGo.transform;

        var tint = MakeImage(root, "Tint", screenTint);
        Stretch((RectTransform)tint.transform);
        tint.gameObject.SetActive(screenTint.a > 0f);

        hurtEdge = MakeImage(root, "HurtEdge", new Color(1f, 1f, 1f, 0f));
        hurtEdge.sprite = EdgeGlow();
        Stretch((RectTransform)hurtEdge.transform);

        healthRoot = new GameObject("Health", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(Outline));
        healthRoot.transform.SetParent(root, false);
        var hrt = (RectTransform)healthRoot.transform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(0f, 1f);
        hrt.pivot = new Vector2(0f, 1f);
        hrt.anchoredPosition = new Vector2(26, -26);
        hrt.sizeDelta = new Vector2(520, 64);
        healthRoot.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        var hl = healthRoot.GetComponent<HorizontalLayoutGroup>();
        hl.padding = new RectOffset(6, 6, 6, 6);
        hl.spacing = 4;
        hl.childForceExpandWidth = hl.childForceExpandHeight = false;
        hl.childControlWidth = hl.childControlHeight = false;
        healthOutline = healthRoot.GetComponent<Outline>();
        healthOutline.effectDistance = new Vector2(6, 6);
        healthOutline.useGraphicAlpha = false;
        healthOutline.effectColor = new Color(0, 0, 0, 0);
        healthRoot.SetActive(false);

        enemyRoot = new GameObject("EnemyBar", typeof(RectTransform));
        enemyRoot.transform.SetParent(root, false);
        var ert = (RectTransform)enemyRoot.transform;
        ert.anchorMin = ert.anchorMax = new Vector2(0.5f, 1f);
        ert.pivot = new Vector2(0.5f, 1f);
        ert.anchoredPosition = new Vector2(0, -40);
        ert.sizeDelta = new Vector2(900, 90);
        enemyName = MakeText(enemyRoot.transform, "Name", new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(900, 50), 36, TextAnchor.MiddleCenter);
        enemyName.color = Gold;
        var back = MakeImage(enemyRoot.transform, "Back", new Color(0.11f, 0.09f, 0.15f, 0.9f));
        var brt = (RectTransform)back.transform;
        brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 0f); brt.pivot = new Vector2(0.5f, 0f);
        brt.anchoredPosition = Vector2.zero; brt.sizeDelta = new Vector2(0, 30);
        var trail = MakeImage(back.transform, "Trail", new Color(1f, 0.86f, 0.72f, 1f));
        enemyTrail = (RectTransform)trail.transform;
        enemyTrail.anchorMin = Vector2.zero; enemyTrail.anchorMax = Vector2.one;
        enemyTrail.offsetMin = new Vector2(4, 4); enemyTrail.offsetMax = new Vector2(-4, -4);
        var fill = MakeImage(back.transform, "Fill", new Color(0.78f, 0.23f, 0.35f, 1f));
        enemyFill = (RectTransform)fill.transform;
        enemyFill.anchorMin = Vector2.zero; enemyFill.anchorMax = Vector2.one;
        enemyFill.offsetMin = new Vector2(4, 4); enemyFill.offsetMax = new Vector2(-4, -4);
        enemyRoot.SetActive(false);

        timer = MakeText(root, "Timer", new Vector2(0.5f, 1f), new Vector2(0, -160), new Vector2(600, 60), 40, TextAnchor.MiddleCenter);
        timer.color = Gold;
        timer.gameObject.SetActive(false);

        tutorial = MakeText(root, "Tutorial", new Vector2(0.5f, 0f), new Vector2(0, 432), new Vector2(1500, 80), 44, TextAnchor.MiddleCenter);
        prompt = MakeText(root, "Prompt", new Vector2(0.5f, 0f), new Vector2(0, 230), new Vector2(900, 70), 40, TextAnchor.MiddleCenter);
        caption = MakeText(root, "Caption", new Vector2(0.5f, 0f), new Vector2(0, CaptionLow), new Vector2(1400, 90), 48, TextAnchor.MiddleCenter);
        prompt.color = new Color(0, 0, 0, 0);
        interactPill = MakePill(root, "InteractButton");
        interactPill.rt.gameObject.SetActive(false);
        tutorial.gameObject.SetActive(false);
        prompt.gameObject.SetActive(false);
        caption.gameObject.SetActive(false);

        var panelImg = MakeImage(root, "Dialogue", Color.white);
        dialogueImg = panelImg;
        panelImg.sprite = PixelIcons.Art("frame_dialog") ?? PixelIcons.ParchmentPanel; panelImg.type = Image.Type.Sliced;
        dialoguePanel = panelImg.gameObject;
        dialogueGroup = dialoguePanel.AddComponent<CanvasGroup>();
        dialogueGroup.blocksRaycasts = false; dialogueGroup.interactable = false;
        var prt = (RectTransform)dialoguePanel.transform;
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = new Vector2(0.5f, 0f);
        prt.anchoredPosition = new Vector2(0, 36);
        prt.sizeDelta = new Vector2(1560, 300);

        var portraitFrame = MakeImage(dialoguePanel.transform, "PortraitFrame", Color.white);
        portraitFrame.sprite = PixelIcons.Art("frame_portrait") ?? PixelIcons.ParchmentPanel; portraitFrame.type = Image.Type.Sliced;
        var pfr = (RectTransform)portraitFrame.transform;
        pfr.anchorMin = pfr.anchorMax = new Vector2(0f, 0.5f);
        pfr.pivot = new Vector2(0f, 0.5f);
        pfr.anchoredPosition = new Vector2(48, 0);
        pfr.sizeDelta = new Vector2(208, 208);
        var backdrop = MakeImage(portraitFrame.transform, "Backdrop", new Color(0.36f, 0.31f, 0.47f, 1f));
        portraitBackdrop = backdrop; portraitFrameImg = portraitFrame;
        var bdr = (RectTransform)backdrop.transform;
        bdr.anchorMin = Vector2.zero; bdr.anchorMax = Vector2.one; bdr.offsetMin = new Vector2(24, 24); bdr.offsetMax = new Vector2(-24, -24);
        portrait = MakeImage(portraitFrame.transform, "Portrait", Color.white);
        var pr = (RectTransform)portrait.transform;
        pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = new Vector2(24, 24); pr.offsetMax = new Vector2(-24, -24);
        portrait.preserveAspect = true;

        var plate = MakeImage(dialoguePanel.transform, "NamePlate", Color.white);
        plate.sprite = PixelIcons.Art("frame_tag") ?? PixelIcons.ParchmentPanel; plate.type = Image.Type.Sliced;
        namePlate = (RectTransform)plate.transform;
        plateImg = plate;
        namePlate.anchorMin = namePlate.anchorMax = new Vector2(0f, 1f);
        namePlate.pivot = new Vector2(0f, 0.5f);
        namePlate.anchoredPosition = new Vector2(286, 0);
        namePlate.sizeDelta = new Vector2(300, 68);
        speakerName = MakeText(namePlate, "Name", new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(900, 60), 36, TextAnchor.MiddleCenter);
        speakerName.color = new Color(0.29f, 0.18f, 0.1f, 1f);
        speakerName.GetComponent<Shadow>().enabled = false;
        speakerName.horizontalOverflow = HorizontalWrapMode.Overflow;

        body = MakeText(dialoguePanel.transform, "Body", new Vector2(0f, 1f), new Vector2(300, -64), new Vector2(1190, 190), 40, TextAnchor.UpperLeft);
        body.color = Ink;
        body.GetComponent<Shadow>().enabled = false;
        body.lineSpacing = 1.15f;
        bodyRect = (RectTransform)body.transform;
        bodyRect.pivot = new Vector2(0f, 1f);
        bodyHome = bodyRect.anchoredPosition;
        hint = MakeText(dialoguePanel.transform, "Hint", new Vector2(1f, 0f), new Vector2(-40, 25), new Vector2(400, 40), 28, TextAnchor.LowerRight);
        ((RectTransform)hint.transform).pivot = new Vector2(1f, 0f);
        hint.text = TouchControls.Enabled ? "" : "hold Ctrl to skip";
        hint.fontSize = 22;
        hint.color = new Color(0.45f, 0.34f, 0.24f, 0.85f);
        hint.GetComponent<Shadow>().enabled = false;
        var arrowImg = MakeImage(hint.transform, "NextArrow", Color.white);
        arrowImg.sprite = PixelIcons.NextArrow;
        nextArrow = (RectTransform)arrowImg.transform;
        nextArrow.SetParent(dialoguePanel.transform, false);
        nextArrow.SetParent(hint.transform, true);
        nextArrow.anchorMin = nextArrow.anchorMax = new Vector2(1f, 0f);
        nextArrow.sizeDelta = new Vector2(36, 24);
        choices = MakeText(dialoguePanel.transform, "Choices", new Vector2(0f, 1f), new Vector2(300, -150), new Vector2(1140, 140), 36, TextAnchor.UpperLeft);
        ((RectTransform)choices.transform).pivot = new Vector2(0f, 1f);
        choices.supportRichText = true;
        choices.gameObject.SetActive(false);
        dialoguePanel.SetActive(false);

        flash = MakeImage(root, "Flash", new Color(1, 1, 1, 0));
        Stretch((RectTransform)flash.transform);
        flash.gameObject.SetActive(false);
        fade = MakeImage(root, "Fade", new Color(0.06f, 0.05f, 0.09f, 1f));
        Stretch((RectTransform)fade.transform);

        endCard = MakeText(root, "EndCard", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 200), 72, TextAnchor.MiddleCenter);
        endCard.color = Gold;
        endCard.gameObject.SetActive(false);

        safeRoot = SafeArea.Wrap(root, healthRoot.transform, enemyRoot.transform, timer.transform, tutorial.transform, caption.transform, dialoguePanel.transform);
    }
    RectTransform safeRoot;

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    class Pill
    {
        public RectTransform rt;
        public Image bg, key;
        public Text label, keyText;
        public Outline edge;
        public float shownAt;
    }

    static readonly Color PillIdle = new Color(0.23f, 0.16f, 0.1f, 1f);
    static readonly Color PillHot = new Color(0.62f, 0.2f, 0.1f, 1f);
    static readonly Color Ink = new Color(0.23f, 0.157f, 0.1f, 1f);
    static readonly Color TipInk = new Color(0.95f, 0.92f, 0.84f, 1f), TipDone = new Color(0.72f, 0.93f, 0.6f, 1f);
    const float GemRoom = 44f;
    Image stepGem;

    Pill MakePill(Transform parent, string name)
    {
        var p = new Pill();
        p.bg = MakeImage(parent, name, Color.white);
        p.bg.sprite = PixelIcons.ParchmentPanel; p.bg.type = Image.Type.Sliced;
        p.rt = (RectTransform)p.bg.transform;
        p.rt.anchorMin = p.rt.anchorMax = new Vector2(0.5f, 0.5f);
        p.rt.pivot = new Vector2(0f, 0.5f);
        p.rt.sizeDelta = new Vector2(500f, 70f);
        p.edge = p.bg.gameObject.AddComponent<Outline>();
        p.edge.effectDistance = new Vector2(3, 3); p.edge.useGraphicAlpha = false;
        p.edge.effectColor = new Color(0.88f, 0.69f, 0.31f, 0.55f);
        p.key = MakeImage(p.rt, "Key", new Color(0.47f, 0.31f, 0.17f, 1f));
        var krt = (RectTransform)p.key.transform;
        krt.anchorMin = krt.anchorMax = new Vector2(0f, 0.5f); krt.pivot = new Vector2(0f, 0.5f);
        krt.anchoredPosition = new Vector2(12f, 0f); krt.sizeDelta = new Vector2(46f, 46f);
        p.keyText = MakeText(krt, "KeyText", new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(46f, 46f), 30, TextAnchor.MiddleCenter);
        p.keyText.color = new Color(0.98f, 0.93f, 0.82f, 1f);
        p.keyText.GetComponent<Shadow>().enabled = false;
        p.label = MakeText(p.rt, "Label", new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(420f, 60f), 34, TextAnchor.MiddleLeft);
        var lrt = (RectTransform)p.label.transform;
        lrt.pivot = new Vector2(0f, 0.5f); lrt.anchoredPosition = new Vector2(74f, 1f);
        p.label.horizontalOverflow = HorizontalWrapMode.Overflow;
        p.label.color = PillIdle;
        p.label.GetComponent<Shadow>().enabled = false;
        return p;
    }

    void SetPill(Pill p, string key, string text)
    {
        p.keyText.text = key;
        p.label.text = text;
        p.rt.sizeDelta = new Vector2(Mathf.Max(320f, PixelTextView.Measure(p.label).x + 110f), 70f);
        p.shownAt = Time.unscaledTime;
    }

    static bool Over(Pill p) => p != null && p.rt.gameObject.activeInHierarchy &&
        RectTransformUtility.RectangleContainsScreenPoint(p.rt, Input.mousePosition, null);

    void StylePill(Pill p, Vector2 home, bool hot)
    {
        float e = Mathf.Clamp01((Time.unscaledTime - p.shownAt) / 0.16f);
        e = 1f - (1f - e) * (1f - e);
        p.rt.anchoredPosition = home + new Vector2(40f * (1f - e) + (hot ? 10f : 0f), 0f);
        p.label.color = hot ? PillHot : PillIdle;
        p.edge.effectColor = hot ? new Color(1f, 0.82f, 0.4f, 1f) : new Color(0.88f, 0.69f, 0.31f, 0.55f);
        p.bg.color = hot ? new Color(1f, 0.92f, 0.78f, 1f) : Color.white;
        var c = p.bg.color; c.a *= e; p.bg.color = c;
    }

    static string PromptLabel(string text)
    {
        string s = System.Text.RegularExpressions.Regex.Replace(text ?? "", @"^\s*(press|hold)\s+\w+\s+(to\s+)?", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Trim();
        if (s.Length == 0) return "Interact";
        return char.ToUpper(s[0]) + s.Substring(1);
    }

    Pill interactPill;
    static readonly Vector2 InteractHome = new Vector2(150f, -40f);

    public bool PointerOverPrompt() => interactPill != null && interactPill.rt.gameObject.activeSelf && Over(interactPill);

    public static bool InteractPressed()
    {
        if (Input.GetKeyDown(KeyCode.E) || Pad.Confirm || TouchControls.InteractDown) return true;
        return Instance != null && Input.GetMouseButtonDown(0) && Instance.PointerOverPrompt();
    }

    void UpdateInteractPill()
    {
        if (interactPill == null) return;
        bool show = prompt.gameObject.activeSelf && prompt.enabled && !DialogueOpen;
        if (show != interactPill.rt.gameObject.activeSelf)
        {
            interactPill.rt.gameObject.SetActive(show);
            if (show) interactPill.shownAt = Time.unscaledTime;
        }
        if (show) StylePill(interactPill, InteractHome, Over(interactPill));
    }

    Image MakeImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    Text MakeText(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
        go.AddComponent<PixelTextView>();
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var sh = go.GetComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.8f);
        sh.effectDistance = new Vector2(3, -3);
        return t;
    }
}
