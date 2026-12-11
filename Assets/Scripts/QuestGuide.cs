using UnityEngine;
using UnityEngine.SceneManagement;

public static class QuestGuide
{
    public struct Objective
    {
        public string title, step;
        public string[] targets;
    }

    static Objective O(string title, string step, params string[] targets) => new Objective { title = title, step = step, targets = targets };

    static string[] ToVillage(string scene)
    {
        switch (scene)
        {
            case "House": return new[] { "Door" };
            case "HomeYard": return new[] { "Exit_Forest_East" };
            case "ForestPath": return new[] { "Exit_Village" };
            case "CursedLand": return new[] { "Exit_Village" };
            case "Graveyard": return new[] { "Exit_Village" };
            case "Crypt": return new[] { "Exit_Graveyard" };
            case "SkyIslands": return new[] { "Exit_Village" };
            case "Summit": return new string[0];
            default: return new string[0];
        }
    }

    public static Objective Current()
    {
        var s = GameState.Instance;
        string scene = SceneManager.GetActiveScene().name;
        bool l1 = s.HasItem("shrine_lantern_1"), l2 = s.HasItem("shrine_lantern_2");

        if (!s.HasFlag("prologue_done"))
        {
            if (scene == "ForestPath")
            {
                var sword = GameObject.Find("RustySword");
                if (sword != null && sword.activeInHierarchy && !(sword.TryGetComponent<SwordPickup>(out var sp) && sp.Asleep)) return O("Prologue", "Something glints at the edge of the clearing - grab it!", "RustySword");
                foreach (var b in Object.FindObjectsByType<BruteEnemy>(FindObjectsSortMode.None))
                    if (b.gameObject.activeInHierarchy && b.Current != BruteEnemy.State.Dead && (b.aiEnabled || b.Acting))
                        return O("Prologue", "Defeat the Corrupted Sporeling!");
                if (!s.HasFlag("prologue_encounter")) return O("Prologue", "Follow the path through the forest.", "EncounterZone");
                return O("Prologue", "Survive the Corrupted Sporeling!");
            }
            if (scene == "HomeYard") return O("Prologue", "Take the road east into the forest.", "Exit_Forest_East");
            if (scene == "House" && !s.HasFlag(HouseTutorial.DoneFlag)) return O("Prologue", "Look around the house.", "Chest", "props_2");
            return O("Prologue", "Head outside.", "Door");
        }
        if (!s.HasFlag("lantern_quest"))
            return O("Speak with the Elder", "The Elder waits at the north end of the village square.",
                     scene == "Village" ? new[] { "Elder" } : ToVillage(scene));

        if (!l1)
        {
            string step = "Find Shrine Lantern I in the Cursed Land, east of the village.";
            if (scene == "Village") return O("The First Lantern", step, "Exit_CursedLand");
            if (scene != "CursedLand") return O("The First Lantern", step, ToVillage(scene));
            var gate = Object.FindFirstObjectByType<PuzzleGate>();
            if (gate != null && !gate.IsOpen)
                return O("The First Lantern", "Push the two stones onto the two plates to open the gate.", "PressurePlate");
            return O("The First Lantern", "Defeat the Blighted Sporeling and take the lantern.", "MiniBoss", "ItemPickup");
        }
        if (!s.HasFlag("told_lantern_1"))
            return O("Return to the Elder", "Bring Shrine Lantern I back to the Elder.", scene == "Village" ? new[] { "Elder" } : ToVillage(scene));

        if (!s.HasFlag("lantern1_placed"))
        {
            string step = "Hold the lantern up to the pedestal by the crypt door in the Old Graveyard, north-west of the village.";
            if (scene == "Village") return O("The Sealed Crypt", step, "Exit_Graveyard");
            if (scene == "Graveyard") return O("The Sealed Crypt", "Hold the lantern up to the pedestal by the crypt door.", "LanternPedestal");
            return O("The Sealed Crypt", step, ToVillage(scene));
        }
        if (!l2)
        {
            const string t = "The Undead Crypt";
            if (scene == "Village") return O(t, "Enter the crypt through the Old Graveyard, north-west of the village.", "Exit_Graveyard");
            if (scene == "Graveyard") return O(t, "Enter the crypt at the far end of the graveyard.", "Exit_Crypt");
            if (scene != "Crypt") return O(t, "Enter the crypt through the Old Graveyard.", ToVillage(scene));
            if (!s.HasFlag("crypt_room_cleared")) return O(t, "Explore the crypt. Something guards the hall ahead...", "RoomLock");
            if (!s.HasFlag("crypt_door_open") && !s.HasItem("crypt_key")) return O(t, "Pick up the Crypt Key.", "ItemPickup", "RoomLock");
            if (!s.HasFlag("crypt_door_open")) return O(t, "Open the iron door with the Crypt Key.", "LockedDoor");
            if (!s.HasFlag("crypt_lever")) return O(t, "Cross the spike hall and pull the lever at the end.", "Lever");
            if (!s.HasFlag("ghost_told")) return O(t, "Someone is waiting in the chamber beyond. Speak to them.", "GhostOfTheGravekeeper");
            return O(t, "Defeat the Crypt Guardian and claim Shrine Lantern II.", "CryptGuardian", "ItemPickup");
        }
        if (!s.HasFlag("told_lantern_2"))
            return O("Return to the Elder", "Tell the Elder what the ghost revealed.", scene == "Village" ? new[] { "Elder" } : ToVillage(scene));

        if (!s.HasItem("shrine_lantern_3"))
        {
            const string t = "The Last Lantern";
            if (scene == "Village") return O(t, "Climb the glowing old stair at the north-east of the village.", "Exit_Sky");
            if (scene != "SkyIslands") return O(t, "Climb the old stair in the village to the Flying Islands.", ToVillage(scene));
            if (!s.HasFlag("sky_bridge1")) return O(t, "Push the two stones onto the plates to call a bridge.", "PressurePlate");
            if (!s.HasFlag("sky_bridge2")) return O(t, "Wake the three rune stones on this island.", "RuneStone");
            if (!s.HasFlag("sky_bridge3")) return O(t, "Something gathers on the next island. Survive it.", "RoomLock");
            if (!s.HasFlag("warden_journal")) return O(t, "Someone made camp on this island long ago. Look around before you go on.", "WardenJournal");
            return O(t, "Take Shrine Lantern III from the last island.", "LanternIII");
        }
        if (!s.HasFlag("altar_lit"))
            return O("Three Lights", "Set all three lanterns into the altar on the last island.", scene == "SkyIslands" ? new[] { "LanternAltar" } : (scene == "Village" ? new[] { "Exit_Sky" } : ToVillage(scene)));
        if (!s.HasFlag("curse_lifted"))
            return O("The Final Confrontation", scene == "Summit" ? "Face the Lantern Warden." : "The road of light climbs toward the highest island.",
                     scene == "SkyIslands" ? new[] { "Exit_Final" } : scene == "Summit" ? new[] { "Warden" } : new string[0]);
        if (s.HasFlag("game_complete")) return O("Home", "The lanterns are lit. Thank you for playing.");
        if (scene == "Village") return O("Home", s.HasFlag("epilogue_elder") ? "Go home - south through the forest path." : "Talk to the Elder, then go home.",
                                         s.HasFlag("epilogue_elder") ? new[] { "Exit_ForestPath" } : new[] { "Elder" });
        if (scene == "ForestPath") return O("Home", "Your house is at the foot of the forest path.", "Exit_House");
        if (scene == "House") return O("Home", "Rest the sword on the table.", "RestingSword");
        return O("Home", "Head back to the village.", ToVillage(scene));
    }

    static Transform Nearest<T>(T[] items, System.Func<T, bool> todo, System.Func<T, Transform> at) where T : Component
    {
        var player = GameObject.FindWithTag("Player");
        Vector2 from = player != null ? (Vector2)player.transform.position : Vector2.zero;
        Transform best = null; float bestD = float.MaxValue;
        foreach (var it in items)
        {
            if (it == null || !it.gameObject.activeInHierarchy || !todo(it)) continue;
            var t = at(it);
            float d = ((Vector2)t.position - from).sqrMagnitude;
            if (d < bestD) { bestD = d; best = t; }
        }
        return best;
    }

    public static Transform FindTarget(Objective o)
    {
        if (o.targets == null) return null;
        foreach (var n in o.targets)
        {
            if (n == "RuneStone")
            {
                var t = Nearest(Object.FindObjectsByType<RuneStone>(FindObjectsSortMode.None), r => !r.Lit, r => r.transform.parent != null ? r.transform.parent : r.transform);
                if (t != null) return t;
                continue;
            }
            if (n == "PressurePlate")
            {
                var t = Nearest(Object.FindObjectsByType<PressurePlate>(FindObjectsSortMode.None), p => !p.IsActive, p => p.transform);
                if (t != null) return t;
                continue;
            }
            var go = GameObject.Find(n);
            if (go != null && go.activeInHierarchy) return go.transform;
        }
        return null;
    }
}
