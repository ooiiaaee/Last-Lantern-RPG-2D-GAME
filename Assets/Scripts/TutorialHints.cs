using UnityEngine;

public class TutorialHints : MonoBehaviour
{
    static TutorialHints instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("TutorialHints");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<TutorialHints>();
    }

    static readonly string[] Order = { "tut_aim", "tut_quests", "tut_hotbar", "tut_combo", "tut_charge", "tut_tab", "tut_stamina", "tut_perfect", "tut_potion", "tut_food", "tut_knives", "tut_dash" };

    string current;
    float shownAt, doneAt = -1f, nextAllowed;
    bool sawDialogue, didIt, swungFinisher, swungCharged;
    PlayerCombat hooked;

    void Hook(PlayerCombat pc)
    {
        if (pc == hooked) return;
        if (hooked != null) { hooked.OnFinisherSwing -= Finisher; hooked.OnChargedSwing -= Charged; }
        hooked = pc;
        if (pc != null) { pc.OnFinisherSwing += Finisher; pc.OnChargedSwing += Charged; }
    }
    void Finisher() => swungFinisher = true;
    void Charged() => swungCharged = true;

    static string Text(string id)
    {
        switch (id)
        {
            case "tut_talk": return "<color=#F2C462>Left-click</color> to keep talking.";
            case "tut_aim": return "<color=#F2C462>Left-click</color> to swing toward the mouse. Hold, then let go, to charge.";
            case "tut_hotbar": return "Press <color=#F2C462>1</color>-<color=#F2C462>0</color> or <color=#F2C462>scroll</color> to change what you hold.";
            case "tut_tab": return "Press <color=#F2C462>TAB</color> to open your bag.";
            case "tut_quests": return "Your quest is in the top-right. The gold arrow shows the way.";
            case "tut_potion": return "Low on hearts? Press <color=#F2C462>H</color> to drink a potion.";
            case "tut_food": return "Hurt? Hold food on the hotbar and <color=#F2C462>right-click</color> to eat it.";
            case "tut_knives": return "<color=#F2C462>Right-click</color> to throw a knife at the mouse.";
            case "tut_combo": return "Slash <color=#F2C462>3 times in a row</color> - the third hit is a powerful finisher.";
            case "tut_charge": return "<color=#F2C462>Hold</color> left-click, then let go, for a big charged slash.";
            case "tut_stamina": return "Running and rolling use stamina - the bar over your head. Rest to refill it.";
            case "tut_perfect": return "Roll right as an attack lands: a <color=#F2C462>Perfect Dodge</color> slows time and makes your next hit critical.";
            case "tut_dash": return "New move! Run with <color=#F2C462>SHIFT</color>, then attack to dash-strike.";
            default: return "";
        }
    }

    bool Ready(string id, GameState s, PrologueHUD hud, PlayerCombat pc)
    {
        bool menu = FindFirstObjectByType<GameMenuUI>() != null;
        switch (id)
        {
            case "tut_talk": return hud.DialogueOpen || hud.PromptVisible;
            case "tut_aim": return menu && pc != null && s.hasSword;
            case "tut_hotbar": return menu && s.HasFlag("tut_aim") && s.HasFlag("tut_quests");
            case "tut_tab": return menu && s.HasFlag("tut_hotbar");
            case "tut_quests": return menu && s.HasFlag("prologue_done");
            case "tut_combo": return menu && pc != null && pc.hasSword && s.HasFlag("tut_hotbar");
            case "tut_charge": return menu && pc != null && pc.hasSword && s.HasFlag("tut_combo");
            case "tut_stamina": { var st = pc != null ? pc.GetComponent<Stamina>() : null; return st != null && st.Value < st.max * 0.55f; }
            case "tut_perfect": return menu && pc != null && pc.canRoll && s.HasFlag("tut_combo") && s.HasFlag("tut_quests");
            case "tut_potion": return pc != null && s.potions > 0 && pc.Health < pc.maxHealth;
            case "tut_food": return menu && (s.Count("apple") > 0 || s.Count("bread") > 0) && pc != null && pc.Health > 0 && pc.Health < pc.maxHealth;
            case "tut_knives": return pc != null && s.HasItem("knives");
            case "tut_dash": return pc != null && s.HasFlag("dash_attack");
            default: return false;
        }
    }

    bool Did(string id, GameState s, PrologueHUD hud)
    {
        switch (id)
        {
            case "tut_talk": if (hud.DialogueOpen) sawDialogue = true; return sawDialogue && !hud.DialogueOpen;
            case "tut_aim": return Input.GetMouseButtonDown(0) || TouchControls.AttackDown || Pad.Attack;
            case "tut_hotbar": return Input.mouseScrollDelta.y != 0f || AnyNumberKey();
            case "tut_tab": return s.HasFlag("tut_tab");
            case "tut_potion": return Input.GetKeyDown(KeyCode.H) || Input.GetMouseButtonDown(1) || TouchControls.UseDown || Pad.UseItem;
            case "tut_food": return Input.GetMouseButtonDown(1) || TouchControls.UseDown || Pad.UseItem;
            case "tut_knives": return Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.K) || TouchControls.UseDown || Pad.UseItem;
            case "tut_perfect": return s.HasFlag("perfect_dodged");
            case "tut_combo": return swungFinisher;
            case "tut_charge": return swungCharged;
            default: return false;
        }
    }

    static float Lifetime(string id)
    {
        switch (id)
        {
            case "tut_aim": case "tut_hotbar": return 14f;
            case "tut_tab": return 20f;
            case "tut_potion": case "tut_knives": return 12f;
            case "tut_food": case "tut_perfect": return 8f;
            case "tut_combo": case "tut_charge": return 15f;
            case "tut_stamina": return 6f;
            case "tut_quests": case "tut_dash": return 5f;
            default: return 9999f;
        }
    }

    static bool AnyNumberKey()
    {
        for (int i = 0; i < 10; i++) if (Input.GetKeyDown(KeyCode.Alpha0 + i)) return true;
        return false;
    }

    void Update()
    {
        var hud = PrologueHUD.Instance;
        if (hud == null || !GameState.Exists) { current = null; return; }
        var s = GameState.Instance;
        if (s.HasFlag("prologue_done"))
        {
            if (current != null && hud.StepText == Text(current)) hud.HideStep();
            current = null;
            return;
        }
        var p = GameObject.FindWithTag("Player");
        var pc = p != null ? p.GetComponent<PlayerCombat>() : null;
        Hook(pc);

        if (current != null)
        {
            if (current != "tut_talk" && hud.DialogueOpen) { hud.HideStep(); current = null; return; }
            if (hud.EnemyBarVisible) { if (hud.StepText == Text(current)) hud.HideStep(); current = null; return; }
            float age = Time.unscaledTime - shownAt;
            if (doneAt < 0f && age > 1.2f && Did(current, s, hud)) { doneAt = Time.unscaledTime; didIt = true; }
            if (doneAt < 0f && age > Lifetime(current)) { doneAt = Time.unscaledTime; didIt = false; }
            if (doneAt >= 0f && Time.unscaledTime - doneAt > 0.6f)
            {
                s.SetFlag(current);
                if (hud.StepText == Text(current)) { if (didIt) hud.CompleteStep(); else hud.HideStep(); }
                current = null;
                nextAllowed = Time.unscaledTime + 4f;
            }
            return;
        }
        if (Time.unscaledTime < nextAllowed || hud.StepVisible || hud.Completing || hud.InCutscene() || hud.EnemyBarVisible || hud.AreaCardShowing) return;
        foreach (var id in Order)
        {
            if (s.HasFlag(id)) continue;
            if (id != "tut_talk" && hud.DialogueOpen) continue;
            if (!Ready(id, s, hud, pc)) continue;
            current = id;
            shownAt = Time.unscaledTime;
            doneAt = -1f;
            sawDialogue = false;
            swungFinisher = swungCharged = false;
            hud.ShowStep(Text(id));
            return;
        }
    }
}
