using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

/// <summary>
/// Menyusun scene Level1 dari aset Kenney "Pixel Platformer" (CC0) di Assets/Art/Kenney.
/// - Sprite: diimpor sebagai pixel art (Point filter, 18 PPU, tanpa kompresi).
/// - Animasi: Animation Clip + Animator Controller untuk Player, Slime, Coin, dan Flag.
/// - World: Tilemap (Ground, OneWayPlatforms, Decor) dengan Tile asset di Assets/Tiles.
/// Jalankan lewat menu Tools > Platformer > Build Level Scene.
/// </summary>
public static class GameSceneBuilder
{
    const string KenneyDir = "Assets/Art/Kenney";
    const string AnimDir = "Assets/Animations";
    const string TileDir = "Assets/Tiles";
    const string PhysicsDir = "Assets/Physics";
    const string ScenePath = "Assets/Scenes/Level1.unity";

    // Semua tile Kenney berukuran 18 px, jadi 18 PPU = 1 tile per 1 unit (sama dengan 1 cell Grid).
    // Karakter berukuran 24 px, jadi tingginya 1.33 unit dengan kerapatan piksel yang sama.
    const int PixelsPerUnit = 18;
    const float CharacterHalfHeight = 24f / PixelsPerUnit * 0.5f;

    const int SortClouds = -40, SortMountains = -30, SortDecor = -5;
    const int SortGround = 0, SortItems = 5, SortEnemy = 8, SortPlayer = 10;

    const int GroundBottomY = -6;

    static readonly Color SkyColor = new Color32(223, 246, 245, 255);

    class ArtSet
    {
        public Sprite[] playerFrames, slimeFrames, coinFrames, flagFrames;
        public Sprite slimeSquashed, heart, gem, flagPole;
        public Sprite bgClouds, bgTrees, bgFill;
        public RuntimeAnimatorController playerController, slimeController, coinController, flagController;
        public PhysicsMaterial2D noFriction;
        public TerrainTiles terrain;
        public Dictionary<string, Tile> decor;
    }

    class TerrainTiles
    {
        public Tile grassSingle, grassStripLeft, grassStripMid, grassStripRight;
        public Tile grassColumn, grassTopLeft, grassTop, grassTopRight;
        public Tile[] dirtFill;
        public Tile dirtColumn, dirtLeft, dirtRight;
        public Tile dirtColumnBottom, dirtBottomLeft, dirtBottom, dirtBottomRight;
        public Tile cloudLeft, cloudMid, cloudRight, cloudSingle;
    }

    [MenuItem("Tools/Platformer/Build Level Scene")]
    public static void BuildFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (Build())
            EditorUtility.DisplayDialog("Platformer", "Level1 berhasil dibuat.\nTekan Play untuk mencoba.", "OK");
    }

    public static bool Build()
    {
        EnsureFolder(AnimDir);
        EnsureFolder(TileDir + "/Terrain");
        EnsureFolder(TileDir + "/Decor");
        EnsureFolder(PhysicsDir);
        EnsureFolder("Assets/Scenes");

        missingSprites.Clear();
        var art = LoadArt();
        CreateTiles(art);
        if (missingSprites.Count > 0)
        {
            // Berhenti sebelum menyentuh scene, supaya Level1.unity yang lama tidak rusak.
            string list = string.Join("\n", missingSprites.GetRange(0, Mathf.Min(5, missingSprites.Count)));
            EditorUtility.DisplayDialog("Platformer",
                $"{missingSprites.Count} sprite gagal dimuat, scene tidak dibuat.\n\n{list}\n\nDetail lengkap ada di Console.", "OK");
            return false;
        }
        CreateAnimations(art);
        BuildScene(art);

        PlayerSettings.productName = "Pixel Runner";
        PlayerSettings.companyName = "GameProg Kelompok";
        AssetDatabase.SaveAssets();
        Debug.Log("[GameSceneBuilder] Level1 berhasil dibuat di " + ScenePath);
        return true;
    }

    // ------------------------------------------------------------------ Sprites

    static ArtSet LoadArt()
    {
        var a = new ArtSet();
        var center = new Vector2(0.5f, 0.5f);
        var bottom = new Vector2(0.5f, 0f);
        var top = new Vector2(0.5f, 1f);

        a.playerFrames = new[] { LoadSprite("Characters/Player_0", center), LoadSprite("Characters/Player_1", center) };
        a.slimeFrames = new[] { LoadSprite("Characters/Slime_0", center), LoadSprite("Characters/Slime_1", center) };
        a.slimeSquashed = LoadSprite("Characters/Slime_Squashed", center);

        a.coinFrames = new[] { LoadSprite("Items/Coin_0", center), LoadSprite("Items/Coin_1", center) };
        a.heart = LoadSprite("Items/Heart", center);
        a.gem = LoadSprite("Items/Gem", center);
        a.flagFrames = new[] { LoadSprite("Items/Flag_0", bottom), LoadSprite("Items/Flag_1", bottom) };
        a.flagPole = LoadSprite("Items/Flag_Pole", bottom);

        a.bgClouds = LoadSprite("Background/BG_Clouds", bottom);
        a.bgTrees = LoadSprite("Background/BG_Trees", bottom);
        a.bgFill = LoadSprite("Background/BG_Fill", top);

        string matPath = PhysicsDir + "/NoFriction.physicsMaterial2D";
        a.noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(matPath);
        if (a.noFriction == null)
        {
            a.noFriction = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(a.noFriction, matPath);
        }
        return a;
    }

    /// <summary>Mengatur import setting PNG sebagai sprite pixel art lalu memuat sprite-nya.</summary>
    static Sprite LoadSprite(string name, Vector2 pivot)
    {
        string path = $"{KenneyDir}/{name}.png";
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            ReportMissingSprite(path);
            return null;
        }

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
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            // Beberapa versi Unity menyimpan sprite Single sebagai sub-asset, jadi cari juga di sana.
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite s) { sprite = s; break; }
        }
        if (sprite == null) ReportMissingSprite(path);
        return sprite;
    }

    static readonly List<string> missingSprites = new List<string>();

    static void ReportMissingSprite(string path)
    {
        string reason = "Unity tidak membuat Sprite dari file ini.";
        string fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
        {
            reason = "File tidak ada di disk. Pastikan sudah pull versi terbaru.";
        }
        else
        {
            var head = new byte[64];
            int read;
            using (var fs = File.OpenRead(fullPath)) read = fs.Read(head, 0, head.Length);
            string text = System.Text.Encoding.ASCII.GetString(head, 0, read);
            if (text.StartsWith("version https://git-lfs"))
                reason = "File masih berupa pointer Git LFS, bukan gambar. Jalankan 'git lfs pull' atau pull ulang.";
            else if (read < 8 || head[0] != 0x89 || head[1] != (byte)'P')
                reason = "File bukan PNG yang valid.";
        }
        missingSprites.Add($"{path}: {reason}");
        Debug.LogError($"[GameSceneBuilder] Sprite gagal dimuat: {path}. {reason}");
    }

    // --------------------------------------------------------------- Animation

    static void CreateAnimations(ArtSet a)
    {
        var idle = CreateSpriteClip("Player_Idle", a.playerFrames, 2f, true);
        var run = CreateSpriteClip("Player_Run", a.playerFrames, 8f, true);
        var jump = CreateSpriteClip("Player_Jump", new[] { a.playerFrames[1] }, 10f, false);
        var fall = CreateSpriteClip("Player_Fall", new[] { a.playerFrames[0] }, 10f, false);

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

        AddCondition(Instant(sIdle.AddTransition(sRun)), AnimatorConditionMode.Greater, 0.1f, "Speed", AnimatorConditionMode.If, "IsGrounded");
        AddCondition(Instant(sRun.AddTransition(sIdle)), AnimatorConditionMode.Less, 0.1f, "Speed", AnimatorConditionMode.If, "IsGrounded");

        var toJump = Instant(sm.AddAnyStateTransition(sJump));
        toJump.canTransitionToSelf = false;
        AddCondition(toJump, AnimatorConditionMode.Greater, 0.1f, "VelocityY", AnimatorConditionMode.IfNot, "IsGrounded");

        var toFall = Instant(sm.AddAnyStateTransition(sFall));
        toFall.canTransitionToSelf = false;
        AddCondition(toFall, AnimatorConditionMode.Less, -0.1f, "VelocityY", AnimatorConditionMode.IfNot, "IsGrounded");

        Instant(sJump.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        Instant(sFall.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

        a.playerController = ctrl;
        a.slimeController = CreateSingleStateController("Slime", CreateSpriteClip("Slime_Walk", a.slimeFrames, 4f, true));
        a.coinController = CreateSingleStateController("Coin", CreateSpriteClip("Coin_Spin", a.coinFrames, 5f, true));
        a.flagController = CreateSingleStateController("Flag", CreateSpriteClip("Flag_Wave", a.flagFrames, 4f, true));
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

    // ------------------------------------------------------------------- Tiles

    static void CreateTiles(ArtSet a)
    {
        var center = new Vector2(0.5f, 0.5f);
        Tile T(string name) => GetOrCreateTile($"{TileDir}/Terrain/{name}.asset", LoadSprite("Terrain/" + name, center), Tile.ColliderType.Grid);

        a.terrain = new TerrainTiles
        {
            grassSingle = T("Grass_Single"),
            grassStripLeft = T("Grass_StripLeft"),
            grassStripMid = T("Grass_StripMid"),
            grassStripRight = T("Grass_StripRight"),
            grassColumn = T("Grass_Column"),
            grassTopLeft = T("Grass_TopLeft"),
            grassTop = T("Grass_Top"),
            grassTopRight = T("Grass_TopRight"),
            dirtFill = new[] { T("Dirt_Fill_A"), T("Dirt_Fill_B"), T("Dirt_Fill_C") },
            dirtColumn = T("Dirt_Column"),
            dirtLeft = T("Dirt_Left"),
            dirtRight = T("Dirt_Right"),
            dirtColumnBottom = T("Dirt_ColumnBottom"),
            dirtBottomLeft = T("Dirt_BottomLeft"),
            dirtBottom = T("Dirt_Bottom"),
            dirtBottomRight = T("Dirt_BottomRight"),
            cloudLeft = T("Cloud_Left"),
            cloudMid = T("Cloud_Mid"),
            cloudRight = T("Cloud_Right"),
            cloudSingle = T("Cloud_Single"),
        };

        a.decor = new Dictionary<string, Tile>();
        foreach (var name in new[] { "Sprout_Small", "Sprout_Tall", "Pine", "Mushroom", "Sign_Arrow" })
            a.decor[name] = GetOrCreateTile($"{TileDir}/Decor/{name}.asset", LoadSprite("Decor/" + name, center), Tile.ColliderType.None);
    }

    /// <summary>Tile asset dipakai ulang (GUID tetap) supaya scene lain yang di-paint manual tidak rusak saat rebuild.</summary>
    static Tile GetOrCreateTile(string path, Sprite sprite, Tile.ColliderType colliderType)
    {
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }
        tile.sprite = sprite;
        tile.colliderType = colliderType;
        tile.color = Color.white;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    // ------------------------------------------------------------- Level data
    // Semua angka dalam unit = cell Grid. Permukaan tanah/platform selalu di bilangan bulat.

    /// <summary>(xMin, xMax, topY): cell x dari xMin s.d. xMax-1, tanah setinggi topY.</summary>
    static readonly Vector3Int[] GroundSegments =
    {
        new Vector3Int(-30, 22, 0),
        new Vector3Int(25, 45, 0),
        new Vector3Int(49, 58, 0),
        new Vector3Int(58, 62, 2),
        new Vector3Int(62, 70, 0),
        new Vector3Int(74, 95, 0),
        new Vector3Int(95, 140, 2),
    };

    /// <summary>(xMin, xMax, topY) untuk one-way platform awan.</summary>
    static readonly Vector3Int[] Platforms =
    {
        new Vector3Int(6, 10, 2),
        new Vector3Int(12, 16, 4),
        new Vector3Int(29, 33, 2),
        new Vector3Int(36, 40, 4),
        new Vector3Int(46, 48, 1),
        new Vector3Int(64, 68, 3),
        new Vector3Int(71, 74, 2),
        new Vector3Int(79, 83, 3),
        new Vector3Int(85, 89, 5),
        new Vector3Int(103, 107, 4),
        new Vector3Int(110, 113, 6),
    };

    static readonly Vector2[] Coins =
    {
        new Vector2(2, 0.8f), new Vector2(3, 0.8f), new Vector2(4, 0.8f),
        new Vector2(7, 2.8f), new Vector2(8, 2.8f), new Vector2(9, 2.8f),
        new Vector2(13, 4.8f), new Vector2(14, 4.8f), new Vector2(15, 4.8f),
        new Vector2(22.5f, 2f), new Vector2(23.5f, 2.8f), new Vector2(24.5f, 2f),
        new Vector2(27, 0.8f),
        new Vector2(30, 2.8f), new Vector2(32, 2.8f),
        new Vector2(37, 4.8f), new Vector2(38, 4.8f), new Vector2(39, 4.8f),
        new Vector2(47, 2.1f),
        new Vector2(59, 2.8f), new Vector2(61, 2.8f),
        new Vector2(65, 3.8f), new Vector2(66, 3.8f), new Vector2(67, 3.8f),
        new Vector2(72, 2.8f), new Vector2(73, 2.8f),
        new Vector2(76, 0.8f), new Vector2(77, 0.8f), new Vector2(78, 0.8f),
        new Vector2(80, 3.8f), new Vector2(81, 3.8f), new Vector2(82, 3.8f),
        new Vector2(86, 5.8f), new Vector2(88, 5.8f),
        new Vector2(99, 2.8f), new Vector2(100, 2.8f), new Vector2(101, 2.8f),
        new Vector2(104, 4.8f), new Vector2(105, 4.8f), new Vector2(106, 4.8f),
        new Vector2(111, 6.8f), new Vector2(112, 6.8f),
        new Vector2(115, 2.8f), new Vector2(116, 2.8f), new Vector2(117, 2.8f),
    };

    static readonly Vector2[] HealthPotions = { new Vector2(31, 2.8f), new Vector2(60, 2.8f), new Vector2(87, 5.8f) };
    static readonly Vector2[] SpeedBoosts = { new Vector2(43, 0.9f), new Vector2(97, 2.9f) };

    /// <summary>(x, permukaan tempat berdiri, jarak patroli).</summary>
    static readonly Vector3[] Enemies =
    {
        new Vector3(18f, 0f, 2.5f),
        new Vector3(35f, 0f, 3f),
        new Vector3(41f, 0f, 2f),
        new Vector3(53f, 0f, 3f),
        new Vector3(66f, 3f, 1.5f),
        new Vector3(78f, 0f, 3f),
        new Vector3(90f, 0f, 3f),
        new Vector3(105f, 4f, 1.5f),
        new Vector3(108f, 2f, 3f),
        new Vector3(114f, 2f, 2f),
    };

    /// <summary>Dekorasi di atas tanah: (cell x, nama tile). Tinggi otomatis mengikuti permukaan tanah.</summary>
    static readonly (int x, string tile)[] DecorItems =
    {
        (-12, "Pine"), (-8, "Sprout_Tall"), (-7, "Sprout_Small"), (-6, "Sign_Arrow"),
        (5, "Sprout_Small"), (11, "Pine"), (19, "Sprout_Tall"), (20, "Mushroom"),
        (27, "Pine"), (33, "Sprout_Small"), (43, "Pine"), (52, "Sprout_Tall"), (54, "Mushroom"),
        (60, "Sprout_Small"), (67, "Pine"), (76, "Sprout_Tall"), (82, "Mushroom"), (92, "Pine"),
        (98, "Pine"), (102, "Sprout_Tall"), (109, "Mushroom"), (118, "Sprout_Small"), (119, "Pine"),
    };

    static readonly Vector2 GoalPosition = new Vector2(121f, 2f);
    static readonly Vector2 WorldMin = new Vector2(-14f, -4f);
    static readonly Vector2 WorldMax = new Vector2(124f, 20f);
    static Vector3 PlayerSpawn => new Vector3(-10f, CharacterHalfHeight + 0.05f, 0f);

    // ------------------------------------------------------------------- Scene

    static void BuildScene(ArtSet a)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var lightGo = new GameObject("Global Light 2D");
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.intensity = 1f;

        var player = CreateSpriteObject("Player", null, a.playerFrames[0], PlayerSpawn, SortPlayer);
        player.tag = "Player";
        var prb = player.AddComponent<Rigidbody2D>();
        prb.gravityScale = 3f;
        prb.freezeRotation = true;
        prb.interpolation = RigidbodyInterpolation2D.Interpolate;
        prb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        // Collider pas dengan badan astronot (kaki di bawah sprite, helm sedikit dimaafkan).
        const float playerColliderHeight = 1.15f;
        var pcol = player.AddComponent<CapsuleCollider2D>();
        pcol.size = new Vector2(0.75f, playerColliderHeight);
        pcol.offset = new Vector2(0f, -CharacterHalfHeight + playerColliderHeight * 0.5f);
        pcol.sharedMaterial = a.noFriction;
        player.AddComponent<Animator>().runtimeAnimatorController = a.playerController;
        var playerComp = player.AddComponent<Player>();
        SetFields(playerComp,
            ("moveSpeed", 6f),
            ("maxHealth", 3),
            ("spriteFacesRight", false),
            ("groundCheckOffset", new Vector2(0f, -CharacterHalfHeight)),
            ("groundCheckSize", new Vector2(0.6f, 0.12f)));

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

        var gmGo = new GameObject("GameManager");
        var gm = gmGo.AddComponent<GameManager>();
        SetFields(gm,
            ("player", playerComp),
            ("heartIcon", a.heart.texture),
            ("coinIcon", a.coinFrames[0].texture),
            ("boltIcon", a.gem.texture));

        BuildBackground(a);
        BuildLevel(a);

        EditorSceneManager.SaveScene(scene, ScenePath);

        var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != ScenePath) scenes.Add(s);
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static void BuildBackground(ArtSet a)
    {
        var root = new GameObject("Background").transform;
        float band = 24f / PixelsPerUnit;

        // Lapisan jauh: awan putih + kabut, bergerak paling lambat terhadap dunia.
        var far = CreateParallaxLayer("Clouds_Far", root, 0.85f, new Vector3(0f, 2.5f, 0f));
        CreateTiled("Clouds", far, a.bgClouds, new Vector2(130f, band), Vector3.zero, SortClouds, 2f);
        CreateTiled("Fog", far, a.bgFill, new Vector2(130f, 6f), Vector3.zero, SortClouds, 2f);

        // Lapisan dekat: siluet pohon, bergerak lebih cepat dari awan.
        var near = CreateParallaxLayer("Trees_Near", root, 0.6f, new Vector3(0f, 2.8f, 0f));
        CreateTiled("Trees", near, a.bgTrees, new Vector2(130f, band), Vector3.zero, SortMountains, 2f);
        CreateTiled("Fog", near, a.bgFill, new Vector2(130f, 6f), Vector3.zero, SortMountains, 2f);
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

        // ---- Tilemap: Grid berisi 3 layer (Ground, OneWayPlatforms, Decor)
        var gridGo = new GameObject("Grid");
        gridGo.transform.SetParent(world, false);
        gridGo.AddComponent<Grid>().cellSize = new Vector3(1f, 1f, 0f);

        var solid = new HashSet<Vector2Int>();
        foreach (var g in GroundSegments)
            for (int x = g.x; x < g.y; x++)
                for (int y = GroundBottomY; y < g.z; y++)
                    solid.Add(new Vector2Int(x, y));

        var groundMap = CreateTilemapLayer("Ground", gridGo.transform, SortGround, true);
        foreach (var cell in solid)
            groundMap.SetTile(new Vector3Int(cell.x, cell.y, 0), PickTerrainTile(a.terrain, solid, cell));
        AddSolidCollider(groundMap.gameObject, false);

        var platformMap = CreateTilemapLayer("OneWayPlatforms", gridGo.transform, SortGround, true);
        foreach (var p in Platforms)
        {
            int row = p.z - 1;
            int width = p.y - p.x;
            for (int x = p.x; x < p.y; x++)
            {
                Tile t = width == 1 ? a.terrain.cloudSingle
                    : x == p.x ? a.terrain.cloudLeft
                    : x == p.y - 1 ? a.terrain.cloudRight
                    : a.terrain.cloudMid;
                platformMap.SetTile(new Vector3Int(x, row, 0), t);
            }
        }
        AddSolidCollider(platformMap.gameObject, true);

        var decorMap = CreateTilemapLayer("Decor", gridGo.transform, SortDecor, false);
        foreach (var (x, tileName) in DecorItems)
        {
            int surface = SurfaceTop(solid, x);
            if (surface == int.MinValue) continue;
            decorMap.SetTile(new Vector3Int(x, surface, 0), a.decor[tileName]);
        }

        CreateWall(world, "Wall_Left", WorldMin.x - 0.5f);
        CreateWall(world, "Wall_Right", WorldMax.x + 0.5f);

        // ---- Consumables
        var items = new GameObject("Consumables").transform;
        items.SetParent(world, false);
        foreach (var c in Coins)
        {
            var go = CreateConsumable<Coin>("Coin", items, a.coinFrames[0], c, 0.35f);
            go.AddComponent<Animator>().runtimeAnimatorController = a.coinController;
        }
        foreach (var h in HealthPotions)
            SetFields(CreateConsumable<HealthPotion>("HealthPotion", items, a.heart, h, 0.4f).GetComponent<HealthPotion>(), ("scoreValue", 25));
        foreach (var s in SpeedBoosts)
            SetFields(CreateConsumable<SpeedBoost>("SpeedBoost", items, a.gem, s, 0.4f).GetComponent<SpeedBoost>(), ("scoreValue", 25));

        // ---- Enemies (slime biru Kenney)
        var enemies = new GameObject("Enemies").transform;
        enemies.SetParent(world, false);
        const float slimeColliderHeight = 0.7f;
        for (int i = 0; i < Enemies.Length; i++)
        {
            var e = Enemies[i];
            var go = CreateSpriteObject($"Slime_{i}", enemies, a.slimeFrames[0], new Vector3(e.x, e.y + CharacterHalfHeight + 0.02f, 0f), SortEnemy);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.mass = 2f;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.8f, slimeColliderHeight);
            col.offset = new Vector2(0f, -CharacterHalfHeight + slimeColliderHeight * 0.5f);
            col.sharedMaterial = a.noFriction;
            go.AddComponent<Animator>().runtimeAnimatorController = a.slimeController;
            var enemy = go.AddComponent<Enemy>();
            SetFields(enemy,
                ("maxHealth", 1),
                ("spriteFacesRight", false),
                ("moveSpeed", 1.6f),
                ("patrolDistance", e.z),
                ("startMovingRight", i % 2 == 0),
                ("squashedSprite", a.slimeSquashed));
        }

        // ---- Goal: tiang 2 tile + bendera beranimasi
        var goal = new GameObject("Goal");
        goal.transform.SetParent(world, false);
        goal.transform.position = new Vector3(GoalPosition.x, GoalPosition.y, 0f);
        CreateSpriteObject("Pole_0", goal.transform, a.flagPole, goal.transform.position, SortItems);
        CreateSpriteObject("Pole_1", goal.transform, a.flagPole, goal.transform.position + Vector3.up, SortItems);
        var flag = CreateSpriteObject("Flag", goal.transform, a.flagFrames[0], goal.transform.position + Vector3.up * 2f, SortItems);
        flag.AddComponent<Animator>().runtimeAnimatorController = a.flagController;
        var gcol = goal.AddComponent<BoxCollider2D>();
        gcol.size = new Vector2(1f, 3f);
        gcol.offset = new Vector2(0f, 1.5f);
        gcol.isTrigger = true;
        goal.AddComponent<Goal>();
    }

    static Tilemap CreateTilemapLayer(string name, Transform grid, int sortingOrder, bool solid)
    {
        var go = new GameObject(name);
        go.transform.SetParent(grid, false);
        var map = go.AddComponent<Tilemap>();
        var renderer = go.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = sortingOrder;
        if (solid)
        {
            // Rigidbody static dulu, supaya CompositeCollider2D tidak menambah Rigidbody dynamic sendiri.
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        }
        return map;
    }

    /// <summary>TilemapCollider2D digabung CompositeCollider2D jadi satu bentuk mulus (tanpa celah antar tile).</summary>
    static void AddSolidCollider(GameObject go, bool oneWay)
    {
        var tilemapCollider = go.AddComponent<TilemapCollider2D>();
        tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

        var composite = go.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;

        if (!oneWay) return;
        composite.usedByEffector = true;
        var effector = go.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 160f;
    }

    /// <summary>Auto-tiling sederhana: pilih tile berdasarkan tetangga atas/bawah/kiri/kanan.</summary>
    static Tile PickTerrainTile(TerrainTiles t, HashSet<Vector2Int> solid, Vector2Int c)
    {
        bool up = solid.Contains(c + Vector2Int.up);
        bool down = solid.Contains(c + Vector2Int.down);
        bool left = solid.Contains(c + Vector2Int.left);
        bool right = solid.Contains(c + Vector2Int.right);

        if (!up)
        {
            if (down)
                return left && right ? t.grassTop : right ? t.grassTopLeft : left ? t.grassTopRight : t.grassColumn;
            return left && right ? t.grassStripMid : right ? t.grassStripLeft : left ? t.grassStripRight : t.grassSingle;
        }
        if (down)
        {
            if (left && right) return t.dirtFill[Hash(c.x, c.y) % t.dirtFill.Length];
            return right ? t.dirtLeft : left ? t.dirtRight : t.dirtColumn;
        }
        return left && right ? t.dirtBottom : right ? t.dirtBottomLeft : left ? t.dirtBottomRight : t.dirtColumnBottom;
    }

    static int SurfaceTop(HashSet<Vector2Int> solid, int x)
    {
        int top = int.MinValue;
        foreach (var c in solid)
            if (c.x == x && c.y + 1 > top) top = c.y + 1;
        return top;
    }

    static int Hash(int x, int y)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263;
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) & 0x7fffffff;
        }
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
