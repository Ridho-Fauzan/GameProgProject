using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Generator otomatis: membuat sprite, animation clip, animator controller, dan scene level.
/// Jalankan dari menu: Tools > Platformer > Build Level Scene.
/// Aman dijalankan berulang kali (aset lama akan ditimpa).
/// </summary>
public static class GameSceneBuilder
{
    const string ArtDir = "Assets/Art/Generated";
    const string AnimDir = "Assets/Animations";
    const string ScenePath = "Assets/Scenes/Level1.unity";
    const int PixelsPerUnit = 16;

    // Urutan render (sorting order)
    const int SortClouds = -40, SortMountains = -30, SortHills = -20, SortDecor = -5;
    const int SortGround = 0, SortItems = 5, SortEnemy = 8, SortPlayer = 10;

    static readonly Color SkyColor = new Color(0.53f, 0.79f, 0.96f);

    class ArtSet
    {
        public Sprite[] playerIdle, playerRun, slimeWalk, coinSpin;
        public Sprite playerJump, playerFall, heart, bolt;
        public Sprite grass, dirt, platform, mountains, hills, cloud, bush, tree, flag;
        public RuntimeAnimatorController playerController, slimeController, coinController;
        public PhysicsMaterial2D noFriction;
    }

    [MenuItem("Tools/Platformer/Build Level Scene")]
    public static void BuildFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
        EditorUtility.DisplayDialog("Platformer", "Level1 berhasil dibuat.\nTekan Play untuk mencoba.", "OK");
    }

    /// <summary>Entry point untuk batch mode: Unity -batchmode -executeMethod GameSceneBuilder.Build -quit</summary>
    public static void Build()
    {
        EnsureFolder(ArtDir);
        EnsureFolder(AnimDir);
        EnsureFolder("Assets/Scenes");

        var art = CreateArt();
        CreateAnimations(art);
        BuildScene(art);

        PlayerSettings.productName = "Pixel Runner";
        PlayerSettings.companyName = "GameProg Kelompok";
        AssetDatabase.SaveAssets();
        Debug.Log("[GameSceneBuilder] Level1 berhasil dibuat di " + ScenePath);
    }

    // ================================================================ ART

    static ArtSet CreateArt()
    {
        var a = new ArtSet();
        var center = new Vector2(0.5f, 0.5f);
        var bottom = new Vector2(0.5f, 0f);

        a.playerIdle = SaveFrames("Player_Idle", GameArt.PlayerIdle(), center);
        a.playerRun = SaveFrames("Player_Run", GameArt.PlayerRun(), center);
        a.playerJump = SaveSprite("Player_Jump", GameArt.PlayerJump(), center);
        a.playerFall = SaveSprite("Player_Fall", GameArt.PlayerFall(), center);
        a.slimeWalk = SaveFrames("Slime_Walk", GameArt.SlimeWalk(), center);
        a.coinSpin = SaveFrames("Coin_Spin", GameArt.CoinSpin(), center);
        a.heart = SaveSprite("Heart", GameArt.Heart(), center);
        a.bolt = SaveSprite("Bolt", GameArt.Bolt(), center);

        a.grass = SaveSprite("Tile_Grass", GameArt.GrassTile(), center);
        a.dirt = SaveSprite("Tile_Dirt", GameArt.DirtTile(), center);
        a.platform = SaveSprite("Tile_Platform", GameArt.PlatformTile(), center);
        a.mountains = SaveSprite("BG_Mountains", GameArt.Mountains(), bottom);
        a.hills = SaveSprite("BG_Hills", GameArt.Hills(), bottom);
        a.cloud = SaveSprite("BG_Cloud", GameArt.Cloud(), center);
        a.bush = SaveSprite("Decor_Bush", GameArt.Bush(), bottom);
        a.tree = SaveSprite("Decor_Tree", GameArt.Tree(), bottom);
        a.flag = SaveSprite("Goal_Flag", GameArt.Flag(), bottom);

        string matPath = ArtDir + "/NoFriction.physicsMaterial2D";
        AssetDatabase.DeleteAsset(matPath);
        a.noFriction = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
        AssetDatabase.CreateAsset(a.noFriction, matPath);

        return a;
    }

    static Sprite[] SaveFrames(string name, PixelCanvas[] frames, Vector2 pivot)
    {
        var sprites = new Sprite[frames.Length];
        for (int i = 0; i < frames.Length; i++) sprites[i] = SaveSprite($"{name}_{i}", frames[i], pivot);
        return sprites;
    }

    static Sprite SaveSprite(string name, PixelCanvas canvas, Vector2 pivot)
    {
        string path = $"{ArtDir}/{name}.png";
        var tex = canvas.ToTexture();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect; // wajib untuk draw mode Tiled
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ================================================================ ANIMATION

    static void CreateAnimations(ArtSet a)
    {
        var idle = CreateSpriteClip("Player_Idle", a.playerIdle, 3f, true);
        var run = CreateSpriteClip("Player_Run", a.playerRun, 10f, true);
        var jump = CreateSpriteClip("Player_Jump", new[] { a.playerJump }, 10f, false);
        var fall = CreateSpriteClip("Player_Fall", new[] { a.playerFall }, 10f, false);

        string path = AnimDir + "/Player.controller";
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("VelocityY", AnimatorControllerParameterType.Float);

        var sm = ctrl.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle", new Vector3(300, 0));
        var sRun = sm.AddState("Run", new Vector3(300, 120));
        var sJump = sm.AddState("Jump", new Vector3(600, 0));
        var sFall = sm.AddState("Fall", new Vector3(600, 120));
        sIdle.motion = idle;
        sRun.motion = run;
        sJump.motion = jump;
        sFall.motion = fall;
        sm.defaultState = sIdle;

        // Idle <-> Run berdasarkan kecepatan
        AddCondition(Instant(sIdle.AddTransition(sRun)), AnimatorConditionMode.Greater, 0.1f, "Speed", AnimatorConditionMode.If, "IsGrounded");
        AddCondition(Instant(sRun.AddTransition(sIdle)), AnimatorConditionMode.Less, 0.1f, "Speed", AnimatorConditionMode.If, "IsGrounded");

        // Udara: Any State -> Jump (naik) / Fall (turun)
        var toJump = Instant(sm.AddAnyStateTransition(sJump));
        toJump.canTransitionToSelf = false;
        AddCondition(toJump, AnimatorConditionMode.Greater, 0.1f, "VelocityY", AnimatorConditionMode.IfNot, "IsGrounded");

        var toFall = Instant(sm.AddAnyStateTransition(sFall));
        toFall.canTransitionToSelf = false;
        AddCondition(toFall, AnimatorConditionMode.Less, -0.1f, "VelocityY", AnimatorConditionMode.IfNot, "IsGrounded");

        // Mendarat
        Instant(sJump.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        Instant(sFall.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

        a.playerController = ctrl;
        a.slimeController = CreateSingleStateController("Slime", CreateSpriteClip("Slime_Walk", a.slimeWalk, 4f, true));
        a.coinController = CreateSingleStateController("Coin", CreateSpriteClip("Coin_Spin", a.coinSpin, 8f, true));
    }

    static AnimatorStateTransition Instant(AnimatorStateTransition t)
    {
        t.hasExitTime = false;
        t.duration = 0f;
        t.exitTime = 0f;
        return t;
    }

    static void AddCondition(AnimatorStateTransition t, AnimatorConditionMode floatMode, float threshold, string floatParam,
        AnimatorConditionMode boolMode, string boolParam)
    {
        t.AddCondition(floatMode, threshold, floatParam);
        t.AddCondition(boolMode, 0f, boolParam);
    }

    static AnimationClip CreateSpriteClip(string name, Sprite[] frames, float fps, bool loop)
    {
        string path = $"{AnimDir}/{name}.anim";
        AssetDatabase.DeleteAsset(path);

        var clip = new AnimationClip { frameRate = fps, name = name };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");

        // Key terakhir menahan frame terakhir supaya durasi tiap frame sama.
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    static RuntimeAnimatorController CreateSingleStateController(string name, AnimationClip clip)
    {
        string path = $"{AnimDir}/{name}.controller";
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var state = ctrl.layers[0].stateMachine.AddState(clip.name);
        state.motion = clip;
        ctrl.layers[0].stateMachine.defaultState = state;
        return ctrl;
    }

    // ================================================================ SCENE

    // Data level: (xMin, xMax, topY)
    static readonly Vector3[] GroundSegments =
    {
        new Vector3(-30f, 22f, 0f), // diperpanjang melewati dinding kiri supaya tepi layar tidak kosong
        new Vector3(25f, 45f, 0f),
        new Vector3(49f, 58f, 0f),
        new Vector3(58f, 62f, 2f),
        new Vector3(62f, 70f, 0f),
        new Vector3(74f, 95f, 0f),
        new Vector3(95f, 140f, 1.5f),
    };

    static readonly Vector3[] Platforms =
    {
        new Vector3(6f, 10f, 2.5f),
        new Vector3(12f, 16f, 4.5f),
        new Vector3(29f, 33f, 2.5f),
        new Vector3(36f, 40f, 4.5f),
        new Vector3(46f, 48f, 1.5f),
        new Vector3(64f, 68f, 3.5f),
        new Vector3(70.5f, 73.5f, 2f),
        new Vector3(79f, 83f, 3f),
        new Vector3(85f, 89f, 5.5f),
        new Vector3(103f, 107f, 4f),
        new Vector3(110f, 113f, 6f),
    };

    static readonly Vector2[] Coins =
    {
        new Vector2(2, 0.8f), new Vector2(3, 0.8f), new Vector2(4, 0.8f),
        new Vector2(7, 3.3f), new Vector2(8, 3.3f), new Vector2(9, 3.3f),
        new Vector2(13, 5.3f), new Vector2(14, 5.3f), new Vector2(15, 5.3f),
        new Vector2(22.5f, 2f), new Vector2(23.5f, 2.8f), new Vector2(24.5f, 2f),
        new Vector2(27, 0.8f),
        new Vector2(30, 3.3f), new Vector2(32, 3.3f),
        new Vector2(37, 5.3f), new Vector2(38, 5.3f), new Vector2(39, 5.3f),
        new Vector2(47, 2.6f),
        new Vector2(59, 2.8f), new Vector2(61, 2.8f),
        new Vector2(65, 4.3f), new Vector2(66, 4.3f), new Vector2(67, 4.3f),
        new Vector2(71.5f, 2.8f), new Vector2(72.5f, 2.8f),
        new Vector2(76, 0.8f), new Vector2(77, 0.8f), new Vector2(78, 0.8f),
        new Vector2(80, 3.8f), new Vector2(81, 3.8f), new Vector2(82, 3.8f),
        new Vector2(86, 6.3f), new Vector2(88, 6.3f),
        new Vector2(99, 2.3f), new Vector2(100, 2.3f), new Vector2(101, 2.3f),
        new Vector2(104, 4.8f), new Vector2(105, 4.8f), new Vector2(106, 4.8f),
        new Vector2(111, 6.8f), new Vector2(112, 6.8f),
        new Vector2(115, 2.3f), new Vector2(116, 2.3f), new Vector2(117, 2.3f),
    };

    static readonly Vector2[] HealthPotions = { new Vector2(31, 3.3f), new Vector2(60, 2.8f), new Vector2(87, 6.3f) };
    static readonly Vector2[] SpeedBoosts = { new Vector2(43, 0.9f), new Vector2(97, 2.4f) };

    // (x, groundTopY, patrolDistance)
    static readonly Vector3[] Enemies =
    {
        new Vector3(18f, 0f, 2.5f),
        new Vector3(35f, 0f, 3f),
        new Vector3(41f, 0f, 2f),
        new Vector3(53f, 0f, 3f),
        new Vector3(66f, 3.5f, 2f),
        new Vector3(78f, 0f, 3f),
        new Vector3(90f, 0f, 3f),
        new Vector3(105f, 4f, 2f),
        new Vector3(108f, 1.5f, 3f),
        new Vector3(114f, 1.5f, 2f),
    };

    static readonly Vector2[] Bushes = { new Vector2(-8, 0), new Vector2(5, 0), new Vector2(19.5f, 0), new Vector2(33, 0), new Vector2(52, 0), new Vector2(82, 0), new Vector2(102, 1.5f) };
    static readonly Vector2[] Trees = { new Vector2(-11, 0), new Vector2(11, 0), new Vector2(28, 0), new Vector2(43.5f, 0), new Vector2(67, 0), new Vector2(76, 0), new Vector2(92, 0), new Vector2(98, 1.5f), new Vector2(119, 1.5f) };

    static readonly Vector3 PlayerSpawn = new Vector3(-10f, 0.6f, 0f);
    static readonly Vector2 GoalPosition = new Vector2(121f, 1.5f);
    static readonly Vector2 WorldMin = new Vector2(-14f, -4f);
    static readonly Vector2 WorldMax = new Vector2(124f, 20f);

    static void BuildScene(ArtSet a)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Lighting 2D (URP): satu global light supaya sprite Lit tampil terang.
        var lightGo = new GameObject("Global Light 2D");
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.intensity = 1f;

        // --- Player
        var player = CreateSpriteObject("Player", null, a.playerIdle[0], PlayerSpawn, SortPlayer);
        player.tag = "Player";
        var prb = player.AddComponent<Rigidbody2D>();
        prb.gravityScale = 3f;
        prb.freezeRotation = true;
        prb.interpolation = RigidbodyInterpolation2D.Interpolate;
        prb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var pcol = player.AddComponent<CapsuleCollider2D>();
        pcol.size = new Vector2(0.6f, 0.9f);
        pcol.offset = new Vector2(0f, -0.05f);
        pcol.sharedMaterial = a.noFriction;
        player.AddComponent<Animator>().runtimeAnimatorController = a.playerController;
        var playerComp = player.AddComponent<Player>();
        SetFields(playerComp, ("moveSpeed", 6f), ("maxHealth", 3));

        // --- Camera
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        camGo.transform.position = new Vector3(PlayerSpawn.x, PlayerSpawn.y + 1.5f, -10f);
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SkyColor;
        camGo.AddComponent<AudioListener>();
        var follow = camGo.AddComponent<CameraFollow>();
        SetFields(follow, ("target", player.transform), ("minBounds", WorldMin), ("maxBounds", WorldMax));

        // --- Game Manager
        var gmGo = new GameObject("GameManager");
        var gm = gmGo.AddComponent<GameManager>();
        SetFields(gm,
            ("player", playerComp),
            ("heartIcon", a.heart.texture),
            ("coinIcon", a.coinSpin[0].texture),
            ("boltIcon", a.bolt.texture));

        BuildBackground(a);
        BuildLevel(a);

        EditorSceneManager.SaveScene(scene, ScenePath);

        // Masukkan Level1 sebagai scene pertama di Build Settings.
        var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != ScenePath) scenes.Add(s);
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static void BuildBackground(ArtSet a)
    {
        var root = new GameObject("Background").transform;

        // Gunung (paling jauh, bergerak paling lambat terhadap layar)
        var mountains = CreateParallaxLayer("Mountains", root, 0.8f, new Vector3(0f, -2f, 0f));
        CreateTiled("Sprite", mountains, a.mountains, new Vector2(200f, 4f), Vector3.zero, SortMountains, 2f);

        // Bukit
        var hills = CreateParallaxLayer("Hills", root, 0.55f, new Vector3(0f, -1.5f, 0f));
        CreateTiled("Sprite", hills, a.hills, new Vector2(200f, 2f), Vector3.zero, SortHills, 2f);

        // Awan
        var clouds = CreateParallaxLayer("Clouds", root, 0.9f, Vector3.zero);
        for (int i = 0; i < 18; i++)
        {
            float x = -30f + i * 13f + (i % 3) * 2.5f;
            float y = 6f + (i % 4) * 1.2f;
            var cloud = CreateSpriteObject($"Cloud_{i}", clouds, a.cloud, new Vector3(x, y, 0f), SortClouds);
            cloud.transform.localScale = Vector3.one * (1f + (i % 3) * 0.3f);
        }
    }

    static Transform CreateParallaxLayer(string name, Transform parent, float factor, Vector3 position)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        SetFields(go.AddComponent<ParallaxLayer>(), ("parallaxFactor", factor));
        return go.transform;
    }

    static void BuildLevel(ArtSet a)
    {
        var world = new GameObject("World").transform;

        // Tanah
        var ground = new GameObject("Ground").transform;
        ground.SetParent(world, false);
        foreach (var g in GroundSegments) CreateGround(ground, a, g.x, g.y, g.z, -6f);

        // Dinding tak terlihat di ujung kiri & kanan world
        CreateWall(world, "Wall_Left", WorldMin.x - 0.5f);
        CreateWall(world, "Wall_Right", WorldMax.x + 0.5f);

        // Platform one-way (bisa dilompati dari bawah)
        var platforms = new GameObject("Platforms").transform;
        platforms.SetParent(world, false);
        for (int i = 0; i < Platforms.Length; i++)
        {
            var p = Platforms[i];
            float w = p.y - p.x;
            var go = new GameObject($"Platform_{i}");
            go.transform.SetParent(platforms, false);
            go.transform.position = new Vector3((p.x + p.y) * 0.5f, p.z - 0.25f, 0f);
            CreateTiled("Sprite", go.transform, a.platform, new Vector2(w, 0.5f), Vector3.zero, SortGround);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(w, 0.5f);
            col.usedByEffector = true;
            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
        }

        // Dekorasi
        var decor = new GameObject("Decor").transform;
        decor.SetParent(world, false);
        foreach (var b in Bushes) CreateSpriteObject("Bush", decor, a.bush, new Vector3(b.x, b.y - 0.1f, 0f), SortDecor);
        foreach (var t in Trees) CreateSpriteObject("Tree", decor, a.tree, new Vector3(t.x, t.y - 0.1f, 0f), SortDecor - 1);

        // Consumables
        var items = new GameObject("Consumables").transform;
        items.SetParent(world, false);
        foreach (var c in Coins)
        {
            var go = CreateConsumable<Coin>("Coin", items, a.coinSpin[0], c, 0.35f);
            go.AddComponent<Animator>().runtimeAnimatorController = a.coinController;
        }
        foreach (var h in HealthPotions)
            SetFields(CreateConsumable<HealthPotion>("HealthPotion", items, a.heart, h, 0.4f).GetComponent<HealthPotion>(), ("scoreValue", 25));
        foreach (var s in SpeedBoosts)
            SetFields(CreateConsumable<SpeedBoost>("SpeedBoost", items, a.bolt, s, 0.4f).GetComponent<SpeedBoost>(), ("scoreValue", 25));

        // Musuh
        var enemies = new GameObject("Enemies").transform;
        enemies.SetParent(world, false);
        for (int i = 0; i < Enemies.Length; i++)
        {
            var e = Enemies[i];
            var go = CreateSpriteObject($"Slime_{i}", enemies, a.slimeWalk[0], new Vector3(e.x, e.y + 0.55f, 0f), SortEnemy);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.mass = 2f;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.8f, 0.55f);
            col.offset = new Vector2(0f, -0.22f);
            col.sharedMaterial = a.noFriction;
            go.AddComponent<Animator>().runtimeAnimatorController = a.slimeController;
            var enemy = go.AddComponent<Enemy>();
            SetFields(enemy, ("maxHealth", 1), ("moveSpeed", 1.6f), ("patrolDistance", e.z), ("startMovingRight", i % 2 == 0));
        }

        // Finish
        var goal = CreateSpriteObject("Goal", world, a.flag, new Vector3(GoalPosition.x, GoalPosition.y, 0f), SortItems);
        var gcol = goal.AddComponent<BoxCollider2D>();
        gcol.size = new Vector2(1f, 2f);
        gcol.offset = new Vector2(0f, 1f);
        gcol.isTrigger = true;
        goal.AddComponent<Goal>();
    }

    static void CreateGround(Transform parent, ArtSet a, float xMin, float xMax, float topY, float bottomY)
    {
        float w = xMax - xMin;
        float h = topY - bottomY;
        var go = new GameObject($"Ground_{xMin:0}_{xMax:0}");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((xMin + xMax) * 0.5f, (topY + bottomY) * 0.5f, 0f);
        go.AddComponent<BoxCollider2D>().size = new Vector2(w, h);

        CreateTiled("Grass", go.transform, a.grass, new Vector2(w, 1f), new Vector3(0f, h * 0.5f - 0.5f, 0f), SortGround);
        CreateTiled("Dirt", go.transform, a.dirt, new Vector2(w, h - 1f), new Vector3(0f, -0.5f, 0f), SortGround);
    }

    static void CreateWall(Transform parent, string name, float x)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, 8f, 0f);
        go.AddComponent<BoxCollider2D>().size = new Vector2(1f, 30f);
    }

    static GameObject CreateConsumable<T>(string name, Transform parent, Sprite sprite, Vector2 pos, float radius) where T : Consumable
    {
        var go = CreateSpriteObject(name, parent, sprite, new Vector3(pos.x, pos.y, 0f), SortItems);
        var col = go.AddComponent<CircleCollider2D>();
        col.radius = radius;
        col.isTrigger = true;
        go.AddComponent<T>();
        return go;
    }

    // ================================================================ HELPERS

    static GameObject CreateSpriteObject(string name, Transform parent, Sprite sprite, Vector3 position, int sortingOrder)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = position;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        return go;
    }

    static void CreateTiled(string name, Transform parent, Sprite sprite, Vector2 size, Vector3 localPos, int sortingOrder, float scale = 1f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = size;
        sr.sortingOrder = sortingOrder;
    }

    /// <summary>Isi field [SerializeField] private lewat SerializedObject.</summary>
    static void SetFields(Object target, params (string name, object value)[] fields)
    {
        var so = new SerializedObject(target);
        foreach (var (name, value) in fields)
        {
            var prop = so.FindProperty(name);
            if (prop == null)
            {
                Debug.LogError($"[GameSceneBuilder] Field '{name}' tidak ditemukan di {target.GetType().Name}");
                continue;
            }
            switch (value)
            {
                case int i: prop.intValue = i; break;
                case float f: prop.floatValue = f; break;
                case bool b: prop.boolValue = b; break;
                case Vector2 v: prop.vector2Value = v; break;
                case Object o: prop.objectReferenceValue = o; break;
                default: Debug.LogError($"[GameSceneBuilder] Tipe tidak didukung untuk '{name}'"); break;
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
