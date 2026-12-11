using System;
using System.Collections;
using UnityEngine;

public class FightDirector : MonoBehaviour
{
    public BruteEnemy brute;
    public SwordPickup swordPickup;
    public Sprite[] markFrames;

    public float survivalTime = 30f;
    [Range(0f, 1f)] public float phase1HealthFloor = 0.5f;
    public string swordHint = "J / Left Click to slash   -   hold, then release to charge";
    public string markText = "It left a glowing mark... pointing toward the Cursed Land.";
    public string endTitle = "End of the Prologue";
    [TextArea] public string[] endingNarration =
    {
        "The creature was gone. Only the mark remained - pulsing, like a heartbeat.",
        "It pointed east. Past the forest. Past the village. Toward the land the old songs called cursed.",
        "That same night, far away, the light of a shrine lantern flickered... and went out.",
        "And somewhere in that darkness, someone who had once sworn to protect the village watched the last light die... and told himself it was for the best.",
    };
    public string chapterTitle = "CHAPTER  I";
    public string chapterSubtitle = "The Village";
    public string nextScene = "Village";
    public float endCardTime = 3f;

    void Awake()
    {
        if (endingNarration != null)
            for (int i = 0; i < endingNarration.Length; i++)
                if (endingNarration[i] != null && endingNarration[i].EndsWith("... smiled."))
                    endingNarration[i] = "And somewhere in that darkness, someone who had once sworn to protect the village watched the last light die... and told himself it was for the best.";
        swordHint = "<color=#F2C462>Left-click</color> to slash.   Hold and release for a big hit.";
    }

    public void Begin() => StartCoroutine(Run());

    IEnumerator SwordStep(PrologueHUD hud, string text, Action<Action> sub, Action<Action> unsub, Func<bool> over)
    {
        if (over()) yield break;
        bool did = false;
        Action h = () => did = true;
        sub(h);
        if (hud != null) hud.ShowStep(text);
        float shown = 0f;
        while (!over() && shown < 9f && (!did || shown < 1.2f))
        {
            if (hud == null || hud.StepText == text) shown += Time.deltaTime;
            yield return null;
        }
        unsub(h);
        if (hud != null) { if (did) hud.CompleteStep(quick: true); else hud.HideStep(); }
        while (hud != null && hud.Completing) yield return null;
        yield return new WaitForSeconds(0.4f);
    }

    IEnumerator Run()
    {
        AudioFx.Music("boss");
        AudioFx.Story(false);
        var hud = PrologueHUD.Instance;
        var playerGo = GameObject.FindWithTag("Player");
        var player = playerGo != null ? playerGo.GetComponent<PlayerCombat>() : null;
        if (brute == null) yield break;
        if (swordPickup != null) swordPickup.Sleep();

        bool dead = false;
        brute.OnDied += () =>
        {
            dead = true;
            if (player != null) player.ForgiveDeath();
        };
        if (player != null) player.OnDied += () =>
        {
            if (dead) return;
            brute.aiEnabled = false;
            brute.attacksEnabled = false;
        };

        brute.healthFloor = Mathf.CeilToInt(brute.maxHealth * phase1HealthFloor);
        brute.chargeEnabled = true;
        brute.attacksEnabled = true;
        brute.aiEnabled = true;
        if (hud != null)
        {
            hud.ShowEnemyBar(brute.displayName);
            hud.SetEnemyBar((float)brute.Health / brute.maxHealth);
            brute.OnHealthChanged += (h, m) => hud.SetEnemyBar((float)h / m);
            hud.ShowCaption("Your fists barely scratch it...", 2.5f);
        }
        brute.maxHitDamage = 1;
        int punches = 0;
        Action punched = () => punches++;
        if (player != null) player.OnPunchHit += punched;
        for (float t = 0f; t < 5f && punches < 3; t += Time.deltaTime) yield return null;
        if (player != null) player.OnPunchHit -= punched;
        yield return new WaitForSeconds(0.5f);

        bool got = false;
        if (swordPickup != null)
        {
            swordPickup.OnPicked += () => got = true;
            brute.aiEnabled = false;
            brute.attacksEnabled = false;
            PlayerLock.Set(true);
            swordPickup.Wake();
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            Transform back = cam != null ? cam.target : null;
            if (cam != null) { cam.target = swordPickup.transform; cam.ZoomTo(3.8f); }
            AudioFx.Play("seal", 1.2f, 0.8f);
            if (hud != null) hud.ShowCaption("Something glints at the edge of the clearing...", 2.6f);
            yield return new WaitForSeconds(2.2f);
            if (cam != null) { cam.target = back; cam.ZoomTo(6f); }
            yield return new WaitForSeconds(0.6f);
            PlayerLock.Set(false);
            if (hud != null && !got) hud.ShowStep("A <color=#F2C462>sword</color>! Walk over to it to pick it up.");
            while (!got) yield return null;
            if (hud != null) hud.CompleteStep();
            yield return new WaitForSeconds(0.6f);
        }
        else if (player != null) { GameState.Instance.GiveSword(); player.EquipSword(); }

        brute.maxHitDamage = 0;
        brute.healthFloor = Mathf.CeilToInt(brute.maxHealth * 0.2f);
        brute.attacksEnabled = true;
        brute.aiEnabled = true;
        if (hud != null) hud.ShowCaption("Now fight back!", 1.8f);
        var s = GameState.Instance;
        if (player != null)
        {
            yield return SwordStep(hud, "<color=#F2C462>Left-click</color> to slash with your sword.", h => player.OnSlash += h, h => player.OnSlash -= h, () => dead);
            yield return SwordStep(hud, "Slash <color=#F2C462>3 times in a row</color> - the third hit is a powerful finisher.", h => player.OnFinisherSwing += h, h => player.OnFinisherSwing -= h, () => dead);
            yield return SwordStep(hud, "<color=#F2C462>Hold</color> left-click, then let go, for a big charged slash.", h => player.OnChargedSwing += h, h => player.OnChargedSwing -= h, () => dead);
        }
        s.SetFlag("tut_aim"); s.SetFlag("tut_combo"); s.SetFlag("tut_charge");
        brute.healthFloor = 0;
        if (hud != null && !dead) hud.ShowCaption("Finish it!", 1.8f);
        while (!dead) yield return null;

        Vector3 spot = brute.transform.position;
        if (hud != null) hud.HideEnemyBar();
        PlayerLock.Set(true);
        AudioFx.Eerie();
        yield return new WaitForSeconds(1.5f);

        if (markFrames != null && markFrames.Length > 0)
        {
            var mark = new GameObject("GlowingMark");
            mark.transform.position = spot + new Vector3(0f, 0.3f, 0f);
            var sr = mark.AddComponent<SpriteRenderer>();
            sr.sprite = markFrames[0];
            sr.sortingOrder = 2;
            var a = mark.AddComponent<SpriteFrameAnimator>();
            a.frames = markFrames;
            a.fps = 4f;
        }
        var follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (hud != null) hud.Letterbox(true);
        if (follow != null) { follow.ZoomTo(3.6f); follow.Shake(0.06f, 1.2f); }
        if (hud != null) hud.ShowCaption(markText, 3.5f);
        yield return new WaitForSeconds(2.2f);
        if (hud != null) hud.Flash(new Color(0.9f, 0.2f, 0.25f, 0.55f), 1.2f);
        yield return new WaitForSeconds(2f);
        GameState.Instance.SetFlag("prologue_done");
        if (hud != null) yield return hud.StoryEnding(endingNarration, chapterTitle, chapterSubtitle, titleDrop: true, cutscene: "prologue");
        if (string.IsNullOrEmpty(nextScene)) yield break;
        UnityEngine.SceneManagement.SceneManager.LoadScene(nextScene);
    }
}
