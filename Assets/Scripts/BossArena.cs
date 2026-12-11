using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Collider2D))]
public class BossArena : MonoBehaviour
{
    public BruteEnemy boss;
    public string bossTitle = "Blighted Sporeling";
    public Tilemap walls;
    public TileBase sealTile;
    public Vector3Int[] sealCells;
    public Vector3Int[] rewardGateCells;

    [Header("Reward")]
    public Sprite lanternSprite;
    public string rewardItem = "shrine_lantern_1";
    public string rewardFlag = "dash_attack";
    public string rewardMessage = "Shrine Lantern I!   New ability - Dash Attack: hold Shift to run, then attack.";
    public string victoryCaption = "The creature's light fades... something glows where it fell.";

    [Header("Optional second reward")]
    public Sprite bonusSprite;
    public string bonusItem = "";
    public string bonusMessage = "";

    [Header("Captions when the boss changes phase (phase 2, phase 3)")]
    public string[] phaseCaptions;

    [Header("Before the fight: the boss speaks, asks you something, and then attacks")]
    [TextArea] public string[] introLines;
    public string question = "";
    public string[] options;
    [TextArea] public string[] secondReply;
    [TextArea] public string[] beginLines;
    public bool stutter;
    public string epithet = "";
    public bool cinematicIntro = true;

    bool started;

    void Awake()
    {
        if (introLines != null && introLines.Length > 0) return;
        if (bossTitle.Contains("Blighted"))
        {
            stutter = true;
            introLines = new[]
            {
                "...Light. You c-carry... light.",
                "It's f-full of us. Can't you hear? Everything we f-forgot... it ate it.",
                "The keeper knew. He put the lanterns out to s-save us. And the blight... came for us instead.",
                "It hurts. Your light h-hurts. Put it out!",
            };
            question = "Put out the lantern...?";
            options = new[] { "Never.", "Let me help you." };
            secondReply = new[] { "...Help? The keeper said that too. Then he f-forgot our names." };
            beginLines = new[] { "Then b-burn with it!" };
        }
        if (string.IsNullOrEmpty(epithet))
            epithet = bossTitle.Contains("Blighted") ? "Heart of the Blight" : bossTitle.Contains("Crypt") ? "The Oath-Bound" : "";
        if (bossTitle.Contains("Crypt") && (introLines == null || introLines.Length == 0))
        {
            introLines = new[]
            {
                "Halt. None pass into the deep crypt.",
                "I swore an oath to the keeper: guard the lantern below, and let no flame be lit again.",
                "...You smell of shrine-fire. And of him. Strange.",
            };
            question = "Turn back, and live.";
            options = new[] { "I need that lantern.", "The Warden is wrong." };
            secondReply = new[] { "...Perhaps he is. But he made me swear to keep one soul out above all others.", "He described you very well." };
            beginLines = new[] { "Then face the oath-bound!" };
        }
    }

    IEnumerator Talk(PrologueHUD hud, Sprite face, string[] lines)
    {
        if (hud == null || lines == null || lines.Length == 0) yield break;
        bool done = false;
        hud.PlayDialogue(bossTitle, face, lines, () => done = true, stutter);
        while (!done) yield return null;
    }

    Sprite BossFace()
    {
        var bsr = boss.GetComponentInChildren<SpriteRenderer>();
        return bsr != null ? bsr.sprite : null;
    }

    IEnumerator Conversation(PrologueHUD hud)
    {
        var bsr = boss.GetComponentInChildren<SpriteRenderer>();
        Sprite face = bsr != null ? bsr.sprite : null;
        yield return Talk(hud, face, introLines);
        if (!string.IsNullOrEmpty(question) && options != null && options.Length > 0)
        {
            int choice = 0; bool picked = false;
            hud.PlayChoice(bossTitle, face, question, options, i => { choice = i; picked = true; });
            while (!picked) yield return null;
            if (choice == 1) yield return Talk(hud, face, secondReply);
        }
        yield return Talk(hud, face, beginLines);
    }

    void Start()
    {
        if (boss == null || !GameState.Instance.HasItem(rewardItem)) return;
        started = true;
        boss.gameObject.SetActive(false);
        foreach (var c in rewardGateCells) walls.SetTile(c, null);
        if (!string.IsNullOrEmpty(bonusItem) && !GameState.Instance.HasItem(bonusItem))
            Drop(transform.position, bonusItem, bonusSprite, bonusMessage, "", "");
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (started || boss == null || !other.CompareTag("Player")) return;
        if (bossTitle.Contains("Crypt") && !BossRush.Active && !GameState.Instance.HasFlag("ghost_told"))
        {
            var rb = other.attachedRigidbody;
            if (rb != null) rb.position += Vector2.left * 1.2f;
            if (PrologueHUD.Instance != null)
                PrologueHUD.Instance.ShowCaption(TouchControls.Adapt("A cold voice calls you back... The ghost in the last chamber wants to speak with you first."), 3f);
            return;
        }
        started = true;
        StartCoroutine(Fight());
    }

    IEnumerator Fight()
    {
        var hud = PrologueHUD.Instance;
        foreach (var c in sealCells) walls.SetTile(c, sealTile);
        var cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.Shake(0.2f, 0.5f);

        bool talks = hud != null && introLines != null && introLines.Length > 0;
        if (cinematicIntro)
        {
            string met = "met_" + bossTitle;
            bool again = GameState.Instance.HasFlag(met);
            GameState.Instance.SetFlag(met);
            System.Func<IEnumerator> talk = null;
            if (talks) talk = again ? (() => Talk(hud, BossFace(), beginLines != null && beginLines.Length > 0 ? beginLines : new[] { "You again." })) : (System.Func<IEnumerator>)(() => Conversation(hud));
            yield return BossCinematics.Intro(this, boss.transform, bossTitle, epithet, talk);
        }
        else if (talks)
        {
            PlayerLock.Set(true);
            yield return new WaitForSeconds(0.6f);
            yield return Conversation(hud);
            PlayerLock.Set(false);
        }

        bool dead = false;
        boss.OnDied += () => dead = true;
        boss.OnPhaseChanged += phase =>
        {
            int i = phase - 2;
            string cap = phaseCaptions != null && i >= 0 && i < phaseCaptions.Length ? phaseCaptions[i] : "";
            if (cinematicIntro) StartCoroutine(BossCinematics.Phase(boss.transform, cap));
            else if (hud != null && !string.IsNullOrEmpty(cap)) hud.ShowCaption(cap, 2.5f);
        };
        if (hud != null)
        {
            if (!cinematicIntro) hud.ShowCaption(bossTitle, 2.5f);
            hud.ShowEnemyBar(bossTitle);
            boss.OnHealthChanged += (h, m) => hud.SetEnemyBar((float)h / m);
        }
        yield return new WaitForSeconds(cinematicIntro ? 0.4f : 1.2f);
        boss.aiEnabled = true;
        AudioFx.Music(bossTitle.Contains("Blighted") ? "boss_spore" : bossTitle.Contains("Crypt") ? "boss_guardian" : "boss");
        AudioFx.Story(false);
        boss.attacksEnabled = true;

        while (!dead) yield return null;

        var p = GameObject.FindWithTag("Player");
        var pc = p != null ? p.GetComponent<PlayerCombat>() : null;
        if (pc != null) pc.ForgiveDeath();
        if (hud != null) hud.HideEnemyBar();
        Vector3 spot = boss.transform.position;
        if (cinematicIntro) yield return BossCinematics.Finale(boss.transform);
        else yield return new WaitForSeconds(1.6f);
        foreach (var c in sealCells) walls.SetTile(c, null);
        foreach (var c in rewardGateCells) walls.SetTile(c, null);
        if (pc != null) pc.Invulnerable = false;

        if (BossRush.Active) { AudioFx.SceneMusic(); BossRush.Next(); yield break; }
        Drop(spot + new Vector3(0f, 0.2f, 0f), rewardItem, lanternSprite, rewardMessage, "lanterns", rewardFlag);
        if (!string.IsNullOrEmpty(bonusItem))
            Drop(spot + new Vector3(1.4f, 0.2f, 0f), bonusItem, bonusSprite, bonusMessage, "", "");
        string charm = bossTitle.Contains("Blighted") ? "charm_ember" : bossTitle.Contains("Crypt") ? "charm_fang" : null;
        if (charm != null && !GameState.Instance.HasItem(charm)) Charms.Drop(spot + new Vector3(-1.4f, 0.2f, 0f), charm);
        if (hud != null) hud.ShowCaption(victoryCaption, 3f);
        AudioFx.SceneMusic();
        AudioFx.Play("seal");
    }

    static void Drop(Vector3 at, string item, Sprite sprite, string message, string quest, string flag)
    {
        var pickup = ItemPickup.Spawn(at, ItemPickup.Kind.Item, 1, sprite != null ? new[] { sprite } : null);
        pickup.itemId = item;
        pickup.questId = quest;
        pickup.unlockFlag = flag;
        pickup.message = message;
    }
}
