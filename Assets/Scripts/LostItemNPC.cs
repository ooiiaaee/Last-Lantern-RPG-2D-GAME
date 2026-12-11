using System.Collections;
using UnityEngine;

public class LostItemNPC : Interactable
{
    public string itemId = "locket";
    public string questId = "lost_locket";
    public string returnedFlag = "locket_returned";
    public int rewardGold = 25;

    const string QuestTitle = "The Lost Locket";
    const string QuestText = "Find the locket a villager dropped in the woods east of the village.";

    protected override IEnumerator Interact()
    {
        if (State.HasFlag(returnedFlag)) { yield return Say("I keep it close now. Thank you again."); yield break; }

        if (State.HasItem(itemId))
        {
            bool heardOfIt = State.GetQuest(questId) != null;
            if (heardOfIt) yield return Say("That's... my locket! You found it!", "Please, take this. It's all I can spare.");
            else yield return Say("Wait - that locket... it's mine! My mother's!",
                                  "I dropped it in the woods when the creatures chased me off. I never thought I'd see it again.",
                                  "Please, take this. It's all I can spare.");
            yield return Say("I open it every night. Just to check I still know her face.");
            State.RemoveItem(itemId);
            State.AddGold(rewardGold);
            State.AddPotion();
            State.SetFlag(returnedFlag);
            if (State.GetQuest(questId) == null) State.StartQuest(questId, QuestTitle, QuestText, 1, side: true);
            State.CompleteQuest(questId);
            yield break;
        }

        if (State.GetQuest(questId) != null)
        {
            yield return Say("It should be somewhere in the woods east of the village. Please be careful.");
            yield break;
        }

        yield return Say("Oh... sorry. I'm not myself today.",
                         "I dropped my mother's locket in the woods east of here when the creatures chased me off.");
        int choice = 0;
        yield return Ask("Could you look for it?", new[] { "I'll look for it.", "Not right now." }, i => choice = i);
        if (choice == 0)
        {
            State.StartQuest(questId, QuestTitle, QuestText, 1, side: true);
            yield return Say("Thank you! Mind yourself out there.");
        }
        else yield return Say("I understand. If you change your mind...");
    }
}
