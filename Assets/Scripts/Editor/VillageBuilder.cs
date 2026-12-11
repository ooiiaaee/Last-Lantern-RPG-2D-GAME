using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class VillageBuilder
{
    const string VillageScene = "Assets/Scenes/Village.unity";
    const string ForestScene = "Assets/Scenes/ForestPath.unity";
    const string HouseScene = "Assets/Scenes/House.unity";

    const string Grass = "terrain_0", Grass2 = "terrain_1", Flowers = "terrain_2";
    const string Cobble = "terrain2_18", FlowerBed = "terrain2_22", TallGrassA = "terrain2_20", TallGrassB = "terrain2_24";
    const string Tree = "props_10", Bush = "props_8", Rock = "props_9", Barrel = "props_0", Crate = "props_1", Stump = "props_11";
    const string Bench = "furniture2_12", Sack = "furniture2_8";
    const string Well = "outdoor_0", Signpost = "outdoor_1", LampPost = "outdoor_2", HayBale = "outdoor_5", Cart = "outdoor_6",
                 Mushrooms = "outdoor_7", FlowerBush = "outdoor_8", Log = "outdoor_9", Pine = "outdoor_10", Beehive = "outdoor_15",
                 AppleBarrel = "outdoor_14";

    const int MX0 = -24, MX1 = 35, MY0 = -18, MY1 = 18;
    static bool Walkable(int x, int y) =>
        (x >= -18 && x <= 17 && y >= -14 && y <= 13) ||
        (x >= 18 && x <= 31 && y >= -7 && y <= 7) ||
        (x >= 32 && x <= 34 && y >= -1 && y <= 0) ||
        (x >= -1 && x <= 0 && y >= -17 && y <= -15);

    const int InteriorX = 60, InteriorY = 0, InteriorStep = 16;
    const string Wood = "terrain_7", WallTop = "terrain_9", Wall = "terrain_10", WallBase = "terrain_11", Stone = "terrain_5";
    const string Bed = "props_7", Bookshelf = "props_6", Table = "props_4", Chair = "props_5", Pot = "props_3", Chest = "props_2";
    const string Wardrobe = "furniture2_0", Desk = "furniture2_1", Armchair = "furniture2_2", Stove = "furniture2_3",
                 Counter = "furniture2_4", Cupboard = "furniture2_5", Clock = "furniture2_6", RoundTable = "furniture2_7",
                 Firewood = "furniture2_9", Bucket = "furniture2_10", TallPlant = "furniture2_11", Candles = "furniture2_13",
                 Cushion = "furniture2_14";
    const string Window = "interior_1", Sconce = "interior_3", Plant = "interior_13", Lamp = "interior_17",
                 Painting = "interior_16", Doormat = "interior_18", Shelf = "interior_19";

    [MenuItem("Tools/Chapter 1/Build Village")]
    public static void BuildMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Chapter 1", "Stop Play mode first, then run this again.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildAll();
    }

    public static void BuildAll()
    {
        try
        {
            Debug.Log("VillageBuilder: starting");
            var items = PixelImport.SliceGrid("Assets/Sprites/UI/items.png", "items", false);
            var stone = PixelImport.SliceGrid("Assets/Sprites/Village/save_stone.png", "save_stone", true);
            if (items.Length < 6 || stone.Length < 4) { Debug.LogError("VillageBuilder: item / save stone sprites missing"); return; }

            UpdateEnemyPrefabs(items);
            BuildVillage(items, stone);
            LinkPrologue();
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(VillageScene, OpenSceneMode.Single);
            Debug.Log("VillageBuilder: done. Village.unity is open - press Play to try Chapter 1 directly.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError("VillageBuilder: failed - " + ex);
        }
    }

    static void UpdateEnemyPrefabs(Sprite[] items)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Enemies" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            var eh = root.GetComponent<EnemyHealth>();
            if (eh == null) eh = root.AddComponent<EnemyHealth>();
            eh.maxHealth = root.name.Contains("Bat") ? 2 : 3;
            eh.goldDrop = 3;
            eh.coinFrames = new[] { items[0], items[1] };
            eh.potionSprite = items[2];
            if (root.GetComponent<EnemyContactDamage>() == null) root.AddComponent<EnemyContactDamage>();
            if (root.GetComponent<YSort>() == null) root.AddComponent<YSort>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("VillageBuilder: enemy prefabs updated (health, contact damage, drops)");
    }

    static void BuildVillage(Sprite[] items, Sprite[] stone)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(31, 62, 38, 255);
        camGo.transform.position = new Vector3(0f, -11f, -10f);

        var grid = new GameObject("Grid", typeof(Grid));
        var floor = Map(grid, "Floor", 0);
        var decor = Map(grid, "Decor", 1);
        var walls = Map(grid, "Walls", 1);
        var furn = Map(grid, "Furniture", 2);
        var blockers = Map(grid, "Blockers", 0);
        blockers.GetComponent<TilemapRenderer>().enabled = false;

        var rng = new System.Random(21);
        for (int x = MX0; x <= MX1; x++)
            for (int y = MY0; y <= MY1; y++)
            {
                double r = rng.NextDouble();
                floor.SetTile(P(x, y), T(r < 0.1 ? Flowers : r < 0.55 ? Grass : Grass2));
            }

        Fill(floor, -1, -17, 0, -4, Cobble);
        Fill(floor, -4, -3, 3, 2, Cobble);
        Fill(floor, 4, -1, 17, 0, Cobble);
        Fill(floor, -1, 3, 0, 5, Cobble);
        Fill(floor, -7, 0, -5, 1, Cobble);
        Area9(floor, "terrain2", 0, 18, -2, 14, 4);
        Fill(floor, 32, -1, 34, 0, Cobble);
        Fill(floor, 4, -7, 8, -5, FlowerBed);
        Fill(floor, -14, 5, -11, 6, FlowerBed);

        var blocker = BlockerTile();
        for (int x = MX0; x <= MX1; x++)
            for (int y = MY0; y <= MY1; y++)
            {
                if (Walkable(x, y)) continue;
                bool edge = false;
                for (int dx = -1; dx <= 1 && !edge; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        if (Walkable(x + dx, y + dy)) { edge = true; break; }
                if (edge) blockers.SetTile(P(x, y), blocker);
                double r = rng.NextDouble();
                if (edge || r < 0.7) furn.SetTile(P(x, y), T(r < 0.45 ? Pine : r < 0.85 ? Tree : Bush));
            }

        var props = new (int, int, string)[]
        {
            (-3, 1, Well), (-3, -3, LampPost), (2, -3, LampPost), (-2, -9, LampPost), (1, -9, LampPost),
            (-4, -2, Bench), (5, -2, Signpost),
            (-11, 2, Barrel), (-12, 2, Barrel), (-11, 3, Crate), (-12, 3, Sack),
            (12, 3, HayBale), (12, 5, Cart), (13, 4, AppleBarrel), (16, -13, Beehive),
            (14, 11, Pine), (-14, -12, Pine), (13, -12, Tree), (-16, -2, Tree), (16, 9, Tree),
            (-6, 10, FlowerBush), (6, 10, FlowerBush), (-13, -5, FlowerBush), (11, -5, Bush), (-8, 11, Stump),
            (9, -4, Rock), (-16, 4, Rock),
            (20, 5, Mushrooms), (24, 6, Log), (29, -1, Signpost), (26, -6, Rock), (19, -6, Pine), (31, 6, Tree), (23, -7, Bush),
        };
        breakParent = new GameObject("Breakables").transform;
        foreach (var p in props)
        {
            string kind = BreakablesBuild.KindOf(p.Item3);
            if (kind != null) BreakablesBuild.Make(kind, p.Item1, p.Item2, breakParent);
            else furn.SetTile(P(p.Item1, p.Item2), T(p.Item3));
        }
        foreach (var b in new[] { ("pot", 21, -4), ("crate", 27, 5), ("pot", 30, 3), ("crate", 19, 2), ("pot", 30, -3), ("barrel", 16, -6) })
            BreakablesBuild.Make(b.Item1, b.Item2, b.Item3, breakParent);
        for (int i = 0; i < 45; i++)
        {
            int x = rng.Next(-18, 32), y = rng.Next(-14, 14);
            if (!Walkable(x, y) || floor.GetTile(P(x, y)) == T(Cobble) || furn.HasTile(P(x, y))) continue;
            decor.SetTile(P(x, y), T(rng.NextDouble() < 0.5 ? TallGrassA : TallGrassB));
        }
        GraveyardBuild.Build(decor, furn);
        EnsureCollider(furn);
        EnsureCollider(walls);
        EnsureCollider(blockers);

        var houses = new (string name, string png, Vector2 pos, string kind, string title)[]
        {
            ("ElderHouse", "Assets/Sprites/Village/cottage_blue.png", new Vector2(0f, 6f), "elder", "The Elder's House"),
            ("Shop", "Assets/Sprites/Village/shop.png", new Vector2(-8f, 2f), "shop", "General Store"),
            ("FarmerHouse", "Assets/Sprites/Village/cottage_green.png", new Vector2(8.5f, 3f), "farmer", "Farmhouse"),
            ("CottageSW", "Assets/Sprites/Village/cottage_red.png", new Vector2(-9f, -9f), "cottageA", "Cottage"),
            ("CottageSE", "Assets/Sprites/Village/cottage_blue.png", new Vector2(9f, -10f), "cottageB", "Cottage"),
        };
        var villageMin = new Vector2(MX0, MY0);
        var villageMax = new Vector2(MX1 + 1, MY1 + 1);
        Vector2 shopCounter = new Vector2(-6f, 1.1f);
        InteriorProp.Reset();
        var interiors = new GameObject("Interiors");
        for (int i = 0; i < houses.Length; i++)
        {
            var h = houses[i];
            Building(h.name, h.png, h.pos);
            int ox = InteriorX + i * InteriorStep, oy = InteriorY;
            BuildInterior(h.kind, ox, oy, floor, decor, walls, furn, blockers, blocker);
            var inside = Marker(interiors.transform, h.name + "_Inside", new Vector2(ox + 4f, oy + 0.25f));
            var outside = Marker(interiors.transform, h.name + "_Outside", new Vector2(h.pos.x, h.pos.y - 0.9f));
            Portal(interiors.transform, h.name + "_Door", new Vector2(h.pos.x, h.pos.y - 0.05f), new Vector2(0.9f, 0.6f),
                   inside, DoorPortal.Direction.Up, new Vector2(ox - 1, oy - 2), new Vector2(ox + 9, oy + 7), h.title);
            Portal(interiors.transform, h.name + "_Exit", new Vector2(ox + 4f, oy - 0.6f), new Vector2(1.8f, 0.8f),
                   outside, DoorPortal.Direction.Down, villageMin, villageMax, "");
            if (h.kind == "shop") shopCounter = new Vector2(ox + 4f, oy + 3.05f);
        }

        var elder = Npc<ElderNPC>("Elder", "elder", new Vector2(2.3f, 5.1f), false);
        elder.speakerName = "Elder";
        var shop = Npc<ShopNPC>("Shopkeeper", "baker", shopCounter, false);
        shop.speakerName = "Shopkeeper";
        shop.GetComponent<CircleCollider2D>().radius = 1.9f;
        var farmer = Npc<LostItemNPC>("Farmer", "farmhand", new Vector2(10.6f, 2.2f), false);
        farmer.speakerName = "Farmer";
        var worried = Npc<TalkNPC>("WorriedVillager", "maiden", new Vector2(-3.5f, -4.6f), false);
        worried.speakerName = "Villager";
        worried.lines = new[]
        {
            "You're back! We heard the noise from the forest... was it one of them?",
            "Gentle little things they were, the sporelings. Now they bare their teeth at anyone.",
            "Go and see the Elder. North end of the square.",
        };
        worried.linesAfterFlag = new[] { "The Elder sent you after the lanterns? Then may the light keep you." };
        var strange = Npc<TalkNPC>("StrangeVillager", "stranger", new Vector2(3.6f, -2.4f), true);
        strange.speakerName = "Villager?";
        strange.lines = new[]
        {
            "The lanterns... can you hear them? They're whispering.",
            "Heh... sorry. Sorry. What were we talking about?",
        };
        strange.linesAfterFlag = new[] { "Three lights... three... the dark is counting them too." };
        strange.epilogueLines = new[] { "...It stopped. The whispering. I can hear my own thoughts again.", "Thank you. I don't know what you did up there, but thank you." };
        worried.epilogueLines = new[] { "The sporelings are back to their silly selves - one fell asleep in my vegetable patch!", "Welcome home, hero." };

        {
            var stairSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Sky/sky_stair.png");
            var imp = AssetImporter.GetAtPath("Assets/Sprites/Sky/sky_stair.png") as TextureImporter;
            if (imp != null && (imp.spriteImportMode != SpriteImportMode.Single || !Mathf.Approximately(imp.spritePixelsPerUnit, 32f)))
            {
                imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.spritePixelsPerUnit = 32f;
                imp.filterMode = FilterMode.Point; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false;
                var st = new TextureImporterSettings(); imp.ReadTextureSettings(st); st.spriteAlignment = (int)SpriteAlignment.BottomCenter; imp.SetTextureSettings(st);
                imp.SaveAndReimport();
                stairSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Sky/sky_stair.png");
            }
            var stair = new GameObject("OldStair");
            stair.transform.position = new Vector3(13.5f, 10.4f, 0f);
            stair.AddComponent<SpriteRenderer>().sprite = stairSprite;
            stair.AddComponent<YSort>();
            var scol = stair.AddComponent<BoxCollider2D>();
            scol.size = new Vector2(1.6f, 1.2f);
            scol.offset = new Vector2(0f, 1.0f);
            var up = new GameObject("Exit_Sky");
            up.transform.position = new Vector3(13.5f, 10.55f, 0f);
            var ucol = up.AddComponent<BoxCollider2D>();
            ucol.isTrigger = true;
            ucol.size = new Vector2(1.2f, 0.4f);
            var upExit = up.AddComponent<SceneExit>();
            upExit.targetScene = "SkyIslands";
            upExit.spawnId = "stair";
            upExit.requireFlag = "told_lantern_2";
            upExit.blockedText = "An old stone stair climbs into the clouds, but the way is cold and dark. The Elder may know of it.";
            upExit.pushBack = Vector2.down;
            var skySpawn = new GameObject("Spawn_sky");
            skySpawn.transform.position = new Vector3(13.5f, 9.6f, 0f);
            skySpawn.AddComponent<SpawnPoint>().id = "sky";
        }

        var smith = Npc<TalkNPC>("Blacksmith", "smith", new Vector2(-11.4f, 0.4f), false);
        smith.speakerName = "Blacksmith";
        smith.lines = new[]
        {
            "Bring me iron and I'll make you a blade worth swinging. ...Ah, who am I fooling.",
            "Nobody's dug ore in months. Not with those things prowling the hills.",
        };
        smith.linesAfterFlag = new[] { "That old sword of yours holds up. It's not the steel that's failing out there - it's the light." };
        smith.epilogueLines = new[] { "Folk are already talking about digging the old mine again. I'll have real iron by spring!", "Keep that sword. It's earned a rest - so have you." };
        var kid = Npc<TalkNPC>("Child", "child", new Vector2(2.2f, -1.6f), false);
        kid.speakerName = "Pip";
        kid.lines = new[] { "Are you gonna fight monsters? Can I come?", "...Mum says no." };
        kid.linesAfterFlag = new[] { "When the lanterns are lit again, can we play by the forest? Promise?" };
        kid.wantItem = "apple";
        kid.wantHint = "...Hey, you don't have an apple, do you? I'm SO hungry.";
        kid.wantAsk = "Pip stares at your apple. Give it to Pip?";
        kid.wantThanks = new[] { "An apple! You're the best!", "Here - I found these by the well. Finders keepers, but you can have 'em." };
        kid.rewardGold = 12;
        kid.epilogueLines = new[] { "The lanterns are lit! Mum says I can go to the forest now - and the slimes are friendly again!" };
        var granny = Npc<TalkNPC>("Granny", "granny", new Vector2(-5.6f, -7.3f), false);
        granny.speakerName = "Old Maren";
        granny.lines = new[]
        {
            "When I was a girl the lanterns burned every night, and we'd sing to them on the hill.",
            "Nobody sings anymore, dear. Nobody's had much to sing about.",
        };
        granny.linesAfterFlag = new[] { "Bring them home, dear. I'd like to hear the singing one more time." };
        granny.wantItem = "bread";
        granny.wantHint = "My old hands can't knead dough like they used to... I do miss a fresh loaf.";
        granny.wantAsk = "Old Maren eyes your bread. Give it to her?";
        granny.wantThanks = new[] { "Oh, bless you, dear. Still warm, too.", "Take this - my mother's tonic. It's mended more scrapes than I can count." };
        granny.rewardItem = "potion";
        granny.epilogueLines = new[] { "Listen... can you hear it? They're singing on the hill again.", "I'd nearly forgotten the words. Thank you, dear." };
        var guard = Npc<TalkNPC>("Guard", "guard", new Vector2(16.3f, 1.4f), false);
        guard.speakerName = "Guard";
        guard.lines = new[]
        {
            "This road runs east to the Cursed Land. My orders are to turn people back.",
            "Go and see the Elder first. If the Elder says you go, you go.",
        };
        guard.linesAfterFlag = new[] { "The Elder's blessing, eh? Then mind the red sands. Things move under them." };
        guard.wantItem = "bread";
        guard.wantHint = "Twelve hours on this road and nobody's thought to bring me lunch.";
        guard.wantAsk = "The guard's stomach growls. Share your bread?";
        guard.wantThanks = new[] { "Now THAT is a proper ration. Here, for your trouble." };
        guard.rewardGold = 10;
        guard.epilogueLines = new[] { "Quiet road today. Quiet road every day now, I hope.", "If anyone asks who to thank, I'll send them your way." };

        var ws = new GameObject("Waystone");
        ws.transform.position = new Vector3(-3f, -8.6f, 0f);
        var wsr = ws.AddComponent<SpriteRenderer>();
        wsr.sprite = stone[0];
        var wa = ws.AddComponent<SpriteFrameAnimator>();
        wa.frames = stone;
        wa.fps = 4f;
        ws.AddComponent<YSort>();
        var wcol = ws.AddComponent<BoxCollider2D>();
        wcol.size = new Vector2(0.55f, 0.3f);
        wcol.offset = new Vector2(0f, 0.2f);
        var talk = new GameObject("Interact");
        talk.transform.SetParent(ws.transform, false);
        var tcol = talk.AddComponent<CircleCollider2D>();
        tcol.isTrigger = true;
        tcol.radius = 1.1f;
        tcol.offset = new Vector2(0f, 0.4f);
        var save = talk.AddComponent<SavePoint>();
        save.promptText = "Press E to rest and save";
        save.speakerName = "Waystone";

        var locket = new GameObject("LostLocket");
        locket.transform.position = new Vector3(30.5f, -6f, 0f);
        locket.AddComponent<SpriteRenderer>().sprite = items[3];
        locket.AddComponent<YSort>();
        var lcol = locket.AddComponent<CircleCollider2D>();
        lcol.isTrigger = true;
        lcol.radius = 0.45f;
        var lp = locket.AddComponent<ItemPickup>();
        lp.kind = ItemPickup.Kind.Item;
        lp.itemId = "locket";
        lp.message = "You found a locket. Someone in the village must be missing it.";

        new GameObject("Spawn_south").AddComponent<SpawnPoint>().id = "south";
        GameObject.Find("Spawn_south").transform.position = new Vector3(0f, -15.1f, 0f);
        var eastSpawn = new GameObject("Spawn_east");
        eastSpawn.transform.position = new Vector3(32.5f, -0.4f, 0f);
        eastSpawn.AddComponent<SpawnPoint>().id = "east";
        var exit = new GameObject("Exit_CursedLand");
        exit.transform.position = new Vector3(34.6f, 0f, 0f);
        var ecol = exit.AddComponent<BoxCollider2D>();
        ecol.isTrigger = true;
        ecol.size = new Vector2(0.8f, 2f);
        var se = exit.AddComponent<SceneExit>();
        se.targetScene = "CursedLand";
        se.spawnId = "west";
        se.requireFlag = "lantern_quest";
        se.blockedText = "This road leads to the Cursed Land. The Elder will want to see you first.";
        se.pushBack = Vector2.left;
        var home = new GameObject("Exit_ForestPath");
        home.transform.position = new Vector3(0f, -16.6f, 0f);
        var hcol = home.AddComponent<BoxCollider2D>();
        hcol.isTrigger = true;
        hcol.size = new Vector2(2f, 0.8f);
        var hse = home.AddComponent<SceneExit>();
        hse.targetScene = "ForestPath";
        hse.spawnId = "north";
        hse.pushBack = Vector2.up;
        new GameObject("StartingKit").AddComponent<StartingKit>();

        var player = Scene1Setup.SetupPlayer(new Vector3(0f, -12.5f, 0f));
        SetupPlayerCombat(player);

        var follow = camGo.AddComponent<CameraFollow>();
        follow.target = player.transform;
        follow.useBounds = true;
        follow.boundsMin = new Vector2(MX0, MY0);
        follow.boundsMax = new Vector2(MX1 + 1, MY1 + 1);

        var hud = new GameObject("PrologueHUD").AddComponent<PrologueHUD>();
        hud.showMovementTutorial = false;
        hud.showHealthOnStart = true;
        hud.startCaption = "Chapter 1:  The Village";

        var menu = new GameObject("GameMenu").AddComponent<GameMenuUI>();
        menu.coinIcon = items[0];
        menu.potionIcon = items[2];
        menu.locketIcon = items[3];
        menu.shieldIcon = items[4];
        menu.lanternIcon = items[5];
        menu.swordIcon = SwordIcon();
        SetCryptIcons(menu);

        if (System.IO.File.Exists("Assets/Maps/Own/village.json"))
            OwnDress.Apply("Assets/Maps/Own/village.json", floor, decor, furn, new RectInt(-26, -20, 63, 40), true, false, "Woods");

        EditorSceneManager.SaveScene(scene, VillageScene);
        Debug.Log("VillageBuilder: Village.unity saved");
    }

    public static void SetCryptIcons(GameMenuUI menu)
    {
        var crypt = GraveyardBuild.Crypt();
        if (crypt.Length < 16) return;
        menu.knivesIcon = crypt[12];
        menu.keyIcon = crypt[9];
    }

    public static Sprite SwordIcon() =>
        PixelImport.SliceGrid("Assets/Sprites/UI/sword_pickup.png", "sword_pickup", false).FirstOrDefault();

    static Transform Marker(Transform parent, string name, Vector2 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        return go.transform;
    }

    static void Portal(Transform parent, string name, Vector2 pos, Vector2 size, Transform destination,
                       DoorPortal.Direction dir, Vector2 boundsMin, Vector2 boundsMax, string text)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = size;
        var p = go.AddComponent<DoorPortal>();
        p.destination = destination;
        p.requireDirection = dir;
        p.destinationUsesBounds = true;
        p.destinationBoundsMin = boundsMin;
        p.destinationBoundsMax = boundsMax;
        p.arriveText = text;
    }

    static Transform breakParent;

    static void BuildInterior(string kind, int ox, int oy, Tilemap floor, Tilemap decor, Tilemap walls, Tilemap furn,
                              Tilemap blockers, TileBase blocker)
    {
        for (int x = 0; x <= 7; x++)
            for (int y = 0; y <= 3; y++)
                floor.SetTile(P(ox + x, oy + y), T(Wood));
        floor.SetTile(P(ox + 3, oy - 1), T(Stone));
        floor.SetTile(P(ox + 4, oy - 1), T(Stone));
        for (int x = -1; x <= 8; x++)
        {
            walls.SetTile(P(ox + x, oy + 6), T(WallTop));
            if (x != 3 && x != 4) walls.SetTile(P(ox + x, oy - 1), T(WallTop));
        }
        for (int y = -1; y <= 6; y++)
        {
            walls.SetTile(P(ox - 1, oy + y), T(WallTop));
            walls.SetTile(P(ox + 8, oy + y), T(WallTop));
        }
        for (int x = 0; x <= 7; x++)
        {
            walls.SetTile(P(ox + x, oy + 5), T(Wall));
            walls.SetTile(P(ox + x, oy + 4), T(WallBase));
        }
        walls.SetTile(P(ox + 1, oy + 5), T(Window));
        walls.SetTile(P(ox + 6, oy + 5), T(Window));
        blockers.SetTile(P(ox + 3, oy - 2), blocker);
        blockers.SetTile(P(ox + 4, oy - 2), blocker);
        decor.SetTile(P(ox + 3, oy), T(Doormat));
        decor.SetTile(P(ox + 4, oy), T(Doormat));

        void F(int x, int y, string t)
        {
            string kind = BreakablesBuild.KindOf(t);
            if (kind != null) BreakablesBuild.Make(kind, ox + x, oy + y, breakParent);
            else furn.SetTile(P(ox + x, oy + y), T(t));
        }
        const float Big = 1.5f, Small = 1.3f;
        float Back(float left, string t, float sc) => InteriorProp.BackWall(t, ox + left, oy + 4f, sc, true) - ox + 0.04f;
        float BackR(float right, string t, float sc) => InteriorProp.BackWall(t, ox + right, oy + 4f, sc, false) - ox - 0.04f;
        void Side(bool leftWall, float y, string t, float sc) => InteriorProp.SideWall(t, leftWall ? ox + 0.02f : ox + 7.98f, oy + y, sc, leftWall);
        void Free(float cx, float y, string t, float sc) => InteriorProp.Free(t, ox + cx, oy + y, sc);
        float l, r;
        switch (kind)
        {
            case "elder":
                walls.SetTile(P(ox + 3, oy + 5), T(Shelf)); walls.SetTile(P(ox + 4, oy + 5), T(Painting));
                l = Back(0f, Bed, Big); l = Back(l, Wardrobe, Big);
                InteriorProp.BackWall(Desk, ox + 3.5f, oy + 4f, Big, null);
                r = BackR(8f, Clock, Big); r = BackR(r, Bookshelf, Big); BackR(r, Bookshelf, Big);
                Side(true, 1.3f, Lamp, Small); Side(true, 0.05f, Plant, Small);
                Side(false, 1.0f, Armchair, Small); Free(5.9f, 1.1f, Candles, Small);
                break;
            case "shop":
                walls.SetTile(P(ox + 2, oy + 5), T(Shelf)); walls.SetTile(P(ox + 5, oy + 5), T(Shelf));
                for (int x = 2; x <= 5; x++) F(x, 2, Counter);
                l = Back(0f, Cupboard, Big); Back(l, Cupboard, Big);
                F(6, 3, Crate); F(7, 3, Barrel); F(7, 2, Barrel);
                F(0, 0, "furniture2_8"); F(7, 0, "furniture2_8"); F(6, 0, Pot);
                break;
            case "farmer":
                walls.SetTile(P(ox + 3, oy + 4), T(Sconce));
                Back(0f, Bed, Big);
                r = BackR(8f, Firewood, Small); r = BackR(r, Stove, Big); BackR(r, Counter, Big);
                Free(2f, 1.0f, Table, Big); Free(0.9f, 1.05f, Chair, Small); Free(3.1f, 1.05f, Chair, Small);
                F(7, 0, "furniture2_8"); Side(false, 1.2f, Bucket, Small);
                break;
            case "cottageA":
                walls.SetTile(P(ox + 4, oy + 5), T(Painting));
                l = Back(0f, TallPlant, Small); Back(l, Bookshelf, Big);
                r = BackR(8f, Bed, Big); BackR(r, Wardrobe, Big);
                Free(2.2f, 1.2f, RoundTable, Big); Free(3.4f, 1.2f, Cushion, Small);
                Side(false, 0.1f, Lamp, Small); Side(true, 0.1f, Chest, Small);
                break;
            default:
                walls.SetTile(P(ox + 3, oy + 5), T(Shelf));
                l = Back(0f, Bed, Big); Back(l + 0.3f, Candles, Small);
                r = BackR(8f, Bookshelf, Big); BackR(r, Bookshelf, Big);
                Side(false, 1.0f, Armchair, Small); F(7, 0, Pot); Side(true, 0.05f, Plant, Small);
                break;
        }
    }

    public static void SetupPlayerCombat(GameObject player)
    {
        var actions = PixelImport.SliceGrid("Assets/Sprites/Player/player_actions.png", "player_actions", true);
        var swordSet = PixelImport.SliceGrid("Assets/Sprites/Player/player_sword_sheet.png", "player_sword_sheet", true);
        var slashes = PixelImport.SliceGrid("Assets/Sprites/Player/sword_actions.png", "sword_actions", true);
        var pc = player.GetComponent<PlayerCombat>();
        if (pc == null) pc = player.AddComponent<PlayerCombat>();
        pc.canRoll = true;
        pc.canPunch = true;
        if (actions.Length >= 12)
        {
            pc.punchDown = Take(actions, 0, 2); pc.punchUp = Take(actions, 2, 2);
            pc.punchLeft = Take(actions, 4, 2); pc.punchRight = Take(actions, 6, 2);
            pc.rollFrames = Take(actions, 8, 4);
        }
        if (swordSet.Length >= 24) pc.swordWalkSet = swordSet;
        if (slashes.Length >= 12)
        {
            pc.slashDown = Take(slashes, 0, 2); pc.slashUp = Take(slashes, 2, 2);
            pc.slashLeft = Take(slashes, 4, 2); pc.slashRight = Take(slashes, 6, 2);
            pc.chargedDown = Take(slashes, 8, 1); pc.chargedUp = Take(slashes, 9, 1);
            pc.chargedLeft = Take(slashes, 10, 1); pc.chargedRight = Take(slashes, 11, 1);
        }
        var crypt = GraveyardBuild.Crypt();
        if (crypt.Length > 13) pc.knifeSprite = crypt[13];
        pc.hasSword = true;
        EditorUtility.SetDirty(pc);
    }

    static void Building(string name, string png, Vector2 position)
    {
        var sprite = PixelImport.SliceGrid(png, System.IO.Path.GetFileNameWithoutExtension(png), true, 96).FirstOrDefault();
        var go = new GameObject(name);
        go.transform.position = position;
        go.AddComponent<SpriteRenderer>().sprite = sprite;
        go.AddComponent<YSort>();
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(2.6f, 1.25f);
        col.offset = new Vector2(0f, 0.65f);
    }

    static TNpc Npc<TNpc>(string name, string look, Vector2 position, bool strange) where TNpc : Interactable
    {
        var frames = PixelImport.SliceGrid($"Assets/Sprites/NPCs/npc_{look}.png", $"npc_{look}", true);
        var go = new GameObject(name);
        go.transform.position = position;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames.Length > 0 ? frames[0] : null;
        var anim = go.AddComponent<SpriteFrameAnimator>();
        anim.frames = Take(frames, 0, 2);
        anim.fps = 2f;
        go.AddComponent<YSort>();
        var body = go.AddComponent<BoxCollider2D>();
        body.size = new Vector2(0.5f, 0.3f);
        body.offset = new Vector2(0f, 0.15f);
        if (strange) go.AddComponent<StrangeTwitch>();

        var talk = new GameObject("Talk");
        talk.transform.SetParent(go.transform, false);
        var tc = talk.AddComponent<CircleCollider2D>();
        tc.isTrigger = true;
        tc.radius = 1.1f;
        tc.offset = new Vector2(0f, 0.4f);
        var npc = talk.AddComponent<TNpc>();
        npc.portrait = sr.sprite;
        return npc;
    }

    static void LinkPrologue()
    {
        var scene = EditorSceneManager.OpenScene(ForestScene, OpenSceneMode.Single);
        var director = Object.FindObjectsByType<FightDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        if (director != null)
        {
            director.nextScene = "Village";
            EditorUtility.SetDirty(director);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("VillageBuilder: prologue ending now leads to the Village");
        }
        else Debug.LogWarning("VillageBuilder: no FightDirector in ForestPath - prologue not linked");
    }

    static void AddToBuildSettings()
    {
        var list = EditorBuildSettings.scenes.Where(s => s.path != HouseScene && s.path != ForestScene && s.path != VillageScene).ToList();
        list.Insert(0, new EditorBuildSettingsScene(VillageScene, true));
        list.Insert(0, new EditorBuildSettingsScene(ForestScene, true));
        list.Insert(0, new EditorBuildSettingsScene(HouseScene, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    static Sprite[] Take(Sprite[] all, int start, int count) => all.Skip(start).Take(count).ToArray();
    static Vector3Int P(int x, int y) => new Vector3Int(x, y, 0);

    static TileBase T(string name)
    {
        var t = AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/{name}.asset");
        if (t == null) Debug.LogWarning($"VillageBuilder: missing tile asset {name}");
        return t;
    }

    static void Fill(Tilemap map, int x0, int y0, int x1, int y1, string tile)
    {
        var t = T(tile);
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                map.SetTile(P(x, y), t);
    }

    static void Area9(Tilemap map, string sheet, int first, int left, int bottom, int w, int h)
    {
        for (int cx = 0; cx < w; cx++)
            for (int cy = 0; cy < h; cy++)
            {
                int ix = cx == 0 ? 0 : (cx == w - 1 ? 2 : 1);
                int iy = cy == h - 1 ? 0 : (cy == 0 ? 2 : 1);
                map.SetTile(P(left + cx, bottom + cy), T($"{sheet}_{first + iy * 3 + ix}"));
            }
    }

    static TileBase BlockerTile()
    {
        string path = $"{PixelImport.TileDir}/blocker.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (existing != null) return existing;
        var source = T("terrain_9") as Tile;
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = source != null ? source.sprite : null;
        tile.colliderType = Tile.ColliderType.Grid;
        AssetDatabase.CreateAsset(tile, path);
        return tile;
    }

    static Tilemap Map(GameObject grid, string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(grid.transform, false);
        go.GetComponent<TilemapRenderer>().sortingOrder = sortingOrder;
        return go.GetComponent<Tilemap>();
    }

    static void EnsureCollider(Tilemap map)
    {
        if (map.GetComponent<TilemapCollider2D>() == null) map.gameObject.AddComponent<TilemapCollider2D>();
    }
}
