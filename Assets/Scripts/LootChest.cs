using System.Collections;
using UnityEngine;

public class LootChest : Interactable
{
    public string chestId = "";
    public SpriteRenderer chest;
    public Sprite openSprite;
    public int goldMin = 8, goldMax = 20;
    public string[] loot = { "apple", "bread", "shield" };

    string Flag => "chest_" + chestId;
    public bool Opened => GameState.Instance.HasFlag(Flag);

    void Start()
    {
        if (string.IsNullOrEmpty(chestId))
            chestId = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "_" + Mathf.RoundToInt(transform.position.x * 10) + "_" + Mathf.RoundToInt(transform.position.y * 10);
        if (GameState.Instance.HasFlag(Flag)) ShowOpen();
    }

    void ShowOpen()
    {
        if (chest != null && openSprite != null) chest.sprite = openSprite;
        promptText = "Press E to open";
    }

    protected override IEnumerator Interact()
    {
        if (!State.HasFlag(Flag))
        {
            State.SetFlag(Flag);
            var rng = new System.Random(chestId.GetHashCode());
            string item = loot[rng.Next(loot.Length)];
            if (item == "shield" && State.hasShield) item = "bread";
            if (item == "knives" && State.HasItem("knives")) item = "apple";
            State.ChestAdd(chestId, "gold", rng.Next(goldMin, goldMax + 1));
            State.ChestAdd(chestId, item, item == "apple" ? rng.Next(1, 3) : 1);
        }
        ShowOpen();
        AudioFx.Play("chest");
        if (!ChestUI.Open(chestId))
        {
            for (int i = 0; i < GameState.ChestSize; i++)
            {
                var c = State.ChestGet(chestId, i);
                if (c == null) continue;
                State.Receive(c.id, c.count);
                State.ChestRemove(chestId, i, c.count);
            }
            AudioFx.Play("pickup");
            yield return Say("You take what's inside.");
            yield break;
        }
        while (ChestUI.IsOpen) yield return null;
        yield return null;
    }
}
