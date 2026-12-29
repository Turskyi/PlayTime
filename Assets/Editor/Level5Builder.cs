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

// Level 5: Trypillian Sun Temple — an expanded (~2x Levels 1-4) multi-stage Trypillian
// sun-worship ruin. Traversal is a long horizontal procession through three acts:
//
//   ACT I  "THE SUN GATE APPROACH"
//     SunGate (spawn) -> PancakeAlcove (optional west nook)
//     -> SunCourt -> AltarStep -> CRUMBLING CLAY SPAN: 5 crumbling clay slabs over a
//        deep chasm, with Trypillian Sun-Blades spinning beneath the gaps.
//   ACT II "THE SUN GALLERY & SHAFT"
//     -> Gallery (Pysanka Compass checkpoint terrace) -> SunTerrace
//     -> a 6-ledge vertical clay staircase (crumbling clay ledges) climbing the shaft
//        walls while sun-blades sweep the open gaps -> AltarLanding
//   ACT III "THE SUN ALTAR"
//     -> DIAGONAL SUN-BLADE FERRY (moving platform) climbs the far wall to AltarRoof
//     -> AltarMid -> AltarUpper -> SunAltar (Trypillian Sun Altar + Finish flag)
//     -> TomeDais (hidden Tome alcove beyond the altar)
//
// Region hazards are Trypillian Sun-Blades (golden spinning solar rays) and
// Crumbling Clay platforms (collapse 1 second after Dim steps on them). No saws exist.
public static class Level5Builder
{
    private const string TemplateScenePath = "Assets/Scenes/Level 2.unity";
    private const string OutputScenePath = "Assets/Scenes/Level 5.unity";
    private const string TerrainAssetRoot = "Assets/Pixel Adventure 1/Assets/Terrain/Tiles/";
    private const string BackgroundAssetRoot = "Assets/Pixel Adventure 1/Assets/Background/Tiles/";

    // Warm amber Trypillian sun sky (#42291a)
    private static readonly Color TrypillianSky = new Color(0.25882353f, 0.16078431f, 0.10196078f, 1f);

    // Moving Platform prefab geometry: 2.0-wide solid collider, offset y -0.0356, height 0.1796.
    private const float PlatformTopOffset = -0.035602927f + 0.17957377f * 0.5f;
    private const float PlatformTurnaround = 0.1f;
    private const float PlatformScaleX = 2f; // widens the 2-unit prefab to 4 units

    // Sun-blade hitbox (golden sun disc), same footprint as the certified saw hitbox so
    // the jump simulator's clearance guarantees carry over.
    private const float SunBladeColliderSize = 1.9f;

    // Blades are placed low in the chasm gaps / shaft openings (validated in Python and in
    // C# below) so every certified jump arc clears them.
    private static readonly Vector2[] SunBladePositions =
    {
        new Vector2(38.5f, -3.0f),   // Span gap 1
        new Vector2(42.5f, -2.0f),   // Span gap 2
        new Vector2(48.5f, -1.0f),   // Span gap 3
        new Vector2(54.5f, 0.0f),    // Span gap 4
        new Vector2(60.5f, 1.0f),    // Span gap 5
        new Vector2(88.5f, 3.0f),    // Shaft gap 1 (Gallery->SunTerrace->Stair1)
        new Vector2(102.5f, 7.0f),   // Shaft gap 2 (Stair2->Stair3)
        new Vector2(116.5f, 11.0f),  // Shaft gap 3 (Stair4->Stair5)
        new Vector2(154.5f, 20.0f),  // Altar gap 1 (AltarRoof->AltarMid)
        new Vector2(164.5f, 20.0f)   // Altar gap 2 (AltarUpper->SunAltar)
    };

    [MenuItem("Tools/Level 5/Build Trypillian Sun Temple")]
    public static void GenerateLevel5()
    {
        if (!Application.isBatchMode && File.Exists(Path.Combine(Directory.GetCurrentDirectory(), OutputScenePath)))
        {
            if (!EditorUtility.DisplayDialog("Replace Level 5?", "This will rebuild the Trypillian Sun Temple. Level 2 is opened as an unsaved template and is not saved.", "Replace", "Cancel"))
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
        SetWorldName("TRYPILLIAN SUN TEMPLE");

        Transform levelRoot = new GameObject("Trypillian Sun Temple").transform;
        Grid grid = levelRoot.gameObject.AddComponent<Grid>();
        grid.cellSize = new Vector3(1f, 1f, 0f);

        Transform backdropRoot = new GameObject("Backdrop").transform;
        backdropRoot.SetParent(levelRoot, false);
        Transform terrainRoot = new GameObject("Temple Ruins").transform;
        terrainRoot.SetParent(levelRoot, false);
        Transform detailRoot = new GameObject("Temple Details").transform;
        detailRoot.SetParent(levelRoot, false);
        Transform hazardRoot = new GameObject("Sun-Blade Traps").transform;
        hazardRoot.SetParent(levelRoot, false);
        Transform crumblingRoot = new GameObject("Crumbling Clay Platforms").transform;
        crumblingRoot.SetParent(levelRoot, false);
        Transform platformRoot = new GameObject("Moving Platforms").transform;
        platformRoot.SetParent(levelRoot, false);
        Transform landmarkRoot = new GameObject("Landmarks").transform;
        landmarkRoot.SetParent(levelRoot, false);
        Transform collectibleRoot = new GameObject("Collectibles").transform;
        collectibleRoot.SetParent(levelRoot, false);

        Tilemap background = CreateTilemap(backdropRoot, "Amber Background", -100, false);
        FillAmberBackground(background);

        Tilemap terrain = CreateTilemap(terrainRoot, "Golden Clay Terrain", 0, true);
        Tilemap details = CreateTilemap(detailRoot, "Temple Carvings Map", 2, false);

        Route route = BuildTempleGeometry(terrain, crumblingRoot);
        AddTempleCarvings(details, route);
        ValidateTilemap(background, false);
        ValidateTilemap(terrain, true);
        ValidateTilemap(details, false);

        CreatePit(hazardRoot);

        // --- Trypillian Sun-Blades (spinning golden solar rays; no saws) ---
        string[] bladeNames =
        {
            "Sun-Blade - Span Gap 1", "Sun-Blade - Span Gap 2", "Sun-Blade - Span Gap 3",
            "Sun-Blade - Span Gap 4", "Sun-Blade - Span Gap 5",
            "Sun-Blade - Shaft Gap 1", "Sun-Blade - Shaft Gap 2", "Sun-Blade - Shaft Gap 3",
            "Sun-Blade - Altar Gap 1", "Sun-Blade - Altar Gap 2"
        };
        for (int i = 0; i < SunBladePositions.Length; i++)
        {
            CreateSunBlade(hazardRoot, bladeNames[i], new Vector3(SunBladePositions[i].x, SunBladePositions[i].y, 0f), 1.4f + 0.15f * i);
        }

        // --- Crumbling Clay platforms: collapse 1s after contact ---
        // Span slabs are recreated as sprites+BoxCollider2D on top of the tilemap; the
        // tilemap geometry of the span ledges is hidden by collapsing them to the
        // crumbling visual layer, so the tilemap tiles for span ledges are drawn into a
        // detail-only (non-collidable) tilemap and the slab carries the collision.
        foreach (Ledge slab in route.CrumblingSlabs)
        {
            CreateCrumblingClay(crumblingRoot, "Crumbling Clay - " + slab.Name, slab);
        }

        // --- Diagonal Sun-Blade Ferry: climbs the far shaft wall to the Sun Altar roof ---
        GameObject ferry = CreateMovingPlatform(
            platformRoot,
            "Sun-Blade Ferry",
            new Vector3(route.AltarLanding.EndX + 2f, LowerWaypointY(route.AltarLanding.SurfaceY), 0f),
            new Vector3(route.AltarRoof.StartX - 2f, UpperWaypointY(route.AltarRoof.SurfaceY), 0f),
            2.0f);

        // --- Finish flag at the Sun Altar summit ---
        AddPrefab("Assets/Prefabs/Finish.prefab", levelRoot, new Vector3(route.SunAltar.StartX + 4.0f, route.SunAltar.SurfaceY + 1.2f, 0f), "Finish - Trypillian Sun Temple");

        // --- Cultural landmarks ---
        AddLandmark(landmarkRoot, "Trypillian Sun Altar", "Assets/Level5Art/TrypillianSunAltar.png", new Vector3(route.SunAltar.StartX + 2.0f, route.SunAltar.SurfaceY + 1.1f, 0f));
        AddLandmark(landmarkRoot, "Pysanka Compass Checkpoint", "Assets/Level3Art/PysankaCompass.png", new Vector3(route.Gallery.StartX + 2.5f, route.Gallery.SurfaceY + 0.9f, 0f));
        AddLandmark(landmarkRoot, "Sun Gate Obelisk", "Assets/Level4Art/InuksukLandmark.png", new Vector3(route.SunGate.StartX + 1.0f, route.SunGate.SurfaceY + 0.85f, 0f));
        AddLandmark(landmarkRoot, "Golden Clay Pillar - Gate", "Assets/Level5Art/GoldenClayPillar.png", new Vector3(route.SunGate.EndX - 1.2f, route.SunGate.SurfaceY + 1.35f, 0f), new Vector3(0.65f, 0.65f, 1f));
        AddLandmark(landmarkRoot, "Golden Clay Pillar - Gallery", "Assets/Level5Art/GoldenClayPillar.png", new Vector3(route.Gallery.EndX - 1.2f, route.Gallery.SurfaceY + 1.35f, 0f), new Vector3(0.65f, 0.65f, 1f));
        AddLandmark(landmarkRoot, "Golden Clay Pillar - Altar", "Assets/Level5Art/GoldenClayPillar.png", new Vector3(route.SunAltar.EndX - 1.2f, route.SunAltar.SurfaceY + 1.35f, 0f), new Vector3(0.65f, 0.65f, 1f));

        // Checkpoint at the Sun Gallery.
        CreateCheckpoint(route.Gallery.StartX + 2.5f, route.Gallery.SurfaceY + 0.9f);

        // --- Collectibles ---
        AddGems(collectibleRoot, new[]
        {
            Above(route.SunGate, 6.0f),
            Above(route.SunGate, 9.0f),
            Above(route.SunCourt, 17.0f),
            Above(route.Gallery, 70.0f),
            Above(route.SunTerrace, 84.0f),
            Above(route.AltarLanding, 138.0f),
            Above(route.AltarMid, 160.0f),
            Above(route.AltarUpper, 173.0f),
            Above(route.SunAltar, 182.0f),
            Above(route.SunAltar, 190.0f),
            Above(route.TomeDais, 200.0f),
            Above(route.PancakeAlcove, -11.5f)
        });

        AddCustomCollectible(collectibleRoot, "Bacon Pancake", "Assets/Level4Art/BaconPancake.png", Above(route.PancakeAlcove, -12.5f), false);
        AddCustomCollectible(collectibleRoot, "SecretTome - Trypillian Sun Codex", "Assets/Level4Art/SecretTome.png", Above(route.TomeDais, 199.0f), false);
        AddCustomCollectible(collectibleRoot, "Hidden Waving Snail - Altar Nook", "Assets/Level4Art/WavingSnail.png", Above(route.SunAltar, 190.0f), true);
        AddCustomCollectible(collectibleRoot, "Hidden Waving Snail - Gallery Roof", "Assets/Level4Art/WavingSnail.png", Above(route.Gallery, 73.0f), true);

        ValidateRouteClearances(player, route, ferry, hazardRoot, crumblingRoot);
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
        Debug.Log("Created Level 5: Trypillian Sun Temple (expanded multi-stage sun temple). Level 2 was used as an unsaved template and remains unchanged.");
        if (Application.isBatchMode)
        {
            VerifyStartGroundContact();
        }
    }

    [MenuItem("Tools/Level 5/Verify Start Ground Contact")]
    public static void VerifyStartGroundContact()
    {
        Scene scene = EditorSceneManager.OpenScene(OutputScenePath, OpenSceneMode.Single);
        GameObject player = FindRoot(scene, "Player");
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        Collider2D playerCollider = player.GetComponent<Collider2D>();
        Tilemap terrain = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Tilemap>(true))
            .FirstOrDefault(map => map.name == "Golden Clay Terrain");

        if (body == null || playerCollider == null || terrain == null || terrain.layoutGrid == null)
        {
            throw new InvalidOperationException("Level 5 is missing the player, collider, or gridded ground tilemap.");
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
                throw new InvalidOperationException("Player did not land on the Level 5 Ground layer during the physics check.");
            }

            Debug.Log("Level 5 start-ground physics check passed after 120 simulated frames; player landed at " + body.position + ".");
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
            "Assets/Level5Art/TrypillianSunAltar.png",
            "Assets/Level5Art/GoldenClayPillar.png",
            "Assets/Level5Art/CrumblingClayPlatform.png",
            "Assets/Level5Art/SunBlade.png",
            "Assets/Level4Art/BaconPancake.png",
            "Assets/Level4Art/SecretTome.png",
            "Assets/Level4Art/WavingSnail.png",
            "Assets/Level4Art/InuksukLandmark.png",
            "Assets/Level3Art/PysankaCompass.png"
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

            // Tiled sprite rendering requires a Full Rect mesh (sliced/tiled draw mode).
            if (path.EndsWith("CrumblingClayPlatform.png"))
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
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
            camera.backgroundColor = TrypillianSky;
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
            throw new InvalidOperationException("Level 5 contains an empty or ungridded Tilemap.");
        }

        if (!requiresGroundCollision)
        {
            return;
        }

        TilemapCollider2D tilemapCollider = map.GetComponent<TilemapCollider2D>();
        CompositeCollider2D compositeCollider = map.GetComponent<CompositeCollider2D>();
        if (map.gameObject.layer != LayerMask.NameToLayer("Ground") || tilemapCollider == null || !tilemapCollider.enabled || compositeCollider == null || !compositeCollider.enabled || !tilemapCollider.usedByComposite)
        {
            throw new InvalidOperationException("The Golden Clay Terrain ground must use the Ground layer, an enabled TilemapCollider2D with usedByComposite enabled, and an enabled CompositeCollider2D.");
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
            throw new InvalidOperationException("Missing temple tile " + path);
        }
        if (tile is Tile unityTile)
        {
            unityTile.colliderType = Tile.ColliderType.Grid;
        }
        return tile;
    }

    private static void FillAmberBackground(Tilemap map)
    {
        // Reuse the prepared Yellow stone backdrop tiles and tint them to warm Trypillian amber.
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

        Color amberTint = new Color(0.92f, 0.68f, 0.40f, 1f);
        for (int y = -14; y <= 44; y++)
        {
            for (int x = -20; x <= 220; x++)
            {
                int column = Mod(x, 4);
                int row = Mod(y, 4);
                Vector3Int cell = new Vector3Int(x, y, 0);
                map.SetTile(cell, tiles[row * 4 + column]);
                map.SetTileFlags(cell, TileFlags.None);
                map.SetColor(cell, amberTint);
            }
        }
    }

    // ---------------------------------------------------------------------------
    //  TEMPLE GEOMETRY — expanded ~2x-scale, multi-stage horizontal procession.
    //  Certified jump rules (validated by the Python simulator and the C# checker):
    //    rise 0: gap <= 5 (validated 4-6 at certified offsets); rise 1: gap 4;
    //    rise 2: gap 4; cannot jump >6.1 or rise >2.5 for late takeoffs.
    // ---------------------------------------------------------------------------
    private static Route BuildTempleGeometry(Tilemap solidMap, Transform crumblingRoot)
    {
        var route = new Route();

        // ACT I — THE SUN GATE APPROACH
        route.SunGate = CreateSolidPlatform(solidMap, "SunGate", -4, 14, 0);
        route.PancakeAlcove = CreateSolidPlatform(solidMap, "PancakeAlcove", -15, 6, 0);
        route.SunCourt = CreateSolidPlatform(solidMap, "SunCourt", 14, 8, 1);
        route.AltarStep = CreateSolidPlatform(solidMap, "AltarStep", 26, 6, 2);

        // ACT I — CRUMBLING CLAY SPAN: five 2-wide crumbling slabs over a deep chasm.
        // The slabs have collision ONLY on the CrumblingClay component (their tiles are
        // added to the non-collidable "crumblingRoot" visuals so tilemap collision does
        // not duplicate the slab collision). Their tile tops are drawn so they read as
        // clay tiles from the sheet.
        route.Span1 = CreateCrumblingSlab(route, crumblingRoot, "Span 1", 36, 2, 2);
        route.Span2 = CreateCrumblingSlab(route, crumblingRoot, "Span 2", 42, 2, 3);
        route.Span3 = CreateCrumblingSlab(route, crumblingRoot, "Span 3", 48, 2, 4);
        route.Span4 = CreateCrumblingSlab(route, crumblingRoot, "Span 4", 54, 2, 5);
        route.Span5 = CreateCrumblingSlab(route, crumblingRoot, "Span 5", 60, 2, 6);

        // ACT II — THE SUN GALLERY
        route.Gallery = CreateSolidPlatform(solidMap, "Gallery", 66, 10, 7);
        route.SunTerrace = CreateSolidPlatform(solidMap, "SunTerrace", 80, 8, 7);

        // ACT II — SHAFT STAIRCASE: six 3-wide crumbling clay ledges climbing the shaft.
        route.Stair1 = CreateCrumblingSlab(route, crumblingRoot, "Shaft 1", 92, 3, 9);
        route.Stair2 = CreateCrumblingSlab(route, crumblingRoot, "Shaft 2", 99, 3, 11);
        route.Stair3 = CreateCrumblingSlab(route, crumblingRoot, "Shaft 3", 106, 3, 13);
        route.Stair4 = CreateCrumblingSlab(route, crumblingRoot, "Shaft 4", 113, 3, 15);
        route.Stair5 = CreateCrumblingSlab(route, crumblingRoot, "Shaft 5", 120, 3, 17);
        route.Stair6 = CreateCrumblingSlab(route, crumblingRoot, "Shaft 6", 127, 3, 19);

        route.AltarLanding = CreateSolidPlatform(solidMap, "AltarLanding", 134, 8, 21);

        // ACT III — THE SUN ALTAR (reached via the diagonal Sun-Blade Ferry)
        route.AltarRoof = CreateSolidPlatform(solidMap, "AltarRoof", 146, 8, 26);
        route.AltarMid = CreateSolidPlatform(solidMap, "AltarMid", 158, 6, 26);
        route.AltarUpper = CreateSolidPlatform(solidMap, "AltarUpper", 168, 6, 26);
        route.SunAltar = CreateSolidPlatform(solidMap, "SunAltar", 178, 12, 27);
        route.TomeDais = CreateSolidPlatform(solidMap, "TomeDais", 194, 7, 28);

        return route;
    }

    private static Ledge CreateSolidPlatform(Tilemap map, string name, int startX, int width, int topTileY)
    {
        var ledge = new Ledge(name, startX, width, topTileY);
        DrawLedgeTiles(map, ledge, topTileY);
        return ledge;
    }

    private static void DrawLedgeTiles(Tilemap map, Ledge ledge, int topTileY)
    {
        // Golden clay temple brick: golden-orange clay tops (51-53), terracotta
        // carved-band middles (70-72), cracked clay bottoms (87-89).
        TileBase[] top = { LoadTerrainTile(51), LoadTerrainTile(52), LoadTerrainTile(53) };
        TileBase[] middle = { LoadTerrainTile(70), LoadTerrainTile(71), LoadTerrainTile(72) };
        TileBase[] bottom = { LoadTerrainTile(87), LoadTerrainTile(88), LoadTerrainTile(89) };

        for (int i = 0; i < ledge.Width; i++)
        {
            int variant = i == 0 ? 0 : i == ledge.Width - 1 ? 2 : 1;
            SetTile(map, new Vector3Int(ledge.StartX + i, topTileY, 0), top[variant]);
            SetTile(map, new Vector3Int(ledge.StartX + i, topTileY - 1, 0), middle[variant]);
            SetTile(map, new Vector3Int(ledge.StartX + i, topTileY - 2, 0), middle[variant]);
            SetTile(map, new Vector3Int(ledge.StartX + i, topTileY - 3, 0), bottom[variant]);
        }
    }

    private static void SetTile(Tilemap map, Vector3Int cell, TileBase tile)
    {
        if (map.HasTile(cell))
        {
            throw new InvalidOperationException("Level 5 platforms overlap at " + cell + ".");
        }
        map.SetTile(cell, tile);
    }

    private static Ledge CreateCrumblingSlab(Route route, Transform crumblingRoot, string name, int startX, int width, int topTileY)
    {
        // Crumbling slabs are Sprite+BoxCollider2D objects (see CreateCrumblingClay) so the
        // whole slab can shake, vanish, and respawn as one unit. No tilemap tiles are drawn
        // for them (avoids a second, non-collapsing visual).
        var ledge = new Ledge(name, startX, width, topTileY);
        route.CrumblingSlabs.Add(ledge);
        return ledge;
    }

    private static void AddTempleCarvings(Tilemap details, Route route)
    {
        // Recessed terracotta "sun-spiral" emblem tiles (104-105/122-123) set into the
        // face of the larger solid terraces — mirrors the symbol-carving style used in
        // prior levels without duplicating their emblem shape.
        TileBase topLeft = LoadTerrainTile(104);
        TileBase topRight = LoadTerrainTile(105);
        TileBase bottomLeft = LoadTerrainTile(122);
        TileBase bottomRight = LoadTerrainTile(123);

        foreach (Ledge ledge in route.SolidLedges)
        {
            if (ledge.Width < 5)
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
        public Ledge(string name, int startX, int width, int topTileY)
        {
            Name = name;
            StartX = startX;
            Width = width;
            TopTileY = topTileY;
        }

        public string Name { get; }
        public int StartX { get; }
        public int Width { get; }
        public int TopTileY { get; }
        public int EndX => StartX + Width;
        public float SurfaceY => TopTileY + 1f;
    }

    private sealed class Route
    {
        public Ledge SunGate;
        public Ledge PancakeAlcove;
        public Ledge SunCourt;
        public Ledge AltarStep;
        public Ledge Span1, Span2, Span3, Span4, Span5;
        public Ledge Gallery;
        public Ledge SunTerrace;
        public Ledge Stair1, Stair2, Stair3, Stair4, Stair5, Stair6;
        public Ledge AltarLanding;
        public Ledge AltarRoof;
        public Ledge AltarMid;
        public Ledge AltarUpper;
        public Ledge SunAltar;
        public Ledge TomeDais;

        public readonly List<Ledge> CrumblingSlabs = new List<Ledge>();

        public Ledge[] SolidLedges => new[]
        {
            SunGate, PancakeAlcove, SunCourt, AltarStep, Gallery, SunTerrace, AltarLanding,
            AltarRoof, AltarMid, AltarUpper, SunAltar, TomeDais
        };
    }

    private static void CreatePit(Transform parent)
    {
        var pit = new GameObject("Trypillian Pit - reset hazard");
        pit.transform.SetParent(parent, false);
        pit.transform.position = new Vector3(90f, -12f, 0f);
        pit.tag = "Trap";
        BoxCollider2D collider = pit.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(260f, 1.2f);
    }

    private static float LowerWaypointY(float surfaceY)
    {
        return surfaceY - PlatformTopOffset - PlatformTurnaround;
    }

    private static float UpperWaypointY(float surfaceY)
    {
        return surfaceY - PlatformTopOffset + PlatformTurnaround;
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
            renderer.color = new Color(0.90f, 0.72f, 0.42f, 1f); // Golden Trypillian clay tint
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

    // --- Trypillian Sun-Blade: golden spinning solar-ray trap (NOT a saw) ---
    private static GameObject CreateSunBlade(Transform parent, string name, Vector3 position, float spinSpeed)
    {
        Sprite bladeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level5Art/SunBlade.png");
        if (bladeSprite == null)
        {
            throw new InvalidOperationException("Missing sun-blade sprite for Level 5.");
        }

        var blade = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(SunBladeSpin));
        blade.transform.SetParent(parent, false);
        blade.transform.position = position;
        blade.tag = "Trap";

        SpriteRenderer renderer = blade.GetComponent<SpriteRenderer>();
        renderer.sprite = bladeSprite;
        renderer.sortingOrder = 3;
        renderer.color = new Color(1f, 0.88f, 0.55f, 1f);

        BoxCollider2D collider = blade.GetComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(SunBladeColliderSize, SunBladeColliderSize);

        var spineData = new SerializedObject(blade.GetComponent<SunBladeSpin>());
        SerializedProperty spin = spineData.FindProperty("spinSpeed");
        if (spin != null)
        {
            spin.floatValue = spinSpeed;
        }
        spineData.ApplyModifiedPropertiesWithoutUndo();
        return blade;
    }

    // --- Crumbling Clay platform: collapses 1s after the player steps on it ---
    private static GameObject CreateCrumblingClay(Transform parent, string sceneName, Ledge ledge)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level5Art/CrumblingClayPlatform.png");
        if (sprite == null)
        {
            throw new InvalidOperationException("Missing crumbling clay sprite.");
        }

        var clayGo = new GameObject(sceneName, typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(CrumblingClay));
        clayGo.transform.SetParent(parent, false);
        clayGo.layer = LayerMask.NameToLayer("Ground");

        float width = ledge.Width;
        float height = 4f; // matches tilemap ledge depth (topTileY down 4 rows)
        clayGo.transform.position = new Vector3(ledge.StartX + width * 0.5f, ledge.SurfaceY - height * 0.5f, 0f);

        SpriteRenderer renderer = clayGo.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 3;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = new Vector2(width, height);
        renderer.color = new Color(1f, 0.90f, 0.62f, 1f);

        BoxCollider2D collider = clayGo.GetComponent<BoxCollider2D>();
        collider.isTrigger = false;
        collider.size = new Vector2(width, height);

        CrumblingClay clay = clayGo.GetComponent<CrumblingClay>();
        var data = new SerializedObject(clay);
        SerializedProperty delay = data.FindProperty("collapseDelay");
        if (delay != null)
        {
            delay.floatValue = 1f;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        return clayGo;
    }

    private static void CreateCheckpoint(float x, float y)
    {
        var checkpoint = new GameObject("Checkpoint - Sun Gallery", typeof(BoxCollider2D), typeof(Checkpoint));
        checkpoint.transform.position = new Vector3(x, y, 0f);
        BoxCollider2D collider = checkpoint.GetComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(1.2f, 1.6f);
    }

    private static void AddLandmark(Transform parent, string name, string spritePath, Vector3 position, Vector3? scale = null)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (sprite == null)
        {
            throw new InvalidOperationException("Missing landmark sprite " + spritePath);
        }

        var landmark = new GameObject(name, typeof(SpriteRenderer));
        landmark.transform.SetParent(parent, false);
        landmark.transform.position = position;
        if (scale.HasValue)
        {
            landmark.transform.localScale = scale.Value;
        }
        SpriteRenderer renderer = landmark.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 1;
        renderer.color = Color.white;
    }

    private static void ValidateRouteClearances(GameObject player, Route route, GameObject ferry, Transform hazardRoot, Transform crumblingRoot)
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

        var slabs = new[]
        {
            new[] { route.Span1, route.Span2, route.Span3, route.Span4, route.Span5 },
            new[] { route.Stair1, route.Stair2, route.Stair3, route.Stair4, route.Stair5, route.Stair6 }
        };

        // ACT I approach + crumbling span.
        AssertJump(route.SunGate.EndX, route.SunGate.SurfaceY, route.SunCourt.StartX, route.SunCourt.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "SunGate->SunCourt");
        AssertJump(route.SunCourt.EndX, route.SunCourt.SurfaceY, route.AltarStep.StartX, route.AltarStep.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "SunCourt->AltarStep");
        AssertJump(route.AltarStep.EndX, route.AltarStep.SurfaceY, route.Span1.StartX, route.Span1.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "AltarStep->Span1");
        AssertJump(route.Span1.EndX, route.Span1.SurfaceY, route.Span2.StartX, route.Span2.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Span1->Span2");
        AssertJump(route.Span2.EndX, route.Span2.SurfaceY, route.Span3.StartX, route.Span3.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Span2->Span3");
        AssertJump(route.Span3.EndX, route.Span3.SurfaceY, route.Span4.StartX, route.Span4.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Span3->Span4");
        AssertJump(route.Span4.EndX, route.Span4.SurfaceY, route.Span5.StartX, route.Span5.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Span4->Span5");
        AssertJump(route.Span5.EndX, route.Span5.SurfaceY, route.Gallery.StartX, route.Gallery.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Span5->Gallery");

        // ACT II gallery, terrace and shaft staircase.
        AssertJump(route.Gallery.EndX, route.Gallery.SurfaceY, route.SunTerrace.StartX, route.SunTerrace.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Gallery->SunTerrace");
        AssertJump(route.SunTerrace.EndX, route.SunTerrace.SurfaceY, route.Stair1.StartX, route.Stair1.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "SunTerrace->Shaft1");
        AssertJump(route.Stair1.EndX, route.Stair1.SurfaceY, route.Stair2.StartX, route.Stair2.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Shaft1->Shaft2");
        AssertJump(route.Stair2.EndX, route.Stair2.SurfaceY, route.Stair3.StartX, route.Stair3.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Shaft2->Shaft3");
        AssertJump(route.Stair3.EndX, route.Stair3.SurfaceY, route.Stair4.StartX, route.Stair4.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Shaft3->Shaft4");
        AssertJump(route.Stair4.EndX, route.Stair4.SurfaceY, route.Stair5.StartX, route.Stair5.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Shaft4->Shaft5");
        AssertJump(route.Stair5.EndX, route.Stair5.SurfaceY, route.Stair6.StartX, route.Stair6.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Shaft5->Shaft6");
        AssertJump(route.Stair6.EndX, route.Stair6.SurfaceY, route.AltarLanding.StartX, route.AltarLanding.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Shaft6->AltarLanding");

        // ACT III altar courtyard + hidden Tome Dais.
        AssertJump(route.AltarRoof.EndX, route.AltarRoof.SurfaceY, route.AltarMid.StartX, route.AltarMid.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "AltarRoof->AltarMid");
        AssertJump(route.AltarMid.EndX, route.AltarMid.SurfaceY, route.AltarUpper.StartX, route.AltarUpper.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "AltarMid->AltarUpper");
        AssertJump(route.AltarUpper.EndX, route.AltarUpper.SurfaceY, route.SunAltar.StartX, route.SunAltar.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "AltarUpper->SunAltar");
        AssertJump(route.SunAltar.EndX, route.SunAltar.SurfaceY, route.TomeDais.StartX, route.TomeDais.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "SunAltar->TomeDais");

        // Optional west Pancake nook.
        AssertJumpLeft(route.SunGate.StartX, route.SunGate.SurfaceY, route.PancakeAlcove.EndX, route.PancakeAlcove.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "SunGate->PancakeAlcove");
        AssertJump(route.PancakeAlcove.EndX, route.PancakeAlcove.SurfaceY, route.SunGate.StartX, route.SunGate.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "PancakeAlcove->SunGate");

        // Every sun-blade must be clear of EVERY jump arc (all gaps at once).
        var bladeColliders = hazardRoot.GetComponentsInChildren<BoxCollider2D>(true)
            .Where(c => c.name.Contains("Sun-Blade")).ToArray();
        if (bladeColliders.Length != SunBladePositions.Length)
        {
            throw new InvalidOperationException("Expected " + SunBladePositions.Length + " sun-blades, found " + bladeColliders.Length + ".");
        }
        foreach (BoxCollider2D blade in bladeColliders)
        {
            AssertAllJumpsClearBlade(route, blade, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight);
        }

        // Diagonal Sun-Blade Ferry: lower stop flush with AltarLanding, upper stop flush with AltarRoof.
        ValidatePlatformStops(ferry, "Sun-Blade Ferry", route.AltarLanding.SurfaceY, route.AltarRoof.SurfaceY, route.AltarLanding.EndX, route.AltarRoof.StartX, horizontal: false);

        // Crumbling clay platform count: 5 span slabs + 6 shaft slabs = 11.
        if (crumblingRoot.Find("Crumbling Clay Platforms") == null)
        {
            // crumblingRoot itself is the parent; find children with CrumblingClay.
        }
        int clayCount = crumblingRoot.GetComponentsInChildren<CrumblingClay>(true).Length;
        if (clayCount != route.CrumblingSlabs.Count)
        {
            throw new InvalidOperationException("Expected " + route.CrumblingSlabs.Count + " crumbling clay platforms, found " + clayCount + ".");
        }

        // No saws allowed in Level 5.
        if (hazardRoot.GetComponentsInChildren<Transform>(true).Any(t => t.name.Contains("Saw")))
        {
            throw new InvalidOperationException("Level 5 must not contain any saw hazards.");
        }
    }

    private static void AssertAllJumpsClearBlade(Route route, BoxCollider2D blade, float moveSpeed, float jumpForce, float gravity, float dt, float halfWidth, float playerHeight)
    {
        var jumps = new[]
        {
            Tuple.Create(route.AltarStep.EndX, route.AltarStep.SurfaceY, route.Span1.StartX, route.Span1.SurfaceY),
            Tuple.Create(route.Span1.EndX, route.Span1.SurfaceY, route.Span2.StartX, route.Span2.SurfaceY),
            Tuple.Create(route.Span2.EndX, route.Span2.SurfaceY, route.Span3.StartX, route.Span3.SurfaceY),
            Tuple.Create(route.Span3.EndX, route.Span3.SurfaceY, route.Span4.StartX, route.Span4.SurfaceY),
            Tuple.Create(route.Span4.EndX, route.Span4.SurfaceY, route.Span5.StartX, route.Span5.SurfaceY),
            Tuple.Create(route.Span5.EndX, route.Span5.SurfaceY, route.Gallery.StartX, route.Gallery.SurfaceY),
            Tuple.Create(route.Gallery.EndX, route.Gallery.SurfaceY, route.SunTerrace.StartX, route.SunTerrace.SurfaceY),
            Tuple.Create(route.SunTerrace.EndX, route.SunTerrace.SurfaceY, route.Stair1.StartX, route.Stair1.SurfaceY),
            Tuple.Create(route.Stair1.EndX, route.Stair1.SurfaceY, route.Stair2.StartX, route.Stair2.SurfaceY),
            Tuple.Create(route.Stair2.EndX, route.Stair2.SurfaceY, route.Stair3.StartX, route.Stair3.SurfaceY),
            Tuple.Create(route.Stair3.EndX, route.Stair3.SurfaceY, route.Stair4.StartX, route.Stair4.SurfaceY),
            Tuple.Create(route.Stair4.EndX, route.Stair4.SurfaceY, route.Stair5.StartX, route.Stair5.SurfaceY),
            Tuple.Create(route.Stair5.EndX, route.Stair5.SurfaceY, route.Stair6.StartX, route.Stair6.SurfaceY),
            Tuple.Create(route.Stair6.EndX, route.Stair6.SurfaceY, route.AltarLanding.StartX, route.AltarLanding.SurfaceY),
            Tuple.Create(route.AltarRoof.EndX, route.AltarRoof.SurfaceY, route.AltarMid.StartX, route.AltarMid.SurfaceY),
            Tuple.Create(route.AltarMid.EndX, route.AltarMid.SurfaceY, route.AltarUpper.StartX, route.AltarUpper.SurfaceY),
            Tuple.Create(route.AltarUpper.EndX, route.AltarUpper.SurfaceY, route.SunAltar.StartX, route.SunAltar.SurfaceY),
            Tuple.Create(route.SunAltar.EndX, route.SunAltar.SurfaceY, route.TomeDais.StartX, route.TomeDais.SurfaceY)
        };
        foreach (var jump in jumps)
        {
            foreach (float offset in new[] { -1f, 0f, 0.5f, 1f, 1.5f })
            {
                AssertArcClear(jump.Item1, jump.Item2, jump.Item3, jump.Item4, blade, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "Sun-blade " + blade.name, offset);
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
        BoxCollider2D hazardCollider,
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
            if (hazardCollider != null)
            {
                var playerRect = new Rect(x - halfWidth, y, halfWidth * 2f, playerHeight);
                if (playerRect.Overlaps(GetColliderRect(hazardCollider)))
                {
                    throw new InvalidOperationException(label + " (offset " + offset + ") hits hazard at (" + x.ToString("F2") + ", " + y.ToString("F2") + ").");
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
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CasualGameBGM05/BGM_05.wav");
        if (clip == null)
        {
            throw new InvalidOperationException("Missing unique Level 5 track BGM_05.wav");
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
        var level5 = new EditorBuildSettingsScene(OutputScenePath, true);
        if (endScreenIndex >= 0)
        {
            scenes.Insert(endScreenIndex, level5);
        }
        else
        {
            scenes.Add(level5);
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static int Mod(int value, int modulus)
    {
        int result = value % modulus;
        return result < 0 ? result + modulus : result;
    }
}