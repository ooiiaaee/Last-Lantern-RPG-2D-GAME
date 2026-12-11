using System.Collections;
using UnityEngine;

public class TalkNPC : Interactable
{
    [TextArea] public string[] lines = { "..." };
    public string changeAfterFlag = "lantern_quest";
    [TextArea] public string[] linesAfterFlag;
    [Header("Asks for an item from your bag (optional)")]
    public string wantItem = "";
    [TextArea] public string wantHint = "";
    public string wantAsk = "";
    [TextArea] public string[] wantThanks;
    public int rewardGold = 0;
    public string rewardItem = "";

    [TextArea] public string[] epilogueLines;

    protected override IEnumerator Interact()
    {
        if (epilogueLines != null && epilogueLines.Length > 0 && State.HasFlag("curse_lifted")) { yield return Say(epilogueLines); yield break; }
        bool handled = false;
        yield return SideQuests.Talk(speakerName, Say, Ask, h => handled = h);
        if (handled) yield break;
        if (DayNight.NightHere && (string.IsNullOrEmpty(wantItem) || State.Count(wantItem) == 0) && Random.value < 0.7f)
        { yield return Say(DayNight.SleepyLine(speakerName)); yield break; }
        string gaveFlag = "gave_" + wantItem + "_" + name + "_" + speakerName;
        if (!string.IsNullOrEmpty(wantItem) && !State.HasFlag(gaveFlag) && State.Count(wantItem) > 0)
        {
            int c = 0;
            yield return Ask(wantAsk, new[] { "Give it", "Not now" }, i => c = i);
            if (c == 0)
            {
                State.UseStack(wantItem);
                State.SetFlag(gaveFlag);
                if (wantThanks != null && wantThanks.Length > 0) yield return Say(wantThanks);
                if (rewardGold > 0) { State.AddGold(rewardGold); AudioFx.Play("coin"); }
                if (rewardItem == "potion") State.AddPotion();
                else if (GameState.IsStack(rewardItem)) State.AddStack(rewardItem, 1);
                else if (rewardItem == "shield") State.GiveShield();
                else if (!string.IsNullOrEmpty(rewardItem)) State.AddItem(rewardItem);
                if (!string.IsNullOrEmpty(rewardItem) || rewardGold > 0) AudioFx.Play("pickup");
                yield break;
            }
        }
        bool after = !string.IsNullOrEmpty(changeAfterFlag) && State.HasFlag(changeAfterFlag)
                     && linesAfterFlag != null && linesAfterFlag.Length > 0;
        yield return Say(after ? linesAfterFlag : lines);
        if (!string.IsNullOrEmpty(wantItem) && !string.IsNullOrEmpty(wantHint) && !State.HasFlag(gaveFlag)) yield return Say(wantHint);
    }
}
