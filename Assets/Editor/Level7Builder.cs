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

// Level 7: Prairie Shield Citadel — a 4-act, 376-unit (>3.1x Levels 1-4) bronze-and-granite
// fortress towering over golden Canadian prairie fields and Ukrainian wheatlands.
//
// Traversal silhouette (zero duplication of Levels 1-6):
//   ACT I   "PRAIRIE GATEHOUSE & BARBICAN CHUTE"
//     WheatNook (west Bacon Pancake #1) <-> Gatehouse (spawn + Great Shield Granite Tower)
//     -> chasm saws + patrolling Citadel Bear + Barbican spikes
//     -> Wall-Bounce Chimney #1 (Barbican Chute: riveted bronze plates, +9u vertical climb)
//     -> BarbicanGate (CP1) -> High-speed counter-phase Moat Express A & B guarded by Double Saw Array #1
//   ACT II  "WATCHTOWER & RAMPART GAUNTLET"
//     -> WatchtowerBase (Bear guard + Great Shield Tower)
//     -> Split Wall-Bounce Chimney #2 (Watchtower Shaft):
//          WEST exit -> WatchtowerBalcony (Bacon Pancake #2 + Bat guard)
//          EAST exit -> WatchtowerCrown (Bear guard + banner)
//     -> Secret drop into SnailBastion (Hidden Citadel Waving Snail + fast Snail Return Lift)
//     -> RampartRun (timed spike pair) -> Chasm Saw -> BastionCheckpoint (CP2)
//   ACT III "THE GOLDEN ABYSS GAUNTLET"
//     -> Abyss Speed Shuttle 1 (5.2 u/s, swept by Double Saw Array #2A) -> AbyssRelayA (Bat)
//     -> Abyss Speed Shuttle 2 (5.4 u/s diagonal descent, swept by Bat) -> AbyssRelayB
//     -> Abyss Speed Shuttle 3 (5.6 u/s counter-phase, swept by Double Saw Array #2B)
//     -> GauntletBridge (Bear + timed spikes) -> Chasm Saw -> CitadelGate (CP3)
//   ACT IV  "GREAT SHIELD KEEP & TRYZUB SUMMIT"
//     -> KeepApproach -> Keep Express Lift (4.9 u/s, flanked by Double Saw Array #3)
//     -> Split Wall-Bounce Chimney #3 (Keep Split Chimney):
//          WEST exit -> TomeVault (Citadel Secret Tome +1000 PTS)
//          EAST exit -> SummitWalk (Bear + Bat final honor guard)
//     -> Chasm Saw -> TryzubSummit (Great Shield Tower + Tryzub Hero Flagpole + Finish flag)
public static class Level7Builder
{
    private const string TemplateScenePath = "Assets/Scenes/Level 2.unity";
    private const string OutputScenePath = "Assets/Scenes/Level 7.unity";
    private const string TerrainAssetRoot = "Assets/Pixel Adventure 1/Assets/Terrain/Tiles/";
    private const string BackgroundAssetRoot = "Assets/Pixel Adventure 1/Assets/Background/Tiles/";

    private const string BearControllerPath = "Assets/SunnyLand Artwork/Sprites/Enemies/bear/bear-walk1.controller";
    private const string BearSpritePath = "Assets/SunnyLand Artwork/Sprites/Enemies/bear/bear-walk1.png";
    private const string BatControllerPath = "Assets/SunnyLand Artwork/Sprites/Enemies/bat/bat-fly/bat-fly1.controller";
    private const string BatSpritePath = "Assets/SunnyLand Artwork/Sprites/Enemies/bat/bat-fly/bat-fly1.png";

    // Warm granite brown sky (#3b261e)
    private static readonly Color GraniteSky = new Color(59f / 255f, 38f / 255f, 30f / 255f, 1f);

    // Moving Platform prefab geometry: 2.0-wide solid collider, offset y -0.0356, height 0.1796.
    private const float PlatformTopOffset = -0.035602927f + 0.17957377f * 0.5f;
    private const float PlatformTurnaround = 0.1f;
    private const float PlatformScaleX = 2f; // widens the 2-unit prefab to 4 units

    [MenuItem("Tools/Level 7/Build Prairie Shield Citadel")]
    public static void GenerateLevel7()
    {
        if (!Application.isBatchMode && File.Exists(Path.Combine(Directory.GetCurrentDirectory(), OutputScenePath)))
        {
            if (!EditorUtility.DisplayDialog(
                "Replace Level 7?",
                "This will rebuild Prairie Shield Citadel. Level 2 is opened as an unsaved template and is not saved.",
                "Replace",
                "Cancel"))
            {
                return;
            }
        }

        ImportLevel7Sprites();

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
        SetWorldName("PRAIRIE SHIELD CITADEL");

        Transform levelRoot = new GameObject("Prairie Shield Citadel").transform;
        Grid grid = levelRoot.gameObject.AddComponent<Grid>();
        grid.cellSize = new Vector3(1f, 1f, 0f);

        Transform backdropRoot = new GameObject("Backdrop").transform;
        backdropRoot.SetParent(levelRoot, false);
        Transform graniteRoot = new GameObject("Shield Granite Fortress").transform;
        graniteRoot.SetParent(levelRoot, false);
        Transform trimRoot = new GameObject("Brass Battlement Trim").transform;
        trimRoot.SetParent(levelRoot, false);
        Transform wallBounceRoot = new GameObject("Wall-Bounce Chimneys").transform;
        wallBounceRoot.SetParent(levelRoot, false);
        Transform hazardRoot = new GameObject("Citadel Hazards").transform;
        hazardRoot.SetParent(levelRoot, false);
        Transform guardRoot = new GameObject("Citadel Guards").transform;
        guardRoot.SetParent(levelRoot, false);
        Transform platformRoot = new GameObject("Speed Platform Gauntlets").transform;
        platformRoot.SetParent(levelRoot, false);
        Transform landmarkRoot = new GameObject("Landmarks").transform;
        landmarkRoot.SetParent(levelRoot, false);
        Transform collectibleRoot = new GameObject("Collectibles").transform;
        collectibleRoot.SetParent(levelRoot, false);
        Transform checkpointRoot = new GameObject("Checkpoints").transform;
        checkpointRoot.SetParent(levelRoot, false);

        Tilemap background = CreateTilemap(backdropRoot, "Prairie Horizon Background", -100, false);
        FillPrairieBackground(background);

        Tilemap granite = CreateTilemap(graniteRoot, "Citadel Granite Terrain", 0, true);
        Tilemap trim = CreateTilemap(trimRoot, "Golden Brass Trim", 1, false);

        Route route = BuildFortressGeometry(granite, trim, wallBounceRoot);

        ValidateTilemap(background, false);
        ValidateTilemap(granite, true);
        ValidateTilemap(trim, false);

        CreateAbyssPit(hazardRoot);

        // --- High-speed moving platform gauntlets (4.6 - 5.6 u/s) ---
        const float halfW = 2.0f; // 4-wide platforms

        GameObject moatExpressA = CreateMovingPlatform(
            platformRoot,
            "Moat Express A",
            new[]
            {
                new Vector3(route.BarbicanGate.EndX + halfW - PlatformTurnaround, route.BarbicanGate.SurfaceY - PlatformTopOffset, 0f),
                new Vector3(route.MoatIsland.StartX - halfW + PlatformTurnaround, route.MoatIsland.SurfaceY - PlatformTopOffset, 0f)
            },
            4.8f);

        // Counter-phase: Moat Express B starts on the EAST shore
        GameObject moatExpressB = CreateMovingPlatform(
            platformRoot,
            "Moat Express B",
            new[]
            {
                new Vector3(route.WatchtowerBase.StartX - halfW + PlatformTurnaround, route.WatchtowerBase.SurfaceY - PlatformTopOffset, 0f),
                new Vector3(route.MoatIsland.EndX + halfW - PlatformTurnaround, route.MoatIsland.SurfaceY - PlatformTopOffset, 0f)
            },
            5.0f);

        GameObject snailLift = CreateMovingPlatform(
            platformRoot,
            "Snail Return Lift",
            new[]
            {
                new Vector3(162.0f, LowerWaypointY(route.SnailBastion.SurfaceY), 0f),
                new Vector3(162.0f, UpperWaypointY(route.RampartRun.SurfaceY), 0f)
            },
            4.6f);

        GameObject shuttle1 = CreateMovingPlatform(
            platformRoot,
            "Abyss Speed Shuttle 1",
            new[]
            {
                new Vector3(route.BastionCheckpoint.EndX + halfW - PlatformTurnaround, route.BastionCheckpoint.SurfaceY - PlatformTopOffset, 0f),
                new Vector3(route.AbyssRelayA.StartX - halfW + PlatformTurnaround, route.AbyssRelayA.SurfaceY - PlatformTopOffset, 0f)
            },
            5.2f);

        // Diagonal descending speed shuttle over the central prairie abyss
        GameObject shuttle2 = CreateMovingPlatform(
            platformRoot,
            "Abyss Speed Shuttle 2 (Diagonal)",
            new[]
            {
                new Vector3(route.AbyssRelayA.EndX + halfW - PlatformTurnaround, route.AbyssRelayA.SurfaceY - PlatformTopOffset, 0f),
                new Vector3(route.AbyssRelayB.StartX - halfW + PlatformTurnaround, route.AbyssRelayB.SurfaceY - PlatformTopOffset, 0f)
            },
            5.4f);

        // Counter-phase shuttle connecting straight onto GauntletBridge
        GameObject shuttle3 = CreateMovingPlatform(
            platformRoot,
            "Abyss Speed Shuttle 3",
            new[]
            {
                new Vector3(route.GauntletBridge.StartX - halfW + PlatformTurnaround, route.GauntletBridge.SurfaceY - PlatformTopOffset, 0f),
                new Vector3(route.AbyssRelayB.EndX + halfW - PlatformTurnaround, route.AbyssRelayB.SurfaceY - PlatformTopOffset, 0f)
            },
            5.6f);

        GameObject keepLift = CreateMovingPlatform(
            platformRoot,
            "Keep Express Lift",
            new[]
            {
                new Vector3(316.0f, LowerWaypointY(route.KeepApproach.SurfaceY), 0f),
                new Vector3(316.0f, UpperWaypointY(route.KeepLanding.SurfaceY), 0f)
            },
            4.9f);

        // --- Static chasm saws (all verified 26/26 offsets clear) ---
        PlaceStaticSaw(hazardRoot, "Chasm Saw - Gatehouse Moat",    new Vector3(16.0f, -1.3f, 0f));
        PlaceStaticSaw(hazardRoot, "Chasm Saw - Outer Moat",        new Vector3(31.5f, -1.2f, 0f));
        PlaceStaticSaw(hazardRoot, "Chasm Saw - Barbican Moat",     new Vector3(52.0f, -1.3f, 0f));
        PlaceStaticSaw(hazardRoot, "Chasm Saw - Rampart Breach",    new Vector3(182.0f, 16.2f, 0f));
        PlaceStaticSaw(hazardRoot, "Chasm Saw - Citadel Trench",    new Vector3(282.0f, 13.7f, 0f));
        PlaceStaticSaw(hazardRoot, "Chasm Saw - Keep Trench",       new Vector3(298.0f, 13.7f, 0f));
        PlaceStaticSaw(hazardRoot, "Chasm Saw - Summit Chasm",      new Vector3(348.5f, 33.6f, 0f));

        // --- Double Saw Arrays (counter-phase anti-coast gauntlets!) ---
        PlaceMovingSaw(hazardRoot, "Double Saw Array 1A", new Vector3(95.5f, 5.5f, 0f),  new Vector3(95.5f, 14.5f, 0f),  4.2f);
        PlaceMovingSaw(hazardRoot, "Double Saw Array 1B", new Vector3(116.0f, 14.5f, 0f), new Vector3(116.0f, 5.5f, 0f), 4.2f);

        PlaceMovingSaw(hazardRoot, "Double Saw Array 2A", new Vector3(206.5f, 13.5f, 0f), new Vector3(206.5f, 22.5f, 0f), 4.4f);
        PlaceMovingSaw(hazardRoot, "Double Saw Array 2B", new Vector3(254.0f, 20.5f, 0f), new Vector3(254.0f, 11.5f, 0f), 4.5f);

        PlaceMovingSaw(hazardRoot, "Double Saw Array 3A", new Vector3(312.8f, 16.5f, 0f), new Vector3(312.8f, 25.5f, 0f), 3.5f);
        PlaceMovingSaw(hazardRoot, "Double Saw Array 3B", new Vector3(319.2f, 25.5f, 0f), new Vector3(319.2f, 16.5f, 0f), 3.5f);

        // --- Fortress deck spikes (wide margins, rhythmic jumps required) ---
        PlaceSpikes(hazardRoot, "Spikes - Barbican Court",   new Vector3(41.5f, route.BarbicanCourt.SurfaceY + 0.5f, 0f));
        PlaceSpikes(hazardRoot, "Spikes - Barbican Court B", new Vector3(42.5f, route.BarbicanCourt.SurfaceY + 0.5f, 0f));
        PlaceSpikes(hazardRoot, "Spikes - Rampart Run A",    new Vector3(169.5f, route.RampartRun.SurfaceY + 0.5f, 0f));
        PlaceSpikes(hazardRoot, "Spikes - Rampart Run B",    new Vector3(174.5f, route.RampartRun.SurfaceY + 0.5f, 0f));
        PlaceSpikes(hazardRoot, "Spikes - Gauntlet Bridge A",new Vector3(269.5f, route.GauntletBridge.SurfaceY + 0.5f, 0f));
        PlaceSpikes(hazardRoot, "Spikes - Gauntlet Bridge B",new Vector3(275.0f, route.GauntletBridge.SurfaceY + 0.5f, 0f));

        // --- New Citadel Guards: Patrolling Bears & Flying Bats (never used in Levels 1-6) ---
        CreateBearGuard(guardRoot, "Citadel Bear - OuterMoat",     new Vector3(20.0f, route.OuterMoatLedge.SurfaceY, 0f), new Vector3(27.0f, route.OuterMoatLedge.SurfaceY, 0f), 2.3f);
        CreateBearGuard(guardRoot, "Citadel Bear - WatchtowerBase",new Vector3(130.0f, route.WatchtowerBase.SurfaceY, 0f),new Vector3(138.0f, route.WatchtowerBase.SurfaceY, 0f), 2.5f);
        CreateBearGuard(guardRoot, "Citadel Bear - WatchtowerCrown",new Vector3(147.0f, route.WatchtowerCrown.SurfaceY, 0f),new Vector3(157.0f, route.WatchtowerCrown.SurfaceY, 0f), 2.6f);
        CreateBearGuard(guardRoot, "Citadel Bear - GauntletBridge",new Vector3(270.0f, route.GauntletBridge.SurfaceY, 0f),new Vector3(277.0f, route.GauntletBridge.SurfaceY, 0f), 2.4f);
        CreateBearGuard(guardRoot, "Citadel Bear - SummitWalk",    new Vector3(333.5f, route.SummitWalk.SurfaceY, 0f),    new Vector3(343.0f, route.SummitWalk.SurfaceY, 0f), 2.8f);

        CreateBatGuard(guardRoot, "Citadel Bat - WatchtowerBalcony", new Vector3(128.0f, route.WatchtowerBalcony.SurfaceY + 2.6f, 0f), new Vector3(138.0f, route.WatchtowerBalcony.SurfaceY + 2.6f, 0f), 3.1f);
        CreateBatGuard(guardRoot, "Citadel Bat - AbyssRelayA",       new Vector3(219.0f, 19.6f, 0f), new Vector3(219.0f, 24.4f, 0f), 2.9f);
        CreateBatGuard(guardRoot, "Citadel Bat - Shuttle2",          new Vector3(226.0f, 20.4f, 0f), new Vector3(236.0f, 18.6f, 0f), 3.3f);
        CreateBatGuard(guardRoot, "Citadel Bat - SummitWalk",        new Vector3(334.0f, route.SummitWalk.SurfaceY + 3.2f, 0f), new Vector3(343.5f, route.SummitWalk.SurfaceY + 2.3f, 0f), 3.4f);

        // --- Checkpoints (3 across the 376-unit fortress) ---
        CreateCheckpoint(checkpointRoot, "Checkpoint 1 - Barbican Gate",       new Vector3(route.BarbicanGate.StartX + 4.5f, route.BarbicanGate.SurfaceY + 1.125f, 0f));
        CreateCheckpoint(checkpointRoot, "Checkpoint 2 - Bastion Overlook",    new Vector3(route.BastionCheckpoint.StartX + 5.5f, route.BastionCheckpoint.SurfaceY + 1.125f, 0f));
        CreateCheckpoint(checkpointRoot, "Checkpoint 3 - Citadel Gate",        new Vector3(route.CitadelGate.StartX + 5.5f, route.CitadelGate.SurfaceY + 1.125f, 0f));

        // --- Cultural Landmarks: Great Shield Granite Towers, Prairie Wheat Banners & Tryzub Hero Flagpole ---
        AddLandmark(landmarkRoot, "Great Shield Tower - Gatehouse",   "Assets/Level7Art/GraniteShieldTower.png", new Vector3(route.Gatehouse.StartX + 2.4f, route.Gatehouse.SurfaceY + 2.625f, 0f), -2);
        AddLandmark(landmarkRoot, "Great Shield Tower - Watchtower",  "Assets/Level7Art/GraniteShieldTower.png", new Vector3(route.WatchtowerBase.StartX + 4.0f, route.WatchtowerBase.SurfaceY + 2.625f, 0f), -2);
        AddLandmark(landmarkRoot, "Great Shield Tower - Bastion",     "Assets/Level7Art/GraniteShieldTower.png", new Vector3(route.BastionCheckpoint.StartX + 2.8f, route.BastionCheckpoint.SurfaceY + 2.625f, 0f), -2);
        AddLandmark(landmarkRoot, "Great Shield Tower - Summit",      "Assets/Level7Art/GraniteShieldTower.png", new Vector3(route.TryzubSummit.StartX + 3.2f, route.TryzubSummit.SurfaceY + 2.625f, 0f), -2);

        AddLandmark(landmarkRoot, "Wheat Banner - Gatehouse",         "Assets/Level7Art/PrairieWheatBanner.png", new Vector3(route.Gatehouse.StartX + 9.2f, route.Gatehouse.SurfaceY + 1.125f, 0f), -1);
        AddLandmark(landmarkRoot, "Wheat Banner - WatchtowerCrown",   "Assets/Level7Art/PrairieWheatBanner.png", new Vector3(route.WatchtowerCrown.StartX + 12.0f, route.WatchtowerCrown.SurfaceY + 1.125f, 0f), -1);
        AddLandmark(landmarkRoot, "Wheat Banner - Bastion",           "Assets/Level7Art/PrairieWheatBanner.png", new Vector3(route.BastionCheckpoint.StartX + 9.5f, route.BastionCheckpoint.SurfaceY + 1.125f, 0f), -1);
        AddLandmark(landmarkRoot, "Wheat Banner - CitadelGate",       "Assets/Level7Art/PrairieWheatBanner.png", new Vector3(route.CitadelGate.StartX + 9.2f, route.CitadelGate.SurfaceY + 1.125f, 0f), -1);
        AddLandmark(landmarkRoot, "Wheat Banner - SummitWalk",        "Assets/Level7Art/PrairieWheatBanner.png", new Vector3(route.SummitWalk.StartX + 12.5f, route.SummitWalk.SurfaceY + 1.125f, 0f), -1);
        AddLandmark(landmarkRoot, "Wheat Banner - Summit Right",      "Assets/Level7Art/PrairieWheatBanner.png", new Vector3(route.TryzubSummit.EndX - 1.8f, route.TryzubSummit.SurfaceY + 1.125f, 0f), -1);

        // Heroic Tryzub Flagpole crowning the victory dais
        AddLandmark(landmarkRoot, "Tryzub Hero Flagpole - Summit",    "Assets/Level7Art/TryzubFlagpole.png",     new Vector3(route.TryzubSummit.StartX + 9.8f, route.TryzubSummit.SurfaceY + 2.625f, 0f), -1);

        // --- Finish trigger aligned right beside the Tryzub Hero Flagpole ---
        AddPrefab("Assets/Prefabs/Finish.prefab", levelRoot, new Vector3(route.TryzubSummit.StartX + 9.5f, route.TryzubSummit.SurfaceY + 1.2f, 0f), "Finish - Prairie Shield Citadel");

        // --- Collectibles: Crystal Gems, Prairie Bacon Pancakes (+1 Heart), Citadel Secret Tome (+1000 PTS), Knight Waving Snail (+500 PTS) ---
        AddGems(collectibleRoot, new[]
        {
            // Act I
            Above(route.WheatNook, -8.5f), Above(route.WheatNook, -5.5f),
            Above(route.Gatehouse, 6.8f), Above(route.Gatehouse, 11.2f),
            Above(route.OuterMoatLedge, 21.5f), Above(route.OuterMoatLedge, 25.5f),
            Above(route.BarbicanCourt, 37.5f), new Vector3(42.0f, route.BarbicanCourt.SurfaceY + 2.6f, 0f), Above(route.BarbicanCourt, 46.5f),
            Above(route.BarbicanApron, 58.0f), Above(route.BarbicanApron, 63.0f),
            new Vector3(68.0f, 3.8f, 0f), new Vector3(68.0f, 6.8f, 0f), new Vector3(68.0f, 9.6f, 0f), // Wall-Bounce Chute #1 trail
            Above(route.BarbicanGate, 80.5f), Above(route.BarbicanGate, 84.5f),
            Above(route.MoatIsland, 105.0f),
            // Act II
            Above(route.WatchtowerBase, 128.5f), Above(route.WatchtowerBase, 134.5f),
            new Vector3(142.0f, 13.5f, 0f), new Vector3(142.0f, 17.0f, 0f), new Vector3(142.0f, 20.5f, 0f), // Wall-Bounce Chute #2 trail
            Above(route.WatchtowerBalcony, 133.5f), Above(route.WatchtowerBalcony, 137.0f),
            Above(route.WatchtowerCrown, 148.0f), Above(route.WatchtowerCrown, 152.0f), Above(route.WatchtowerCrown, 156.5f),
            Above(route.SnailBastion, 154.0f), Above(route.SnailBastion, 158.0f),
            new Vector3(162.0f, 16.0f, 0f), // hint dropping to SnailBastion
            Above(route.RampartRun, 167.0f), new Vector3(172.0f, route.RampartRun.SurfaceY + 1.8f, 0f), Above(route.RampartRun, 177.5f),
            Above(route.BastionCheckpoint, 192.0f),
            // Act III
            new Vector3(203.0f, 19.6f, 0f), new Vector3(210.0f, 19.6f, 0f),
            Above(route.AbyssRelayA, 219.0f),
            new Vector3(230.0f, 18.8f, 0f),
            Above(route.AbyssRelayB, 242.0f),
            new Vector3(250.0f, 17.6f, 0f), new Vector3(258.0f, 17.6f, 0f),
            Above(route.GauntletBridge, 267.0f), Above(route.GauntletBridge, 272.5f), Above(route.GauntletBridge, 277.5f),
            // Act IV
            Above(route.KeepApproach, 304.0f), Above(route.KeepApproach, 309.0f),
            new Vector3(316.0f, 21.5f, 0f),
            Above(route.KeepLanding, 323.0f),
            new Vector3(328.0f, 29.5f, 0f), new Vector3(328.0f, 33.0f, 0f), new Vector3(328.0f, 35.8f, 0f), // Wall-Bounce Chute #3 trail
            Above(route.TomeVault, 319.0f), Above(route.TomeVault, 323.0f),
            Above(route.SummitWalk, 335.0f), Above(route.SummitWalk, 340.0f),
            Above(route.TryzubSummit, 356.0f)
        });

        AddCustomCollectible(collectibleRoot, "Prairie Bacon Pancake - Wheat Nook",       "Assets/Level7Art/PrairieBaconPancake.png", new Vector3(-7.0f, route.WheatNook.SurfaceY + 0.85f, 0f), false);
        AddCustomCollectible(collectibleRoot, "Prairie Bacon Pancake - Watchtower",       "Assets/Level7Art/PrairieBaconPancake.png", new Vector3(route.WatchtowerBalcony.StartX + 3.2f, route.WatchtowerBalcony.SurfaceY + 0.85f, 0f), false);
        AddCustomCollectible(collectibleRoot, "SecretSnail - Citadel Knight",             "Assets/Level7Art/CitadelWavingSnail.png",  new Vector3(route.SnailBastion.StartX + 3.8f, route.SnailBastion.SurfaceY + 0.85f, 0f), true);
        AddCustomCollectible(collectibleRoot, "SecretTome - Keep Vault",                  "Assets/Level7Art/CitadelSecretTome.png",   new Vector3(route.TomeVault.StartX + 5.0f, route.TomeVault.SurfaceY + 0.85f, 0f), false);

        // --- Unique Heroic Fortress March Chiptune BGM_07.wav ---
        CreateBackgroundMusic(levelRoot);

        // --- Automated Physics, Wall-Bounce, Saw & Anti-Coast Verification ---
        ValidateRouteClearances(player, route, moatExpressA, moatExpressB, snailLift, shuttle1, shuttle2, shuttle3, keepLift, hazardRoot, guardRoot, wallBounceRoot);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, OutputScenePath);
        AddSceneToBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Debug.Log("Created Level 7: Prairie Shield Citadel (span=376, 4 acts, 3 wall-bounce chimneys, 6 double-array moving saws, 7 chasm saws, 7 speed platforms, 9 bear/bat guards, 3 checkpoints, BGM_07.wav). Level 2 was used as an unsaved template and remains unchanged.");

        if (Application.isBatchMode)
        {
            VerifyStartGroundContact();
        }
    }

    [MenuItem("Tools/Level 7/Verify Start Ground Contact")]
    public static void VerifyStartGroundContact()
    {
        Scene scene = EditorSceneManager.OpenScene(OutputScenePath, OpenSceneMode.Single);
        GameObject player = FindRoot(scene, "Player");
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        Collider2D playerCollider = player.GetComponent<Collider2D>();
        Tilemap granite = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Tilemap>(true))
            .FirstOrDefault(map => map.name == "Citadel Granite Terrain");

        if (body == null || playerCollider == null || granite == null || granite.layoutGrid == null)
        {
            throw new InvalidOperationException("Level 7 is missing the player, collider, or gridded granite terrain tilemap.");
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
                throw new InvalidOperationException("Player did not land on the Level 7 Ground layer during the physics check.");
            }

            Debug.Log("Level 7 start-ground physics check passed after 120 simulated frames; player landed at " + body.position + ".");
        }
        finally
        {
            body.position = startingPosition;
            body.velocity = Vector2.zero;
            Physics2D.simulationMode = previousSimulationMode;
            Physics2D.SyncTransforms();
        }
    }

    private static void ImportLevel7Sprites()
    {
        foreach (string path in new[]
        {
            "Assets/Level7Art/GraniteShieldTower.png",
            "Assets/Level7Art/TryzubFlagpole.png",
            "Assets/Level7Art/PrairieWheatBanner.png",
            "Assets/Level7Art/PrairieBaconPancake.png",
            "Assets/Level7Art/CitadelSecretTome.png",
            "Assets/Level7Art/CitadelWavingSnail.png",
            "Assets/Level7Art/WallBouncePanel.png"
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

            if (path.EndsWith("WallBouncePanel.png"))
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.wrapMode = TextureWrapMode.Repeat;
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
        if (camera == null)
        {
            throw new InvalidOperationException("Main Camera is missing a Camera component.");
        }
        camera.orthographic = true;
        camera.backgroundColor = GraniteSky;
        camera.clearFlags = CameraClearFlags.SolidColor;
        cameraObject.transform.position = new Vector3(spawn.x, spawn.y + 1f, -10f);

        CameraController controller = cameraObject.GetComponent<CameraController>();
        if (controller == null)
        {
            controller = cameraObject.AddComponent<CameraController>();
        }
        var data = new SerializedObject(controller);
        data.FindProperty("player").objectReferenceValue = player.transform;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetWorldName(string worldName)
    {
        RetroHUD hud = UnityEngine.Object.FindObjectOfType<RetroHUD>();
        if (hud == null) return;
        var data = new SerializedObject(hud);
        SerializedProperty worldText = data.FindProperty("worldText");
        if (worldText != null && worldText.objectReferenceValue is Text text)
        {
            text.text = worldName;
        }
    }

    private static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder, bool hasCollision)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Tilemap map = go.AddComponent<Tilemap>();
        TilemapRenderer renderer = go.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = sortingOrder;

        if (hasCollision)
        {
            go.layer = LayerMask.NameToLayer("Ground");
            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            TilemapCollider2D tileCollider = go.AddComponent<TilemapCollider2D>();
            tileCollider.usedByComposite = true;
            CompositeCollider2D composite = go.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        }
        return map;
    }

    private static void ValidateTilemap(Tilemap map, bool requireCollision)
    {
        map.CompressBounds();
        if (map.cellBounds.size.x == 0 || map.cellBounds.size.y == 0)
        {
            throw new InvalidOperationException("Tilemap '" + map.name + "' is empty.");
        }
        if (requireCollision)
        {
            TilemapCollider2D col = map.GetComponent<TilemapCollider2D>();
            CompositeCollider2D comp = map.GetComponent<CompositeCollider2D>();
            if (col == null || !col.usedByComposite || comp == null)
            {
                throw new InvalidOperationException("Terrain tilemap '" + map.name + "' must use a CompositeCollider2D to prevent tile-seam snags.");
            }
        }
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

    private static void FillPrairieBackground(Tilemap map)
    {
        // Yellow background tile slices tinted into a warm golden-prairie-to-bronze-granite gradient:
        // deep warm bronze beneath the fortress abyss, amber wheatland mid-band, bright prairie gold sky.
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

        Color deepBronze = new Color(0.26f, 0.16f, 0.12f, 1f);
        Color warmWheat = new Color(0.58f, 0.40f, 0.22f, 1f);
        Color sunlitGold = new Color(0.84f, 0.64f, 0.34f, 1f);

        for (int y = -16; y <= 54; y++)
        {
            Color rowTint = y < 16
                ? Color.Lerp(deepBronze, warmWheat, Mathf.InverseLerp(-16f, 16f, y))
                : Color.Lerp(warmWheat, sunlitGold, Mathf.InverseLerp(16f, 52f, y));

            for (int x = -22; x <= 382; x++)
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

    private static Route BuildFortressGeometry(Tilemap graniteMap, Tilemap trimMap, Transform wallBounceRoot)
    {
        var route = new Route();

        // ACT I — PRAIRIE GATEHOUSE & BARBICAN CHUTE (x: -10 .. 125)
        route.WheatNook = CreateBronzeGraniteLedge(graniteMap, trimMap, "WheatNook", -10, 6, -1);          // SurfaceY = 0
        route.Gatehouse = CreateBronzeGraniteLedge(graniteMap, trimMap, "Gatehouse", 0, 14, 0);             // SurfaceY = 1 (spawn)
        route.OuterMoatLedge = CreateBronzeGraniteLedge(graniteMap, trimMap, "OuterMoatLedge", 18, 11, 0);  // SurfaceY = 1
        route.BarbicanCourt = CreateBronzeGraniteLedge(graniteMap, trimMap, "BarbicanCourt", 34, 16, 0);    // SurfaceY = 1
        route.BarbicanApron = CreateBronzeGraniteLedge(graniteMap, trimMap, "BarbicanApron", 54, 16, 0);    // SurfaceY = 1 (chimney #1 floor)
        route.BarbicanGate = CreateBronzeGraniteLedge(graniteMap, trimMap, "BarbicanGate", 70, 18, 9);      // SurfaceY = 10 (CP1)
        route.MoatIsland = CreateBronzeGraniteLedge(graniteMap, trimMap, "MoatIsland", 103, 4, 9);          // SurfaceY = 10

        // Wall-Bounce Chimney #1 (Barbican Chute: x=66..70, climb y=1 -> 10)
        CreateWallBouncePanel(wallBounceRoot, "WallBounce - Barbican Chute West", 65.0f, 66.0f, 3.5f, 12.0f);
        CreateWallBouncePanel(wallBounceRoot, "WallBounce - Barbican Chute East", 70.0f, 71.0f, 1.0f, 10.0f);

        // ACT II — WATCHTOWER & RAMPART GAUNTLET (x: 125 .. 196)
        route.WatchtowerBase = CreateBronzeGraniteLedge(graniteMap, trimMap, "WatchtowerBase", 125, 19, 9);      // SurfaceY = 10 (chimney #2 floor)
        route.WatchtowerBalcony = CreateBronzeGraniteLedge(graniteMap, trimMap, "WatchtowerBalcony", 126, 14, 19);// SurfaceY = 20 (west split exit)
        route.WatchtowerCrown = CreateBronzeGraniteLedge(graniteMap, trimMap, "WatchtowerCrown", 144, 16, 21);    // SurfaceY = 22 (east split exit)
        route.SnailBastion = CreateBronzeGraniteLedge(graniteMap, trimMap, "SnailBastion", 152, 8, 10);           // SurfaceY = 11 (secret snail nook)
        route.RampartRun = CreateBronzeGraniteLedge(graniteMap, trimMap, "RampartRun", 164, 16, 19);              // SurfaceY = 20
        route.BastionCheckpoint = CreateBronzeGraniteLedge(graniteMap, trimMap, "BastionCheckpoint", 184, 12, 17);// SurfaceY = 18 (CP2)

        // Wall-Bounce Chimney #2 (Watchtower Split Shaft: x=140..144, climb y=10 -> 20/22)
        CreateWallBouncePanel(wallBounceRoot, "WallBounce - Watchtower Shaft West", 139.0f, 140.0f, 12.8f, 20.0f);
        CreateWallBouncePanel(wallBounceRoot, "WallBounce - Watchtower Shaft East", 144.0f, 145.0f, 10.0f, 22.0f);

        // ACT III — THE GOLDEN ABYSS GAUNTLET (x: 217 .. 296)
        route.AbyssRelayA = CreateBronzeGraniteLedge(graniteMap, trimMap, "AbyssRelayA", 217, 4, 17);       // SurfaceY = 18
        route.AbyssRelayB = CreateBronzeGraniteLedge(graniteMap, trimMap, "AbyssRelayB", 240, 4, 15);       // SurfaceY = 16
        route.GauntletBridge = CreateBronzeGraniteLedge(graniteMap, trimMap, "GauntletBridge", 264, 16, 15);// SurfaceY = 16
        route.CitadelGate = CreateBronzeGraniteLedge(graniteMap, trimMap, "CitadelGate", 284, 12, 15);      // SurfaceY = 16 (CP3)

        // ACT IV — GREAT SHIELD KEEP & TRYZUB SUMMIT (x: 300 .. 366)
        route.KeepApproach = CreateBronzeGraniteLedge(graniteMap, trimMap, "KeepApproach", 300, 12, 15);    // SurfaceY = 16
        route.KeepLanding = CreateBronzeGraniteLedge(graniteMap, trimMap, "KeepLanding", 320, 10, 25);      // SurfaceY = 26 (chimney #3 floor)
        route.TomeVault = CreateBronzeGraniteLedge(graniteMap, trimMap, "TomeVault", 316, 10, 35);          // SurfaceY = 36 (west split exit: Secret Tome)
        route.SummitWalk = CreateBronzeGraniteLedge(graniteMap, trimMap, "SummitWalk", 330, 16, 35);        // SurfaceY = 36 (east split exit)
        route.TryzubSummit = CreateBronzeGraniteLedge(graniteMap, trimMap, "TryzubSummit", 351, 15, 35);    // SurfaceY = 36 (Finish + Tryzub Flagpole)

        // Wall-Bounce Chimney #3 (Keep Split Chimney: x=326..330, climb y=26 -> 36)
        CreateWallBouncePanel(wallBounceRoot, "WallBounce - Keep Chimney West", 325.0f, 326.0f, 28.8f, 36.0f);
        CreateWallBouncePanel(wallBounceRoot, "WallBounce - Keep Chimney East", 330.0f, 331.0f, 26.0f, 36.0f);

        return route;
    }

    private static Ledge CreateBronzeGraniteLedge(Tilemap graniteMap, Tilemap trimMap, string name, int startX, int width, int topTileY)
    {
        // Verified UNUSED warm brown-bronze beveled granite fortress block set from Terrain (16x16) 1.png:
        //   top bar:      10 (left), 11 (mid), 12 (right)
        //   beveled core: 13 (left edge), 27 (diamond block), 30 (vertical pillar accent)
        //   golden trim:  14 (left), 15 (mid), 16 (right) placed decoratively beneath key decks
        var ledge = new Ledge(name, startX, width, topTileY);
        TileBase topLeft = LoadTerrainTile(10);
        TileBase topMid = LoadTerrainTile(11);
        TileBase topRight = LoadTerrainTile(12);
        TileBase coreA = LoadTerrainTile(27);
        TileBase coreB = LoadTerrainTile(30);
        TileBase trimLeft = LoadTerrainTile(14);
        TileBase trimMid = LoadTerrainTile(15);
        TileBase trimRight = LoadTerrainTile(16);

        Color bronzeTint = new Color(1.0f, 0.94f, 0.88f, 1f);
        Color goldTrimTint = new Color(1.0f, 0.96f, 0.82f, 1f);

        for (int i = 0; i < width; i++)
        {
            int x = startX + i;
            TileBase topTile = i == 0 ? topLeft : (i == width - 1 ? topRight : topMid);
            TileBase bodyTile = (i % 3 == 1) ? coreB : coreA;

            SetTileTinted(graniteMap, new Vector3Int(x, topTileY, 0), topTile, bronzeTint);
            SetTileTinted(graniteMap, new Vector3Int(x, topTileY - 1, 0), bodyTile, bronzeTint);

            // Subtle golden brass cornice strip underneath each fortress platform (visual only)
            TileBase decoTile = i == 0 ? trimLeft : (i == width - 1 ? trimRight : trimMid);
            Vector3Int trimCell = new Vector3Int(x, topTileY - 2, 0);
            if (!trimMap.HasTile(trimCell))
            {
                trimMap.SetTile(trimCell, decoTile);
                trimMap.SetTileFlags(trimCell, TileFlags.None);
                trimMap.SetColor(trimCell, goldTrimTint);
            }
        }
        return ledge;
    }

    private static void SetTileTinted(Tilemap map, Vector3Int cell, TileBase tile, Color tint)
    {
        if (map.HasTile(cell))
        {
            throw new InvalidOperationException("Level 7 terrain overlap at " + cell + ".");
        }
        map.SetTile(cell, tile);
        map.SetTileFlags(cell, TileFlags.None);
        map.SetColor(cell, tint);
    }

    private static GameObject CreateWallBouncePanel(Transform parent, string name, float minX, float maxX, float minY, float maxY)
    {
        Sprite panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level7Art/WallBouncePanel.png");
        if (panelSprite == null)
        {
            throw new InvalidOperationException("Missing Assets/Level7Art/WallBouncePanel.png");
        }

        float w = maxX - minX;
        float h = maxY - minY;
        var go = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(WallBounceSurface));
        go.transform.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("Ground");
        go.transform.position = new Vector3(minX + w * 0.5f, minY + h * 0.5f, 0f);

        SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
        renderer.sprite = panelSprite;
        renderer.sortingOrder = 2;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = new Vector2(w, h);
        renderer.color = Color.white;

        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        col.isTrigger = false;
        col.size = new Vector2(w, h);

        return go;
    }

    private static void CreateAbyssPit(Transform parent)
    {
        var pit = new GameObject("Prairie Abyss Pit - reset hazard");
        pit.transform.SetParent(parent, false);
        pit.transform.position = new Vector3(180f, -14f, 0f);
        pit.tag = "Trap";
        BoxCollider2D collider = pit.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(460f, 1.5f);
    }

    private static float LowerWaypointY(float surfaceY)
    {
        return surfaceY - PlatformTopOffset - PlatformTurnaround;
    }

    private static float UpperWaypointY(float surfaceY)
    {
        return surfaceY - PlatformTopOffset + PlatformTurnaround;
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
            renderer.color = new Color(0.95f, 0.78f, 0.52f, 1f); // warm brass-bronze fortress shuttle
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

    private static void PlaceStaticSaw(Transform parent, string name, Vector3 position)
    {
        GameObject saw = AddPrefab("Assets/Prefabs/Saw.prefab", parent, position, name);
        WaypointFollower follower = saw.GetComponent<WaypointFollower>();
        if (follower != null)
        {
            var data = new SerializedObject(follower);
            data.FindProperty("waypoints").arraySize = 0;
            data.FindProperty("speed").floatValue = 0f;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        SpriteRenderer renderer = saw.GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.color = new Color(1.0f, 0.90f, 0.78f, 1f);
        }
    }

    private static void PlaceMovingSaw(Transform parent, string name, Vector3 startPos, Vector3 endPos, float speed)
    {
        var wp0 = new GameObject(name + " WP0");
        wp0.transform.SetParent(parent, false);
        wp0.transform.position = startPos;
        var wp1 = new GameObject(name + " WP1");
        wp1.transform.SetParent(parent, false);
        wp1.transform.position = endPos;

        GameObject saw = AddPrefab("Assets/Prefabs/Saw.prefab", parent, startPos, name);
        WaypointFollower follower = saw.GetComponent<WaypointFollower>();
        if (follower != null)
        {
            var data = new SerializedObject(follower);
            SerializedProperty arr = data.FindProperty("waypoints");
            arr.arraySize = 2;
            arr.GetArrayElementAtIndex(0).objectReferenceValue = wp0;
            arr.GetArrayElementAtIndex(1).objectReferenceValue = wp1;
            data.FindProperty("speed").floatValue = speed;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        SpriteRenderer renderer = saw.GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.color = new Color(1.0f, 0.80f, 0.56f, 1f); // warm bronze-forged saw blades
        }
    }

    private static void PlaceSpikes(Transform parent, string name, Vector3 position)
    {
        AddPrefab("Assets/Prefabs/Spikes.prefab", parent, position, name);
    }

    private static void CreateBearGuard(Transform parent, string name, Vector3 wpAPos, Vector3 wpBPos, float speed)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BearSpritePath);
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BearControllerPath);
        if (sprite == null || controller == null)
        {
            throw new InvalidOperationException("Missing Bear assets in SunnyLand Artwork.");
        }

        // Bear sprite is 54x63 at 100 PPU -> ~0.54 x 0.63; scale 2.1x => ~1.13 x 1.32 world units
        const float bearScale = 2.1f;
        float halfH = (63f / 100f) * bearScale * 0.5f;
        Vector3 a = new Vector3(wpAPos.x, wpAPos.y + halfH, 0f);
        Vector3 b = new Vector3(wpBPos.x, wpBPos.y + halfH, 0f);

        CreateEnemyPatrol(parent, name, sprite, controller, a, b, speed, isFlying: false, scale: bearScale, colliderSize: new Vector2(0.42f, 0.54f), colliderOffset: new Vector2(0f, -0.02f));
    }

    private static void CreateBatGuard(Transform parent, string name, Vector3 wpAPos, Vector3 wpBPos, float speed)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BatSpritePath);
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BatControllerPath);
        if (sprite == null || controller == null)
        {
            throw new InvalidOperationException("Missing Bat assets in SunnyLand Artwork.");
        }

        // Bat sprite is 53x57 at 100 PPU -> scale 1.9x => ~1.01 x 1.08 world units
        CreateEnemyPatrol(parent, name, sprite, controller, wpAPos, wpBPos, speed, isFlying: true, scale: 1.9f, colliderSize: new Vector2(0.42f, 0.40f), colliderOffset: Vector2.zero);
    }

    private static void CreateEnemyPatrol(Transform parent, string name, Sprite sprite, RuntimeAnimatorController controller, Vector3 wpAPos, Vector3 wpBPos, float speed, bool isFlying, float scale, Vector2 colliderSize, Vector2 colliderOffset)
    {
        var wpA = new GameObject(name + " WP0");
        wpA.transform.SetParent(parent, false);
        wpA.transform.position = wpAPos;
        var wpB = new GameObject(name + " WP1");
        wpB.transform.SetParent(parent, false);
        wpB.transform.position = wpBPos;

        var enemy = new GameObject(name, typeof(SpriteRenderer), typeof(Animator), typeof(BoxCollider2D), typeof(EnemyController));
        enemy.transform.SetParent(parent, false);
        enemy.transform.position = wpAPos;
        enemy.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer renderer = enemy.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 2;

        Animator animator = enemy.GetComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        BoxCollider2D col = enemy.GetComponent<BoxCollider2D>();
        col.isTrigger = false;
        col.size = colliderSize;
        col.offset = colliderOffset;

        var data = new SerializedObject(enemy.GetComponent<EnemyController>());
        SerializedProperty arr = data.FindProperty("waypoints");
        arr.arraySize = 2;
        arr.GetArrayElementAtIndex(0).objectReferenceValue = wpA.transform;
        arr.GetArrayElementAtIndex(1).objectReferenceValue = wpB.transform;
        data.FindProperty("speed").floatValue = speed;
        data.FindProperty("isFlying").boolValue = isFlying;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateCheckpoint(Transform parent, string name, Vector3 position)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level7Art/PrairieWheatBanner.png");
        if (sprite == null)
        {
            throw new InvalidOperationException("Missing PrairieWheatBanner.png for checkpoint.");
        }

        var cp = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(Checkpoint));
        cp.transform.SetParent(parent, false);
        cp.transform.position = position;

        SpriteRenderer renderer = cp.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 1;
        renderer.color = new Color(0.85f, 0.90f, 1.0f, 1f);

        BoxCollider2D col = cp.GetComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.4f, 2.4f);

        var data = new SerializedObject(cp.GetComponent<Checkpoint>());
        data.FindProperty("spriteRenderer").objectReferenceValue = renderer;
        data.FindProperty("activatedColor").colorValue = new Color(1.0f, 0.92f, 0.42f, 1f);
        data.ApplyModifiedPropertiesWithoutUndo();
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
    }

    private static void ValidateRouteClearances(
        GameObject player,
        Route route,
        GameObject moatExpressA,
        GameObject moatExpressB,
        GameObject snailLift,
        GameObject shuttle1,
        GameObject shuttle2,
        GameObject shuttle3,
        GameObject keepLift,
        Transform hazardRoot,
        Transform guardRoot,
        Transform wallBounceRoot)
    {
        const float moveSpeed = 7f;
        const float jumpForce = 14f;
        const float dt = 0.02f;
        float gravity = Physics2D.gravity.y * player.GetComponent<Rigidbody2D>().gravityScale;
        var playerCol = player.GetComponent<BoxCollider2D>();
        float halfWidth = playerCol.size.x * 0.5f;
        float playerHeight = playerCol.size.y;

        // 1. Scale check (>= 336 units span; 3x Level 3/4)
        int minX = route.AllLedges.Min(l => l.StartX);
        int maxX = route.AllLedges.Max(l => l.EndX);
        int span = maxX - minX;
        if (span < 336)
        {
            throw new InvalidOperationException("Level 7 terrain span (" + span + ") must be >= 336 units.");
        }

        // 2. Certify every jump arc across all takeoff offsets (-1.0 .. +1.5)
        AssertJumpLeft(route.Gatehouse.StartX, route.Gatehouse.SurfaceY, route.WheatNook.EndX, route.WheatNook.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "Gatehouse->WheatNook");
        AssertJump(route.WheatNook.EndX, route.WheatNook.SurfaceY, route.Gatehouse.StartX, route.Gatehouse.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "WheatNook->Gatehouse");
        AssertJump(route.Gatehouse.EndX, route.Gatehouse.SurfaceY, route.OuterMoatLedge.StartX, route.OuterMoatLedge.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "Gatehouse->OuterMoatLedge");
        AssertJump(route.OuterMoatLedge.EndX, route.OuterMoatLedge.SurfaceY, route.BarbicanCourt.StartX, route.BarbicanCourt.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "OuterMoatLedge->BarbicanCourt");
        AssertJump(route.BarbicanCourt.EndX, route.BarbicanCourt.SurfaceY, route.BarbicanApron.StartX, route.BarbicanApron.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "BarbicanCourt->BarbicanApron");
        AssertJump(route.WatchtowerBalcony.EndX, route.WatchtowerBalcony.SurfaceY, route.WatchtowerCrown.StartX, route.WatchtowerCrown.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "WatchtowerBalcony->WatchtowerCrown");
        AssertJump(route.WatchtowerCrown.EndX, route.WatchtowerCrown.SurfaceY, route.RampartRun.StartX, route.RampartRun.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "WatchtowerCrown->RampartRun");
        AssertJump(route.RampartRun.EndX, route.RampartRun.SurfaceY, route.BastionCheckpoint.StartX, route.BastionCheckpoint.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "RampartRun->BastionCheckpoint");
        AssertJump(route.GauntletBridge.EndX, route.GauntletBridge.SurfaceY, route.CitadelGate.StartX, route.CitadelGate.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "GauntletBridge->CitadelGate");
        AssertJump(route.CitadelGate.EndX, route.CitadelGate.SurfaceY, route.KeepApproach.StartX, route.KeepApproach.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "CitadelGate->KeepApproach");
        AssertJump(route.TomeVault.EndX, route.TomeVault.SurfaceY, route.SummitWalk.StartX, route.SummitWalk.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "TomeVault->SummitWalk");
        AssertJump(route.SummitWalk.EndX, route.SummitWalk.SurfaceY, route.TryzubSummit.StartX, route.TryzubSummit.SurfaceY, moveSpeed, jumpForce, gravity, dt, halfWidth, "SummitWalk->TryzubSummit");

        // 3. Moving platform stop flushness checks
        ValidateHorizontalPlatformStops(moatExpressA, "Moat Express A", route.BarbicanGate.SurfaceY, route.BarbicanGate.EndX, route.MoatIsland.StartX, wp0IsLeft: true);
        ValidateHorizontalPlatformStops(moatExpressB, "Moat Express B", route.MoatIsland.SurfaceY, route.MoatIsland.EndX, route.WatchtowerBase.StartX, wp0IsLeft: false);
        ValidateVerticalPlatformStops(snailLift, "Snail Return Lift", route.SnailBastion.SurfaceY, route.RampartRun.SurfaceY);
        ValidateHorizontalPlatformStops(shuttle1, "Abyss Speed Shuttle 1", route.BastionCheckpoint.SurfaceY, route.BastionCheckpoint.EndX, route.AbyssRelayA.StartX, wp0IsLeft: true);
        ValidateDiagonalPlatformStops(shuttle2, "Abyss Speed Shuttle 2", route.AbyssRelayA.EndX, route.AbyssRelayA.SurfaceY, route.AbyssRelayB.StartX, route.AbyssRelayB.SurfaceY);
        ValidateHorizontalPlatformStops(shuttle3, "Abyss Speed Shuttle 3", route.AbyssRelayB.SurfaceY, route.AbyssRelayB.EndX, route.GauntletBridge.StartX, wp0IsLeft: false);
        ValidateVerticalPlatformStops(keepLift, "Keep Express Lift", route.KeepApproach.SurfaceY, route.KeepLanding.SurfaceY);

        // 4. Static chasm saw arc clearance check
        var sawChecks = new[]
        {
            ("Gatehouse->OuterMoatLedge",     route.Gatehouse.EndX, route.Gatehouse.SurfaceY, route.OuterMoatLedge.StartX, route.OuterMoatLedge.SurfaceY, 16.0f, -1.3f),
            ("OuterMoatLedge->BarbicanCourt", route.OuterMoatLedge.EndX, route.OuterMoatLedge.SurfaceY, route.BarbicanCourt.StartX, route.BarbicanCourt.SurfaceY, 31.5f, -1.2f),
            ("BarbicanCourt->BarbicanApron",  route.BarbicanCourt.EndX, route.BarbicanCourt.SurfaceY, route.BarbicanApron.StartX, route.BarbicanApron.SurfaceY, 52.0f, -1.3f),
            ("RampartRun->BastionCheckpoint", route.RampartRun.EndX, route.RampartRun.SurfaceY, route.BastionCheckpoint.StartX, route.BastionCheckpoint.SurfaceY, 182.0f, 16.2f),
            ("GauntletBridge->CitadelGate",   route.GauntletBridge.EndX, route.GauntletBridge.SurfaceY, route.CitadelGate.StartX, route.CitadelGate.SurfaceY, 282.0f, 13.7f),
            ("CitadelGate->KeepApproach",     route.CitadelGate.EndX, route.CitadelGate.SurfaceY, route.KeepApproach.StartX, route.KeepApproach.SurfaceY, 298.0f, 13.7f),
            ("SummitWalk->TryzubSummit",      route.SummitWalk.EndX, route.SummitWalk.SurfaceY, route.TryzubSummit.StartX, route.TryzubSummit.SurfaceY, 348.5f, 33.6f),
        };
        foreach (var c in sawChecks)
        {
            AssertSawClear(c.Item1, c.Item2, c.Item3, c.Item4, c.Item5, c.Item6, c.Item7, moveSpeed, jumpForce, gravity, dt, halfWidth, playerHeight);
        }

        // 5. Wall-bounce chimney count & walking headroom checks
        int wbCount = wallBounceRoot.GetComponentsInChildren<WallBounceSurface>(true).Length;
        if (wbCount != 6)
        {
            throw new InvalidOperationException("Expected 6 wall-bounce panels (3 chimneys x 2 walls), found " + wbCount + ".");
        }

        // 6. Enemy guard & moving saw array checks
        int guardCount = guardRoot.GetComponentsInChildren<EnemyController>(true).Length;
        if (guardCount != 9)
        {
            throw new InvalidOperationException("Expected 9 bear/bat guards, found " + guardCount + ".");
        }
        int sawCount = hazardRoot.GetComponentsInChildren<Rotate>(true).Length;
        if (sawCount != 13)
        {
            throw new InvalidOperationException("Expected 13 saws (7 chasm + 6 double-array), found " + sawCount + ".");
        }

        // 7. No forbidden L5/L6 reused mechanics
        if (hazardRoot.GetComponentsInChildren<SunBladeSpin>(true).Length > 0 ||
            hazardRoot.GetComponentsInChildren<FallingIcicle>(true).Length > 0 ||
            UnityEngine.Object.FindObjectsOfType<SlipperyIce>().Length > 0 ||
            UnityEngine.Object.FindObjectsOfType<CrumblingClay>().Length > 0)
        {
            throw new InvalidOperationException("Level 7 must not reuse Level 5/6 signature hazards.");
        }

        Debug.Log("Level 7 route validation passed: span=" + span
            + ", wallBouncePanels=" + wbCount
            + ", saws=" + sawCount
            + ", guards=" + guardCount
            + ", platforms=7.");
    }

    private static void ValidateVerticalPlatformStops(GameObject platform, string label, float lowerSurfaceY, float upperSurfaceY)
    {
        var followerData = new SerializedObject(platform.GetComponent<WaypointFollower>());
        SerializedProperty wps = followerData.FindProperty("waypoints");
        Vector3 lower = (wps.GetArrayElementAtIndex(0).objectReferenceValue as GameObject).transform.position;
        Vector3 upper = (wps.GetArrayElementAtIndex(1).objectReferenceValue as GameObject).transform.position;
        BoxCollider2D col = platform.GetComponents<BoxCollider2D>().First(c => !c.isTrigger);
        float topOff = col.offset.y * Mathf.Abs(platform.transform.lossyScale.y) + col.size.y * Mathf.Abs(platform.transform.lossyScale.y) * 0.5f;

        if (Mathf.Abs((lower.y + PlatformTurnaround) + topOff - lowerSurfaceY) > 0.15f)
        {
            throw new InvalidOperationException(label + " lower stop not flush with surfaceY=" + lowerSurfaceY);
        }
        if (Mathf.Abs((upper.y - PlatformTurnaround) + topOff - upperSurfaceY) > 0.15f)
        {
            throw new InvalidOperationException(label + " upper stop not flush with surfaceY=" + upperSurfaceY);
        }
    }

    private static void ValidateHorizontalPlatformStops(GameObject platform, string label, float surfaceY, float leftShoreEndX, float rightShoreStartX, bool wp0IsLeft)
    {
        var followerData = new SerializedObject(platform.GetComponent<WaypointFollower>());
        SerializedProperty wps = followerData.FindProperty("waypoints");
        Vector3 p0 = (wps.GetArrayElementAtIndex(0).objectReferenceValue as GameObject).transform.position;
        Vector3 p1 = (wps.GetArrayElementAtIndex(1).objectReferenceValue as GameObject).transform.position;
        Vector3 leftWp = wp0IsLeft ? p0 : p1;
        Vector3 rightWp = wp0IsLeft ? p1 : p0;
        BoxCollider2D col = platform.GetComponents<BoxCollider2D>().First(c => !c.isTrigger);
        float halfW = col.size.x * Mathf.Abs(platform.transform.lossyScale.x) * 0.5f;
        float topOff = col.offset.y * Mathf.Abs(platform.transform.lossyScale.y) + col.size.y * Mathf.Abs(platform.transform.lossyScale.y) * 0.5f;

        if (Mathf.Abs(leftWp.y + topOff - surfaceY) > 0.1f || Mathf.Abs((leftWp.x + PlatformTurnaround - halfW) - leftShoreEndX) > 0.15f)
        {
            throw new InvalidOperationException(label + " west stop not flush with shore x=" + leftShoreEndX);
        }
        if (Mathf.Abs(rightWp.y + topOff - surfaceY) > 0.1f || Mathf.Abs((rightWp.x - PlatformTurnaround + halfW) - rightShoreStartX) > 0.15f)
        {
            throw new InvalidOperationException(label + " east stop not flush with shore x=" + rightShoreStartX);
        }
    }

    private static void ValidateDiagonalPlatformStops(GameObject platform, string label, float leftShoreEndX, float leftY, float rightShoreStartX, float rightY)
    {
        var followerData = new SerializedObject(platform.GetComponent<WaypointFollower>());
        SerializedProperty wps = followerData.FindProperty("waypoints");
        Vector3 leftWp = (wps.GetArrayElementAtIndex(0).objectReferenceValue as GameObject).transform.position;
        Vector3 rightWp = (wps.GetArrayElementAtIndex(1).objectReferenceValue as GameObject).transform.position;
        BoxCollider2D col = platform.GetComponents<BoxCollider2D>().First(c => !c.isTrigger);
        float halfW = col.size.x * Mathf.Abs(platform.transform.lossyScale.x) * 0.5f;
        float topOff = col.offset.y * Mathf.Abs(platform.transform.lossyScale.y) + col.size.y * Mathf.Abs(platform.transform.lossyScale.y) * 0.5f;

        if (Mathf.Abs(leftWp.y + topOff - leftY) > 0.2f || Mathf.Abs((leftWp.x - halfW) - leftShoreEndX) > 0.2f)
        {
            throw new InvalidOperationException(label + " west stop not flush.");
        }
        if (Mathf.Abs(rightWp.y + topOff - rightY) > 0.2f || Mathf.Abs((rightWp.x + halfW) - rightShoreStartX) > 0.2f)
        {
            throw new InvalidOperationException(label + " east stop not flush.");
        }
    }

    private static void AssertSawClear(string label, float sx, float sy, float tx, float ty, float sawX, float sawY, float moveSpeed, float jumpForce, float gravity, float dt, float halfWidth, float playerHeight)
    {
        const float sawHalfW = 2.1451335f * 0.5f;
        const float sawHalfH = 2.164402f * 0.5f;
        const float sawOx = -0.006048918f;
        const float sawOy = 0.020611525f;

        int clear = 0;
        for (int i = -10; i <= 15; i++)
        {
            float offset = i * 0.1f;
            float vy = jumpForce;
            float x = sx + offset;
            float y = sy;
            float prevY = sy;
            bool hit = false;
            bool landed = false;
            for (int step = 0; step < 220; step++)
            {
                vy += gravity * dt;
                y += vy * dt;
                x += moveSpeed * dt;
                float scx = sawX + sawOx;
                float scy = sawY + sawOy;
                if (x + halfWidth > scx - sawHalfW && x - halfWidth < scx + sawHalfW &&
                    y + playerHeight > scy - sawHalfH && y < scy + sawHalfH)
                {
                    hit = true;
                    break;
                }
                if (prevY >= ty && y < ty && x + halfWidth > tx)
                {
                    landed = true;
                    break;
                }
                prevY = y;
            }
            if (landed && !hit) clear++;
        }
        if (clear < 12)
        {
            throw new InvalidOperationException("Chasm saw on " + label + " left only " + clear + "/26 clear offsets.");
        }
    }

    private static void AssertJump(float startX, float startY, float targetStartX, float targetSurfaceY, float moveSpeed, float jumpForce, float gravity, float dt, float halfWidth, string label)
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

    private static void AssertJumpLeft(float startX, float startY, float targetEndX, float targetSurfaceY, float moveSpeed, float jumpForce, float gravity, float dt, float halfWidth, string label)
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
        collider.size = new Vector2(0.95f, 0.95f);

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
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CasualGameBGM05/BGM_07.wav");
        if (clip == null)
        {
            throw new InvalidOperationException("Missing unique Level 7 fortress march BGM_07.wav");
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
        var level7 = new EditorBuildSettingsScene(OutputScenePath, true);
        if (endScreenIndex >= 0)
        {
            scenes.Insert(endScreenIndex, level7);
        }
        else
        {
            scenes.Add(level7);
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
        public Ledge WheatNook, Gatehouse, OuterMoatLedge, BarbicanCourt, BarbicanApron, BarbicanGate, MoatIsland;
        public Ledge WatchtowerBase, WatchtowerBalcony, WatchtowerCrown, SnailBastion, RampartRun, BastionCheckpoint;
        public Ledge AbyssRelayA, AbyssRelayB, GauntletBridge, CitadelGate;
        public Ledge KeepApproach, KeepLanding, TomeVault, SummitWalk, TryzubSummit;

        public Ledge[] AllLedges => new[]
        {
            WheatNook, Gatehouse, OuterMoatLedge, BarbicanCourt, BarbicanApron, BarbicanGate, MoatIsland,
            WatchtowerBase, WatchtowerBalcony, WatchtowerCrown, SnailBastion, RampartRun, BastionCheckpoint,
            AbyssRelayA, AbyssRelayB, GauntletBridge, CitadelGate,
            KeepApproach, KeepLanding, TomeVault, SummitWalk, TryzubSummit
        };
    }
}
