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

public static class Level3Builder
{
    private const string TemplateScenePath = "Assets/Scenes/Level 2.unity";
    private const string OutputScenePath = "Assets/Scenes/Level 3.unity";
    private const string TerrainAssetRoot = "Assets/Pixel Adventure 1/Assets/Terrain/Tiles/";
    private const string BackgroundAssetRoot = "Assets/Pixel Adventure 1/Assets/Background/Tiles/";

    [MenuItem("Tools/Level 3/Build Maple-Aurora Cavern")]
    public static void GenerateLevel3()
    {
        if (!Application.isBatchMode && File.Exists(Path.Combine(Directory.GetCurrentDirectory(), OutputScenePath)))
        {
            if (!EditorUtility.DisplayDialog("Replace Level 3?", "This will rebuild the Maple-Aurora Cavern. Level 2 is opened as a template and is not saved.", "Replace", "Cancel"))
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

        Route route = null;
        ConfigurePlayerAndCamera(player, cameraObject, new Vector3(2.2f, 1.98f, 0f));
        SetWorldName("MAPLE AURORA");

        Transform levelRoot = new GameObject("Maple-Aurora Cavern").transform;
        Grid grid = levelRoot.gameObject.AddComponent<Grid>();
        grid.cellSize = new Vector3(1f, 1f, 0f);
        Transform backdropRoot = new GameObject("Backdrop").transform;
        backdropRoot.SetParent(levelRoot, false);
        Transform terrainRoot = new GameObject("Cavern Platforms").transform;
        terrainRoot.SetParent(levelRoot, false);
        Transform detailRoot = new GameObject("Crystal Details").transform;
        detailRoot.SetParent(levelRoot, false);
        Transform hazardRoot = new GameObject("Traps").transform;
        hazardRoot.SetParent(levelRoot, false);
        Transform platformRoot = new GameObject("Moving Platforms").transform;
        platformRoot.SetParent(levelRoot, false);
        Transform landmarkRoot = new GameObject("Landmarks").transform;
        landmarkRoot.SetParent(levelRoot, false);
        Transform collectibleRoot = new GameObject("Collectibles").transform;
        collectibleRoot.SetParent(levelRoot, false);

        Tilemap background = CreateTilemap(backdropRoot, "Blue Background", -100, false);
        FillBlueBackground(background);

        Tilemap terrain = CreateTilemap(terrainRoot, "Cyan Stone", 0, true);
        Tilemap details = CreateTilemap(detailRoot, "Crystal Veins", 2, false);
        route = BuildCavernGeometry(terrain);
        AddCrystalDetails(details, route);
        ValidateTilemap(background, false);
        ValidateTilemap(terrain, true);
        ValidateTilemap(details, false);

        CreatePit(hazardRoot);
        // Spike band sits on the widened balcony with comfortable landing and takeoff margins.
        AddPrefab("Assets/Prefabs/Spikes.prefab", hazardRoot, new Vector3(30.7f, route.Spikes.SurfaceY + 0.5f, 0f), "Spikes - Balcony Left");
        AddPrefab("Assets/Prefabs/Spikes.prefab", hazardRoot, new Vector3(31.9f, route.Spikes.SurfaceY + 0.5f, 0f), "Spikes - Balcony Right");
        // Saws sit in the 4-cell chasms below the jump arc so full jumps clear cleanly while walk-offs and short hops are punished.
        AddPrefab("Assets/Prefabs/Saw.prefab", hazardRoot, new Vector3(56f, route.PreSaw.SurfaceY - 1f, 0f), "Crystal Saw - Mid Gap");
        AddPrefab("Assets/Prefabs/Saw.prefab", hazardRoot, new Vector3(79f, route.PostLift.SurfaceY - 1f, 0f), "Crystal Saw - Finish Gap");

        // Upper waypoint accounts for WaypointFollower's 0.1f turnaround radius and the Moving Platform collider top (+0.054f)
        // so the lift peaks flush with PostLift (SurfaceY = 16.0f).
        GameObject lift = CreateMovingLift(
            platformRoot,
            new Vector3(67.5f, route.PostSaw.SurfaceY + 0.45f, 0f),
            new Vector3(67.5f, route.PostLift.SurfaceY + 0.05f, 0f),
            1.8f);

        AddPrefab("Assets/Prefabs/Finish.prefab", levelRoot, new Vector3(86f, route.Finish.SurfaceY + 1.2f, 0f), "Finish - Maple Aurora");

        // Landmark near spawn pointing toward the optional shrine to the left.
        AddLandmark(landmarkRoot, "Pysanka Compass Landmark", "Assets/Level3Art/PysankaCompass.png", new Vector3(0.9f, route.Floor.SurfaceY + 0.75f, 0f));

        AddGems(collectibleRoot, new[]
        {
            Above(route.Floor, 4f),
            Above(route.Ledge, 19.5f),
            Above(route.Spikes, 35.5f),
            Above(route.Climb, 42.5f),
            Above(route.PreSaw, 51f),
            Above(route.PostSaw, 60.5f),
            Above(route.PostLift, 73f),
            Above(route.Finish, 84f),
            Above(route.Shrine, -13f)
        });
        AddCustomCollectible(collectibleRoot, "Bacon Pancake", "Assets/Level3Art/BaconPancake.png", Above(route.Shrine, -15f), false);
        AddCustomCollectible(collectibleRoot, "SecretTome - Aurora Field Notes", "Assets/Level3Art/SecretTome.png", Above(route.Shrine, -11f), false);
        AddCustomCollectible(collectibleRoot, "Hidden Waving Snail - Lower Nook", "Assets/Level3Art/WavingSnail.png", Above(route.Shrine, -7f), true);
        AddCustomCollectible(collectibleRoot, "Hidden Waving Snail - Upper Nook", "Assets/Level3Art/WavingSnail.png", Above(route.UpperNook, 95f), true);

        ValidateRouteClearances(player, route, lift, hazardRoot);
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
        Debug.Log("Created Level 3: The Maple-Aurora Cavern. Level 2 was used as an unsaved template and remains unchanged.");
        if (Application.isBatchMode)
        {
            VerifyStartGroundContact();
        }
    }

    [MenuItem("Tools/Level 3/Verify Start Ground Contact")]
    public static void VerifyStartGroundContact()
    {
        Scene scene = EditorSceneManager.OpenScene(OutputScenePath, OpenSceneMode.Single);
        GameObject player = FindRoot(scene, "Player");
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        Collider2D playerCollider = player.GetComponent<Collider2D>();
        Tilemap terrain = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Tilemap>(true))
            .FirstOrDefault(map => map.name == "Cyan Stone");

        if (body == null || playerCollider == null || terrain == null || terrain.layoutGrid == null)
        {
            throw new InvalidOperationException("Level 3 is missing the player, collider, or gridded ground tilemap.");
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
                throw new InvalidOperationException("Player did not land on the Level 3 Ground layer during the physics check.");
            }

            Debug.Log("Level 3 start-ground physics check passed after 120 simulated frames; player landed at " + body.position + ".");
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
            "Assets/Level3Art/PysankaCompass.png",
            "Assets/Level3Art/SecretTome.png",
            "Assets/Level3Art/WavingSnail.png",
            "Assets/Level3Art/BaconPancake.png"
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
            camera.backgroundColor = new Color(0.055f, 0.075f, 0.16f, 1f);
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
            throw new InvalidOperationException("Level 3 contains an empty or ungridded Tilemap.");
        }

        if (!requiresGroundCollision)
        {
            return;
        }

        TilemapCollider2D tilemapCollider = map.GetComponent<TilemapCollider2D>();
        CompositeCollider2D compositeCollider = map.GetComponent<CompositeCollider2D>();
        if (map.gameObject.layer != LayerMask.NameToLayer("Ground") || tilemapCollider == null || !tilemapCollider.enabled || compositeCollider == null || !compositeCollider.enabled || !tilemapCollider.usedByComposite)
        {
            throw new InvalidOperationException("The Crystal Mine ground must use the Ground layer, an enabled TilemapCollider2D with usedByComposite enabled, and an enabled CompositeCollider2D.");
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
            throw new InvalidOperationException("Missing cavern tile " + path);
        }
        if (tile is Tile unityTile)
        {
            unityTile.colliderType = Tile.ColliderType.Grid;
        }
        return tile;
    }

    private static void FillBlueBackground(Tilemap map)
    {
        var tiles = new TileBase[16];
        for (int i = 0; i < tiles.Length; i++)
        {
            string path = BackgroundAssetRoot + "Blue_" + i + ".asset";
            tiles[i] = AssetDatabase.LoadAssetAtPath<TileBase>(path);
            if (tiles[i] == null)
            {
                throw new InvalidOperationException("Missing blue background tile " + path);
            }
        }

        for (int y = -12; y <= 28; y++)
        {
            for (int x = -22; x <= 106; x++)
            {
                int column = Mod(x, 4);
                int row = Mod(y, 4);
                map.SetTile(new Vector3Int(x, y, 0), tiles[row * 4 + column]);
            }
        }
    }

    private static Route BuildCavernGeometry(Tilemap map)
    {
        // Surfaces are topTileY + 1. Required walking jumps stay within a held jump:
        // about 3.19 units of height and under 5.3 units of reach (at rise 2) at speed 7 / gravity scale 3.
        // Ledges never share a column, so a 4-tile-thick platform cannot ceiling the player.
        var route = new Route
        {
            Shrine = CreatePlatform(map, -16, 11, -3),
            Step = CreatePlatform(map, -5, 5, -1),
            Floor = CreatePlatform(map, 0, 14, 0),
            Ledge = CreatePlatform(map, 17, 6, 2),
            Spikes = CreatePlatform(map, 26, 11, 3),
            Climb = CreatePlatform(map, 40, 6, 5),
            PreSaw = CreatePlatform(map, 49, 5, 7),
            PostSaw = CreatePlatform(map, 58, 6, 9),
            PostLift = CreatePlatform(map, 70, 7, 15),
            Finish = CreatePlatform(map, 81, 9, 17),
            UpperNook = CreatePlatform(map, 93, 4, 19)
        };

        AssertStep(route.Shrine, route.Step);
        AssertStep(route.Step, route.Floor);
        AssertJump(route.Floor, route.Ledge);
        AssertJump(route.Ledge, route.Spikes);
        AssertJump(route.Spikes, route.Climb);
        AssertJump(route.Climb, route.PreSaw);
        AssertJump(route.PreSaw, route.PostSaw);
        AssertJump(route.PostLift, route.Finish);
        AssertJump(route.Finish, route.UpperNook);
        return route;
    }

    private static void AssertStep(Ledge from, Ledge to)
    {
        int gap = to.StartX - from.EndX;
        float rise = to.SurfaceY - from.SurfaceY;
        if (gap != 0 || rise < 1f || rise > 2f)
        {
            throw new InvalidOperationException("Level 3 step from x=" + from.StartX + " is not a 1-2 unit stair.");
        }
    }

    private static void AssertJump(Ledge from, Ledge to)
    {
        int gap = to.StartX - from.EndX;
        float rise = to.SurfaceY - from.SurfaceY;
        if (gap < 2 || gap > 4 || rise < 0f || rise > 2.5f)
        {
            throw new InvalidOperationException(
                "Level 3 jump from x=" + from.EndX + " to x=" + to.StartX + " is outside the held-jump window (gap " + gap + ", rise " + rise + ").");
        }
    }

    private static Ledge CreatePlatform(Tilemap map, int startX, int width, int topTileY)
    {
        TileBase[] top = { LoadTerrainTile(96), LoadTerrainTile(97), LoadTerrainTile(98) };
        TileBase[] middle = { LoadTerrainTile(114), LoadTerrainTile(115), LoadTerrainTile(116) };
        TileBase[] bottom = { LoadTerrainTile(132), LoadTerrainTile(133), LoadTerrainTile(134) };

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
            throw new InvalidOperationException("Level 3 platforms overlap at " + cell + ".");
        }
        map.SetTile(cell, tile);
    }

    private static void AddCrystalDetails(Tilemap details, Route route)
    {
        // Tiles 99/100 (top row) and 117/118 (bottom row) form the 2x2 teal emblem recessed inside the dark stone interior.
        TileBase topLeft = LoadTerrainTile(99);
        TileBase topRight = LoadTerrainTile(100);
        TileBase bottomLeft = LoadTerrainTile(117);
        TileBase bottomRight = LoadTerrainTile(118);

        foreach (Ledge ledge in new[] { route.Shrine, route.Floor, route.Ledge, route.Spikes, route.Climb, route.PreSaw, route.PostSaw, route.PostLift, route.Finish, route.UpperNook })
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
        public Ledge Shrine;
        public Ledge Step;
        public Ledge Floor;
        public Ledge Ledge;
        public Ledge Spikes;
        public Ledge Climb;
        public Ledge PreSaw;
        public Ledge PostSaw;
        public Ledge PostLift;
        public Ledge Finish;
        public Ledge UpperNook;
    }

    private static void CreatePit(Transform parent)
    {
        var pit = new GameObject("Crystal Pit - reset hazard");
        pit.transform.SetParent(parent, false);
        pit.transform.position = new Vector3(42f, -8f, 0f);
        pit.tag = "Trap";
        BoxCollider2D collider = pit.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(168f, 1.2f);
    }

    private static GameObject CreateMovingLift(Transform parent, Vector3 lower, Vector3 upper, float liftSpeed)
    {
        var lowerPoint = new GameObject("Lift Lower Waypoint");
        lowerPoint.transform.SetParent(parent, false);
        lowerPoint.transform.position = lower;

        var upperPoint = new GameObject("Lift Upper Waypoint");
        upperPoint.transform.SetParent(parent, false);
        upperPoint.transform.position = upper;

        GameObject lift = AddPrefab("Assets/Prefabs/Moving Platform.prefab", parent, lower, "Crystal Lift");
        foreach (SpriteRenderer renderer in lift.GetComponentsInChildren<SpriteRenderer>())
        {
            renderer.color = new Color(0.58f, 0.9f, 1f, 1f);
        }

        WaypointFollower follower = lift.GetComponent<WaypointFollower>();
        if (follower == null)
        {
            throw new InvalidOperationException("Moving Platform prefab has no WaypointFollower.");
        }

        var followerData = new SerializedObject(follower);
        SerializedProperty waypoints = followerData.FindProperty("waypoints");
        waypoints.arraySize = 2;
        waypoints.GetArrayElementAtIndex(0).objectReferenceValue = lowerPoint;
        waypoints.GetArrayElementAtIndex(1).objectReferenceValue = upperPoint;
        SerializedProperty speed = followerData.FindProperty("speed");
        if (speed != null)
        {
            speed.floatValue = liftSpeed;
        }
        followerData.ApplyModifiedPropertiesWithoutUndo();
        return lift;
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

    private static void ValidateRouteClearances(GameObject player, Route route, GameObject lift, Transform hazardRoot)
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

        // Verify the moving lift peaks flush enough with PostLift (accounting for WaypointFollower's 0.1f turnaround radius).
        WaypointFollower follower = lift.GetComponent<WaypointFollower>();
        BoxCollider2D liftCollider = lift.GetComponents<BoxCollider2D>().FirstOrDefault(c => !c.isTrigger);
        if (follower == null || liftCollider == null)
        {
            throw new InvalidOperationException("Crystal Lift is missing WaypointFollower or solid BoxCollider2D.");
        }

        var followerData = new SerializedObject(follower);
        SerializedProperty waypoints = followerData.FindProperty("waypoints");
        var upperWaypoint = waypoints.GetArrayElementAtIndex(1).objectReferenceValue as GameObject;
        var lowerWaypoint = waypoints.GetArrayElementAtIndex(0).objectReferenceValue as GameObject;
        if (lowerWaypoint == null || upperWaypoint == null)
        {
            throw new InvalidOperationException("Crystal Lift is missing its lower or upper waypoint.");
        }

        float lowerLiftTopY = (lowerWaypoint.transform.position.y + 0.1f) + liftCollider.offset.y + liftCollider.size.y * 0.5f;
        float peakLiftTopY = (upperWaypoint.transform.position.y - 0.1f) + liftCollider.offset.y + liftCollider.size.y * 0.5f;
        if (Mathf.Abs(peakLiftTopY - route.PostLift.SurfaceY) > 0.35f)
        {
            throw new InvalidOperationException(
                "Crystal Lift peak surface (" + peakLiftTopY.ToString("F2") + ") is not aligned with PostLift (" + route.PostLift.SurfaceY.ToString("F2") + ").");
        }

        float liftLeftEdge = lift.transform.position.x - liftCollider.size.x * 0.5f;
        float liftRightEdge = lift.transform.position.x + liftCollider.size.x * 0.5f;
        AssertArcClear(route.PostSaw.EndX, route.PostSaw.SurfaceY, liftLeftEdge, lowerLiftTopY, null, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "PostSaw->Lift");
        AssertArcClear(liftRightEdge, peakLiftTopY, route.PostLift.StartX, route.PostLift.SurfaceY, null, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Lift->PostLift");

        // Verify both saw jumps clear cleanly across takeoff offsets from early (-1.0) through coyote (+0.3).
        Transform midSaw = hazardRoot.Find("Crystal Saw - Mid Gap");
        Transform finishSaw = hazardRoot.Find("Crystal Saw - Finish Gap");
        if (midSaw == null || finishSaw == null)
        {
            throw new InvalidOperationException("Missing expected saw hazards for clearance verification.");
        }

        foreach (float offset in new[] { -1f, 0f, 0.3f })
        {
            AssertArcClear(route.PreSaw.EndX + offset, route.PreSaw.SurfaceY, route.PostSaw.StartX, route.PostSaw.SurfaceY, midSaw.GetComponent<BoxCollider2D>(), moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "PreSaw->PostSaw");
            AssertArcClear(route.PostLift.EndX + offset, route.PostLift.SurfaceY, route.Finish.StartX, route.Finish.SurfaceY, finishSaw.GetComponent<BoxCollider2D>(), moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "PostLift->Finish");
        }

        // Verify balcony spikes clear cleanly and land back on the balcony.
        BoxCollider2D leftSpikes = hazardRoot.Find("Spikes - Balcony Left")?.GetComponent<BoxCollider2D>();
        BoxCollider2D rightSpikes = hazardRoot.Find("Spikes - Balcony Right")?.GetComponent<BoxCollider2D>();
        if (leftSpikes == null || rightSpikes == null)
        {
            throw new InvalidOperationException("Missing balcony spikes for clearance verification.");
        }

        float spikeTakeoffX = GetColliderRect(leftSpikes).xMin - 1.5f;
        float vx = moveSpeed;
        float vy = jumpForce;
        float x = spikeTakeoffX;
        float y = route.Spikes.SurfaceY;
        bool landedOnBalcony = false;
        for (int step = 0; step < 120; step++)
        {
            vy += gravity * dt;
            y += vy * dt;
            x += vx * dt;
            var playerRect = new Rect(x - halfWidth, y, halfWidth * 2f, playerHeight);
            if (playerRect.Overlaps(GetColliderRect(leftSpikes)) || playerRect.Overlaps(GetColliderRect(rightSpikes)))
            {
                throw new InvalidOperationException("Balcony spike jump intersects spikes at x=" + x.ToString("F2") + ".");
            }
            if (y <= route.Spikes.SurfaceY)
            {
                landedOnBalcony = x - halfWidth <= route.Spikes.EndX;
                break;
            }
        }
        if (!landedOnBalcony)
        {
            throw new InvalidOperationException("Balcony spike jump overshoots the balcony edge.");
        }
    }

    private static void AssertArcClear(
        float startX,
        float startY,
        float targetStartX,
        float targetSurfaceY,
        BoxCollider2D sawCollider,
        float moveSpeed,
        float jumpForce,
        float gravity,
        float dt,
        float halfWidth,
        float playerHeight,
        string label)
    {
        float vy = jumpForce;
        float x = startX;
        float y = startY;
        float prevY = startY;
        for (int step = 0; step < 140; step++)
        {
            vy += gravity * dt;
            y += vy * dt;
            x += moveSpeed * dt;
            if (sawCollider != null)
            {
                var playerRect = new Rect(x - halfWidth, y, halfWidth * 2f, playerHeight);
                if (playerRect.Overlaps(GetColliderRect(sawCollider)))
                {
                    throw new InvalidOperationException(label + " jump from x=" + startX.ToString("F2") + " hits saw at (" + x.ToString("F2") + ", " + y.ToString("F2") + ").");
                }
            }
            if (x + halfWidth > targetStartX && y < targetSurfaceY - 0.05f && prevY < targetSurfaceY - 0.05f)
            {
                throw new InvalidOperationException(label + " jump from x=" + startX.ToString("F2") + " hits target side wall.");
            }
            if (prevY >= targetSurfaceY && y < targetSurfaceY && x + halfWidth > targetStartX)
            {
                return;
            }
            prevY = y;
        }
        throw new InvalidOperationException(label + " jump from x=" + startX.ToString("F2") + " did not land on target platform.");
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
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CasualGameBGM05/BGM_01.wav");
        if (clip == null)
        {
            throw new InvalidOperationException("Missing unique Level 3 track BGM_01.wav");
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
        var level3 = new EditorBuildSettingsScene(OutputScenePath, true);
        if (endScreenIndex >= 0)
        {
            scenes.Insert(endScreenIndex, level3);
        }
        else
        {
            scenes.Add(level3);
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static int Mod(int value, int modulus)
    {
        int result = value % modulus;
        return result < 0 ? result + modulus : result;
    }
}
