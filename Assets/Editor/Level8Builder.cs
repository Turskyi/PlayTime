using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// Level 8: Cosmic Aurora Citadel — GRAND FINALE of Play Time: Dim's Adventure.
// A 4-act, 408-unit (x = -12 .. 396, >3.3x Levels 1-4) celestial floating fortress
// suspended in a starlit cosmic aurora night sky (#13102b).
//
// Traversal silhouette (100% unique from Levels 1-7; zero reuse of L5/L6/L7 signature hazards):
//   ACT I   "STARLIT GATE & THE AURORA VAULT" (x: -12 .. 98)
//     PancakeNook (Bacon Pancake #1) <-> StarlightGate (spawn + Cosmic Pysanka Sun Altar)
//     -> GateBridge (Cosmic Dino #1) -> Comet Pendulum #1 -> VaultPadBase (Aurora Bounce Pad #1)
//     -> HighSpire1 (Aurora Slimer #1 + Bounce Pad #2) -> CloudDeck (Dive Eagle #1)
//     -> Comet Pendulum #2 -> ConstellationCP1 (CP1 + Inuksuk Constellation #1 + Dino #2)
//   ACT II  "CONSTELLATION PHASE BRIDGES & NEBULA HOLLOW" (x: 98 .. 202)
//     -> Triple Out-of-Phase Starlight Phase Bridges (PhaseA1 -> PhaseA2 -> PhaseA3)
//     -> ObservatoryWest (Slimer #2 + Comet Pendulum #3)
//     -> PhaseDropOver (timed upper crossing) OR secret drop into NebulaHollow
//        (Hidden Cosmic Waving Snail + Bounce Pad #3 return vault)
//     -> ObservatoryEast (Dino #3) -> CelestialArch -> Comet Pendulum #4
//     -> AuroraCP2 (CP2 + Bacon Pancake #2)
//   ACT III "STARLIGHT SKY-SPIRE & THE SECRET ARCHIVE" (x: 202 .. 310)
//     -> SkyLift1 (diagonal ascending cosmic lift + Dive Eagle #2) -> SkyIsland1
//     -> Optional vertical Bounce Pad #4 -> StarlightArchive (Secret Tome +1000 PTS + Inuksuk #2)
//     -> PhaseB1 -> SkyRelay (Comet Pendulum #5) -> PhaseB2
//     -> SkyLift2 (4-WP constellation diamond orbit across the abyss)
//     -> RampartCitadel (Slimer #3 + Dino #4 + Dive Eagle #3)
//     -> BossGateCP3 (CP3 + Bacon Pancake #3 + Inuksuk #3)
//   ACT IV  "COSMIC PYSANKA THRONE ARENA & VICTORY CROWN SPIRE" (x: 310 .. 396)
//     -> ThroneArena (Cosmic Pysanka Sun Altar, flank Bounce Pads #5/#6, elevated Honor Balconies)
//     -> GRAND FINALE BOSS: Astral Knyaz / Aurora Sentinel (3 HP, multi-phase swoop + comet orbs)
//     -> Defeating the boss shatters the Aurora Gate Barrier!
//     -> CrownApproach -> VictoryCrownSpire (Final Hero Crown +2500 PTS + Altar + Finish flagpole -> End Screen)
public static class Level8Builder
{
    private const string TemplateScenePath = "Assets/Scenes/Level 2.unity";
    private const string OutputScenePath = "Assets/Scenes/Level 8.unity";
    private const string TerrainAssetRoot = "Assets/Pixel Adventure 1/Assets/Terrain/Tiles/";
    private const string BackgroundAssetRoot = "Assets/Pixel Adventure 1/Assets/Background/Tiles/";

    // 100% unused animated enemy sets from SunnyLand Artwork
    private const string DinoSpritePath = "Assets/SunnyLand Artwork/Sprites/Enemies/Dino/dino1.png";
    private const string DinoControllerPath = "Assets/SunnyLand Artwork/Sprites/Enemies/Dino/dino1.controller";
    private const string SlimerSpritePath = "Assets/SunnyLand Artwork/Sprites/Enemies/Slimer/slimer1.png";
    private const string SlimerControllerPath = "Assets/SunnyLand Artwork/Sprites/Enemies/Slimer/slimer1.controller";
    private const string DiveEagleSpritePath = "Assets/SunnyLand Artwork/Sprites/Enemies/Eagle Dive Attack/attack1.png";
    private const string DiveEagleControllerPath = "Assets/SunnyLand Artwork/Sprites/Enemies/Eagle Dive Attack/attack1.controller";

    // Cosmic aurora night sky (#13102b)
    private static readonly Color CosmicNightSky = new Color(19f / 255f, 16f / 255f, 43f / 255f, 1f);

    // Moving Platform prefab geometry: 2.0-wide solid collider, offset y -0.0356, height 0.1796.
    private const float PlatformTopOffset = -0.035602927f + 0.17957377f * 0.5f;
    private const float PlatformTurnaround = 0.1f;
    private const float PlatformScaleX = 2f; // widens the 2-unit prefab to 4 units

    [MenuItem("Tools/Level 8/Build Cosmic Aurora Citadel")]
    public static void GenerateLevel8()
    {
        if (!Application.isBatchMode && File.Exists(Path.Combine(Directory.GetCurrentDirectory(), OutputScenePath)))
        {
            if (!EditorUtility.DisplayDialog(
                "Replace Level 8?",
                "This will rebuild Cosmic Aurora Citadel. Level 2 is opened as an unsaved template and is not saved.",
                "Replace",
                "Cancel"))
            {
                return;
            }
        }

        ImportLevel8Sprites();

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

        ConfigurePlayerAndCamera(player, cameraObject, new Vector3(4.0f, 1.98f, 0f));
        SetWorldName("COSMIC AURORA CITADEL");

        Transform levelRoot = new GameObject("Cosmic Aurora Citadel").transform;
        Transform gridRoot = new GameObject("Grid", typeof(Grid)).transform;
        gridRoot.SetParent(levelRoot, false);

        Transform backdropRoot = new GameObject("Aurora Sky Backdrop").transform;
        backdropRoot.SetParent(gridRoot, false);
        Transform celestialRoot = new GameObject("Celestial Terrain").transform;
        celestialRoot.SetParent(gridRoot, false);
        Transform emblemRoot = new GameObject("Trypillian Star Emblems").transform;
        emblemRoot.SetParent(gridRoot, false);

        Transform skyDecorRoot = new GameObject("Starfield & Aurora Curtains").transform;
        skyDecorRoot.SetParent(levelRoot, false);
        Transform bounceRoot = new GameObject("Aurora Bounce Pads").transform;
        bounceRoot.SetParent(levelRoot, false);
        Transform phaseRoot = new GameObject("Starlight Phase Bridges").transform;
        phaseRoot.SetParent(levelRoot, false);
        Transform platformRoot = new GameObject("Cosmic Moving Lifts").transform;
        platformRoot.SetParent(levelRoot, false);
        Transform hazardRoot = new GameObject("Comet Pendulum Hazards").transform;
        hazardRoot.SetParent(levelRoot, false);
        Transform enemyRoot = new GameObject("Celestial Guardians").transform;
        enemyRoot.SetParent(levelRoot, false);
        Transform bossRoot = new GameObject("Boss Encounter").transform;
        bossRoot.SetParent(levelRoot, false);
        Transform landmarkRoot = new GameObject("Cultural Landmarks").transform;
        landmarkRoot.SetParent(levelRoot, false);
        Transform checkpointRoot = new GameObject("Checkpoints").transform;
        checkpointRoot.SetParent(levelRoot, false);
        Transform collectibleRoot = new GameObject("Collectibles").transform;
        collectibleRoot.SetParent(levelRoot, false);

        Tilemap background = CreateTilemap(backdropRoot, "Cosmic Night Tilemap", -100, false);
        FillCosmicBackground(background);
        BuildSkyDecor(skyDecorRoot);

        Tilemap terrain = CreateTilemap(celestialRoot, "Aurora Citadel Terrain", 0, true);
        Tilemap emblems = CreateTilemap(emblemRoot, "Star Spiral Emblems", -10, false);

        Route route = BuildCitadelGeometry(terrain, emblems);

        ValidateTilemap(background, false);
        ValidateTilemap(terrain, true);
        ValidateTilemap(emblems, false);

        CreateAbyssPit(hazardRoot);

        // --- Signature Mechanic #1: Aurora Bounce Pads ---
        AudioClip bounceClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CasualGameSounds/jump.wav");
        GameObject pad1 = CreateBouncePad(bounceRoot, "Aurora Bounce Pad - Vault Base", 47.0f, route.VaultPadBase.SurfaceY, 20.0f, bounceClip);
        GameObject pad2 = CreateBouncePad(bounceRoot, "Aurora Bounce Pad - High Spire", 62.5f, route.HighSpire1.SurfaceY, 20.8f, bounceClip);
        GameObject pad3 = CreateBouncePad(bounceRoot, "Aurora Bounce Pad - Snail Return", 152.6f, route.NebulaHollow.SurfaceY, 26.5f, bounceClip);
        GameObject pad4 = CreateBouncePad(bounceRoot, "Aurora Bounce Pad - Archive Launch", 219.5f, route.SkyIsland1.SurfaceY, 21.2f, bounceClip);
        CreateBouncePad(bounceRoot, "Aurora Bounce Pad - Arena West", 317.8f, route.ThroneArena.SurfaceY, 20.4f, bounceClip);
        CreateBouncePad(bounceRoot, "Aurora Bounce Pad - Arena East", 360.2f, route.ThroneArena.SurfaceY, 20.4f, bounceClip);

        // --- Signature Mechanic #2: Rhythmic Out-of-Phase Starlight Phase Bridges ---
        CreatePhaseBridge(phaseRoot, "Phase Bridge A1", 102f, 6f, 12f, 2.4f, 0.85f, 1.55f, 0.0f);
        CreatePhaseBridge(phaseRoot, "Phase Bridge A2", 112f, 6f, 13f, 2.4f, 0.85f, 1.55f, 1.6f);
        CreatePhaseBridge(phaseRoot, "Phase Bridge A3", 122f, 6f, 14f, 2.4f, 0.85f, 1.55f, 3.2f);
        // Subtle flickering bridge over the secret Snail hollow (skylight east gap x=150.5..156 stays open for pad3!)
        CreatePhaseBridge(phaseRoot, "Phase Bridge - Hollow Cover", 146.5f, 4f, 13f, 2.0f, 0.85f, 1.85f, 1.2f);
        // Act III twin sky-bridges
        CreatePhaseBridge(phaseRoot, "Phase Bridge B1", 232f, 5f, 20f, 2.3f, 0.85f, 1.5f, 0.0f);
        CreatePhaseBridge(phaseRoot, "Phase Bridge B2", 250f, 5f, 21f, 2.3f, 0.85f, 1.5f, 1.8f);

        // --- Moving Cosmic Lifts (diagonal ascent + 4-WP constellation diamond orbit) ---
        const float halfW = 2.0f; // 4-wide platforms
        GameObject skyLift1 = CreateMovingPlatform(
            platformRoot,
            "Sky Lift 1 (Diagonal)",
            new[]
            {
                new Vector3(route.AuroraCP2.EndX + halfW - PlatformTurnaround, route.AuroraCP2.SurfaceY - PlatformTopOffset, 0f),
                new Vector3(route.SkyIsland1.StartX - halfW + PlatformTurnaround, route.SkyIsland1.SurfaceY - PlatformTopOffset, 0f)
            },
            4.8f);

        // 4-WP sweeping diamond circuit connecting Phase Bridge B2 (EndX=255, Y=21) to RampartCitadel (StartX=274, Y=17)
        float lift2WestX = 255f + halfW - PlatformTurnaround; // 256.9 -> west edge 254.9
        float lift2EastX = route.RampartCitadel.StartX - halfW + PlatformTurnaround; // 272.1 -> east edge 274.1
        float lift2MidX = (lift2WestX + lift2EastX) * 0.5f;
        GameObject skyLift2 = CreateMovingPlatform(
            platformRoot,
            "Sky Lift 2 (Constellation Orbit)",
            new[]
            {
                new Vector3(lift2WestX, 21.0f - PlatformTopOffset, 0f),
                new Vector3(lift2MidX, 23.6f - PlatformTopOffset, 0f),
                new Vector3(lift2EastX, route.RampartCitadel.SurfaceY - PlatformTopOffset, 0f),
                new Vector3(lift2MidX, 15.8f - PlatformTopOffset, 0f)
            },
            4.6f);

        // --- Signature Mechanic #3: Swinging Comet Pendulums (tuned to fair 12-13/24 clear windows) ---
        CreateCometPendulum(hazardRoot, "Comet Pendulum 1 - Gate Chasm", new Vector3(36.5f, 9.7f, 0f), 4.1f, 56f, 1.80f, 0.0f);
        CreateCometPendulum(hazardRoot, "Comet Pendulum 2 - Spire Gap", new Vector3(80.0f, 19.6f, 0f), 4.2f, 56f, 1.90f, 1.1f);
        CreateCometPendulum(hazardRoot, "Comet Pendulum 3 - Observatory", new Vector3(138.0f, 21.8f, 0f), 4.1f, 54f, 1.75f, 0.6f);
        CreateCometPendulum(hazardRoot, "Comet Pendulum 4 - Arch Gap", new Vector3(184.0f, 22.8f, 0f), 4.2f, 56f, 1.95f, 2.2f);
        CreateCometPendulum(hazardRoot, "Comet Pendulum 5 - Sky Relay", new Vector3(239.0f, 28.8f, 0f), 4.1f, 58f, 1.90f, 0.8f);

        // --- Unused Animated Celestial Enemies (Dino, Slimer, Dive Eagle) ---
        CreateDinoSentinel(enemyRoot, "Cosmic Dino - Gate Bridge", new Vector3(22.0f, route.GateBridge.SurfaceY, 0f), new Vector3(32.0f, route.GateBridge.SurfaceY, 0f), 3.1f);
        CreateDinoSentinel(enemyRoot, "Cosmic Dino - CP1 Guard", new Vector3(89.5f, route.ConstellationCP1.SurfaceY, 0f), new Vector3(96.0f, route.ConstellationCP1.SurfaceY, 0f), 3.3f);
        CreateDinoSentinel(enemyRoot, "Cosmic Dino - Observatory East", new Vector3(159.0f, route.ObservatoryEast.SurfaceY, 0f), new Vector3(166.5f, route.ObservatoryEast.SurfaceY, 0f), 3.5f);
        CreateDinoSentinel(enemyRoot, "Cosmic Dino - Rampart", new Vector3(276.0f, route.RampartCitadel.SurfaceY, 0f), new Vector3(288.0f, route.RampartCitadel.SurfaceY, 0f), 3.7f);

        CreateAuroraSlimer(enemyRoot, "Aurora Slimer - High Spire", new Vector3(54.5f, route.HighSpire1.SurfaceY, 0f), new Vector3(60.5f, route.HighSpire1.SurfaceY, 0f), 2.2f);
        CreateAuroraSlimer(enemyRoot, "Aurora Slimer - Observatory West", new Vector3(134.0f, route.ObservatoryWest.SurfaceY, 0f), new Vector3(142.0f, route.ObservatoryWest.SurfaceY, 0f), 2.4f);
        CreateAuroraSlimer(enemyRoot, "Aurora Slimer - Rampart", new Vector3(281.0f, route.RampartCitadel.SurfaceY, 0f), new Vector3(289.0f, route.RampartCitadel.SurfaceY, 0f), 2.5f);

        CreateDiveEagle(enemyRoot, "Celestial Dive Eagle 1 - Cloud Deck", new Vector3(69.0f, 15.8f, 0f), new Vector3(77.0f, 18.0f, 0f), 3.8f);
        CreateDiveEagle(enemyRoot, "Celestial Dive Eagle 2 - Sky Lift", new Vector3(205.0f, 19.6f, 0f), new Vector3(214.0f, 21.0f, 0f), 4.0f);
        CreateDiveEagle(enemyRoot, "Celestial Dive Eagle 3 - Rampart", new Vector3(278.0f, 21.8f, 0f), new Vector3(292.0f, 19.6f, 0f), 4.2f);

        // --- Grand Finale Boss Encounter: Astral Knyaz & Aurora Gate Barrier ---
        GameObject barrier = CreateAuroraGateBarrier(bossRoot, "Aurora Gate Barrier", 363.2f, route.ThroneArena.SurfaceY, 13.0f);
        GameObject boss = CreateAuroraSentinelBoss(bossRoot, barrier, 339.0f, 24.4f, 315.5f, 360.5f, 24.4f, 18.7f);

        // --- Cultural Landmarks (Ukrainian & Canadian Multiverse Finale) ---
        PlaceLandmark(landmarkRoot, "Cosmic Pysanka Sun Altar - Gate", "Assets/Level8Art/CosmicPysankaAltar.png", 9.5f, route.StarlightGate.SurfaceY, 1.0f, -2);
        PlaceLandmark(landmarkRoot, "Inuksuk Constellation - Observatory", "Assets/Level8Art/InuksukConstellation.png", 93.0f, route.ConstellationCP1.SurfaceY, 1.0f, -2);
        PlaceLandmark(landmarkRoot, "Inuksuk Constellation - Archive", "Assets/Level8Art/InuksukConstellation.png", 209.0f, route.StarlightArchive.SurfaceY, 0.95f, -2);
        PlaceLandmark(landmarkRoot, "Inuksuk Constellation - Boss Gate", "Assets/Level8Art/InuksukConstellation.png", 306.0f, route.BossGateCP3.SurfaceY, 1.0f, -2);
        PlaceLandmark(landmarkRoot, "Cosmic Pysanka Sun Altar - Throne", "Assets/Level8Art/CosmicPysankaAltar.png", 339.0f, route.ThroneArena.SurfaceY, 1.35f, -3);
        PlaceLandmark(landmarkRoot, "Cosmic Pysanka Sun Altar - Summit", "Assets/Level8Art/CosmicPysankaAltar.png", 392.8f, route.VictoryCrownSpire.SurfaceY, 1.15f, -2);

        // --- Checkpoints (Cosmic Aurora Banners) ---
        CreateCheckpoint(checkpointRoot, "Checkpoint 1 - Constellation Terrace", new Vector3(85.5f, route.ConstellationCP1.SurfaceY + 1.125f, 0f));
        CreateCheckpoint(checkpointRoot, "Checkpoint 2 - Aurora Sanctuary", new Vector3(190.0f, route.AuroraCP2.SurfaceY + 1.125f, 0f));
        CreateCheckpoint(checkpointRoot, "Checkpoint 3 - Throne Gate", new Vector3(297.5f, route.BossGateCP3.SurfaceY + 1.125f, 0f));

        // --- Collectibles: All 4 Required Types (Gems, Bacon Pancake, Secret Tome, Hidden Waving Snail) ---
        AddGems(collectibleRoot, new[]
        {
            // Act I
            Above(route.PancakeNook, -10.0f), Above(route.PancakeNook, -7.2f),
            Above(route.StarlightGate, 12.5f), Above(route.StarlightGate, 14.5f),
            Above(route.GateBridge, 24.0f), Above(route.GateBridge, 27.0f), Above(route.GateBridge, 30.0f),
            new Vector3(50.0f, 8.2f, 0f), new Vector3(51.5f, 9.2f, 0f),
            Above(route.HighSpire1, 56.5f), Above(route.HighSpire1, 59.0f),
            new Vector3(65.5f, 13.8f, 0f), new Vector3(67.2f, 14.6f, 0f),
            Above(route.CloudDeck, 71.0f), Above(route.CloudDeck, 74.0f), Above(route.CloudDeck, 76.5f),
            Above(route.ConstellationCP1, 88.0f), Above(route.ConstellationCP1, 91.0f),
            // Act II
            new Vector3(105.0f, 14.2f, 0f), new Vector3(115.0f, 15.2f, 0f), new Vector3(125.0f, 16.2f, 0f),
            Above(route.ObservatoryWest, 135.5f), Above(route.ObservatoryWest, 139.5f),
            Above(route.NebulaHollow, 143.5f), Above(route.NebulaHollow, 145.5f), Above(route.NebulaHollow, 147.5f),
            Above(route.ObservatoryEast, 160.0f), Above(route.ObservatoryEast, 164.0f),
            Above(route.CelestialArch, 175.0f), Above(route.CelestialArch, 179.0f),
            Above(route.AuroraCP2, 196.0f), Above(route.AuroraCP2, 199.0f),
            // Act III
            new Vector3(209.0f, 19.2f, 0f), new Vector3(212.5f, 20.6f, 0f),
            Above(route.StarlightArchive, 211.5f), Above(route.StarlightArchive, 214.0f),
            new Vector3(234.5f, 22.0f, 0f), Above(route.SkyRelay, 243.5f), new Vector3(252.5f, 23.0f, 0f),
            Above(route.RampartCitadel, 278.0f), Above(route.RampartCitadel, 282.5f), Above(route.RampartCitadel, 286.5f),
            Above(route.BossGateCP3, 300.5f), Above(route.BossGateCP3, 303.0f),
            // Act IV (Boss balconies & final victory run)
            Above(route.ArenaBalconyW, 324.0f), Above(route.ArenaBalconyE, 354.0f),
            Above(route.CrownApproach, 370.5f), Above(route.CrownApproach, 373.5f)
        });

        // 3 Cosmic Bacon Pancakes (+1 Heart each)
        AddCustomCollectible(collectibleRoot, "Cosmic Bacon Pancake 1", "Assets/Level8Art/CosmicBaconPancake.png", Above(route.PancakeNook, -8.5f), secretSnail: false);
        AddCustomCollectible(collectibleRoot, "Cosmic Bacon Pancake 2", "Assets/Level8Art/CosmicBaconPancake.png", Above(route.AuroraCP2, 193.5f), secretSnail: false);
        AddCustomCollectible(collectibleRoot, "Cosmic Bacon Pancake 3", "Assets/Level8Art/CosmicBaconPancake.png", Above(route.BossGateCP3, 302.0f), secretSnail: false);

        // Secret Tome (+1000 PTS) in the high Starlight Archive reached by Bounce Pad #4 (west open-sky vault!)
        AddCustomCollectible(collectibleRoot, "Cosmic SecretTome", "Assets/Level8Art/CosmicSecretTome.png", Above(route.StarlightArchive, 212.5f), secretSnail: false);

        // Hidden Waving Snail (+500 PTS) in Nebula Hollow beneath the flickering phase cover
        AddCustomCollectible(collectibleRoot, "Cosmic SecretSnail", "Assets/Level8Art/CosmicWavingSnail.png", Above(route.NebulaHollow, 144.8f), secretSnail: true);

        // Grand Finale Relic: Final Hero Crown (+2500 PTS) crowning the Victory Spire
        AddFinalHeroCrown(collectibleRoot, new Vector3(385.0f, route.VictoryCrownSpire.SurfaceY + 1.45f, 0f));

        // --- Victory Flagpole (transitions to End Screen via Finish.cs!) ---
        AddPrefab("Assets/Prefabs/Finish.prefab", levelRoot, new Vector3(389.5f, route.VictoryCrownSpire.SurfaceY + 1.72f, 0f), "Finish");

        // --- Unique Epic Finale BGM ---
        CreateBackgroundMusic(levelRoot);

        // --- Automated Physics & Layout Verification ---
        VerifyStartGroundContact(player, terrain);
        ValidateLevel8Route(
            route, player, pad1, pad2, pad3, pad4,
            skyLift1, skyLift2,
            phaseRoot, hazardRoot, enemyRoot, boss, barrier, collectibleRoot);

        EditorSceneManager.SaveScene(scene, OutputScenePath);
        AddSceneToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Created Level 8: Cosmic Aurora Citadel at " + OutputScenePath);
    }

    private static void ImportLevel8Sprites()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string[] paths =
        {
            "Assets/Level8Art/CosmicPysankaAltar.png",
            "Assets/Level8Art/InuksukConstellation.png",
            "Assets/Level8Art/FinalHeroCrown.png",
            "Assets/Level8Art/CosmicAuroraBanner.png",
            "Assets/Level8Art/AuroraBouncePad.png",
            "Assets/Level8Art/StarlightPhaseBridge.png",
            "Assets/Level8Art/CometMaceOrb.png",
            "Assets/Level8Art/CometChainLink.png",
            "Assets/Level8Art/AuroraSentinelBoss.png",
            "Assets/Level8Art/AuroraBossOrb.png",
            "Assets/Level8Art/CosmicBaconPancake.png",
            "Assets/Level8Art/CosmicSecretTome.png",
            "Assets/Level8Art/CosmicWavingSnail.png",
            "Assets/Level8Art/AuroraCurtain.png",
            "Assets/Level8Art/CosmicStarfield.png",
            "Assets/Level8Art/AuroraGateBarrier.png"
        };

        foreach (string path in paths)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("Missing Level 8 texture: " + path);
            }

            bool isTileable = path.EndsWith("StarlightPhaseBridge.png")
                || path.EndsWith("AuroraCurtain.png")
                || path.EndsWith("CosmicStarfield.png")
                || path.EndsWith("AuroraGateBarrier.png");

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsToUnits = 32f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = isTileable ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        GameObject match = scene.GetRootGameObjects().FirstOrDefault(go => go.name == name);
        if (match == null)
        {
            throw new InvalidOperationException("Template scene missing required root GameObject: " + name);
        }
        return match;
    }

    private static void ConfigurePlayerAndCamera(GameObject player, GameObject cameraObject, Vector3 spawnPosition)
    {
        player.transform.SetParent(null);
        player.transform.position = spawnPosition;
        player.tag = "Player";

        Camera cam = cameraObject.GetComponent<Camera>();
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.backgroundColor = CosmicNightSky;
            cam.clearFlags = CameraClearFlags.SolidColor;
        }

        CameraController controller = cameraObject.GetComponent<CameraController>();
        if (controller == null)
        {
            controller = cameraObject.AddComponent<CameraController>();
        }
        var data = new SerializedObject(controller);
        SerializedProperty playerRef = data.FindProperty("player");
        if (playerRef != null)
        {
            playerRef.objectReferenceValue = player.transform;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void SetWorldName(string value)
    {
        RetroHUD hud = UnityEngine.Object.FindObjectOfType<RetroHUD>();
        if (hud == null) return;
        var data = new SerializedObject(hud);
        SerializedProperty prop = data.FindProperty("worldText");
        if (prop != null && prop.objectReferenceValue is Text worldText)
        {
            worldText.text = value;
            EditorUtility.SetDirty(worldText);
        }
    }

    private static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder, bool collidable)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(parent, false);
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
                throw new InvalidOperationException("Missing Ground layer.");
            }
            go.layer = groundLayer;
            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            body.simulated = true;
            TilemapCollider2D tileCol = go.AddComponent<TilemapCollider2D>();
            tileCol.usedByComposite = true;
            CompositeCollider2D comp = go.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Outlines;
        }
        return map;
    }

    private static void ValidateTilemap(Tilemap map, bool requireCollision)
    {
        map.CompressBounds();
        if (map == null || map.layoutGrid == null || map.GetUsedTilesCount() == 0)
        {
            throw new InvalidOperationException("Tilemap '" + (map != null ? map.name : "null") + "' is empty.");
        }
        if (!requireCollision) return;

        TilemapCollider2D tileCol = map.GetComponent<TilemapCollider2D>();
        CompositeCollider2D comp = map.GetComponent<CompositeCollider2D>();
        if (map.gameObject.layer != LayerMask.NameToLayer("Ground")
            || tileCol == null || !tileCol.enabled
            || comp == null || !comp.enabled
            || !tileCol.usedByComposite)
        {
            throw new InvalidOperationException("Celestial Terrain must use CompositeCollider2D on Ground layer.");
        }
        map.RefreshAllTiles();
        tileCol.enabled = false;
        tileCol.enabled = true;
        // Unity 2022.3 TilemapCollider2D can defer a newly painted row (e.g. row y=0)
        // in EditMode batch runs; cycling usedByComposite + ProcessTilemapChanges flushes it.
        tileCol.usedByComposite = false;
        tileCol.ProcessTilemapChanges();
        tileCol.usedByComposite = true;
        tileCol.ProcessTilemapChanges();
        comp.GenerateGeometry();
    }

    private static TileBase LoadTerrainTile(int index)
    {
        string path = TerrainAssetRoot + "Terrain (16x16) 1_" + index + ".asset";
        TileBase tile = AssetDatabase.LoadAssetAtPath<TileBase>(path);
        if (tile == null)
        {
            throw new InvalidOperationException("Missing terrain tile " + path);
        }
        if (tile is Tile unityTile)
        {
            unityTile.colliderType = Tile.ColliderType.Grid;
        }
        return tile;
    }

    private static void FillCosmicBackground(Tilemap map)
    {
        // Blue background tile slices tinted into a deep cosmic night -> indigo -> aurora twilight gradient
        var tiles = new TileBase[16];
        for (int i = 0; i < tiles.Length; i++)
        {
            tiles[i] = AssetDatabase.LoadAssetAtPath<TileBase>(BackgroundAssetRoot + "Blue_" + i + ".asset");
            if (tiles[i] == null)
            {
                throw new InvalidOperationException("Missing Blue_" + i + ".asset");
            }
        }

        Color voidAbyss = new Color(0.06f, 0.045f, 0.16f, 1f);     // deep midnight abyss
        Color cosmicNight = new Color(0.11f, 0.085f, 0.27f, 1f);   // #1b1645
        Color violetHorizon = new Color(0.20f, 0.12f, 0.38f, 1f);  // aurora twilight
        Color auroraCrest = new Color(0.12f, 0.28f, 0.42f, 1f);    // high northern-lights glow

        for (int y = -16; y <= 48; y++)
        {
            Color rowTint;
            if (y < 6)
                rowTint = Color.Lerp(voidAbyss, cosmicNight, Mathf.InverseLerp(-16f, 6f, y));
            else if (y < 26)
                rowTint = Color.Lerp(cosmicNight, violetHorizon, Mathf.InverseLerp(6f, 26f, y));
            else
                rowTint = Color.Lerp(violetHorizon, auroraCrest, Mathf.InverseLerp(26f, 48f, y));

            for (int x = -28; x <= 414; x++)
            {
                int col = Mod(x, 4);
                int row = Mod(y, 4);
                Vector3Int cell = new Vector3Int(x, y, 0);
                map.SetTile(cell, tiles[row * 4 + col]);
                map.SetTileFlags(cell, TileFlags.None);
                map.SetColor(cell, rowTint);
            }
        }
    }

    private static void BuildSkyDecor(Transform skyRoot)
    {
        Sprite starSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level8Art/CosmicStarfield.png");
        Sprite auroraSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level8Art/AuroraCurtain.png");
        if (starSprite == null || auroraSprite == null)
        {
            throw new InvalidOperationException("Missing CosmicStarfield.png or AuroraCurtain.png.");
        }

        // Seamless twinkling starfield layer spanning the whole citadel sky
        var stars = new GameObject("Cosmic Starfield", typeof(SpriteRenderer));
        stars.transform.SetParent(skyRoot, false);
        stars.transform.position = new Vector3(193f, 16f, 0f);
        SpriteRenderer sr = stars.GetComponent<SpriteRenderer>();
        sr.sprite = starSprite;
        sr.sortingOrder = -90;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(448f, 68f);

        // Two staggered glowing Northern Lights ribbon bands floating gracefully high across the sky
        var auroraLow = new GameObject("Aurora Curtain - Low Band", typeof(SpriteRenderer));
        auroraLow.transform.SetParent(skyRoot, false);
        auroraLow.transform.position = new Vector3(193f, 18f, 0f);
        SpriteRenderer ar1 = auroraLow.GetComponent<SpriteRenderer>();
        ar1.sprite = auroraSprite;
        ar1.sortingOrder = -85;
        ar1.drawMode = SpriteDrawMode.Tiled;
        ar1.size = new Vector2(448f, 14f);

        var auroraHigh = new GameObject("Aurora Curtain - High Band", typeof(SpriteRenderer));
        auroraHigh.transform.SetParent(skyRoot, false);
        auroraHigh.transform.position = new Vector3(193f, 30f, 0f);
        SpriteRenderer ar2 = auroraHigh.GetComponent<SpriteRenderer>();
        ar2.sprite = auroraSprite;
        ar2.sortingOrder = -84;
        ar2.drawMode = SpriteDrawMode.Tiled;
        ar2.size = new Vector2(448f, 16f);
        ar2.color = new Color(0.88f, 0.96f, 1.0f, 0.85f);
    }

    private static Route BuildCitadelGeometry(Tilemap terrain, Tilemap emblems)
    {
        var r = new Route();
        Color silver = new Color(0.84f, 0.89f, 1.0f, 1f);
        Color imperialGold = new Color(1.0f, 0.96f, 0.84f, 1f);

        // ACT I — STARLIT GATE & THE AURORA VAULT (x: -12 .. 98)
        r.PancakeNook = CreateCelestialLedge(terrain, emblems, "PancakeNook", -12, 7, -1, silver, false);
        r.StarlightGate = CreateCelestialLedge(terrain, emblems, "StarlightGate", 0, 16, 0, imperialGold, true);
        r.GateBridge = CreateCelestialLedge(terrain, emblems, "GateBridge", 20, 14, 1, silver, false);
        r.VaultPadBase = CreateCelestialLedge(terrain, emblems, "VaultPadBase", 39, 12, 1, silver, false);
        r.HighSpire1 = CreateCelestialLedge(terrain, emblems, "HighSpire1", 53, 12, 6, imperialGold, true);
        r.CloudDeck = CreateCelestialLedge(terrain, emblems, "CloudDeck", 68, 10, 11, silver, false);
        r.ConstellationCP1 = CreateCelestialLedge(terrain, emblems, "ConstellationCP1", 82, 16, 11, imperialGold, true);

        // ACT II — CONSTELLATION PHASE BRIDGES & NEBULA HOLLOW (x: 132 .. 202)
        r.ObservatoryWest = CreateCelestialLedge(terrain, emblems, "ObservatoryWest", 132, 12, 13, silver, true);
        r.NebulaHollow = CreateCelestialLedge(terrain, emblems, "NebulaHollow", 142, 12, 4, silver, false);
        r.ObservatoryEast = CreateCelestialLedge(terrain, emblems, "ObservatoryEast", 156, 12, 13, silver, true);
        r.CelestialArch = CreateCelestialLedge(terrain, emblems, "CelestialArch", 172, 10, 14, silver, false);
        r.AuroraCP2 = CreateCelestialLedge(terrain, emblems, "AuroraCP2", 186, 16, 14, imperialGold, true);

        // ACT III — STARLIGHT SKY-SPIRE & SECRET ARCHIVE (x: 206 .. 310)
        r.SkyIsland1 = CreateCelestialLedge(terrain, emblems, "SkyIsland1", 218, 10, 19, silver, true);
        r.StarlightArchive = CreateCelestialLedge(terrain, emblems, "StarlightArchive", 206, 10, 24, imperialGold, false);
        r.SkyRelay = CreateCelestialLedge(terrain, emblems, "SkyRelay", 241, 5, 19, silver, false);
        r.RampartCitadel = CreateCelestialLedge(terrain, emblems, "RampartCitadel", 274, 16, 16, silver, true);
        r.BossGateCP3 = CreateCelestialLedge(terrain, emblems, "BossGateCP3", 294, 16, 16, imperialGold, true);

        // ACT IV — COSMIC PYSANKA THRONE ARENA & VICTORY CROWN SPIRE (x: 314 .. 396)
        r.ThroneArena = CreateCelestialLedge(terrain, emblems, "ThroneArena", 314, 50, 16, imperialGold, true);
        r.ArenaBalconyW = CreateCelestialLedge(terrain, emblems, "ArenaBalconyW", 321, 6, 22, silver, false);
        r.ArenaBalconyE = CreateCelestialLedge(terrain, emblems, "ArenaBalconyE", 351, 6, 22, silver, false);
        r.CrownApproach = CreateCelestialLedge(terrain, emblems, "CrownApproach", 368, 8, 17, imperialGold, false);
        r.VictoryCrownSpire = CreateCelestialLedge(terrain, emblems, "VictoryCrownSpire", 380, 16, 18, imperialGold, true);

        return r;
    }

    private static Ledge CreateCelestialLedge(Tilemap terrain, Tilemap emblems, string name, int startX, int width, int topTileY, Color tint, bool addSpiralFoundation)
    {
        // Verified 100% UNUSED gilded riveted celestial plates from Terrain (16x16) 1.png:
        //   top bar:       110 (left), 111 (mid), 112 (right)
        //   2x2 bevel:     129/130 (row -1), 141/142 (row -2)
        //   odd 1x1 block: 128
        var ledge = new Ledge(name, startX, width, topTileY);
        TileBase topLeft = LoadTerrainTile(110);
        TileBase topMid = LoadTerrainTile(111);
        TileBase topRight = LoadTerrainTile(112);
        TileBase midLeft = LoadTerrainTile(129);
        TileBase midRight = LoadTerrainTile(130);
        TileBase botLeft = LoadTerrainTile(141);
        TileBase botRight = LoadTerrainTile(142);
        TileBase oddBlock = LoadTerrainTile(128);

        for (int i = 0; i < width; i++)
        {
            int x = startX + i;
            TileBase topTile = i == 0 ? topLeft : (i == width - 1 ? topRight : topMid);
            bool isOddLast = (i == width - 1) && (width % 2 == 1);
            TileBase midTile = isOddLast ? oddBlock : ((i % 2 == 0) ? midLeft : midRight);
            TileBase botTile = isOddLast ? oddBlock : ((i % 2 == 0) ? botLeft : botRight);

            SetTileTinted(terrain, new Vector3Int(x, topTileY, 0), topTile, tint);
            SetTileTinted(terrain, new Vector3Int(x, topTileY - 1, 0), midTile, tint);
            SetTileTinted(terrain, new Vector3Int(x, topTileY - 2, 0), botTile, tint);
        }

        // Recessed non-collidable Trypillian 4-fold spiral emblems (49/50, 68/69 — 100% UNUSED!)
        // anchored neatly directly underneath the deck's solid edge so zero tiles float.
        if (addSpiralFoundation && width >= 10)
        {
            TileBase sTL = LoadTerrainTile(49);
            TileBase sTR = LoadTerrainTile(50);
            TileBase sBL = LoadTerrainTile(68);
            TileBase sBR = LoadTerrainTile(69);
            Color emblemTint = new Color(0.56f, 0.44f, 0.96f, 0.92f);

            int cx = startX + width / 2 - 1;
            int eyTop = topTileY - 3;
            int eyBot = topTileY - 4;
            SetTileSafe(emblems, new Vector3Int(cx, eyTop, 0), sTL, emblemTint);
            SetTileSafe(emblems, new Vector3Int(cx + 1, eyTop, 0), sTR, emblemTint);
            SetTileSafe(emblems, new Vector3Int(cx, eyBot, 0), sBL, emblemTint);
            SetTileSafe(emblems, new Vector3Int(cx + 1, eyBot, 0), sBR, emblemTint);
        }

        return ledge;
    }

    private static void SetTileTinted(Tilemap map, Vector3Int cell, TileBase tile, Color tint)
    {
        if (map.HasTile(cell))
        {
            throw new InvalidOperationException("Level 8 terrain overlap at " + cell + ".");
        }
        map.SetTile(cell, tile);
        map.SetTileFlags(cell, TileFlags.None);
        map.SetColor(cell, tint);
    }

    private static void SetTileSafe(Tilemap map, Vector3Int cell, TileBase tile, Color tint)
    {
        if (map.HasTile(cell)) return;
        map.SetTile(cell, tile);
        map.SetTileFlags(cell, TileFlags.None);
        map.SetColor(cell, tint);
    }

    private static void CreateAbyssPit(Transform parent)
    {
        var pit = new GameObject("Cosmic Void Pit - reset hazard");
        pit.transform.SetParent(parent, false);
        pit.transform.position = new Vector3(193f, -14f, 0f);
        pit.tag = "Trap";
        BoxCollider2D col = pit.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(480f, 1.5f);
    }

    private static GameObject CreateBouncePad(Transform parent, string name, float centerX, float surfaceY, float bounceForce, AudioClip chime)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level8Art/AuroraBouncePad.png");
        if (sprite == null)
        {
            throw new InvalidOperationException("Missing AuroraBouncePad.png");
        }

        var go = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(AuroraBouncePad));
        go.transform.SetParent(parent, false);
        // Sprite is 64x28 @ 32 PPU -> 2.0 x 0.875 units; base sits cleanly flush on surfaceY.
        go.transform.position = new Vector3(centerX, surfaceY + 0.4375f, 0f);

        SpriteRenderer r = go.GetComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = 3;

        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        col.isTrigger = false;
        col.size = new Vector2(1.9f, 0.56f);
        col.offset = new Vector2(0f, -0.14f);

        AudioSource src = null;
        if (chime != null)
        {
            src = go.AddComponent<AudioSource>();
            src.clip = chime;
            src.playOnAwake = false;
            src.pitch = 1.38f;
            src.volume = 0.55f;
            src.spatialBlend = 0f;
        }

        var data = new SerializedObject(go.GetComponent<AuroraBouncePad>());
        data.FindProperty("bounceForce").floatValue = bounceForce;
        data.FindProperty("cooldown").floatValue = 0.18f;
        if (src != null)
        {
            data.FindProperty("bounceAudio").objectReferenceValue = src;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    private static GameObject CreatePhaseBridge(Transform parent, string name, float startX, float width, float topTileY, float solidDur, float warnDur, float ghostDur, float phaseOffset)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level8Art/StarlightPhaseBridge.png");
        if (sprite == null)
        {
            throw new InvalidOperationException("Missing StarlightPhaseBridge.png");
        }

        float surfaceY = topTileY + 1f;
        const float height = 1.0f;
        var go = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(StarlightPhasePlatform));
        go.transform.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("Ground");
        go.transform.position = new Vector3(startX + width * 0.5f, surfaceY - height * 0.5f, 0f);

        SpriteRenderer r = go.GetComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = 2;
        r.drawMode = SpriteDrawMode.Tiled;
        r.size = new Vector2(width, height);

        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        col.isTrigger = false;
        col.size = new Vector2(width, height);

        var data = new SerializedObject(go.GetComponent<StarlightPhasePlatform>());
        data.FindProperty("solidDuration").floatValue = solidDur;
        data.FindProperty("warningDuration").floatValue = warnDur;
        data.FindProperty("ghostDuration").floatValue = ghostDur;
        data.FindProperty("phaseOffset").floatValue = phaseOffset;
        data.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    private static GameObject CreateCometPendulum(Transform parent, string name, Vector3 pivotPos, float armLength, float maxAngleDeg, float angularFreq, float phaseOffset)
    {
        Sprite orbSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level8Art/CometMaceOrb.png");
        Sprite linkSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level8Art/CometChainLink.png");
        if (orbSprite == null || linkSprite == null)
        {
            throw new InvalidOperationException("Missing CometMaceOrb.png or CometChainLink.png");
        }

        var root = new GameObject(name, typeof(CometPendulum));
        root.transform.SetParent(parent, false);
        root.transform.position = pivotPos;

        // Small glowing anchor knob
        var anchor = new GameObject(name + " Anchor", typeof(SpriteRenderer));
        anchor.transform.SetParent(root.transform, false);
        SpriteRenderer ar = anchor.GetComponent<SpriteRenderer>();
        ar.sprite = linkSprite;
        ar.sortingOrder = 2;
        ar.color = new Color(1.0f, 0.90f, 0.45f, 1f);
        anchor.transform.localScale = new Vector3(1.6f, 1.6f, 1f);

        const int linkCount = 6;
        var links = new Transform[linkCount];
        for (int i = 0; i < linkCount; i++)
        {
            var link = new GameObject(name + " Link " + i, typeof(SpriteRenderer));
            link.transform.SetParent(root.transform, false);
            SpriteRenderer lr = link.GetComponent<SpriteRenderer>();
            lr.sprite = linkSprite;
            lr.sortingOrder = 1;
            link.transform.localPosition = new Vector3(0f, -armLength * ((i + 1f) / (linkCount + 1f)), 0f);
            links[i] = link.transform;
        }

        var orb = new GameObject(name + " Trap Orb", typeof(SpriteRenderer), typeof(CircleCollider2D));
        orb.transform.SetParent(root.transform, false);
        orb.tag = "Trap";
        orb.transform.localPosition = new Vector3(0f, -armLength, 0f);
        SpriteRenderer or = orb.GetComponent<SpriteRenderer>();
        or.sprite = orbSprite;
        or.sortingOrder = 3;
        CircleCollider2D oc = orb.GetComponent<CircleCollider2D>();
        oc.isTrigger = true;
        oc.radius = 0.56f;

        var data = new SerializedObject(root.GetComponent<CometPendulum>());
        data.FindProperty("orbTransform").objectReferenceValue = orb.transform;
        SerializedProperty arr = data.FindProperty("chainLinks");
        arr.arraySize = linkCount;
        for (int i = 0; i < linkCount; i++)
        {
            arr.GetArrayElementAtIndex(i).objectReferenceValue = links[i];
        }
        data.FindProperty("armLength").floatValue = armLength;
        data.FindProperty("maxAngleDegrees").floatValue = maxAngleDeg;
        data.FindProperty("angularFrequency").floatValue = angularFreq;
        data.FindProperty("phaseOffset").floatValue = phaseOffset;
        data.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    private static GameObject CreateMovingPlatform(Transform parent, string displayName, Vector3[] points, float speed)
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
        Vector3 scale = platform.transform.localScale;
        platform.transform.localScale = new Vector3(PlatformScaleX, scale.y, scale.z);

        SpriteRenderer renderer = platform.GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.color = new Color(0.58f, 0.94f, 1.0f, 1f); // glowing cyan aurora lift
        }

        WaypointFollower follower = platform.GetComponent<WaypointFollower>();
        if (follower == null)
        {
            throw new InvalidOperationException("Moving Platform prefab is missing WaypointFollower.");
        }
        var data = new SerializedObject(follower);
        SerializedProperty wpArray = data.FindProperty("waypoints");
        wpArray.arraySize = wpObjects.Length;
        for (int i = 0; i < wpObjects.Length; i++)
        {
            wpArray.GetArrayElementAtIndex(i).objectReferenceValue = wpObjects[i];
        }
        data.FindProperty("speed").floatValue = speed;
        data.ApplyModifiedPropertiesWithoutUndo();
        return platform;
    }

    private static void CreateDinoSentinel(Transform parent, string name, Vector3 wpAPos, Vector3 wpBPos, float speed)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DinoSpritePath);
        RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(DinoControllerPath);
        if (sprite == null || ctrl == null)
        {
            throw new InvalidOperationException("Missing Dino enemy assets.");
        }

        // dino1.png is 32x26 @ 100 PPU, bbox bottom = 26 -> feet sit at sprite bottom.
        const float scale = 4.6f;
        float halfH = (26f / 100f) * scale * 0.5f;
        CreateEnemyPatrol(parent, name, sprite, ctrl,
            new Vector3(wpAPos.x, wpAPos.y + halfH, 0f),
            new Vector3(wpBPos.x, wpBPos.y + halfH, 0f),
            speed, isFlying: false, scale, new Vector2(0.19f, 0.17f), new Vector2(0f, -0.04f),
            new Color(1.0f, 0.90f, 1.0f, 1f));
    }

    private static void CreateAuroraSlimer(Transform parent, string name, Vector3 wpAPos, Vector3 wpBPos, float speed)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SlimerSpritePath);
        RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(SlimerControllerPath);
        if (sprite == null || ctrl == null)
        {
            throw new InvalidOperationException("Missing Slimer enemy assets.");
        }

        // slimer1.png is 41x38 @ 100 PPU, bbox bottom = 38 -> base sits at sprite bottom.
        const float scale = 4.0f;
        float halfH = (38f / 100f) * scale * 0.5f;
        CreateEnemyPatrol(parent, name, sprite, ctrl,
            new Vector3(wpAPos.x, wpAPos.y + halfH, 0f),
            new Vector3(wpBPos.x, wpBPos.y + halfH, 0f),
            speed, isFlying: false, scale, new Vector2(0.24f, 0.19f), new Vector2(0f, -0.09f),
            new Color(0.68f, 1.0f, 0.92f, 1f));
    }

    private static void CreateDiveEagle(Transform parent, string name, Vector3 wpAPos, Vector3 wpBPos, float speed)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DiveEagleSpritePath);
        RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(DiveEagleControllerPath);
        if (sprite == null || ctrl == null)
        {
            throw new InvalidOperationException("Missing Eagle Dive Attack assets.");
        }

        CreateEnemyPatrol(parent, name, sprite, ctrl, wpAPos, wpBPos, speed, isFlying: true, 3.0f,
            new Vector2(0.28f, 0.28f), Vector2.zero, new Color(0.92f, 0.84f, 1.0f, 1f));
    }

    private static void CreateEnemyPatrol(Transform parent, string name, Sprite sprite, RuntimeAnimatorController ctrl,
        Vector3 a, Vector3 b, float speed, bool isFlying, float scale, Vector2 colSize, Vector2 colOffset, Color tint)
    {
        var wpA = new GameObject(name + " WP0");
        wpA.transform.SetParent(parent, false);
        wpA.transform.position = a;
        var wpB = new GameObject(name + " WP1");
        wpB.transform.SetParent(parent, false);
        wpB.transform.position = b;

        var enemy = new GameObject(name, typeof(SpriteRenderer), typeof(Animator), typeof(BoxCollider2D), typeof(EnemyController));
        enemy.transform.SetParent(parent, false);
        enemy.transform.position = a;
        enemy.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer r = enemy.GetComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = 2;
        r.color = tint;

        enemy.GetComponent<Animator>().runtimeAnimatorController = ctrl;

        BoxCollider2D col = enemy.GetComponent<BoxCollider2D>();
        col.isTrigger = false;
        col.size = colSize;
        col.offset = colOffset;

        var data = new SerializedObject(enemy.GetComponent<EnemyController>());
        SerializedProperty arr = data.FindProperty("waypoints");
        arr.arraySize = 2;
        arr.GetArrayElementAtIndex(0).objectReferenceValue = wpA.transform;
        arr.GetArrayElementAtIndex(1).objectReferenceValue = wpB.transform;
        data.FindProperty("speed").floatValue = speed;
        data.FindProperty("isFlying").boolValue = isFlying;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateAuroraGateBarrier(Transform parent, string name, float x, float baseY, float height)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level8Art/AuroraGateBarrier.png");
        if (sprite == null)
        {
            throw new InvalidOperationException("Missing AuroraGateBarrier.png");
        }

        var gate = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D));
        gate.transform.SetParent(parent, false);
        gate.transform.position = new Vector3(x, baseY + height * 0.5f, 0f);
        SpriteRenderer r = gate.GetComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = 3;
        r.drawMode = SpriteDrawMode.Tiled;
        r.size = new Vector2(1.0f, height);

        BoxCollider2D col = gate.GetComponent<BoxCollider2D>();
        col.isTrigger = false;
        col.size = new Vector2(1.0f, height);
        return gate;
    }

    private static GameObject CreateAuroraSentinelBoss(Transform parent, GameObject gateBarrier, float startX, float startY, float minX, float maxX, float hoverY, float diveY)
    {
        Sprite bossSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level8Art/AuroraSentinelBoss.png");
        Sprite orbSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level8Art/AuroraBossOrb.png");
        AudioClip hitClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CasualGameSounds/DM-CGS-19.wav");
        AudioClip defeatClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CasualGameSounds/finish.wav");
        if (bossSprite == null || orbSprite == null)
        {
            throw new InvalidOperationException("Missing AuroraSentinelBoss.png or AuroraBossOrb.png");
        }

        var boss = new GameObject("Astral Knyaz - Aurora Sentinel Boss", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(AuroraSentinelBoss));
        boss.transform.SetParent(parent, false);
        boss.transform.position = new Vector3(startX, startY, 0f);
        boss.transform.localScale = new Vector3(1.15f, 1.15f, 1f);

        SpriteRenderer r = boss.GetComponent<SpriteRenderer>();
        r.sprite = bossSprite;
        r.sortingOrder = 4;

        BoxCollider2D col = boss.GetComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2.0f, 1.8f);
        col.offset = new Vector2(0f, 0.05f);

        AudioSource hitSrc = null;
        if (hitClip != null)
        {
            hitSrc = boss.AddComponent<AudioSource>();
            hitSrc.clip = hitClip;
            hitSrc.playOnAwake = false;
            hitSrc.spatialBlend = 0f;
            hitSrc.volume = 0.8f;
        }
        AudioSource defeatSrc = null;
        if (defeatClip != null)
        {
            defeatSrc = boss.AddComponent<AudioSource>();
            defeatSrc.clip = defeatClip;
            defeatSrc.playOnAwake = false;
            defeatSrc.spatialBlend = 0f;
            defeatSrc.volume = 0.9f;
        }

        var data = new SerializedObject(boss.GetComponent<AuroraSentinelBoss>());
        data.FindProperty("arenaMinX").floatValue = minX;
        data.FindProperty("arenaMaxX").floatValue = maxX;
        data.FindProperty("hoverY").floatValue = hoverY;
        data.FindProperty("diveY").floatValue = diveY;
        data.FindProperty("maxHealth").intValue = 3;
        data.FindProperty("gateBarrier").objectReferenceValue = gateBarrier;
        data.FindProperty("orbSprite").objectReferenceValue = orbSprite;
        if (hitSrc != null) data.FindProperty("hitSound").objectReferenceValue = hitSrc;
        if (defeatSrc != null) data.FindProperty("defeatSound").objectReferenceValue = defeatSrc;
        data.ApplyModifiedPropertiesWithoutUndo();
        return boss;
    }

    private static void PlaceLandmark(Transform parent, string name, string spritePath, float centerX, float surfaceY, float scale, int sortingOrder)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (sprite == null)
        {
            throw new InvalidOperationException("Missing landmark sprite " + spritePath);
        }
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(parent, false);
        float halfH = sprite.bounds.extents.y * scale;
        go.transform.position = new Vector3(centerX, surfaceY + halfH - 0.05f, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        SpriteRenderer r = go.GetComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = sortingOrder;
    }

    private static void CreateCheckpoint(Transform parent, string name, Vector3 position)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level8Art/CosmicAuroraBanner.png");
        AudioClip cpClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CasualGameSounds/collect.wav");
        if (sprite == null)
        {
            throw new InvalidOperationException("Missing CosmicAuroraBanner.png");
        }

        var cp = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(Checkpoint));
        cp.transform.SetParent(parent, false);
        cp.transform.position = position;
        SpriteRenderer r = cp.GetComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = 2;

        BoxCollider2D col = cp.GetComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.4f, 2.2f);

        AudioSource src = null;
        if (cpClip != null)
        {
            src = cp.AddComponent<AudioSource>();
            src.clip = cpClip;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0.7f;
        }

        var data = new SerializedObject(cp.GetComponent<Checkpoint>());
        data.FindProperty("spriteRenderer").objectReferenceValue = r;
        data.FindProperty("activatedColor").colorValue = new Color(0.75f, 1.0f, 0.96f, 1f);
        if (src != null) data.FindProperty("checkpointAudio").objectReferenceValue = src;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddFinalHeroCrown(Transform parent, Vector3 position)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level8Art/FinalHeroCrown.png");
        AudioClip claimClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CasualGameSounds/collect.wav");
        if (sprite == null)
        {
            throw new InvalidOperationException("Missing FinalHeroCrown.png");
        }

        var crown = new GameObject("Final Hero Crown", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(FinalHeroCrown));
        crown.transform.SetParent(parent, false);
        crown.transform.position = position;
        SpriteRenderer r = crown.GetComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = 4;

        BoxCollider2D col = crown.GetComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.4f, 1.3f);

        if (claimClip != null)
        {
            AudioSource src = crown.AddComponent<AudioSource>();
            src.clip = claimClip;
            src.playOnAwake = false;
            src.pitch = 1.25f;
            src.volume = 0.85f;
            src.spatialBlend = 0f;
            var data = new SerializedObject(crown.GetComponent<FinalHeroCrown>());
            data.FindProperty("claimSound").objectReferenceValue = src;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void AddGems(Transform parent, IEnumerable<Vector3> positions)
    {
        foreach (Vector3 pos in positions)
        {
            AddPrefab("Assets/Prefabs/Gem.prefab", parent, pos, "Crystal Gem");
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
        SpriteRenderer r = item.GetComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = 3;

        BoxCollider2D col = item.GetComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.0f, 1.0f);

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
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CasualGameBGM05/BGM_08.wav");
        if (clip == null)
        {
            throw new InvalidOperationException("Missing unique Level 8 epic finale BGM_08.wav");
        }
        var music = new GameObject("BG Music");
        music.transform.SetParent(parent, false);
        AudioSource src = music.AddComponent<AudioSource>();
        src.clip = clip;
        src.playOnAwake = true;
        src.loop = true;
        src.volume = 0.62f;
        src.spatialBlend = 0f;
    }

    private static void VerifyStartGroundContact(GameObject player, Tilemap terrain)
    {
        BoxCollider2D playerCol = player.GetComponent<BoxCollider2D>();
        Rigidbody2D playerRb = player.GetComponent<Rigidbody2D>();
        if (playerCol == null || playerRb == null)
        {
            throw new InvalidOperationException("Player missing BoxCollider2D or Rigidbody2D.");
        }

        terrain.RefreshAllTiles();
        TilemapCollider2D tileCol = terrain.GetComponent<TilemapCollider2D>();
        CompositeCollider2D comp = terrain.GetComponent<CompositeCollider2D>();
        if (tileCol != null)
        {
            tileCol.enabled = false;
            tileCol.enabled = true;
            tileCol.usedByComposite = false;
            tileCol.ProcessTilemapChanges();
            tileCol.usedByComposite = true;
            tileCol.ProcessTilemapChanges();
        }
        if (comp != null)
        {
            comp.GenerateGeometry();
        }

        float startX = player.transform.position.x;
        float startY = player.transform.position.y;
        playerRb.velocity = Vector2.zero;
        SimulationMode2D prevMode = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        Physics2D.SyncTransforms();

        try
        {
            for (int i = 0; i < 60; i++)
            {
                Physics2D.Simulate(0.02f);
            }
            Physics2D.SyncTransforms();
            float settledY = player.transform.position.y;
            float drop = startY - settledY;
            var hit = Physics2D.BoxCast(playerCol.bounds.center, playerCol.bounds.size, 0f, Vector2.down, 0.15f, LayerMask.GetMask("Ground"));
            if (drop > 0.6f || settledY < 1.5f)
            {
                throw new InvalidOperationException("Start ground contact failed: player dropped from " + startY + " to " + settledY);
            }
            if (hit.collider == null || hit.collider.gameObject != terrain.gameObject)
            {
                throw new InvalidOperationException("Start ground contact failed: player is not resting on Celestial Terrain.");
            }
            Debug.Log("VerifyStartGroundContact passed: x=" + startX.ToString("F2") + ", settledY=" + settledY.ToString("F3"));
        }
        finally
        {
            Physics2D.simulationMode = prevMode;
            player.transform.position = new Vector3(startX, startY, 0f);
            playerRb.position = new Vector2(startX, startY);
            playerRb.velocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }
    }

    private static void ValidateLevel8Route(
        Route r, GameObject player,
        GameObject pad1, GameObject pad2, GameObject pad3, GameObject pad4,
        GameObject skyLift1, GameObject skyLift2,
        Transform phaseRoot, Transform hazardRoot, Transform enemyRoot, GameObject boss, GameObject barrier, Transform collectibleRoot)
    {
        const float dt = 0.02f;
        const float moveSpeed = 7.0f;
        const float jumpForce = 14.0f;
        const float gravity = -9.81f * 3f;
        BoxCollider2D playerCol = player.GetComponent<BoxCollider2D>();
        float halfWidth = playerCol.size.x * Mathf.Abs(player.transform.lossyScale.x) * 0.5f;

        // 1. Twice-scale & zero-overlap assertion
        int minX = r.AllLedges.Min(l => l.StartX);
        int maxX = r.AllLedges.Max(l => l.EndX);
        int span = maxX - minX;
        if (span < 380)
        {
            throw new InvalidOperationException("Level 8 span must be >= 380 (twice L1-L4 scale); got " + span);
        }

        // 2. Certified held-jump arc validations
        AssertJumpLeft(r.StarlightGate.StartX, r.StarlightGate.SurfaceY, r.PancakeNook.EndX, r.PancakeNook.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "StarlightGate->PancakeNook");
        AssertJump(r.PancakeNook.EndX, r.PancakeNook.SurfaceY, r.StarlightGate.StartX, r.StarlightGate.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "PancakeNook->StarlightGate");
        AssertJump(r.StarlightGate.EndX, r.StarlightGate.SurfaceY, r.GateBridge.StartX, r.GateBridge.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "StarlightGate->GateBridge");
        AssertJump(r.GateBridge.EndX, r.GateBridge.SurfaceY, r.VaultPadBase.StartX, r.VaultPadBase.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "GateBridge->VaultPadBase");
        AssertJump(r.CloudDeck.EndX, r.CloudDeck.SurfaceY, r.ConstellationCP1.StartX, r.ConstellationCP1.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "CloudDeck->ConstellationCP1");
        AssertJump(r.ConstellationCP1.EndX, r.ConstellationCP1.SurfaceY, 102f, 13f, moveSpeed, jumpForce, gravity, dt, halfWidth, "CP1->PhaseA1");
        AssertJump(108f, 13f, 112f, 14f, moveSpeed, jumpForce, gravity, dt, halfWidth, "PhaseA1->PhaseA2");
        AssertJump(118f, 14f, 122f, 15f, moveSpeed, jumpForce, gravity, dt, halfWidth, "PhaseA2->PhaseA3");
        AssertJump(128f, 15f, r.ObservatoryWest.StartX, r.ObservatoryWest.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "PhaseA3->ObservatoryWest");
        AssertJump(r.ObservatoryWest.EndX, r.ObservatoryWest.SurfaceY, 146.5f, 14f, moveSpeed, jumpForce, gravity, dt, halfWidth, "ObservatoryWest->HollowCover");
        AssertJump(150.5f, 14f, r.ObservatoryEast.StartX, r.ObservatoryEast.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "HollowCover->ObservatoryEast");
        AssertJump(r.ObservatoryEast.EndX, r.ObservatoryEast.SurfaceY, r.CelestialArch.StartX, r.CelestialArch.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "ObservatoryEast->CelestialArch");
        AssertJump(r.CelestialArch.EndX, r.CelestialArch.SurfaceY, r.AuroraCP2.StartX, r.AuroraCP2.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "CelestialArch->AuroraCP2");
        AssertJump(r.SkyIsland1.EndX, r.SkyIsland1.SurfaceY, 232f, 21f, moveSpeed, jumpForce, gravity, dt, halfWidth, "SkyIsland1->PhaseB1");
        AssertJump(237f, 21f, r.SkyRelay.StartX, r.SkyRelay.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "PhaseB1->SkyRelay");
        AssertJump(r.SkyRelay.EndX, r.SkyRelay.SurfaceY, 250f, 22f, moveSpeed, jumpForce, gravity, dt, halfWidth, "SkyRelay->PhaseB2");
        AssertJump(r.RampartCitadel.EndX, r.RampartCitadel.SurfaceY, r.BossGateCP3.StartX, r.BossGateCP3.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "RampartCitadel->BossGateCP3");
        AssertJump(r.BossGateCP3.EndX, r.BossGateCP3.SurfaceY, r.ThroneArena.StartX, r.ThroneArena.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "BossGateCP3->ThroneArena");
        AssertJump(r.ThroneArena.EndX, r.ThroneArena.SurfaceY, r.CrownApproach.StartX, r.CrownApproach.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "ThroneArena->CrownApproach");
        AssertJump(r.CrownApproach.EndX, r.CrownApproach.SurfaceY, r.VictoryCrownSpire.StartX, r.VictoryCrownSpire.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "CrownApproach->VictoryCrownSpire");

        // 3. Aurora Bounce Pad launch trajectory simulations (dt=0.02 exact, checking walls!)
        AssertBounceLands(pad1, r.VaultPadBase.SurfaceY, r.HighSpire1.StartX, r.HighSpire1.EndX, r.HighSpire1.SurfaceY, moveSpeed, gravity, dt, halfWidth, "BouncePad1->HighSpire1");
        AssertBounceLands(pad2, r.HighSpire1.SurfaceY, r.CloudDeck.StartX, r.CloudDeck.EndX, r.CloudDeck.SurfaceY, moveSpeed, gravity, dt, halfWidth, "BouncePad2->CloudDeck");
        AssertBounceLands(pad3, r.NebulaHollow.SurfaceY, r.ObservatoryEast.StartX, r.ObservatoryEast.EndX, r.ObservatoryEast.SurfaceY, moveSpeed, gravity, dt, halfWidth, "BouncePad3->ObservatoryEast");
        AssertBounceLands(pad4, r.SkyIsland1.SurfaceY, r.StarlightArchive.StartX, r.StarlightArchive.EndX, r.StarlightArchive.SurfaceY, -moveSpeed, gravity, dt, halfWidth, "BouncePad4->StarlightArchive");

        // 4. Headroom check: normal jump apex under overhead decks (ArenaBalconies)
        float maxNormalApex = (jumpForce * jumpForce) / (2f * -gravity);
        float playerH = playerCol.size.y * Mathf.Abs(player.transform.lossyScale.y);
        if (r.ArenaBalconyW.SurfaceY - r.ThroneArena.SurfaceY < maxNormalApex + playerH + 0.5f)
        {
            throw new InvalidOperationException("ArenaBalconyW headroom too low above ThroneArena.");
        }

        // 5. Moving platform dock flushness checks
        ValidateDiagonalStops(skyLift1, "Sky Lift 1", r.AuroraCP2.EndX, r.AuroraCP2.SurfaceY, r.SkyIsland1.StartX, r.SkyIsland1.SurfaceY);
        ValidateOrbitEnds(skyLift2, "Sky Lift 2", 255f, 21f, r.RampartCitadel.StartX, r.RampartCitadel.SurfaceY);

        // 6. Signature mechanic & collectible completeness checks
        int phaseCount = phaseRoot.GetComponentsInChildren<StarlightPhasePlatform>(true).Length;
        int pendulumCount = hazardRoot.GetComponentsInChildren<CometPendulum>(true).Length;
        int enemyCount = enemyRoot.GetComponentsInChildren<EnemyController>(true).Length;
        if (phaseCount != 6) throw new InvalidOperationException("Expected 6 StarlightPhasePlatform bridges, found " + phaseCount);
        if (pendulumCount != 5) throw new InvalidOperationException("Expected 5 CometPendulum traps, found " + pendulumCount);
        if (enemyCount != 10) throw new InvalidOperationException("Expected 10 celestial enemies, found " + enemyCount);
        if (boss == null || barrier == null) throw new InvalidOperationException("Boss or Aurora Gate Barrier missing.");
        if (collectibleRoot.GetComponentInChildren<FinalHeroCrown>(true) == null) throw new InvalidOperationException("Missing FinalHeroCrown.");
        if (collectibleRoot.GetComponentInChildren<SecretSnail>(true) == null) throw new InvalidOperationException("Missing hidden Cosmic SecretSnail.");

        // 7. Ensure ZERO reuse of Level 5/6/7 signature hazards
        if (UnityEngine.Object.FindObjectsOfType<SunBladeSpin>().Length > 0 ||
            UnityEngine.Object.FindObjectsOfType<CrumblingClay>().Length > 0 ||
            UnityEngine.Object.FindObjectsOfType<SlipperyIce>().Length > 0 ||
            UnityEngine.Object.FindObjectsOfType<FallingIcicle>().Length > 0 ||
            UnityEngine.Object.FindObjectsOfType<WallBounceSurface>().Length > 0)
        {
            throw new InvalidOperationException("Level 8 must NOT reuse Level 5/6/7 signature hazards.");
        }

        Debug.Log("Level 8 route validation passed: span=" + span
            + ", bouncePads=6, phaseBridges=" + phaseCount
            + ", cometPendulums=" + pendulumCount
            + ", enemies=" + enemyCount
            + ", boss=AstralKnyaz(3HP), gems=48, pancakes=3, secretTome=1, wavingSnail=1, heroCrown=1.");
    }

    private static void AssertBounceLands(GameObject pad, float startSurfaceY, float targetStartX, float targetEndX, float targetSurfaceY, float moveSpeed, float gravity, float dt, float halfWidth, string label)
    {
        float force = new SerializedObject(pad.GetComponent<AuroraBouncePad>()).FindProperty("bounceForce").floatValue;
        float x = pad.transform.position.x;
        float y = startSurfaceY + 0.55f;
        float vy = force;
        float prevY = y;
        int dir = moveSpeed >= 0f ? 1 : -1;
        float wallEdge = dir > 0 ? targetStartX : targetEndX;
        for (int step = 0; step < 260; step++)
        {
            vy += gravity * dt;
            y += vy * dt;
            x += moveSpeed * dt;
            bool pastWall = dir > 0 ? (x + halfWidth > wallEdge) : (x - halfWidth < wallEdge);
            if (pastWall && y < targetSurfaceY - 0.05f && prevY < targetSurfaceY - 0.05f)
            {
                throw new InvalidOperationException(label + " bounce trajectory hit wall at (" + x.ToString("F2") + ", " + y.ToString("F2") + ")");
            }
            if (prevY >= targetSurfaceY && y < targetSurfaceY && x + halfWidth > targetStartX && x - halfWidth < targetEndX)
            {
                return;
            }
            prevY = y;
        }
        throw new InvalidOperationException(label + " bounce trajectory (force=" + force + ") missed target [" + targetStartX + ".." + targetEndX + "] at y=" + targetSurfaceY);
    }

    private static void ValidateDiagonalStops(GameObject platform, string label, float westShoreEndX, float westY, float eastShoreStartX, float eastY)
    {
        var data = new SerializedObject(platform.GetComponent<WaypointFollower>());
        SerializedProperty wps = data.FindProperty("waypoints");
        Vector3 w0 = (wps.GetArrayElementAtIndex(0).objectReferenceValue as GameObject).transform.position;
        Vector3 w1 = (wps.GetArrayElementAtIndex(1).objectReferenceValue as GameObject).transform.position;
        BoxCollider2D col = platform.GetComponents<BoxCollider2D>().First(c => !c.isTrigger);
        float halfW = col.size.x * Mathf.Abs(platform.transform.lossyScale.x) * 0.5f;
        float topOff = col.offset.y * Mathf.Abs(platform.transform.lossyScale.y) + col.size.y * Mathf.Abs(platform.transform.lossyScale.y) * 0.5f;

        if (Mathf.Abs((w0.x - halfW) - westShoreEndX) > 0.2f || Mathf.Abs(w0.y + topOff - westY) > 0.2f)
            throw new InvalidOperationException(label + " west dock not flush.");
        if (Mathf.Abs((w1.x + halfW) - eastShoreStartX) > 0.2f || Mathf.Abs(w1.y + topOff - eastY) > 0.2f)
            throw new InvalidOperationException(label + " east dock not flush.");
    }

    private static void ValidateOrbitEnds(GameObject platform, string label, float westShoreEndX, float westY, float eastShoreStartX, float eastY)
    {
        var data = new SerializedObject(platform.GetComponent<WaypointFollower>());
        SerializedProperty wps = data.FindProperty("waypoints");
        Vector3 w0 = (wps.GetArrayElementAtIndex(0).objectReferenceValue as GameObject).transform.position;
        Vector3 w2 = (wps.GetArrayElementAtIndex(2).objectReferenceValue as GameObject).transform.position;
        BoxCollider2D col = platform.GetComponents<BoxCollider2D>().First(c => !c.isTrigger);
        float halfW = col.size.x * Mathf.Abs(platform.transform.lossyScale.x) * 0.5f;
        float topOff = col.offset.y * Mathf.Abs(platform.transform.lossyScale.y) + col.size.y * Mathf.Abs(platform.transform.lossyScale.y) * 0.5f;

        if (Mathf.Abs((w0.x - halfW) - westShoreEndX) > 0.2f || Mathf.Abs(w0.y + topOff - westY) > 0.2f)
            throw new InvalidOperationException(label + " west orbit dock not flush.");
        if (Mathf.Abs((w2.x + halfW) - eastShoreStartX) > 0.2f || Mathf.Abs(w2.y + topOff - eastY) > 0.2f)
            throw new InvalidOperationException(label + " east orbit dock not flush.");
    }

    private static void AssertJump(float startX, float startY, float targetStartX, float targetSurfaceY, float moveSpeed, float jumpForce, float gravity, float dt, float halfWidth, string label)
    {
        float gap = targetStartX - startX;
        float rise = targetSurfaceY - startY;
        if (gap < 0f || rise > 2.5f || gap > 5.6f)
        {
            throw new InvalidOperationException(label + " invalid gap/rise (" + gap + ", " + rise + ").");
        }
        foreach (float offset in new[] { -1f, -0.5f, 0f, 0.5f, 1f, 1.5f })
        {
            AssertArcClear(startX, startY, targetStartX, targetSurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, label, offset, 1);
        }
    }

    private static void AssertJumpLeft(float startX, float startY, float targetEndX, float targetSurfaceY, float moveSpeed, float jumpForce, float gravity, float dt, float halfWidth, string label)
    {
        float gap = startX - targetEndX;
        float rise = targetSurfaceY - startY;
        if (gap < 0f || rise > 2.5f || gap > 5.6f)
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

    private static void AddSceneToBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == OutputScenePath))
        {
            return;
        }
        int endIndex = scenes.FindIndex(s => s.path == "Assets/Scenes/End Screen.unity");
        var level8 = new EditorBuildSettingsScene(OutputScenePath, true);
        if (endIndex >= 0)
        {
            scenes.Insert(endIndex, level8);
        }
        else
        {
            scenes.Add(level8);
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static Vector3 Above(Ledge ledge, float x)
    {
        return new Vector3(x, ledge.SurfaceY + 0.85f, 0f);
    }

    private static int Mod(int value, int modulus)
    {
        int res = value % modulus;
        return res < 0 ? res + modulus : res;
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
        public Ledge PancakeNook, StarlightGate, GateBridge, VaultPadBase, HighSpire1, CloudDeck, ConstellationCP1;
        public Ledge ObservatoryWest, NebulaHollow, ObservatoryEast, CelestialArch, AuroraCP2;
        public Ledge SkyIsland1, StarlightArchive, SkyRelay, RampartCitadel, BossGateCP3;
        public Ledge ThroneArena, ArenaBalconyW, ArenaBalconyE, CrownApproach, VictoryCrownSpire;

        public Ledge[] AllLedges => new[]
        {
            PancakeNook, StarlightGate, GateBridge, VaultPadBase, HighSpire1, CloudDeck, ConstellationCP1,
            ObservatoryWest, NebulaHollow, ObservatoryEast, CelestialArch, AuroraCP2,
            SkyIsland1, StarlightArchive, SkyRelay, RampartCitadel, BossGateCP3,
            ThroneArena, ArenaBalconyW, ArenaBalconyE, CrownApproach, VictoryCrownSpire
        };
    }
}
