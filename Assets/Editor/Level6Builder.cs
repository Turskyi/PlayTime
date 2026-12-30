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

// Level 6: Dnipro Glacial Abysses — a 4-act, 351-unit (>3x Levels 1-4) plunging-and-rising
// frozen canyon inspired by northern Canadian shield granite and winter Dnipro river iceflows.
//
// Traversal silhouette (zero duplication of Levels 1-5):
//   ACT I   "FROST GATE & THE FIRST PLUNGE"
//     PancakeAlcove (optional west nook) <-> FrostGate (spawn + Frozen Inuksuk)
//     -> downward slippery ice momentum runs (IceRun1 -> IceRun2) under staggered falling icicles
//     -> deep CrevasseFloor (swept by Frost Vulture) -> ascending ice steps -> Overlook (Checkpoint 1)
//   ACT II  "ICICLE GALLERY & THE HIDDEN CREVASSE"
//     -> Fast vertical Ice-Floe Elevator (+10u, crossed by Frost Vulture) -> HighLedge
//     -> Upper route (IcicleStepA) OR secret drop into SnailHollow (Hidden Waving Snail + Grotto Return Lift)
//     -> GalleryMid (3-icicle reflex gauntlet on slippery ice) -> CrestDrop
//     -> IceSlideBowl (synchronized opposing Frost Vulture pair) -> Bridgehead (Checkpoint 2 + Pancake #2)
//   ACT III "THE GREAT DNIPRO ABYSS"
//     -> Twin counter-phase fast Ice-Floe Ferries over a 28u bottomless abyss (AbyssRelay between them)
//        guarded by anti-phase vertical Frost Vultures -> MidAbyssIsle
//     -> 4-waypoint Diamond Ice-Floe Circuit (first 4-WP loop in the campaign) across a 20u abyss
//        with a peak Frost Vulture -> RapidsEntry -> RapidsHop1 -> SummitGate (Checkpoint 3)
//   ACT IV  "FROST CITADEL & THE GLACIAL ARCHIVE"
//     -> CitadelRun1 (dual icicles) -> steep slippery CitadelStep1/2 (guarded by vertical vulture)
//     -> Diagonal Citadel Express Lift (crossed by vulture) -> CitadelBridge (dual icicles)
//     -> GlacialSummit (Dnipro Ice Arch + Finish flag) -> FrostArchive (Secret Tome +1000 PTS)
public static class Level6Builder
{
    private const string TemplateScenePath = "Assets/Scenes/Level 2.unity";
    private const string OutputScenePath = "Assets/Scenes/Level 6.unity";
    private const string TerrainAssetRoot = "Assets/Pixel Adventure 1/Assets/Terrain/Tiles/";
    private const string BackgroundAssetRoot = "Assets/Pixel Adventure 1/Assets/Background/Tiles/";
    private const string VultureControllerPath = "Assets/SunnyLand Artwork/Sprites/Enemies/Vulture/vulture1.controller";
    private const string VultureSpritePath = "Assets/SunnyLand Artwork/Sprites/Enemies/Vulture/vulture1.png";

    // Deep glacial ice blue sky (#1e3a4c)
    private static readonly Color GlacialSky = new Color(30f / 255f, 58f / 255f, 76f / 255f, 1f);

    // Moving Platform prefab geometry: 2.0-wide solid collider, offset y -0.0356, height 0.1796.
    private const float PlatformTopOffset = -0.035602927f + 0.17957377f * 0.5f;
    private const float PlatformTurnaround = 0.1f;
    private const float PlatformScaleX = 2f; // widens the 2-unit prefab to 4 units

    // Falling icicle dimensions (24x42 at 32 PPU -> 0.75 x 1.3125 units).
    private const float IcicleSpriteHeight = 42f / 32f;
    private const float IcicleTipAboveSurface = 4.15f;
    private const float OverhangBottomAboveSurface = 5.46f;
    private const float IcicleTriggerAhead = 5.6f;
    private const float IcicleTelegraph = 0.38f;
    private const float IcicleFallGravity = 28f;
    private const float IcicleRespawnDelay = 2.6f;

    [MenuItem("Tools/Level 6/Build Dnipro Glacial Abysses")]
    public static void GenerateLevel6()
    {
        if (!Application.isBatchMode && File.Exists(Path.Combine(Directory.GetCurrentDirectory(), OutputScenePath)))
        {
            if (!EditorUtility.DisplayDialog(
                "Replace Level 6?",
                "This will rebuild Dnipro Glacial Abysses. Level 2 is opened as an unsaved template and is not saved.",
                "Replace",
                "Cancel"))
            {
                return;
            }
        }

        ImportLevel6Sprites();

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

        ConfigurePlayerAndCamera(player, cameraObject, new Vector3(3.0f, 1.98f, 0f));
        SetWorldName("DNIPRO GLACIAL ABYSSES");

        Transform levelRoot = new GameObject("Dnipro Glacial Abysses").transform;
        Grid grid = levelRoot.gameObject.AddComponent<Grid>();
        grid.cellSize = new Vector3(1f, 1f, 0f);

        Transform backdropRoot = new GameObject("Backdrop").transform;
        backdropRoot.SetParent(levelRoot, false);
        Transform graniteRoot = new GameObject("Shield Granite Canyon").transform;
        graniteRoot.SetParent(levelRoot, false);
        Transform iceRoot = new GameObject("Slippery Glacial Ice").transform;
        iceRoot.SetParent(levelRoot, false);
        Transform overhangRoot = new GameObject("Ice Overhangs").transform;
        overhangRoot.SetParent(levelRoot, false);
        Transform hazardRoot = new GameObject("Glacial Hazards").transform;
        hazardRoot.SetParent(levelRoot, false);
        Transform vultureRoot = new GameObject("Frost Vultures").transform;
        vultureRoot.SetParent(levelRoot, false);
        Transform platformRoot = new GameObject("Ice-Floe Platforms").transform;
        platformRoot.SetParent(levelRoot, false);
        Transform landmarkRoot = new GameObject("Landmarks").transform;
        landmarkRoot.SetParent(levelRoot, false);
        Transform collectibleRoot = new GameObject("Collectibles").transform;
        collectibleRoot.SetParent(levelRoot, false);
        Transform checkpointRoot = new GameObject("Checkpoints").transform;
        checkpointRoot.SetParent(levelRoot, false);

        Tilemap background = CreateTilemap(backdropRoot, "Glacial Depth Background", -100, false);
        FillGlacialBackground(background);

        Tilemap granite = CreateTilemap(graniteRoot, "Shield Granite Terrain", 0, true);
        Tilemap overhangs = CreateTilemap(overhangRoot, "Icicle Ceiling Overhangs", 1, false);

        Route route = BuildCanyonGeometry(granite, iceRoot);
        PlaceIciclesAndOverhangs(overhangs, hazardRoot, route);

        ValidateTilemap(background, false);
        ValidateTilemap(granite, true);
        ValidateTilemap(overhangs, false);

        CreateAbyssPit(hazardRoot);

        // --- Fast-moving Ice-Floe lifts, counter-phase twin ferries, and 4-WP diamond circuit ---
        GameObject elevator1 = CreateMovingPlatform(
            platformRoot,
            "Ice-Floe Elevator - Shaft",
            new[]
            {
                new Vector3(97.0f, LowerWaypointY(route.Overlook.SurfaceY), 0f),
                new Vector3(97.0f, UpperWaypointY(route.HighLedge.SurfaceY), 0f)
            },
            4.2f,
            slipperyIce: true,
            iceTint: new Color(0.76f, 0.96f, 1.0f, 1f));

        GameObject grottoLift = CreateMovingPlatform(
            platformRoot,
            "Grotto Return Lift",
            new[]
            {
                new Vector3(120.0f, LowerWaypointY(route.SnailHollow.SurfaceY), 0f),
                new Vector3(120.0f, UpperWaypointY(route.GalleryMid.SurfaceY), 0f)
            },
            3.8f,
            slipperyIce: false,
            iceTint: new Color(0.72f, 0.88f, 0.98f, 1f));

        float ferryHalfW = 2.0f; // 4-wide platform
        GameObject ferryA = CreateMovingPlatform(
            platformRoot,
            "Abyss Ice-Floe Ferry A",
            new[]
            {
                new Vector3(route.Bridgehead.EndX + ferryHalfW - PlatformTurnaround, route.Bridgehead.SurfaceY - PlatformTopOffset, 0f),
                new Vector3(route.AbyssRelay.StartX - ferryHalfW + PlatformTurnaround, route.AbyssRelay.SurfaceY - PlatformTopOffset, 0f)
            },
            4.6f,
            slipperyIce: true,
            iceTint: new Color(0.70f, 0.94f, 1.0f, 1f));

        // Counter-phase: Ferry B starts on the EAST shore while Ferry A starts on the WEST shore!
        GameObject ferryB = CreateMovingPlatform(
            platformRoot,
            "Abyss Ice-Floe Ferry B",
            new[]
            {
                new Vector3(route.MidAbyssIsle.StartX - ferryHalfW + PlatformTurnaround, route.MidAbyssIsle.SurfaceY - PlatformTopOffset, 0f),
                new Vector3(route.AbyssRelay.EndX + ferryHalfW - PlatformTurnaround, route.AbyssRelay.SurfaceY - PlatformTopOffset, 0f)
            },
            4.8f,
            slipperyIce: true,
            iceTint: new Color(0.70f, 0.94f, 1.0f, 1f));

        // 4-Waypoint Diamond Ice-Floe Circuit across the 20-unit abyss (never used in Levels 1-5)
        GameObject diamondFloe = CreateMovingPlatform(
            platformRoot,
            "Diamond Ice-Floe Circuit",
            new[]
            {
                new Vector3(route.MidAbyssIsle.EndX + ferryHalfW, route.MidAbyssIsle.SurfaceY - PlatformTopOffset, 0f),
                new Vector3(229.0f, 10.5f - PlatformTopOffset, 0f),
                new Vector3(route.RapidsEntry.StartX - ferryHalfW, route.RapidsEntry.SurfaceY - PlatformTopOffset, 0f),
                new Vector3(229.0f, 4.5f - PlatformTopOffset, 0f)
            },
            4.4f,
            slipperyIce: false,
            iceTint: new Color(0.84f, 0.95f, 1.0f, 1f));

        GameObject expressLift = CreateMovingPlatform(
            platformRoot,
            "Citadel Express Lift",
            new[]
            {
                new Vector3(route.CitadelStep2.EndX + ferryHalfW, LowerWaypointY(route.CitadelStep2.SurfaceY), 0f),
                new Vector3(route.CitadelBridge.StartX - ferryHalfW, UpperWaypointY(route.CitadelBridge.SurfaceY), 0f)
            },
            4.6f,
            slipperyIce: false,
            iceTint: new Color(0.78f, 0.92f, 1.0f, 1f));

        // --- Synchronized animated Frost Vulture patrols ---
        CreateFrostVulture(vultureRoot, "Frost Vulture - Crevasse", new Vector3(47.5f, route.CrevasseFloor.SurfaceY + 2.2f, 0f), new Vector3(60.5f, route.CrevasseFloor.SurfaceY + 2.2f, 0f), 3.4f);
        CreateFrostVulture(vultureRoot, "Frost Vulture - Shaft", new Vector3(93.0f, 3.2f, 0f), new Vector3(101.0f, 3.2f, 0f), 3.2f);
        // Synchronized opposing horizontal pair across the wide IceSlideBowl
        CreateFrostVulture(vultureRoot, "Frost Vulture - Bowl West", new Vector3(151.5f, route.IceSlideBowl.SurfaceY + 1.4f, 0f), new Vector3(158.0f, route.IceSlideBowl.SurfaceY + 1.4f, 0f), 4.2f);
        CreateFrostVulture(vultureRoot, "Frost Vulture - Bowl East", new Vector3(166.5f, route.IceSlideBowl.SurfaceY + 1.4f, 0f), new Vector3(160.0f, route.IceSlideBowl.SurfaceY + 1.4f, 0f), 4.2f);
        // Anti-phase vertical pair sweeping the twin abyss ferry lanes
        CreateFrostVulture(vultureRoot, "Frost Vulture - Abyss Gate A", new Vector3(189.0f, 5.8f, 0f), new Vector3(189.0f, 10.6f, 0f), 3.6f);
        CreateFrostVulture(vultureRoot, "Frost Vulture - Abyss Gate B", new Vector3(204.5f, 10.6f, 0f), new Vector3(204.5f, 5.8f, 0f), 3.6f);
        // Guards the apex of the 4-waypoint diamond circuit
        CreateFrostVulture(vultureRoot, "Frost Vulture - Diamond Peak", new Vector3(225.0f, 12.6f, 0f), new Vector3(233.0f, 12.6f, 0f), 3.8f);
        // Guards the steep citadel climb and diagonal express lift
        CreateFrostVulture(vultureRoot, "Frost Vulture - Citadel Gap", new Vector3(291.0f, 14.5f, 0f), new Vector3(291.0f, 19.2f, 0f), 3.2f);
        CreateFrostVulture(vultureRoot, "Frost Vulture - Express Cross", new Vector3(297.0f, 19.8f, 0f), new Vector3(305.0f, 19.8f, 0f), 3.5f);

        // --- 3 Act Checkpoints ---
        CreateCheckpoint(checkpointRoot, "Checkpoint - Overlook", route.Overlook.StartX + 3.5f, route.Overlook.SurfaceY + 0.9f);
        CreateCheckpoint(checkpointRoot, "Checkpoint - Bridgehead", route.Bridgehead.StartX + 3.5f, route.Bridgehead.SurfaceY + 0.9f);
        CreateCheckpoint(checkpointRoot, "Checkpoint - Summit Gate", route.SummitGate.StartX + 3.5f, route.SummitGate.SurfaceY + 0.9f);

        // --- Cultural Landmarks ---
        AddLandmark(landmarkRoot, "Frozen Inuksuk - Frost Gate", "Assets/Level6Art/FrozenInuksuk.png", new Vector3(route.FrostGate.StartX + 1.6f, route.FrostGate.SurfaceY + 1.375f, 0f), 1);
        AddLandmark(landmarkRoot, "Frozen Inuksuk - Overlook", "Assets/Level6Art/FrozenInuksuk.png", new Vector3(route.Overlook.StartX + 1.8f, route.Overlook.SurfaceY + 1.375f, 0f), 1);
        AddLandmark(landmarkRoot, "Frozen Inuksuk - Bridgehead", "Assets/Level6Art/FrozenInuksuk.png", new Vector3(route.Bridgehead.StartX + 1.8f, route.Bridgehead.SurfaceY + 1.375f, 0f), 1);
        AddLandmark(landmarkRoot, "Frozen Inuksuk - Summit Gate", "Assets/Level6Art/FrozenInuksuk.png", new Vector3(route.SummitGate.StartX + 1.8f, route.SummitGate.SurfaceY + 1.375f, 0f), 1);
        // Grand Ukrainian-Canadian winter archway framing the finish flag
        AddLandmark(landmarkRoot, "Dnipro Ice Arch - Summit", "Assets/Level6Art/DniproIceArch.png", new Vector3(route.GlacialSummit.StartX + 5.5f, route.GlacialSummit.SurfaceY + 1.95f, 0f), 1);

        // --- Finish Flag centered inside the Dnipro Ice Arch ---
        AddPrefab("Assets/Prefabs/Finish.prefab", levelRoot, new Vector3(route.GlacialSummit.StartX + 5.5f, route.GlacialSummit.SurfaceY + 1.2f, 0f), "Finish - Dnipro Glacial Abysses");

        // --- Collectibles: Crystal Gems, Ice-Crystal Bacon Pancakes, Secret Tome, Hidden Waving Snail ---
        AddGems(collectibleRoot, new[]
        {
            // Act I
            Above(route.PancakeAlcove, -9.2f), Above(route.PancakeAlcove, -5.8f),
            Above(route.FrostGate, 6.5f), Above(route.FrostGate, 9.5f),
            Above(route.IceRun1, 18.5f), Above(route.IceRun1, 22.5f), Above(route.IceRun1, 26.0f),
            Above(route.IceRun2, 34.0f), Above(route.IceRun2, 38.2f), Above(route.IceRun2, 42.2f),
            Above(route.CrevasseFloor, 51.0f), Above(route.CrevasseFloor, 57.0f),
            Above(route.GorgeStep1, 67.0f), Above(route.GorgeStep2, 76.5f),
            Above(route.Overlook, 89.5f), Above(route.Overlook, 92.2f),
            // Act II
            new Vector3(97.0f, 3.0f, 0f),
            Above(route.HighLedge, 102.0f), Above(route.HighLedge, 105.5f),
            Above(route.IcicleStepA, 115.0f),
            Above(route.SnailHollow, 111.5f), Above(route.SnailHollow, 116.5f),
            Above(route.GalleryMid, 123.5f), Above(route.GalleryMid, 127.5f), Above(route.GalleryMid, 131.5f),
            Above(route.CrestDrop, 143.5f),
            Above(route.IceSlideBowl, 155.0f), Above(route.IceSlideBowl, 159.0f), Above(route.IceSlideBowl, 163.0f),
            // Act III
            new Vector3(189.0f, 7.6f, 0f), Above(route.AbyssRelay, 196.5f), new Vector3(204.5f, 7.6f, 0f),
            Above(route.MidAbyssIsle, 215.0f),
            new Vector3(229.0f, 11.4f, 0f), // diamond circuit apex reward
            Above(route.RapidsEntry, 242.5f), Above(route.RapidsHop1, 252.0f),
            // Act IV
            Above(route.CitadelRun1, 277.0f),
            Above(route.CitadelStep1, 287.5f), Above(route.CitadelStep2, 294.5f),
            Above(route.CitadelBridge, 310.6f),
            Above(route.GlacialSummit, 320.5f), Above(route.FrostArchive, 335.5f)
        });

        AddCustomCollectible(collectibleRoot, "Ice-Crystal Bacon Pancake - West Alcove", "Assets/Level6Art/IceBaconPancake.png", new Vector3(-7.5f, route.PancakeAlcove.SurfaceY + 0.85f, 0f), false);
        AddCustomCollectible(collectibleRoot, "Ice-Crystal Bacon Pancake - Bridgehead", "Assets/Level6Art/IceBaconPancake.png", new Vector3(route.Bridgehead.StartX + 7.5f, route.Bridgehead.SurfaceY + 0.85f, 0f), false);
        AddCustomCollectible(collectibleRoot, "SecretSnail - Frost Hollow", "Assets/Level6Art/FrostWavingSnail.png", new Vector3(route.SnailHollow.StartX + 4.0f, route.SnailHollow.SurfaceY + 0.85f, 0f), true);
        AddCustomCollectible(collectibleRoot, "SecretTome - Frost Archive", "Assets/Level6Art/FrostSecretTome.png", new Vector3(route.FrostArchive.StartX + 3.5f, route.FrostArchive.SurfaceY + 0.85f, 0f), false);

        // --- Unique Frost Chiptune BGM_06.wav ---
        CreateBackgroundMusic(levelRoot);

        // --- Automated Physics & Anti-Coast Verification ---
        ValidateRouteClearances(player, route, elevator1, grottoLift, ferryA, ferryB, diamondFloe, expressLift, hazardRoot, iceRoot, vultureRoot, overhangs);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, OutputScenePath);
        AddSceneToBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Debug.Log("Created Level 6: Dnipro Glacial Abysses (span=351, 4 acts, 12 falling icicles, 9 frost vultures, 6 fast ice-floes, 3 checkpoints, BGM_06.wav). Level 2 was used as an unsaved template and remains unchanged.");

        if (Application.isBatchMode)
        {
            VerifyStartGroundContact();
        }
    }

    [MenuItem("Tools/Level 6/Verify Start Ground Contact")]
    public static void VerifyStartGroundContact()
    {
        Scene scene = EditorSceneManager.OpenScene(OutputScenePath, OpenSceneMode.Single);
        GameObject player = FindRoot(scene, "Player");
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        Collider2D playerCollider = player.GetComponent<Collider2D>();
        Tilemap granite = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Tilemap>(true))
            .FirstOrDefault(map => map.name == "Shield Granite Terrain");

        if (body == null || playerCollider == null || granite == null || granite.layoutGrid == null)
        {
            throw new InvalidOperationException("Level 6 is missing the player, collider, or gridded granite terrain tilemap.");
        }

        int groundLayer = LayerMask.NameToLayer("Ground");
        Vector2 startingPosition = body.position;
        SimulationMode2D previousSimulationMode = Physics2D.simulationMode;
        try
        {
            granite.RefreshAllTiles();
            TilemapCollider2D tilemapCollider = granite.GetComponent<TilemapCollider2D>();
            if (tilemapCollider != null)
            {
                tilemapCollider.enabled = false;
                tilemapCollider.enabled = true;
            }
            CompositeCollider2D composite = granite.GetComponent<CompositeCollider2D>();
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
                throw new InvalidOperationException("Player did not land on the Level 6 Ground layer during the physics check.");
            }

            Debug.Log("Level 6 start-ground physics check passed after 120 simulated frames; player landed at " + body.position + ".");
        }
        finally
        {
            body.position = startingPosition;
            body.velocity = Vector2.zero;
            Physics2D.simulationMode = previousSimulationMode;
            Physics2D.SyncTransforms();
        }
    }

    private static void ImportLevel6Sprites()
    {
        foreach (string path in new[]
        {
            "Assets/Level6Art/FrozenInuksuk.png",
            "Assets/Level6Art/DniproIceArch.png",
            "Assets/Level6Art/IceBaconPancake.png",
            "Assets/Level6Art/SlipperyIceSlab.png",
            "Assets/Level6Art/FallingIcicle.png",
            "Assets/Level6Art/FrostSecretTome.png",
            "Assets/Level6Art/FrostWavingSnail.png"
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

            if (path.EndsWith("SlipperyIceSlab.png"))
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
            }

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
            camera.backgroundColor = GlacialSky;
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
            throw new InvalidOperationException("Level 6 contains an empty or ungridded Tilemap: " + (map != null ? map.name : "null"));
        }

        if (!requiresGroundCollision)
        {
            return;
        }

        TilemapCollider2D tilemapCollider = map.GetComponent<TilemapCollider2D>();
        CompositeCollider2D compositeCollider = map.GetComponent<CompositeCollider2D>();
        if (map.gameObject.layer != LayerMask.NameToLayer("Ground")
            || tilemapCollider == null || !tilemapCollider.enabled
            || compositeCollider == null || !compositeCollider.enabled
            || !tilemapCollider.usedByComposite)
        {
            throw new InvalidOperationException("Shield Granite Terrain must use the Ground layer, an enabled TilemapCollider2D with usedByComposite, and an enabled CompositeCollider2D.");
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
            throw new InvalidOperationException("Missing granite tile " + path);
        }
        if (tile is Tile unityTile)
        {
            unityTile.colliderType = Tile.ColliderType.Grid;
        }
        return tile;
    }

    private static void FillGlacialBackground(Tilemap map)
    {
        // Use the prepared Blue tileset with a vertical glacial depth gradient:
        // deep abyss indigo below y=-6, crisp glacial blue mid-canyon, frosty cyan high peaks.
        var tiles = new TileBase[16];
        for (int i = 0; i < tiles.Length; i++)
        {
            string path = BackgroundAssetRoot + "Blue_" + i + ".asset";
            tiles[i] = AssetDatabase.LoadAssetAtPath<TileBase>(path);
            if (tiles[i] == null)
            {
                throw new InvalidOperationException("Missing background tile " + path);
            }
        }

        Color deepAbyss = new Color(0.14f, 0.25f, 0.38f, 1f);
        Color midGlacier = new Color(0.28f, 0.50f, 0.66f, 1f);
        Color highAurora = new Color(0.46f, 0.72f, 0.84f, 1f);

        for (int y = -16; y <= 40; y++)
        {
            Color rowTint = y < 4
                ? Color.Lerp(deepAbyss, midGlacier, Mathf.InverseLerp(-16f, 4f, y))
                : Color.Lerp(midGlacier, highAurora, Mathf.InverseLerp(4f, 36f, y));

            for (int x = -22; x <= 356; x++)
            {
                int column = Mod(x, 4);
                int row = Mod(y, 4);
                Vector3Int cell = new Vector3Int(x, y, 0);
                map.SetTile(cell, tiles[row * 4 + column]);
                map.SetTileFlags(cell, TileFlags.None);
                map.SetColor(cell, rowTint);
            }
        }
    }

    private static Route BuildCanyonGeometry(Tilemap graniteMap, Transform iceRoot)
    {
        var route = new Route();

        // ACT I — FROST GATE & THE FIRST PLUNGE (x: -11 .. 95)
        route.PancakeAlcove = CreateGraniteLedge(graniteMap, "PancakeAlcove", -11, 7, -2);   // SurfaceY = -1 (west nook)
        route.FrostGate = CreateGraniteLedge(graniteMap, "FrostGate", 0, 12, 0);            // SurfaceY = 1  (spawn)
        route.IceRun1 = CreateIceLedge(route, iceRoot, "IceRun1", 16, 12, -1);              // SurfaceY = 0  (slippery!)
        route.IceRun2 = CreateIceLedge(route, iceRoot, "IceRun2", 32, 12, -3);              // SurfaceY = -2 (downhill ice!)
        route.CrevasseFloor = CreateGraniteLedge(graniteMap, "CrevasseFloor", 48, 12, -6);  // SurfaceY = -5 (deep plunge)
        route.GorgeStep1 = CreateIceLedge(route, iceRoot, "GorgeStep1", 64, 6, -5);         // SurfaceY = -4
        route.GorgeStep2 = CreateIceLedge(route, iceRoot, "GorgeStep2", 74, 5, -4);         // SurfaceY = -3
        route.Overlook = CreateGraniteLedge(graniteMap, "Overlook", 83, 12, -3);            // SurfaceY = -2 (CP1)

        // ACT II — ICICLE GALLERY & THE HIDDEN CREVASSE (x: 99 .. 183)
        route.HighLedge = CreateGraniteLedge(graniteMap, "HighLedge", 99, 10, 7);           // SurfaceY = 8  (elevator upper)
        route.IcicleStepA = CreateIceLedge(route, iceRoot, "IcicleStepA", 113, 4, 7);       // SurfaceY = 8  (thin 2u over SnailHollow)
        route.SnailHollow = CreateGraniteLedge(graniteMap, "SnailHollow", 110, 8, 1);       // SurfaceY = 2  (secret lower grotto, x=110..118 clear of HighLedge!)
        route.GalleryMid = CreateIceLedge(route, iceRoot, "GalleryMid", 122, 14, 7);        // SurfaceY = 8  (3-icicle gauntlet)
        route.CrestDrop = CreateGraniteLedge(graniteMap, "CrestDrop", 140, 7, 5);           // SurfaceY = 6
        route.IceSlideBowl = CreateIceLedge(route, iceRoot, "IceSlideBowl", 151, 16, 4);    // SurfaceY = 5  (twin vulture sweep)
        route.Bridgehead = CreateGraniteLedge(graniteMap, "Bridgehead", 171, 12, 5);        // SurfaceY = 6  (CP2 + Pancake #2)

        // ACT III — THE GREAT DNIPRO ABYSS (x: 195 .. 268)
        route.AbyssRelay = CreateIceLedge(route, iceRoot, "AbyssRelay", 195, 3, 5);         // SurfaceY = 6  (between twin ferries)
        route.MidAbyssIsle = CreateGraniteLedge(graniteMap, "MidAbyssIsle", 211, 8, 5);     // SurfaceY = 6
        route.RapidsEntry = CreateIceLedge(route, iceRoot, "RapidsEntry", 239, 7, 9);       // SurfaceY = 10 (diamond exit)
        route.RapidsHop1 = CreateIceLedge(route, iceRoot, "RapidsHop1", 250, 4, 10);        // SurfaceY = 11
        route.SummitGate = CreateGraniteLedge(graniteMap, "SummitGate", 258, 10, 11);       // SurfaceY = 12 (CP3)

        // ACT IV — FROST CITADEL & THE GLACIAL ARCHIVE (x: 272 .. 340)
        route.CitadelRun1 = CreateIceLedge(route, iceRoot, "CitadelRun1", 272, 10, 11);     // SurfaceY = 12
        route.CitadelStep1 = CreateIceLedge(route, iceRoot, "CitadelStep1", 286, 3, 13);    // SurfaceY = 14
        route.CitadelStep2 = CreateIceLedge(route, iceRoot, "CitadelStep2", 293, 3, 15);    // SurfaceY = 16
        route.CitadelBridge = CreateIceLedge(route, iceRoot, "CitadelBridge", 306, 8, 20);  // SurfaceY = 21 (express exit)
        route.GlacialSummit = CreateGraniteLedge(graniteMap, "GlacialSummit", 318, 12, 21); // SurfaceY = 22 (Finish + Ice Arch)
        route.FrostArchive = CreateGraniteLedge(graniteMap, "FrostArchive", 334, 6, 22);    // SurfaceY = 23 (Secret Tome)

        return route;
    }

    private static Ledge CreateGraniteLedge(Tilemap map, string name, int startX, int width, int topTileY)
    {
        // Verified cool slate/silver beveled granite set from Terrain (16x16) 1.png:
        //   top horizontal bar: 56 (left), 57 (mid), 58 (right)
        //   2x2 beveled core:   76/77 (upper row), 90/91 (lower row); 78/92 for odd trailing column.
        var ledge = new Ledge(name, startX, width, topTileY, false);
        TileBase topLeft = LoadTerrainTile(56);
        TileBase topMid = LoadTerrainTile(57);
        TileBase topRight = LoadTerrainTile(58);
        TileBase midLeft = LoadTerrainTile(76);
        TileBase midRight = LoadTerrainTile(77);
        TileBase midOdd = LoadTerrainTile(78);
        TileBase botLeft = LoadTerrainTile(90);
        TileBase botRight = LoadTerrainTile(91);
        TileBase botOdd = LoadTerrainTile(92);
        Color graniteTint = new Color(0.88f, 0.95f, 1.0f, 1f);

        for (int i = 0; i < width; i++)
        {
            int x = startX + i;
            TileBase topTile = i == 0 ? topLeft : (i == width - 1 ? topRight : topMid);
            bool isOddLast = (i == width - 1) && (width % 2 == 1);
            TileBase midTile = isOddLast ? midOdd : ((i % 2 == 0) ? midLeft : midRight);
            TileBase botTile = isOddLast ? botOdd : ((i % 2 == 0) ? botLeft : botRight);

            SetTileTinted(map, new Vector3Int(x, topTileY, 0), topTile, graniteTint);
            SetTileTinted(map, new Vector3Int(x, topTileY - 1, 0), midTile, graniteTint);
            SetTileTinted(map, new Vector3Int(x, topTileY - 2, 0), botTile, graniteTint);
        }
        return ledge;
    }

    private static void SetTileTinted(Tilemap map, Vector3Int cell, TileBase tile, Color tint)
    {
        if (map.HasTile(cell))
        {
            throw new InvalidOperationException("Level 6 granite terrain overlap at " + cell + ".");
        }
        map.SetTile(cell, tile);
        map.SetTileFlags(cell, TileFlags.None);
        map.SetColor(cell, tint);
    }

    private static Ledge CreateIceLedge(Route route, Transform iceRoot, string name, int startX, int width, int topTileY)
    {
        Sprite iceSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level6Art/SlipperyIceSlab.png");
        if (iceSprite == null)
        {
            throw new InvalidOperationException("Missing Assets/Level6Art/SlipperyIceSlab.png");
        }

        const float height = 2f; // crisp 2-unit thick glacial ice slab
        var ledge = new Ledge(name, startX, width, topTileY, true);
        route.IceLedges.Add(ledge);

        var go = new GameObject("Slippery Ice - " + name, typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(SlipperyIce));
        go.transform.SetParent(iceRoot, false);
        go.layer = LayerMask.NameToLayer("Ground");
        go.transform.position = new Vector3(startX + width * 0.5f, ledge.SurfaceY - height * 0.5f, 0f);

        SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
        renderer.sprite = iceSprite;
        renderer.sortingOrder = 2;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = new Vector2(width, height);
        renderer.color = Color.white;

        BoxCollider2D collider = go.GetComponent<BoxCollider2D>();
        collider.isTrigger = false;
        collider.size = new Vector2(width, height);

        return ledge;
    }

    private static void PlaceIciclesAndOverhangs(Tilemap overhangs, Transform hazardRoot, Route route)
    {
        var specs = new[]
        {
            new IcicleSpec("Icicle - IceRun1",         22.5f, route.IceRun1.SurfaceY),
            new IcicleSpec("Icicle - IceRun2 A",       36.0f, route.IceRun2.SurfaceY),
            new IcicleSpec("Icicle - IceRun2 B",       40.5f, route.IceRun2.SurfaceY),
            new IcicleSpec("Icicle - CrevasseFloor",   54.0f, route.CrevasseFloor.SurfaceY),
            new IcicleSpec("Icicle - GalleryMid A",   125.5f, route.GalleryMid.SurfaceY),
            new IcicleSpec("Icicle - GalleryMid B",   129.5f, route.GalleryMid.SurfaceY),
            new IcicleSpec("Icicle - GalleryMid C",   133.5f, route.GalleryMid.SurfaceY),
            new IcicleSpec("Icicle - RapidsHop1",     252.0f, route.RapidsHop1.SurfaceY),
            new IcicleSpec("Icicle - CitadelRun1 A",  275.0f, route.CitadelRun1.SurfaceY),
            new IcicleSpec("Icicle - CitadelRun1 B",  279.0f, route.CitadelRun1.SurfaceY),
            new IcicleSpec("Icicle - CitadelBridge A",309.0f, route.CitadelBridge.SurfaceY),
            new IcicleSpec("Icicle - CitadelBridge B",312.2f, route.CitadelBridge.SurfaceY),
        };

        Sprite icicleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level6Art/FallingIcicle.png");
        if (icicleSprite == null)
        {
            throw new InvalidOperationException("Missing Assets/Level6Art/FallingIcicle.png");
        }

        TileBase ohLeft = LoadTerrainTile(56);
        TileBase ohMid = LoadTerrainTile(57);
        TileBase ohRight = LoadTerrainTile(58);
        Color overhangTint = new Color(0.68f, 0.86f, 0.96f, 1f);

        foreach (IcicleSpec spec in specs)
        {
            route.Icicles.Add(spec);

            // Visual-only slate overhang bar tucked >= 5.46 units above the ledge surface
            int ohTileY = Mathf.CeilToInt(spec.SurfaceY + OverhangBottomAboveSurface);
            int centerX = Mathf.FloorToInt(spec.X);
            if (!overhangs.HasTile(new Vector3Int(centerX - 1, ohTileY, 0)))
                SetOverhangTile(overhangs, new Vector3Int(centerX - 1, ohTileY, 0), ohLeft, overhangTint);
            if (!overhangs.HasTile(new Vector3Int(centerX, ohTileY, 0)))
                SetOverhangTile(overhangs, new Vector3Int(centerX, ohTileY, 0), ohMid, overhangTint);
            if (!overhangs.HasTile(new Vector3Int(centerX + 1, ohTileY, 0)))
                SetOverhangTile(overhangs, new Vector3Int(centerX + 1, ohTileY, 0), ohRight, overhangTint);

            var go = new GameObject(spec.Name, typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(FallingIcicle));
            go.transform.SetParent(hazardRoot, false);
            // Position so the icicle bottom tip hangs cleanly at surfaceY + IcicleTipAboveSurface
            go.transform.position = new Vector3(spec.X, spec.SurfaceY + IcicleTipAboveSurface + IcicleSpriteHeight * 0.5f, 0f);
            go.tag = "Trap";

            SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = icicleSprite;
            renderer.sortingOrder = 3;
            renderer.color = Color.white;

            BoxCollider2D collider = go.GetComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.42f, 1.05f);
            collider.offset = new Vector2(0f, -0.05f);

            var data = new SerializedObject(go.GetComponent<FallingIcicle>());
            data.FindProperty("triggerAhead").floatValue = IcicleTriggerAhead;
            data.FindProperty("telegraphDuration").floatValue = IcicleTelegraph;
            data.FindProperty("fallGravity").floatValue = IcicleFallGravity;
            data.FindProperty("respawnDelay").floatValue = IcicleRespawnDelay;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void SetOverhangTile(Tilemap map, Vector3Int cell, TileBase tile, Color tint)
    {
        map.SetTile(cell, tile);
        map.SetTileFlags(cell, TileFlags.None);
        map.SetColor(cell, tint);
    }

    private static void CreateAbyssPit(Transform parent)
    {
        var pit = new GameObject("Dnipro Abyss Pit - reset hazard");
        pit.transform.SetParent(parent, false);
        pit.transform.position = new Vector3(165f, -18f, 0f);
        pit.tag = "Trap";
        BoxCollider2D collider = pit.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(440f, 1.5f);
    }

    private static float LowerWaypointY(float surfaceY)
    {
        return surfaceY - PlatformTopOffset - PlatformTurnaround;
    }

    private static float UpperWaypointY(float surfaceY)
    {
        return surfaceY - PlatformTopOffset + PlatformTurnaround;
    }

    private static GameObject CreateMovingPlatform(Transform parent, string displayName, Vector3[] points, float speed, bool slipperyIce, Color iceTint)
    {
        var wpObjects = new GameObject[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            var wp = new GameObject(displayName + " WP" + i);
            wp.transform.SetParent(parent, false);
            wp.transform.position = points[i];
            wpObjects[i] = wp;
        }

        GameObject platform = AddPrefab("Assets/Prefabs/Moving Platform.prefab", parent, points[0], displayName);
        foreach (SpriteRenderer renderer in platform.GetComponentsInChildren<SpriteRenderer>())
        {
            renderer.color = iceTint;
        }

        Vector3 scale = platform.transform.localScale;
        platform.transform.localScale = new Vector3(scale.x * PlatformScaleX, scale.y, scale.z);

        if (slipperyIce)
        {
            // Slightly gentler ice friction on fast moving floes so players feel slickness without unfair slides
            SlipperyIce ice = platform.AddComponent<SlipperyIce>();
            var iceData = new SerializedObject(ice);
            iceData.FindProperty("acceleration").floatValue = 15.0f;
            iceData.FindProperty("slideDeceleration").floatValue = 5.0f;
            iceData.FindProperty("turnDeceleration").floatValue = 19.0f;
            iceData.ApplyModifiedPropertiesWithoutUndo();
        }

        WaypointFollower follower = platform.GetComponent<WaypointFollower>();
        if (follower == null)
        {
            throw new InvalidOperationException("Moving Platform prefab has no WaypointFollower.");
        }

        var followerData = new SerializedObject(follower);
        SerializedProperty waypoints = followerData.FindProperty("waypoints");
        waypoints.arraySize = wpObjects.Length;
        for (int i = 0; i < wpObjects.Length; i++)
        {
            waypoints.GetArrayElementAtIndex(i).objectReferenceValue = wpObjects[i];
        }
        SerializedProperty speedProperty = followerData.FindProperty("speed");
        if (speedProperty != null)
        {
            speedProperty.floatValue = speed;
        }
        followerData.ApplyModifiedPropertiesWithoutUndo();
        return platform;
    }

    private static GameObject CreateFrostVulture(Transform parent, string name, Vector3 start, Vector3 end, float speed)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(VultureSpritePath);
        RuntimeAnimatorController anim = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(VultureControllerPath);
        if (sprite == null)
        {
            throw new InvalidOperationException("Missing vulture sprite at " + VultureSpritePath);
        }

        var vulture = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(EnemyController));
        vulture.transform.SetParent(parent, false);
        vulture.transform.position = start;
        // Original vulture PNGs are 39x39 at 100 PPU (~0.39u). Scale 3x -> crisp ~1.17u wingspan!
        vulture.transform.localScale = new Vector3(3.0f, 3.0f, 1f);

        SpriteRenderer renderer = vulture.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 4;
        // Tint the desert vulture to arctic frost-blue / silver
        renderer.color = new Color(0.62f, 0.90f, 1.0f, 1f);

        if (anim != null)
        {
            Animator animator = vulture.AddComponent<Animator>();
            animator.runtimeAnimatorController = anim;
        }

        BoxCollider2D collider = vulture.GetComponent<BoxCollider2D>();
        collider.isTrigger = false;
        collider.size = new Vector2(0.30f, 0.22f); // ~0.90 x 0.66 world units

        var wpA = new GameObject(name + " Waypoint A");
        wpA.transform.SetParent(parent, false);
        wpA.transform.position = start;

        var wpB = new GameObject(name + " Waypoint B");
        wpB.transform.SetParent(parent, false);
        wpB.transform.position = end;

        var controllerData = new SerializedObject(vulture.GetComponent<EnemyController>());
        SerializedProperty waypoints = controllerData.FindProperty("waypoints");
        waypoints.arraySize = 2;
        waypoints.GetArrayElementAtIndex(0).objectReferenceValue = wpA.transform;
        waypoints.GetArrayElementAtIndex(1).objectReferenceValue = wpB.transform;
        controllerData.FindProperty("speed").floatValue = speed;
        controllerData.FindProperty("isFlying").boolValue = true;
        controllerData.ApplyModifiedPropertiesWithoutUndo();

        return vulture;
    }

    private static void CreateCheckpoint(Transform parent, string name, float x, float y)
    {
        var checkpoint = new GameObject(name, typeof(BoxCollider2D), typeof(Checkpoint));
        checkpoint.transform.SetParent(parent, false);
        checkpoint.transform.position = new Vector3(x, y, 0f);
        BoxCollider2D collider = checkpoint.GetComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(1.4f, 2.0f);
    }

    private static void AddLandmark(Transform parent, string name, string spritePath, Vector3 position, int sortingOrder)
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
        renderer.sortingOrder = sortingOrder;
        renderer.color = Color.white;
    }

    private static void ValidateRouteClearances(
        GameObject player,
        Route route,
        GameObject elevator1,
        GameObject grottoLift,
        GameObject ferryA,
        GameObject ferryB,
        GameObject diamondFloe,
        GameObject expressLift,
        Transform hazardRoot,
        Transform iceRoot,
        Transform vultureRoot,
        Tilemap overhangs)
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

        // 1. Scale check (>= 3x L1=65, L2=81, L3=112, L4=104 -> span must be >= 336)
        int minX = route.AllLedges.Min(l => l.StartX);
        int maxX = route.AllLedges.Max(l => l.EndX);
        int span = maxX - minX;
        if (span < 336)
        {
            throw new InvalidOperationException("Level 6 terrain span (" + span + ") must be >= 336 units (3x Level 3's 112).");
        }

        // 2. Certify every jump arc across all takeoff offsets (-1.0 .. +1.5)
        AssertJumpLeft(route.FrostGate.StartX, route.FrostGate.SurfaceY, route.PancakeAlcove.EndX, route.PancakeAlcove.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "FrostGate->PancakeAlcove");
        AssertJump(route.PancakeAlcove.EndX, route.PancakeAlcove.SurfaceY, route.FrostGate.StartX, route.FrostGate.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "PancakeAlcove->FrostGate");
        AssertJump(route.FrostGate.EndX, route.FrostGate.SurfaceY, route.IceRun1.StartX, route.IceRun1.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "FrostGate->IceRun1");
        AssertJump(route.IceRun1.EndX, route.IceRun1.SurfaceY, route.IceRun2.StartX, route.IceRun2.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "IceRun1->IceRun2");
        AssertJump(route.IceRun2.EndX, route.IceRun2.SurfaceY, route.CrevasseFloor.StartX, route.CrevasseFloor.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "IceRun2->CrevasseFloor");
        AssertJump(route.CrevasseFloor.EndX, route.CrevasseFloor.SurfaceY, route.GorgeStep1.StartX, route.GorgeStep1.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "CrevasseFloor->GorgeStep1");
        AssertJump(route.GorgeStep1.EndX, route.GorgeStep1.SurfaceY, route.GorgeStep2.StartX, route.GorgeStep2.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "GorgeStep1->GorgeStep2");
        AssertJump(route.GorgeStep2.EndX, route.GorgeStep2.SurfaceY, route.Overlook.StartX, route.Overlook.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "GorgeStep2->Overlook");

        AssertJump(route.HighLedge.EndX, route.HighLedge.SurfaceY, route.IcicleStepA.StartX, route.IcicleStepA.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "HighLedge->IcicleStepA");
        AssertJump(route.IcicleStepA.EndX, route.IcicleStepA.SurfaceY, route.GalleryMid.StartX, route.GalleryMid.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "IcicleStepA->GalleryMid");
        AssertJump(route.GalleryMid.EndX, route.GalleryMid.SurfaceY, route.CrestDrop.StartX, route.CrestDrop.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "GalleryMid->CrestDrop");
        AssertJump(route.CrestDrop.EndX, route.CrestDrop.SurfaceY, route.IceSlideBowl.StartX, route.IceSlideBowl.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "CrestDrop->IceSlideBowl");
        AssertJump(route.IceSlideBowl.EndX, route.IceSlideBowl.SurfaceY, route.Bridgehead.StartX, route.Bridgehead.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "IceSlideBowl->Bridgehead");

        AssertJump(route.RapidsEntry.EndX, route.RapidsEntry.SurfaceY, route.RapidsHop1.StartX, route.RapidsHop1.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "RapidsEntry->RapidsHop1");
        AssertJump(route.RapidsHop1.EndX, route.RapidsHop1.SurfaceY, route.SummitGate.StartX, route.SummitGate.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "RapidsHop1->SummitGate");

        AssertJump(route.SummitGate.EndX, route.SummitGate.SurfaceY, route.CitadelRun1.StartX, route.CitadelRun1.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "SummitGate->CitadelRun1");
        AssertJump(route.CitadelRun1.EndX, route.CitadelRun1.SurfaceY, route.CitadelStep1.StartX, route.CitadelStep1.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "CitadelRun1->CitadelStep1");
        AssertJump(route.CitadelStep1.EndX, route.CitadelStep1.SurfaceY, route.CitadelStep2.StartX, route.CitadelStep2.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "CitadelStep1->CitadelStep2");
        AssertJump(route.CitadelBridge.EndX, route.CitadelBridge.SurfaceY, route.GlacialSummit.StartX, route.GlacialSummit.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "CitadelBridge->GlacialSummit");
        AssertJump(route.GlacialSummit.EndX, route.GlacialSummit.SurfaceY, route.FrostArchive.StartX, route.FrostArchive.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight, "GlacialSummit->FrostArchive");

        // 3. Moving platforms stop flushness checks
        ValidateVerticalPlatformStops(elevator1, "Ice-Floe Elevator", route.Overlook.SurfaceY, route.HighLedge.SurfaceY, route.Overlook.EndX, route.HighLedge.StartX);
        ValidateVerticalPlatformStops(grottoLift, "Grotto Return Lift", route.SnailHollow.SurfaceY, route.GalleryMid.SurfaceY, route.SnailHollow.EndX, route.GalleryMid.StartX);
        ValidateHorizontalPlatformStops(ferryA, "Abyss Ferry A", route.Bridgehead.SurfaceY, route.Bridgehead.EndX, route.AbyssRelay.StartX, wp0IsLeft: true);
        ValidateHorizontalPlatformStops(ferryB, "Abyss Ferry B", route.AbyssRelay.SurfaceY, route.AbyssRelay.EndX, route.MidAbyssIsle.StartX, wp0IsLeft: false);
        ValidateDiamondCircuit(diamondFloe, route.MidAbyssIsle.SurfaceY, route.MidAbyssIsle.EndX, route.RapidsEntry.SurfaceY, route.RapidsEntry.StartX);
        ValidateVerticalPlatformStops(expressLift, "Citadel Express Lift", route.CitadelStep2.SurfaceY, route.CitadelBridge.SurfaceY, route.CitadelStep2.EndX, route.CitadelBridge.StartX);

        // 4. Falling icicle anti-coast & overhang headroom checks
        int icicleCount = hazardRoot.GetComponentsInChildren<FallingIcicle>(true).Length;
        if (icicleCount != route.Icicles.Count)
        {
            throw new InvalidOperationException("Expected " + route.Icicles.Count + " falling icicles, found " + icicleCount + ".");
        }
        float tHitHead = IcicleTelegraph + Mathf.Sqrt(2f * (IcicleTipAboveSurface - playerHeight) / IcicleFallGravity);
        float tHitGround = IcicleTelegraph + Mathf.Sqrt(2f * IcicleTipAboveSurface / IcicleFallGravity);
        float xAtHead = -IcicleTriggerAhead + moveSpeed * tHitHead;
        float xAtGround = -IcicleTriggerAhead + moveSpeed * tHitGround;
        if (!(xAtHead <= 0.7f && xAtGround >= -0.7f))
        {
            throw new InvalidOperationException("Icicle anti-coast window failed: blind run crosses [" + xAtHead.ToString("F2") + ", " + xAtGround.ToString("F2") + "] during drop sweep.");
        }
        if (OverhangBottomAboveSurface < 5.0f)
        {
            throw new InvalidOperationException("Overhang height " + OverhangBottomAboveSurface + " blocks jump arcs (< 5.0).");
        }
        if (overhangs.GetComponent<Collider2D>() != null)
        {
            throw new InvalidOperationException("Overhang tilemap must remain visual-only (no Collider2D).");
        }

        // 5. Slippery ice, frost vulture, and banned-hazard checks
        int iceCount = iceRoot.GetComponentsInChildren<SlipperyIce>(true).Length;
        if (iceCount != route.IceLedges.Count)
        {
            throw new InvalidOperationException("Expected " + route.IceLedges.Count + " slippery ice ledges, found " + iceCount + ".");
        }
        int vultureCount = vultureRoot.GetComponentsInChildren<EnemyController>(true).Length;
        if (vultureCount != 9)
        {
            throw new InvalidOperationException("Expected 9 frost vultures, found " + vultureCount + ".");
        }
        if (hazardRoot.GetComponentsInChildren<Transform>(true).Any(t => t.name.Contains("Saw") || t.name.Contains("Sun-Blade") || t.name.Contains("Crumbling")))
        {
            throw new InvalidOperationException("Level 6 must not reuse saws, sun-blades, or crumbling clay.");
        }

        Debug.Log("Level 6 route validation passed: span=" + span
            + ", iceLedges=" + iceCount
            + ", icicles=" + icicleCount
            + " (anti-coast sweep=[" + xAtHead.ToString("F2") + ", " + xAtGround.ToString("F2") + "])"
            + ", vultures=" + vultureCount + ".");
    }

    private static void ValidateVerticalPlatformStops(GameObject platform, string label, float lowerSurfaceY, float upperSurfaceY, float lowerShoreEndX, float upperShoreStartX)
    {
        var followerData = new SerializedObject(platform.GetComponent<WaypointFollower>());
        SerializedProperty wps = followerData.FindProperty("waypoints");
        var lower = (wps.GetArrayElementAtIndex(0).objectReferenceValue as GameObject).transform.position;
        var upper = (wps.GetArrayElementAtIndex(1).objectReferenceValue as GameObject).transform.position;
        BoxCollider2D col = platform.GetComponents<BoxCollider2D>().First(c => !c.isTrigger);
        float scaleX = Mathf.Abs(platform.transform.lossyScale.x);
        float scaleY = Mathf.Abs(platform.transform.lossyScale.y);
        float topOff = col.offset.y * scaleY + col.size.y * scaleY * 0.5f;
        float halfW = col.size.x * scaleX * 0.5f;

        float lowerTopY = (lower.y + PlatformTurnaround) + topOff;
        float upperTopY = (upper.y - PlatformTurnaround) + topOff;
        if (Mathf.Abs(lowerTopY - lowerSurfaceY) > 0.2f || Mathf.Abs(upperTopY - upperSurfaceY) > 0.2f)
        {
            throw new InvalidOperationException(label + " vertical stops not flush: lower=" + lowerTopY.ToString("F2") + " vs " + lowerSurfaceY + ", upper=" + upperTopY.ToString("F2") + " vs " + upperSurfaceY);
        }
        if (Mathf.Abs((lower.x - halfW) - lowerShoreEndX) > 0.25f || Mathf.Abs((upper.x + halfW) - upperShoreStartX) > 0.25f)
        {
            throw new InvalidOperationException(label + " horizontal shore alignment out of tolerance.");
        }
    }

    private static void ValidateHorizontalPlatformStops(GameObject platform, string label, float surfaceY, float leftShoreEndX, float rightShoreStartX, bool wp0IsLeft)
    {
        var followerData = new SerializedObject(platform.GetComponent<WaypointFollower>());
        SerializedProperty wps = followerData.FindProperty("waypoints");
        var wp0 = (wps.GetArrayElementAtIndex(0).objectReferenceValue as GameObject).transform.position;
        var wp1 = (wps.GetArrayElementAtIndex(1).objectReferenceValue as GameObject).transform.position;
        Vector3 leftWp = wp0IsLeft ? wp0 : wp1;
        Vector3 rightWp = wp0IsLeft ? wp1 : wp0;
        BoxCollider2D col = platform.GetComponents<BoxCollider2D>().First(c => !c.isTrigger);
        float scaleX = Mathf.Abs(platform.transform.lossyScale.x);
        float scaleY = Mathf.Abs(platform.transform.lossyScale.y);
        float topOff = col.offset.y * scaleY + col.size.y * scaleY * 0.5f;
        float halfW = col.size.x * scaleX * 0.5f;

        if (Mathf.Abs(leftWp.y + topOff - surfaceY) > 0.1f || Mathf.Abs(rightWp.y + topOff - surfaceY) > 0.1f)
        {
            throw new InvalidOperationException(label + " ferry height mismatch.");
        }
        float leftEdge = (leftWp.x - halfW) + PlatformTurnaround;
        float rightEdge = (rightWp.x + halfW) - PlatformTurnaround;
        if (Mathf.Abs(leftEdge - leftShoreEndX) > 0.25f || Mathf.Abs(rightEdge - rightShoreStartX) > 0.25f)
        {
            throw new InvalidOperationException(label + " ferry shore edges not flush: L=" + leftEdge.ToString("F2") + " vs " + leftShoreEndX + ", R=" + rightEdge.ToString("F2") + " vs " + rightShoreStartX);
        }
    }

    private static void ValidateDiamondCircuit(GameObject platform, float westY, float westShoreEndX, float eastY, float eastShoreStartX)
    {
        var followerData = new SerializedObject(platform.GetComponent<WaypointFollower>());
        SerializedProperty wps = followerData.FindProperty("waypoints");
        if (wps.arraySize != 4)
        {
            throw new InvalidOperationException("Diamond Ice-Floe Circuit must have exactly 4 waypoints.");
        }
        var wp0 = (wps.GetArrayElementAtIndex(0).objectReferenceValue as GameObject).transform.position;
        var wp2 = (wps.GetArrayElementAtIndex(2).objectReferenceValue as GameObject).transform.position;
        BoxCollider2D col = platform.GetComponents<BoxCollider2D>().First(c => !c.isTrigger);
        float scaleX = Mathf.Abs(platform.transform.lossyScale.x);
        float scaleY = Mathf.Abs(platform.transform.lossyScale.y);
        float topOff = col.offset.y * scaleY + col.size.y * scaleY * 0.5f;
        float halfW = col.size.x * scaleX * 0.5f;

        if (Mathf.Abs(wp0.y + topOff - westY) > 0.2f || Mathf.Abs((wp0.x - halfW) - westShoreEndX) > 0.25f)
        {
            throw new InvalidOperationException("Diamond Circuit west boarding WP0 not flush with MidAbyssIsle.");
        }
        if (Mathf.Abs(wp2.y + topOff - eastY) > 0.2f || Mathf.Abs((wp2.x + halfW) - eastShoreStartX) > 0.25f)
        {
            throw new InvalidOperationException("Diamond Circuit east landing WP2 not flush with RapidsEntry.");
        }
    }

    private static void AssertJump(float startX, float startY, float targetStartX, float targetSurfaceY, float moveSpeed, float jumpForce, float gravity, float dt, float halfWidth, float playerHeight, string label)
    {
        float gap = targetStartX - startX;
        float rise = targetSurfaceY - startY;
        if (gap < 0f || rise > 2.5f || (rise >= 1.5f && (gap < 3f || gap > 4.8f)) || gap > 5.5f)
        {
            throw new InvalidOperationException(label + " invalid gap/rise (" + gap + ", " + rise + ").");
        }
        foreach (float offset in new[] { -1f, -0.5f, 0f, 0.5f, 1f, 1.5f })
        {
            AssertArcClear(startX, startY, targetStartX, targetSurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, label, offset, 1);
        }
    }

    private static void AssertJumpLeft(float startX, float startY, float targetEndX, float targetSurfaceY, float moveSpeed, float jumpForce, float gravity, float dt, float halfWidth, float playerHeight, string label)
    {
        float gap = startX - targetEndX;
        float rise = targetSurfaceY - startY;
        if (gap < 0f || gap > 5.5f || rise > 2.5f)
        {
            throw new InvalidOperationException(label + " invalid gap/rise (" + gap + ", " + rise + ").");
        }
        foreach (float offset in new[] { -1f, -0.5f, 0f, 0.5f, 1f, 1.5f })
        {
            AssertArcClear(startX, startY, targetEndX, targetSurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, label, offset, -1);
        }
    }

    private static void AssertArcClear(float startX, float startY, float targetEdgeX, float targetSurfaceY, float moveSpeed, float jumpForce, float gravity, float dt, float halfWidth, string label, float offset, int direction)
    {
        float vy = jumpForce;
        float x = startX + direction * offset;
        float y = startY;
        float prevY = startY;
        for (int step = 0; step < 200; step++)
        {
            vy += gravity * dt;
            y += vy * dt;
            x += direction * moveSpeed * dt;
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
        renderer.sortingOrder = 3;
        renderer.color = Color.white;

        BoxCollider2D collider = item.GetComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(0.85f, 0.85f);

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
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CasualGameBGM05/BGM_06.wav");
        if (clip == null)
        {
            throw new InvalidOperationException("Missing unique Level 6 frost chiptune BGM_06.wav");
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
        var level6 = new EditorBuildSettingsScene(OutputScenePath, true);
        if (endScreenIndex >= 0)
        {
            scenes.Insert(endScreenIndex, level6);
        }
        else
        {
            scenes.Add(level6);
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static Vector3 Above(Ledge ledge, float x)
    {
        return new Vector3(x, ledge.SurfaceY + 0.85f, 0f);
    }

    private static int Mod(int value, int modulus)
    {
        int result = value % modulus;
        return result < 0 ? result + modulus : result;
    }

    private struct Ledge
    {
        public Ledge(string name, int startX, int width, int topTileY, bool isIce)
        {
            Name = name;
            StartX = startX;
            Width = width;
            TopTileY = topTileY;
            IsIce = isIce;
        }

        public string Name { get; }
        public int StartX { get; }
        public int Width { get; }
        public int TopTileY { get; }
        public bool IsIce { get; }
        public int EndX => StartX + Width;
        public float SurfaceY => TopTileY + 1f;
    }

    private struct IcicleSpec
    {
        public IcicleSpec(string name, float x, float surfaceY)
        {
            Name = name;
            X = x;
            SurfaceY = surfaceY;
        }

        public string Name { get; }
        public float X { get; }
        public float SurfaceY { get; }
    }

    private sealed class Route
    {
        public Ledge PancakeAlcove, FrostGate, IceRun1, IceRun2, CrevasseFloor, GorgeStep1, GorgeStep2, Overlook;
        public Ledge HighLedge, IcicleStepA, SnailHollow, GalleryMid, CrestDrop, IceSlideBowl, Bridgehead;
        public Ledge AbyssRelay, MidAbyssIsle, RapidsEntry, RapidsHop1, SummitGate;
        public Ledge CitadelRun1, CitadelStep1, CitadelStep2, CitadelBridge, GlacialSummit, FrostArchive;

        public readonly List<Ledge> IceLedges = new List<Ledge>();
        public readonly List<IcicleSpec> Icicles = new List<IcicleSpec>();

        public Ledge[] AllLedges => new[]
        {
            PancakeAlcove, FrostGate, IceRun1, IceRun2, CrevasseFloor, GorgeStep1, GorgeStep2, Overlook,
            HighLedge, IcicleStepA, SnailHollow, GalleryMid, CrestDrop, IceSlideBowl, Bridgehead,
            AbyssRelay, MidAbyssIsle, RapidsEntry, RapidsHop1, SummitGate,
            CitadelRun1, CitadelStep1, CitadelStep2, CitadelBridge, GlacialSummit, FrostArchive
        };
    }
}
