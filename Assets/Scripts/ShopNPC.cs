using System.Collections;
using UnityEngine;

public class ShopNPC : Interactable
{
    public int potionPrice = 10;
    public int shieldPrice = 30;
    public int applePrice = 3, breadPrice = 6, breadCost = 8;
    public int rodPrice = 15;

    protected override IEnumerator Interact()
    {
        if (!State.HasFlag("met_shopkeeper"))
        {
            State.SetFlag("met_shopkeeper");
            yield return Say(
                "A customer! Haven't had one since the creatures turned.",
                "Here, a starter potion, on the house. Press H to drink one when you're hurt.",
                "Press Tab any time to look in your bag and check your quests.");
            State.AddPotion();
        }
        else if (!State.HasFlag("story_extra_loaf"))
        {
            State.SetFlag("story_extra_loaf");
            yield return Say(
                "Funny thing. Every morning I bake one loaf more than I sell.",
                "Every morning. For years.",
                "I couldn't tell you who it's for.");
        }

        while (true)
        {
            string shield = State.hasShield ? "Wooden Shield  (sold out)" : $"Wooden Shield  ({shieldPrice} gold)";
            var opts = new System.Collections.Generic.List<string> { $"Potion  ({potionPrice} gold)", shield, $"Bread  ({breadCost} gold)" };
            if (!State.HasItem("fishing_rod")) opts.Add($"Fishing Rod  ({rodPrice} gold)");
            int apples = State.Count("apple"), breads = State.Count("bread");
            if (apples > 0) opts.Add($"Sell an apple  (+{applePrice} gold, you have {apples})");
            if (breads > 0) opts.Add($"Sell a bread  (+{breadPrice} gold, you have {breads})");
            int fishGold = State.Count("minnow") * 4 + State.Count("silverfin") * 9 + State.Count("koi") * 30;
            if (fishGold > 0) opts.Add($"Sell your fish  (+{fishGold} gold)");
            opts.Add("Leave");
            int pick = 0;
            yield return Ask($"What'll it be?   You have {State.gold} gold.", opts.ToArray(), i => pick = i);
            string chosen = opts[pick];
            int choice = chosen.StartsWith("Potion") ? 0 : chosen.StartsWith("Wooden") ? 1 : chosen.StartsWith("Bread") ? 3
                       : chosen.StartsWith("Sell an apple") ? 4 : chosen.StartsWith("Sell a bread") ? 5 : chosen.StartsWith("Sell your fish") ? 6 : chosen.StartsWith("Fishing Rod") ? 7 : 2;

            if (choice == 7)
            {
                if (State.SpendGold(rodPrice))
                {
                    State.AddItem("fishing_rod");
                    AudioFx.Play("pickup");
                    yield return Say("My old rod! Haven't cast it in years.", "The pond's just off the square. Bring me what you catch - I'll pay for it.");
                }
                else yield return Say("Not enough gold for the rod yet. The creatures in the forest drop coins, I hear.");
                continue;
            }

            if (choice == 6)
            {
                foreach (var f in new[] { "minnow", "silverfin", "koi" }) while (State.Count(f) > 0) State.UseStack(f);
                State.AddGold(fishGold);
                AudioFx.Play("coin");
                yield return Say("Fresh from the pond? Lovely. I'll fry these tonight.");
                continue;
            }

            if (choice == 3)
            {
                if (State.SpendGold(breadCost)) { State.AddStack("bread", 1); yield return Say("Fresh this morning. Eat it when you're hurt - right-click with it in hand."); }
                else yield return Say("Not enough gold for bread, I'm afraid.");
            }
            else if (choice == 4) { State.UseStack("apple"); State.AddGold(applePrice); AudioFx.Play("coin"); yield return Say("Lovely apple. I'll put it in a pie."); }
            else if (choice == 5) { State.UseStack("bread"); State.AddGold(breadPrice); AudioFx.Play("coin"); yield return Say("Can't have too much bread in a shop."); }
            else if (choice == 0)
            {
                if (State.SpendGold(potionPrice)) { State.AddPotion(); yield return Say("One potion. Drink it with H."); }
                else yield return Say("Not enough gold, friend. The creatures in the woods drop coins, I hear.");
            }
            else if (choice == 1)
            {
                if (State.hasShield) yield return Say("That was my only shield, I'm afraid.");
                else if (State.SpendGold(shieldPrice))
                {
                    State.GiveShield();
                    yield return Say("A sturdy wooden shield. It'll let you take one more hit.");
                }
                else yield return Say("Not enough gold for that one yet.");
            }
            else
            {
                yield return Say("Come back safe.");
                yield break;
            }
        }
    }
}
