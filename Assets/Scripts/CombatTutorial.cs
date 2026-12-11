using System;
using System.Collections;
using UnityEngine;

public class CombatTutorial : MonoBehaviour
{
    public BruteEnemy brute;
    [TextArea] public string freezeText = "You have nothing to fight with... but you can still defend yourself.";
    public string step1 = "1/3   Press SPACE to dodge-roll through its attack";
    public string step2 = "2/3   Press J or Left Click to punch  (short range, low damage)";
    public string step3 = "3/3   This is your health. Don't let it run out.   [E]";
    public float tutorialTelegraphTime = 1.5f;
    public FightDirector director;
    public float normalZoom = 6f;

    public enum Step { NotStarted, Freeze, Dodge, Punch, Health, Done }
    public Step Current { get; private set; } = Step.NotStarted;

    void Awake()
    {
        step1 = "Here it comes! Press <color=#F2C462>SPACE</color> to roll out of the way.";
        step2 = "Your turn. Get close and <color=#F2C462>left-click</color> to punch.";
        step3 = "Those <color=#F2C462>hearts</color> are your life - don't let them run out.";
    }

    public void Begin() { AudioFx.Music("boss"); AudioFx.Story(false); StartCoroutine(Run()); }

    IEnumerator Run()
    {
        var hud = PrologueHUD.Instance;
        var playerGo = GameObject.FindWithTag("Player");
        var player = playerGo != null ? playerGo.GetComponent<PlayerCombat>() : null;
        var cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.ZoomTo(normalZoom);

        Current = Step.Freeze;
        Time.timeScale = 0f;
        bool read = hud == null;
        if (hud != null) hud.PlayDialogue("", null, new[] { freezeText }, () => read = true);
        while (!read) yield return null;
        Time.timeScale = 1f;

        if (hud != null) hud.SetHealthVisible(true);
        if (player != null) { player.canRoll = false; player.canPunch = false; }
        PlayerLock.Set(false);

        Current = Step.Dodge;
        if (hud != null) hud.ShowStep(step1);
        if (player != null) player.canRoll = true;
        float normalTelegraph = brute != null ? brute.telegraphTime : 0.9f;
        bool dodged = false;
        Action<bool> onSlam = hit =>
        {
            if (!hit && player != null && Time.time - player.LastRollTime < tutorialTelegraphTime + 0.6f) dodged = true;
        };
        if (brute != null)
        {
            brute.telegraphTime = tutorialTelegraphTime;
            brute.attacksEnabled = true;
            brute.aiEnabled = true;
            brute.OnSlam += onSlam;
        }
        Action onRoll = () => dodged = true;
        if (player != null) player.OnRoll += onRoll;
        while (!dodged && brute != null) yield return null;
        if (player != null) player.OnRoll -= onRoll;
        if (brute != null) brute.OnSlam -= onSlam;
        yield return new WaitForSeconds(0.5f);
        if (hud != null) hud.CompleteStep();

        Current = Step.Punch;
        if (brute != null) brute.attacksEnabled = false;
        if (player != null) player.canPunch = true;
        if (hud != null) hud.ShowStep(step2);
        bool punched = false;
        Action onHit = () => punched = true;
        if (player != null) player.OnPunchHit += onHit;
        while (!punched && player != null) yield return null;
        if (player != null) player.OnPunchHit -= onHit;
        if (hud != null) { hud.CompleteStep(); hud.ShowCaption("It barely felt that...", 1.8f); }

        Current = Step.Health;
        if (hud != null) { hud.ShowStep(step3); hud.HighlightHealth(true); }
        while (hud != null && hud.StepText != step3) yield return null;
        yield return new WaitForSeconds(2.6f);
        if (hud != null) { hud.HighlightHealth(false); hud.HideStep(); }

        Current = Step.Done;
        if (brute != null) brute.telegraphTime = normalTelegraph;
        if (director != null) { director.Begin(); yield break; }
        if (brute != null)
        {
            brute.telegraphTime = normalTelegraph;
            brute.attacksEnabled = true;
            brute.aiEnabled = true;
            if (hud != null)
            {
                hud.ShowEnemyBar(brute.displayName);
                brute.OnHealthChanged += (h, m) => hud.SetEnemyBar((float)h / m);
            }
        }
        if (hud != null) hud.ShowCaption("Survive!", 2f);
    }
}
