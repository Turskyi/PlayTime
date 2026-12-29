using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// Level 4: Carpathian Pine Ledges — a vertical cliff-side ascent.
// Traversal structure (distinct from Level 3's flat slab line):
//   BaseCamp (spawn) -> Vault (optional western nook) -> 3 rising cliff outcrops
//   -> a 16-unit chasm crossed by a HORIZONTAL PINE FERRY (an eagle sweeps the lane)
//   -> a DIAGONAL cliff lift riding up a sheer wall to the Summit Camp -> summit flag + nook.
// Flying eagle patrols are the level's signature hazard (no flying enemies in Levels 1-3).
public static class Level4Builder
{
    private const string TemplateScenePath = "Assets/Scenes/Level 2.unity";
    private const string OutputScenePath = "Assets/Scenes/Level 4.unity";
    private const string TerrainAssetRoot = "Assets/Pixel Adventure 1/Assets/Terrain/Tiles/";
    private const string BackgroundAssetRoot = "Assets/Pixel Adventure 1/Assets/Background/Tiles/";
    private const string EagleSpritePath = "Assets/SunnyLand Artwork/Sprites/Enemies/eagle/eagle-attack-1.png";

    // Deep Carpathian forest green (#1a382b) camera sky
    private static readonly Color CarpathianSky = new Color(0.1019608f, 0.2196078f, 0.1686275f, 1f);

    // Moving Platform prefab geometry: 2.0-wide solid collider, offset y -0.0356, height 0.1796.
    private const float PlatformTopOffset = -0.035602927f + 0.17957377f * 0.5f;
    private const float PlatformTurnaround = 0.1f;
    private const float PlatformScaleX = 2f; // widens the 2-unit prefab to 4 units

    [MenuItem("Tools/Level 4/Build Carpathian Pine Ledges")]
    public static void GenerateLevel4()
    {
        if (!Application.isBatchMode && File.Exists(Path.Combine(Directory.GetCurrentDirectory(), OutputScenePath)))
        {
            if (!EditorUtility.DisplayDialog("Replace Level 4?", "This will rebuild Carpathian Pine Ledges. Level 2 is opened as an unsaved template and is not saved.", "Replace", "Cancel"))
            {
                return;
            }
        }

        ImportOriginalPixelSprites();

        Scene scene = EditorSceneManager.OpenScene(TemplateScenePath, OpenSceneMode.Single);
        GameObject player = FindRoot(scene, "Player");
        GameObject cameraObject = FindRoot(scene, "Main Camera");
        GameObject canvas = FindRoot(scene, "Canvas");
        GameObject eventSystem = FindRoot(scene, "EventSystem");

        var preservedRoots = new HashSet<GameObject> { player, cameraObject, canvas, eventSystem };
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (!preservedRoots.Contains(root))
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        ConfigurePlayerAndCamera(player, cameraObject, new Vector3(2.2f, 1.98f, 0f));
        SetWorldName("CARPATHIAN PINES");

        Transform levelRoot = new GameObject("Carpathian Pine Ledges").transform;
        Grid grid = levelRoot.gameObject.AddComponent<Grid>();
        grid.cellSize = new Vector3(1f, 1f, 0f);

        Transform backdropRoot = new GameObject("Backdrop").transform;
        backdropRoot.SetParent(levelRoot, false);
        Transform terrainRoot = new GameObject("Cliff Outcrops").transform;
        terrainRoot.SetParent(levelRoot, false);
        Transform detailRoot = new GameObject("Forest Details").transform;
        detailRoot.SetParent(levelRoot, false);
        Transform hazardRoot = new GameObject("Traps & Hazards").transform;
        hazardRoot.SetParent(levelRoot, false);
        Transform platformRoot = new GameObject("Moving Platforms").transform;
        platformRoot.SetParent(levelRoot, false);
        Transform landmarkRoot = new GameObject("Landmarks").transform;
        landmarkRoot.SetParent(levelRoot, false);
        Transform collectibleRoot = new GameObject("Collectibles").transform;
        collectibleRoot.SetParent(levelRoot, false);

        Tilemap background = CreateTilemap(backdropRoot, "Green Background", -100, false);
        FillGreenBackground(background);

        Tilemap terrain = CreateTilemap(terrainRoot, "Carpathian Soil", 0, true);
        Tilemap details = CreateTilemap(detailRoot, "Forest Details Map", 2, false);
        Route route = BuildCliffGeometry(terrain);
        AddForestDetails(details, route);
        ValidateTilemap(background, false);
        ValidateTilemap(terrain, true);
        ValidateTilemap(details, false);

        CreatePit(hazardRoot);

        // --- Signature hazard: Carpathian eagle patrols sweeping the cliff face ---
        CreateEagle(hazardRoot, "Carpathian Eagle - Chasm", new Vector3(50f, route.Clifftop.SurfaceY + 2.6f, 0f), new Vector3(40f, route.Clifftop.SurfaceY + 2.6f, 0f), 3.0f);
        CreateEagle(hazardRoot, "Carpathian Eagle - Lift Wall", new Vector3(68f, route.Landing.SurfaceY + 4.2f, 0f), new Vector3(62f, route.Landing.SurfaceY + 4.2f, 0f), 2.8f);
        CreateEagle(hazardRoot, "Carpathian Eagle - Summit", new Vector3(80f, route.SummitCamp.SurfaceY + 2.4f, 0f), new Vector3(74f, route.SummitCamp.SurfaceY + 2.4f, 0f), 2.6f);

        // Chasm saw seated deep below the outcrop hops (clears every takeoff timing).
        AddPrefab("Assets/Prefabs/Saw.prefab", hazardRoot, new Vector3(20f, route.Outcrop2.SurfaceY - 4f, 0f), "Forest Saw - Outcrop Chasm");

        // --- Horizontal pine ferry across the 16-unit chasm: 4-wide platform, top flush with both shores ---
        GameObject ferry = CreateMovingPlatform(
            platformRoot,
            "Pine Log Ferry",
            new Vector3(route.Clifftop.EndX + 2f - PlatformTurnaround, FerryY(route.Clifftop.SurfaceY), 0f),
            new Vector3(route.Landing.StartX - 2f + PlatformTurnaround, FerryY(route.Landing.SurfaceY), 0f),
            2.4f);

        // --- Diagonal cliff lift up the sheer wall: lower stop flush with Landing, upper stop flush with SummitCamp ---
        GameObject lift = CreateMovingPlatform(
            platformRoot,
            "Carpathian Pine Lift",
            new Vector3(route.Landing.EndX + 2f, LowerWaypointY(route.Landing.SurfaceY), 0f),
            new Vector3(route.SummitCamp.StartX - 2f, UpperWaypointY(route.SummitCamp.SurfaceY), 0f),
            2.0f);

        AddPrefab("Assets/Prefabs/Finish.prefab", levelRoot, new Vector3(route.SummitCamp.StartX + 2.5f, route.SummitCamp.SurfaceY + 1.2f, 0f), "Finish - Carpathian Pines");

        // Cultural landmarks: Inuksuk stone cairn at the base camp; Sunflower glade in the western vault.
        AddLandmark(landmarkRoot, "Inuksuk Stone Landmark", "Assets/Level4Art/InuksukLandmark.png", new Vector3(-1.5f, route.BaseCamp.SurfaceY + 0.85f, 0f));
        AddLandmark(landmarkRoot, "Sunflower Glade", "Assets/Level4Art/SunflowerGlade.png", new Vector3(-13f, route.Vault.SurfaceY + 0.85f, 0f));

        AddGems(collectibleRoot, new[]
        {
            Above(route.BaseCamp, 5f),
            Above(route.Outcrop1, 15f),
            Above(route.Outcrop2, 25f),
            Above(route.Clifftop, 35f),
            Above(route.Landing, 58f),
            Above(route.SummitCamp, 76f),
            Above(route.SummitNook, 86.5f),
            Above(route.Vault, -12f)
        });

        AddCustomCollectible(collectibleRoot, "Bacon Pancake", "Assets/Level4Art/BaconPancake.png", Above(route.Vault, -10f), false);
        AddCustomCollectible(collectibleRoot, "SecretTome - Carpathian Manuscript", "Assets/Level4Art/SecretTome.png", Above(route.Vault, -14f), false);
        AddCustomCollectible(collectibleRoot, "Hidden Waving Snail - Base Vault", "Assets/Level4Art/WavingSnail.png", Above(route.Vault, -12f), true);
        AddCustomCollectible(collectibleRoot, "Hidden Waving Snail - Summit Nook", "Assets/Level4Art/WavingSnail.png", Above(route.SummitNook, 86.5f), true);

        ValidateRouteClearances(player, route, ferry, lift, hazardRoot);
        CreateBackgroundMusic(levelRoot);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, OutputScenePath, true))
        {
            throw new InvalidOperationException("Unity did not save " + OutputScenePath);
        }

        AssetDatabase.ImportAsset(OutputScenePath, ImportAssetOptions.ForceSynchronousImport);
        AddSceneToBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("Created Level 4: Carpathian Pine Ledges (cliff ascent). Level 2 was used as an unsaved template and remains unchanged.");
        if (Application.isBatchMode)
        {
            VerifyStartGroundContact();
        }
    }

    [MenuItem("Tools/Level 4/Verify Start Ground Contact")]
    public static void VerifyStartGroundContact()
    {
        Scene scene = EditorSceneManager.OpenScene(OutputScenePath, OpenSceneMode.Single);
        GameObject player = FindRoot(scene, "Player");
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        Collider2D playerCollider = player.GetComponent<Collider2D>();
        Tilemap terrain = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Tilemap>(true))
            .FirstOrDefault(map => map.name == "Carpathian Soil");

        if (body == null || playerCollider == null || terrain == null || terrain.layoutGrid == null)
        {
            throw new InvalidOperationException("Level 4 is missing the player, collider, or gridded ground tilemap.");
        }

        int groundLayer = LayerMask.NameToLayer("Ground");
        Vector2 startingPosition = body.position;
        SimulationMode2D previousSimulationMode = Physics2D.simulationMode;
        try
        {
            terrain.RefreshAllTiles();
            TilemapCollider2D tilemapCollider = terrain.GetComponent<TilemapCollider2D>();
            if (tilemapCollider != null)
            {
                tilemapCollider.enabled = false;
                tilemapCollider.enabled = true;
            }
            CompositeCollider2D composite = terrain.GetComponent<CompositeCollider2D>();
            if (composite != null)
            {
                composite.GenerateGeometry();
            }

            body.velocity = Vector2.zero;
            Physics2D.simulationMode = SimulationMode2D.Script;
            Physics2D.SyncTransforms();
            for (int frame = 0; frame < 120; frame++)
            {
                Physics2D.Simulate(1f / 60f);
            }

            Physics2D.SyncTransforms();
            bool grounded = Physics2D.BoxCast(
                playerCollider.bounds.center,
                playerCollider.bounds.size,
                0f,
                Vector2.down,
                0.1f,
                1 << groundLayer);
            if (!grounded)
            {
                throw new InvalidOperationException("Player did not land on the Level 4 Ground layer during the physics check.");
            }

            Debug.Log("Level 4 start-ground physics check passed after 120 simulated frames; player landed at " + body.position + ".");
        }
        finally
        {
            body.position = startingPosition;
            body.velocity = Vector2.zero;
            Physics2D.simulationMode = previousSimulationMode;
            Physics2D.SyncTransforms();
        }
    }

    private static void ImportOriginalPixelSprites()
    {
        foreach (string path in new[]
        {
            "Assets/Level4Art/InuksukLandmark.png",
            "Assets/Level4Art/SunflowerGlade.png",
            "Assets/Level4Art/SecretTome.png",
            "Assets/Level4Art/WavingSnail.png",
            "Assets/Level4Art/BaconPancake.png",
            EagleSpritePath
        })
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("Unable to configure " + path);
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        GameObject result = scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
        if (result == null)
        {
            throw new InvalidOperationException("The Level 2 template is missing root object '" + name + "'.");
        }
        return result;
    }

    private static void ConfigurePlayerAndCamera(GameObject player, GameObject cameraObject, Vector3 spawn)
    {
        if (InternalEditorUtility.tags.Contains("Player"))
        {
            player.tag = "Player";
        }
        player.transform.position = spawn;

        Camera camera = cameraObject.GetComponent<Camera>();
        if (camera != null)
        {
            camera.orthographic = true;
            camera.backgroundColor = CarpathianSky;
        }

        CameraController controller = cameraObject.GetComponent<CameraController>();
        if (controller == null)
        {
            controller = cameraObject.AddComponent<CameraController>();
        }

        var cameraData = new SerializedObject(controller);
        SerializedProperty playerProperty = cameraData.FindProperty("player");
        if (playerProperty != null)
        {
            playerProperty.objectReferenceValue = player.transform;
        }
        SerializedProperty boundsProperty = cameraData.FindProperty("useBounds");
        if (boundsProperty != null)
        {
            boundsProperty.boolValue = false;
        }
        cameraData.ApplyModifiedPropertiesWithoutUndo();
        cameraObject.transform.position = new Vector3(spawn.x, spawn.y, -10f);
    }

    private static void SetWorldName(string value)
    {
        RetroHUD hud = UnityEngine.Object.FindObjectOfType<RetroHUD>(true);
        if (hud == null)
        {
            return;
        }

        var data = new SerializedObject(hud);
        SerializedProperty worldTextProperty = data.FindProperty("worldText");
        if (worldTextProperty != null && worldTextProperty.objectReferenceValue is Text worldText)
        {
            worldText.text = value;
            EditorUtility.SetDirty(worldText);
        }
    }

    private static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder, bool collidable)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(parent, false);
        if (go.GetComponentInParent<Grid>() == null)
        {
            throw new InvalidOperationException("Tilemap '" + name + "' has no Grid ancestor.");
        }
        var map = go.GetComponent<Tilemap>();
        map.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
        var renderer = go.GetComponent<TilemapRenderer>();
        renderer.sortingOrder = sortingOrder;
        renderer.mode = TilemapRenderer.Mode.Chunk;

        if (collidable)
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0)
            {
                throw new InvalidOperationException("The project has no Ground layer for the player's jump check.");
            }
            go.layer = groundLayer;
            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            body.simulated = true;
            TilemapCollider2D collider = go.AddComponent<TilemapCollider2D>();
            collider.usedByComposite = true;
            go.AddComponent<CompositeCollider2D>();
        }

        return map;
    }

    private static void ValidateTilemap(Tilemap map, bool requiresGroundCollision)
    {
        if (map == null || map.layoutGrid == null || map.GetUsedTilesCount() == 0)
        {
            throw new InvalidOperationException("Level 4 contains an empty or ungridded Tilemap.");
        }

        if (!requiresGroundCollision)
        {
            return;
        }

        TilemapCollider2D tilemapCollider = map.GetComponent<TilemapCollider2D>();
        CompositeCollider2D compositeCollider = map.GetComponent<CompositeCollider2D>();
        if (map.gameObject.layer != LayerMask.NameToLayer("Ground") || tilemapCollider == null || !tilemapCollider.enabled || compositeCollider == null || !compositeCollider.enabled || !tilemapCollider.usedByComposite)
        {
            throw new InvalidOperationException("The Carpathian Soil ground must use the Ground layer, an enabled TilemapCollider2D with usedByComposite enabled, and an enabled CompositeCollider2D.");
        }

        map.RefreshAllTiles();
        tilemapCollider.enabled = false;
        tilemapCollider.enabled = true;
        compositeCollider.GenerateGeometry();
    }

    private static TileBase LoadTerrainTile(int index)
    {
        string path = TerrainAssetRoot + "Terrain (16x16) 1_" + index + ".asset";
        TileBase tile = AssetDatabase.LoadAssetAtPath<TileBase>(path);
        if (tile == null)
        {
            throw new InvalidOperationException("Missing forest tile " + path);
        }
        if (tile is Tile unityTile)
        {
            unityTile.colliderType = Tile.ColliderType.Grid;
        }
        return tile;
    }

    private static void FillGreenBackground(Tilemap map)
    {
        // Reuse the prepared Yellow stone backdrop tiles (the only sliced backdrop set in the
        // project besides Blue and Pink) and tint them to a misty Carpathian pine green.
        var tiles = new TileBase[16];
        for (int i = 0; i < tiles.Length; i++)
        {
            string path = BackgroundAssetRoot + "Yellow_" + i + ".asset";
            tiles[i] = AssetDatabase.LoadAssetAtPath<TileBase>(path);
            if (tiles[i] == null)
            {
                throw new InvalidOperationException("Missing background tile " + path);
            }
        }

        Color pineTint = new Color(0.62f, 0.86f, 0.66f, 1f);
        for (int y = -12; y <= 26; y++)
        {
            for (int x = -22; x <= 96; x++)
            {
                int column = Mod(x, 4);
                int row = Mod(y, 4);
                Vector3Int cell = new Vector3Int(x, y, 0);
                map.SetTile(cell, tiles[row * 4 + column]);
                map.SetTileFlags(cell, TileFlags.None);
                map.SetColor(cell, pineTint);
            }
        }
    }

    private static Route BuildCliffGeometry(Tilemap map)
    {
        // Carpathian Cliff Ascent:
        //   BaseCamp (spawn) -> Outcrop1/2/3 climbing the cliff -> Clifftop (ferry boarding)
        //   -> [16-unit chasm crossed by the horizontal Pine Log Ferry] -> Landing
        //   -> [diagonal Carpathian Pine Lift up the sheer wall] -> SummitCamp (flag) -> SummitNook.
        // Vault is an optional western pine hollow behind the base camp.
        return new Route
        {
            BaseCamp   = CreatePlatform(map, -4, 12, 0),    // SurfaceY = 1   x[-4..8]   spawn
            Vault      = CreatePlatform(map, -16, 8, -2),   // SurfaceY = -1  x[-16..-8]
            Outcrop1   = CreatePlatform(map, 12, 6, 2),     // SurfaceY = 3   x[12..18]
            Outcrop2   = CreatePlatform(map, 22, 6, 4),     // SurfaceY = 5   x[22..28]
            Clifftop   = CreatePlatform(map, 32, 6, 6),     // SurfaceY = 7   x[32..38]  ferry boarding
            Landing    = CreatePlatform(map, 54, 8, 6),     // SurfaceY = 7   x[54..62]  ferry landing
            SummitCamp = CreatePlatform(map, 72, 8, 11),    // SurfaceY = 12  x[72..80]  lift upper, flag
            SummitNook = CreatePlatform(map, 84, 5, 13)     // SurfaceY = 14  x[84..89]  hidden snail
        };
    }

    private static Ledge CreatePlatform(Tilemap map, int startX, int width, int topTileY)
    {
        TileBase[] top = { LoadTerrainTile(0), LoadTerrainTile(1), LoadTerrainTile(2) };
        TileBase[] middle = { LoadTerrainTile(18), LoadTerrainTile(19), LoadTerrainTile(20) };
        TileBase[] bottom = { LoadTerrainTile(36), LoadTerrainTile(37), LoadTerrainTile(38) };

        for (int i = 0; i < width; i++)
        {
            int variant = i == 0 ? 0 : i == width - 1 ? 2 : 1;
            SetSolid(map, new Vector3Int(startX + i, topTileY, 0), top[variant]);
            SetSolid(map, new Vector3Int(startX + i, topTileY - 1, 0), middle[variant]);
            SetSolid(map, new Vector3Int(startX + i, topTileY - 2, 0), middle[variant]);
            SetSolid(map, new Vector3Int(startX + i, topTileY - 3, 0), bottom[variant]);
        }

        return new Ledge(startX, width, topTileY);
    }

    private static void SetSolid(Tilemap map, Vector3Int cell, TileBase tile)
    {
        if (map.HasTile(cell))
        {
            throw new InvalidOperationException("Level 4 platforms overlap at " + cell + ".");
        }
        map.SetTile(cell, tile);
    }

    private static void AddForestDetails(Tilemap details, Route route)
    {
        TileBase topLeft = LoadTerrainTile(3);
        TileBase topRight = LoadTerrainTile(4);
        TileBase bottomLeft = LoadTerrainTile(21);
        TileBase bottomRight = LoadTerrainTile(22);

        foreach (Ledge ledge in new[] { route.BaseCamp, route.Vault, route.Outcrop1, route.Outcrop2, route.Clifftop, route.Landing, route.SummitCamp, route.SummitNook })
        {
            if (ledge.Width < 4)
            {
                continue;
            }

            int centerLeftX = ledge.StartX + (ledge.Width - 2) / 2;
            int innerTopY = ledge.TopTileY - 1;
            details.SetTile(new Vector3Int(centerLeftX, innerTopY, 0), topLeft);
            details.SetTile(new Vector3Int(centerLeftX + 1, innerTopY, 0), topRight);
            details.SetTile(new Vector3Int(centerLeftX, innerTopY - 1, 0), bottomLeft);
            details.SetTile(new Vector3Int(centerLeftX + 1, innerTopY - 1, 0), bottomRight);
        }
    }

    private static Vector3 Above(Ledge ledge, float x)
    {
        return new Vector3(x, ledge.SurfaceY + 0.85f, 0f);
    }

    private struct Ledge
    {
        public Ledge(int startX, int width, int topTileY)
        {
            StartX = startX;
            Width = width;
            TopTileY = topTileY;
        }

        public int StartX { get; }
        public int Width { get; }
        public int TopTileY { get; }
        public int EndX => StartX + Width;
        public float SurfaceY => TopTileY + 1f;
    }

    private sealed class Route
    {
        public Ledge BaseCamp;
        public Ledge Vault;
        public Ledge Outcrop1;
        public Ledge Outcrop2;
        public Ledge Clifftop;
        public Ledge Landing;
        public Ledge SummitCamp;
        public Ledge SummitNook;
    }

    private static void CreatePit(Transform parent)
    {
        var pit = new GameObject("Carpathian Pit - reset hazard");
        pit.transform.SetParent(parent, false);
        pit.transform.position = new Vector3(36f, -9f, 0f);
        pit.tag = "Trap";
        BoxCollider2D collider = pit.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(150f, 1.2f);
    }

    private static float LowerWaypointY(float surfaceY)
    {
        return surfaceY - PlatformTopOffset - PlatformTurnaround;
    }

    private static float UpperWaypointY(float surfaceY)
    {
        return surfaceY - PlatformTopOffset + PlatformTurnaround;
    }

    private static float FerryY(float surfaceY)
    {
        return surfaceY - PlatformTopOffset;
    }

    private static GameObject CreateMovingPlatform(Transform parent, string displayName, Vector3 lower, Vector3 upper, float speed)
    {
        var lowerPoint = new GameObject(displayName + " Lower Waypoint");
        lowerPoint.transform.SetParent(parent, false);
        lowerPoint.transform.position = lower;

        var upperPoint = new GameObject(displayName + " Upper Waypoint");
        upperPoint.transform.SetParent(parent, false);
        upperPoint.transform.position = upper;

        GameObject platform = AddPrefab("Assets/Prefabs/Moving Platform.prefab", parent, lower, displayName);
        foreach (SpriteRenderer renderer in platform.GetComponentsInChildren<SpriteRenderer>())
        {
            renderer.color = new Color(0.82f, 0.62f, 0.38f, 1f); // Carpathian pine-wood tint
        }

        Vector3 scale = platform.transform.localScale;
        platform.transform.localScale = new Vector3(scale.x * PlatformScaleX, scale.y, scale.z);

        WaypointFollower follower = platform.GetComponent<WaypointFollower>();
        if (follower == null)
        {
            throw new InvalidOperationException("Moving Platform prefab has no WaypointFollower.");
        }

        var followerData = new SerializedObject(follower);
        SerializedProperty waypoints = followerData.FindProperty("waypoints");
        waypoints.arraySize = 2;
        waypoints.GetArrayElementAtIndex(0).objectReferenceValue = lowerPoint;
        waypoints.GetArrayElementAtIndex(1).objectReferenceValue = upperPoint;
        SerializedProperty speedProperty = followerData.FindProperty("speed");
        if (speedProperty != null)
        {
            speedProperty.floatValue = speed;
        }
        followerData.ApplyModifiedPropertiesWithoutUndo();
        return platform;
    }

    private static GameObject CreateEagle(Transform parent, string name, Vector3 start, Vector3 waypointB, float speed)
    {
        Sprite eagleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(EagleSpritePath);
        if (eagleSprite == null)
        {
            throw new InvalidOperationException("Missing eagle sprite " + EagleSpritePath);
        }

        var eagle = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(EnemyController));
        eagle.transform.SetParent(parent, false);
        eagle.transform.position = start;

        SpriteRenderer renderer = eagle.GetComponent<SpriteRenderer>();
        renderer.sprite = eagleSprite;
        renderer.sortingOrder = 3;
        renderer.color = Color.white;

        BoxCollider2D collider = eagle.GetComponent<BoxCollider2D>();
        collider.isTrigger = false;
        collider.size = new Vector2(0.9f, 0.8f);

        var waypointStart = new GameObject(name + " Waypoint A");
        waypointStart.transform.SetParent(parent, false);
        waypointStart.transform.position = start;

        var waypointEnd = new GameObject(name + " Waypoint B");
        waypointEnd.transform.SetParent(parent, false);
        waypointEnd.transform.position = waypointB;

        EnemyController controller = eagle.GetComponent<EnemyController>();
        var controllerData = new SerializedObject(controller);
        SerializedProperty patrolWaypoints = controllerData.FindProperty("waypoints");
        patrolWaypoints.arraySize = 2;
        patrolWaypoints.GetArrayElementAtIndex(0).objectReferenceValue = waypointStart.transform;
        patrolWaypoints.GetArrayElementAtIndex(1).objectReferenceValue = waypointEnd.transform;
        SerializedProperty speedProperty = controllerData.FindProperty("speed");
        if (speedProperty != null)
        {
            speedProperty.floatValue = speed;
        }
        SerializedProperty flyingProperty = controllerData.FindProperty("isFlying");
        if (flyingProperty != null)
        {
            flyingProperty.boolValue = true;
        }
        controllerData.ApplyModifiedPropertiesWithoutUndo();
        return eagle;
    }

    private static void AddLandmark(Transform parent, string name, string spritePath, Vector3 position)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (sprite == null)
        {
            throw new InvalidOperationException("Missing landmark sprite " + spritePath);
        }

        var landmark = new GameObject(name, typeof(SpriteRenderer));
        landmark.transform.SetParent(parent, false);
        landmark.transform.position = position;
        SpriteRenderer renderer = landmark.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 1;
        renderer.color = Color.white;
    }

    private static void ValidateRouteClearances(GameObject player, Route route, GameObject ferry, GameObject lift, Transform hazardRoot)
    {
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        BoxCollider2D playerBox = player.GetComponent<BoxCollider2D>();
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (body == null || playerBox == null || movement == null)
        {
            throw new InvalidOperationException("Player is missing Rigidbody2D, BoxCollider2D, or PlayerMovement.");
        }

        var movementData = new SerializedObject(movement);
        float moveSpeed = movementData.FindProperty("moveSpeed").floatValue;
        float jumpForce = movementData.FindProperty("jumpForce").floatValue;
        float gravity = Physics2D.gravity.y * body.gravityScale;
        float dt = Time.fixedDeltaTime > 0f ? Time.fixedDeltaTime : 0.02f;
        float halfWidth = playerBox.size.x * Mathf.Abs(player.transform.localScale.x) * 0.5f;
        float playerHeight = playerBox.size.y * Mathf.Abs(player.transform.localScale.y);

        // Outcrop hop chain: rises of 2, gaps of 4, spanning the cliff.
        AssertJump(route.BaseCamp.EndX, route.BaseCamp.SurfaceY, route.Outcrop1.StartX, route.Outcrop1.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "BaseCamp->Outcrop1");
        AssertJump(route.Outcrop1.EndX, route.Outcrop1.SurfaceY, route.Outcrop2.StartX, route.Outcrop2.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Outcrop1->Outcrop2");
        AssertJump(route.Outcrop2.EndX, route.Outcrop2.SurfaceY, route.Clifftop.StartX, route.Clifftop.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Outcrop2->Clifftop");

        // Optional vault round-trip.
        AssertJumpLeft(route.BaseCamp.StartX, route.BaseCamp.SurfaceY, route.Vault.EndX, route.Vault.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "BaseCamp->Vault");
        AssertJump(route.Vault.EndX, route.Vault.SurfaceY, route.BaseCamp.StartX, route.BaseCamp.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Vault->BaseCamp");

        // Summit nook hop.
        AssertJump(route.SummitCamp.EndX, route.SummitCamp.SurfaceY, route.SummitNook.StartX, route.SummitNook.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "SummitCamp->SummitNook");

        // Chasm saw under the Outcrop2 jump clears every takeoff offset.
        BoxCollider2D saw = hazardRoot.Find("Forest Saw - Outcrop Chasm")?.GetComponent<BoxCollider2D>();
        if (saw == null)
        {
            throw new InvalidOperationException("Missing the Outcrop Chasm saw hazard.");
        }
        foreach (float offset in new[] { -1f, 0f, 0.5f, 1f, 1.5f })
        {
            AssertArcClear(route.Outcrop1.EndX, route.Outcrop1.SurfaceY, route.Outcrop2.StartX, route.Outcrop2.SurfaceY, saw, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Outcrop1->Outcrop2 saw", offset);
        }

        // Ferry: horizontal shuttle whose top is flush with both shores at its stops.
        ValidatePlatformStops(ferry, "Pine Log Ferry", route.Clifftop.SurfaceY, route.Landing.SurfaceY, route.Clifftop.EndX, route.Landing.StartX, horizontal: true);
        // Lift: diagonal climb whose lower stop is flush with Landing and upper stop flush with SummitCamp.
        ValidatePlatformStops(lift, "Carpathian Pine Lift", route.Landing.SurfaceY, route.SummitCamp.SurfaceY, route.Landing.EndX, route.SummitCamp.StartX, horizontal: false);

        // Eagles.
        foreach (string eagleName in new[] { "Carpathian Eagle - Chasm", "Carpathian Eagle - Lift Wall", "Carpathian Eagle - Summit" })
        {
            if (hazardRoot.Find(eagleName) == null)
            {
                throw new InvalidOperationException("Missing eagle patrol " + eagleName);
            }
        }
    }

    private static void AssertJump(float startX, float startY, float targetStartX, float targetSurfaceY, float moveSpeed, float jumpForce, float gravity, float dt, float halfWidth, float playerHeight, string label)
    {
        float gap = targetStartX - startX;
        AssertGapRise(gap, targetSurfaceY - startY, label);
        foreach (float offset in new[] { -1f, 0f, 0.5f, 1f, 1.5f })
        {
            AssertArcClear(startX, startY, targetStartX, targetSurfaceY, null, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, label, offset, 1);
        }
    }

    private static void AssertJumpLeft(float startX, float startY, float targetEndX, float targetSurfaceY, float moveSpeed, float jumpForce, float gravity, float dt, float halfWidth, float playerHeight, string label)
    {
        float gap = startX - targetEndX;
        float rise = targetSurfaceY - startY;
        if (gap < 0f || gap > 5.5f || rise > 2.5f)
        {
            throw new InvalidOperationException(label + " has an invalid gap/rise (" + gap + ", " + rise + ").");
        }
        foreach (float offset in new[] { -1f, 0f, 0.5f, 1f, 1.5f })
        {
            AssertArcClear(startX, startY, targetEndX, targetSurfaceY, null, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, label, offset, -1);
        }
    }

    private static void AssertGapRise(float gap, float rise, string label)
    {
        if (gap < 0f || rise < 0f || rise > 2.5f)
        {
            throw new InvalidOperationException(label + " has an invalid gap/rise (" + gap + ", " + rise + ").");
        }
        if (rise >= 1.5f && (gap < 3f || gap > 4.8f))
        {
            throw new InvalidOperationException(label + " rise-" + rise + " gap " + gap + " is outside the certified 3..4.8 window.");
        }
        if (gap > 5.5f)
        {
            throw new InvalidOperationException(label + " gap " + gap + " exceeds the certified reach.");
        }
    }

    private static void ValidatePlatformStops(GameObject platform, string label, float lowerSurfaceY, float upperSurfaceY, float lowerShoreEndX, float upperShoreEdgeX, bool horizontal)
    {
        WaypointFollower follower = platform.GetComponent<WaypointFollower>();
        BoxCollider2D platformCollider = platform.GetComponents<BoxCollider2D>().FirstOrDefault(c => !c.isTrigger);
        if (follower == null || platformCollider == null)
        {
            throw new InvalidOperationException(label + " is missing WaypointFollower or solid BoxCollider2D.");
        }

        var followerData = new SerializedObject(follower);
        SerializedProperty waypoints = followerData.FindProperty("waypoints");
        var lowerWaypoint = waypoints.GetArrayElementAtIndex(0).objectReferenceValue as GameObject;
        var upperWaypoint = waypoints.GetArrayElementAtIndex(1).objectReferenceValue as GameObject;
        if (lowerWaypoint == null || upperWaypoint == null)
        {
            throw new InvalidOperationException(label + " is missing a waypoint.");
        }

        float scaleX = Mathf.Abs(platform.transform.lossyScale.x);
        float scaleY = Mathf.Abs(platform.transform.lossyScale.y);
        float topOffset = platformCollider.offset.y * scaleY + platformCollider.size.y * scaleY * 0.5f;

        float lowerTopY = horizontal ? lowerWaypoint.transform.position.y + topOffset : (lowerWaypoint.transform.position.y + PlatformTurnaround) + topOffset;
        float upperTopY = horizontal ? upperWaypoint.transform.position.y + topOffset : (upperWaypoint.transform.position.y - PlatformTurnaround) + topOffset;

        if (Mathf.Abs(lowerTopY - lowerSurfaceY) > 0.2f)
        {
            throw new InvalidOperationException(label + " lower stop surface (" + lowerTopY.ToString("F2") + ") is not flush with " + lowerSurfaceY.ToString("F2") + ".");
        }
        if (Mathf.Abs(upperTopY - upperSurfaceY) > 0.2f)
        {
            throw new InvalidOperationException(label + " upper stop surface (" + upperTopY.ToString("F2") + ") is not flush with " + upperSurfaceY.ToString("F2") + ".");
        }

        float halfWidth = platformCollider.size.x * scaleX * 0.5f;
        float lowerCenterX = lowerWaypoint.transform.position.x;
        float upperCenterX = upperWaypoint.transform.position.x;
        if (horizontal)
        {
            // Left stop must be flush with the boarding shore; right stop flush with the landing shore.
            float lowerLeftEdge = lowerCenterX - halfWidth + PlatformTurnaround;
            float upperRightEdge = upperCenterX + halfWidth - PlatformTurnaround;
            if (Mathf.Abs(lowerLeftEdge - lowerShoreEndX) > 0.4f)
            {
                throw new InvalidOperationException(label + " left stop edge (" + lowerLeftEdge.ToString("F2") + ") is not flush with the boarding shore (" + lowerShoreEndX.ToString("F2") + ").");
            }
            if (Mathf.Abs(upperRightEdge - upperShoreEdgeX) > 0.4f)
            {
                throw new InvalidOperationException(label + " right stop edge (" + upperRightEdge.ToString("F2") + ") is not flush with the landing shore (" + upperShoreEdgeX.ToString("F2") + ").");
            }
        }
        else
        {
            // Lower stop boards from the lower shore's end (its left edge is flush);
            // upper stop steps off onto the upper shore's start (its right edge is flush).
            float lowerLeftEdge = lowerCenterX - halfWidth;
            float upperRightEdge = upperCenterX + halfWidth;
            if (Mathf.Abs(lowerLeftEdge - lowerShoreEndX) > 0.4f)
            {
                throw new InvalidOperationException(label + " lower stop edge (" + lowerLeftEdge.ToString("F2") + ") is not flush with the lower shore (" + lowerShoreEndX.ToString("F2") + ").");
            }
            if (Mathf.Abs(upperRightEdge - upperShoreEdgeX) > 0.4f)
            {
                throw new InvalidOperationException(label + " upper stop edge (" + upperRightEdge.ToString("F2") + ") is not flush with the upper shore (" + upperShoreEdgeX.ToString("F2") + ").");
            }
        }
    }

    private static void AssertArcClear(
        float startX,
        float startY,
        float targetEdgeX,
        float targetSurfaceY,
        BoxCollider2D sawCollider,
        float moveSpeed,
        float jumpForce,
        float gravity,
        float dt,
        float halfWidth,
        float playerHeight,
        string label,
        float offset,
        int direction = 1)
    {
        float vy = jumpForce;
        float x = startX + direction * offset;
        float y = startY;
        float prevY = startY;
        for (int step = 0; step < 160; step++)
        {
            vy += gravity * dt;
            y += vy * dt;
            x += direction * moveSpeed * dt;
            if (sawCollider != null)
            {
                var playerRect = new Rect(x - halfWidth, y, halfWidth * 2f, playerHeight);
                if (playerRect.Overlaps(GetColliderRect(sawCollider)))
                {
                    throw new InvalidOperationException(label + " (offset " + offset + ") hits saw at (" + x.ToString("F2") + ", " + y.ToString("F2") + ").");
                }
            }
            bool pastEdge = direction > 0 ? (x + halfWidth > targetEdgeX) : (x - halfWidth < targetEdgeX);
            if (pastEdge && y < targetSurfaceY - 0.05f && prevY < targetSurfaceY - 0.05f)
            {
                throw new InvalidOperationException(label + " (offset " + offset + ") hits target side wall at (" + x.ToString("F2") + ", " + y.ToString("F2") + ").");
            }
            if (prevY >= targetSurfaceY && y < targetSurfaceY && pastEdge)
            {
                return;
            }
            prevY = y;
        }
        throw new InvalidOperationException(label + " (offset " + offset + ") did not land.");
    }

    private static Rect GetColliderRect(BoxCollider2D collider)
    {
        Vector3 center = collider.transform.TransformPoint(collider.offset);
        float halfW = collider.size.x * Mathf.Abs(collider.transform.lossyScale.x) * 0.5f;
        float halfH = collider.size.y * Mathf.Abs(collider.transform.lossyScale.y) * 0.5f;
        return new Rect(center.x - halfW, center.y - halfH, halfW * 2f, halfH * 2f);
    }

    private static void AddGems(Transform parent, IEnumerable<Vector3> positions)
    {
        foreach (Vector3 position in positions)
        {
            AddPrefab("Assets/Prefabs/Gem.prefab", parent, position, "Crystal Gem");
        }
    }

    private static void AddCustomCollectible(Transform parent, string name, string spritePath, Vector3 position, bool secretSnail)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (sprite == null)
        {
            throw new InvalidOperationException("Missing collectible sprite " + spritePath);
        }

        var item = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D));
        item.transform.SetParent(parent, false);
        item.transform.position = position;
        SpriteRenderer renderer = item.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 2;
        renderer.color = Color.white;

        BoxCollider2D collider = item.GetComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(0.75f, 0.75f);

        if (secretSnail)
        {
            item.AddComponent<SecretSnail>();
        }
    }

    private static GameObject AddPrefab(string path, Transform parent, Vector3 position, string sceneName)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            throw new InvalidOperationException("Missing prefab " + path);
        }

        GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (instance == null)
        {
            throw new InvalidOperationException("Unable to instantiate " + path);
        }

        instance.name = sceneName;
        instance.transform.SetParent(parent, false);
        instance.transform.position = position;
        return instance;
    }

    private static void CreateBackgroundMusic(Transform parent)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CasualGameBGM05/BGM_04.wav");
        if (clip == null)
        {
            throw new InvalidOperationException("Missing unique Level 4 track BGM_04.wav");
        }

        var music = new GameObject("BG Music");
        music.transform.SetParent(parent, false);
        AudioSource source = music.AddComponent<AudioSource>();
        source.clip = clip;
        source.playOnAwake = true;
        source.loop = true;
        source.volume = 0.6f;
        source.spatialBlend = 0f;
    }

    private static void AddSceneToBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(scene => scene.path == OutputScenePath))
        {
            return;
        }

        int endScreenIndex = scenes.FindIndex(scene => scene.path == "Assets/Scenes/End Screen.unity");
        var level4 = new EditorBuildSettingsScene(OutputScenePath, true);
        if (endScreenIndex >= 0)
        {
            scenes.Insert(endScreenIndex, level4);
        }
        else
        {
            scenes.Add(level4);
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static int Mod(int value, int modulus)
    {
        int result = value % modulus;
        return result < 0 ? result + modulus : result;
    }
}