using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CombatPrologueBuilder
{
    const string ForestScene = "Assets/Scenes/ForestPath.unity";
    const string HouseScene = "Assets/Scenes/House.unity";
    const string ActionsPng = "Assets/Sprites/Player/player_actions.png";
    const string BrutePng = "Assets/Sprites/Enemies/brute_sheet.png";
    const string BangPng = "Assets/Sprites/UI/bubble2_sheet.png";

    [MenuItem("Tools/Prologue/Add P4-P5 (Transformation + Combat Tutorial)")]
    public static void BuildMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Prologue", "Stop Play mode first, then run this again.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildAll();
    }

    public static void BuildAll()
    {
        try
        {
            Debug.Log("CombatPrologueBuilder: starting");
            var actions = PixelImport.SliceGrid(ActionsPng, "player_actions", true);
            var brute = PixelImport.SliceGrid(BrutePng, "brute_sheet", true, 64);
            var bang = PixelImport.SliceGrid(BangPng, "bubble2_sheet", false);
            if (actions.Length < 12 || brute.Length < 8 || bang.Length < 2)
            {
                Debug.LogError($"CombatPrologueBuilder: unexpected sprite counts (actions {actions.Length}, brute {brute.Length}, bang {bang.Length})");
                return;
            }

            var scene = EditorSceneManager.OpenScene(ForestScene, OpenSceneMode.Single);

            var player = GameObject.FindWithTag("Player");
            if (player == null) { Debug.LogError("CombatPrologueBuilder: no Player in ForestPath"); return; }
            var pc = player.GetComponent<PlayerCombat>();
            if (pc == null) pc = player.AddComponent<PlayerCombat>();
            pc.punchDown = Take(actions, 0, 2);
            pc.punchUp = Take(actions, 2, 2);
            pc.punchLeft = Take(actions, 4, 2);
            pc.punchRight = Take(actions, 6, 2);
            pc.rollFrames = Take(actions, 8, 4);
            pc.canRoll = false;
            pc.canPunch = false;
            EditorUtility.SetDirty(pc);

            var creature = GameObject.Find("Creature");
            if (creature == null) { Debug.LogError("CombatPrologueBuilder: no Creature in ForestPath"); return; }
            foreach (var n in new[] { "HostileForm", "CombatTutorial" })
            {
                var old = GameObject.Find(n);
                if (old != null) Object.DestroyImmediate(old);
            }

            var hostile = new GameObject("HostileForm");
            hostile.transform.position = creature.transform.position;
            var hsr = hostile.AddComponent<SpriteRenderer>();
            hsr.sprite = brute[0];
            hsr.sortingOrder = 3;
            var hanim = hostile.AddComponent<SpriteFrameAnimator>();
            hanim.frames = Take(brute, 0, 2);
            hanim.fps = 3f;
            var hrb = hostile.AddComponent<Rigidbody2D>();
            hrb.gravityScale = 0f;
            hrb.freezeRotation = true;
            hrb.mass = 50f;
            hrb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var hcol = hostile.AddComponent<CapsuleCollider2D>();
            hcol.direction = CapsuleDirection2D.Horizontal;
            hcol.size = new Vector2(1.3f, 0.5f);
            hcol.offset = new Vector2(0f, 0.3f);
            var be = hostile.AddComponent<BruteEnemy>();
            be.idleFrames = Take(brute, 0, 2);
            be.telegraphFrames = Take(brute, 2, 2);
            be.slamFrames = Take(brute, 4, 2);
            be.hurtFrames = Take(brute, 6, 2);
            be.aiEnabled = false;
            hostile.SetActive(false);

            var tutorial = new GameObject("CombatTutorial").AddComponent<CombatTutorial>();
            tutorial.brute = be;

            var seq = creature.GetComponent<TransformationSequence>();
            if (seq == null) seq = creature.AddComponent<TransformationSequence>();
            seq.smallForm = creature.GetComponent<SpriteRenderer>();
            var bubble = creature.transform.Find("Bubble");
            seq.smallBubble = bubble != null ? bubble.gameObject : null;
            seq.hostileForm = hostile;
            seq.bangFrames = bang;
            seq.portrait = seq.smallForm != null ? seq.smallForm.sprite : null;
            seq.tutorial = tutorial;
            EditorUtility.SetDirty(seq);

            var enc = Object.FindFirstObjectByType<EncounterTrigger>();
            if (enc != null)
            {
                enc.next = seq;
                enc.afterText = "";
                EditorUtility.SetDirty(enc);
            }
            else Debug.LogWarning("CombatPrologueBuilder: no EncounterTrigger found");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(HouseScene, OpenSceneMode.Single);
            Debug.Log("CombatPrologueBuilder: done. Play from House: door -> forest -> talk -> transformation -> tutorial.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError("CombatPrologueBuilder: failed - " + ex);
        }
    }

    static Sprite[] Take(Sprite[] all, int start, int count) => all.Skip(start).Take(count).ToArray();
}
