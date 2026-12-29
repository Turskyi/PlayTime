# AI Task Ticket & Prompt: Procedural 2D Campaign Expansion for Unity

## Background & Context

* **Project:** *Play Time: Dim's Adventure* (Unity 2D Platformer)
* **Previous Model / Assistant Environment:** Gemini 1.5 Pro / 3.6 / IDE Agent
  in Android Studio & Unity
* **Current State:** The project is a working Proof of Concept (POC) published
  on TestFlight and macOS App Store. The original "Pilot Episode" consists of:
    1. `Start Screen`
    2. `Level 1` (First Level - Green Grassland theme, custom platforms,
       specific hazard layout and BGM)
    3. `Level 2` (Second Level - Pink/Cake theme, completely different platform
       geometry, distinct hazard layout and BGM)
    4. `End Screen`

---

## Technical Analysis of Previous Failure

The previous AI assistant failed to turn this POC into a full campaign due to
the following technical limitations:

1. **Unity YAML Scene Complexity:** Unity `.unity` scene files serialize complex
   object hierarchies, Tilemap grid matrices, and asset GUID references. The
   previous AI attempted to duplicate existing scene YAML files and apply
   geometric coordinate offsets, resulting in redundant visual layouts rather
   than genuinely new level design.
2. **Lack of Asset & Audio Pairing:** A real 2D platformer level requires
   distinct platforming jump arcs, unique hazard placement density, custom
   background artwork, and dedicated audio tracks (BGM). Superficially copying
   `Level 2` across new scene files failed to create the level of artistic and
   structural variation seen between `Level 1` and `Level 2`.
3. **No Quantitative Physics or Hitbox Simulation:** Even after switching to a
   C# Editor builder (`Assets/Editor/Level3Builder.cs`), the previous AI only
   validated static tile gaps/rises and start-ground contact
   (`VerifyStartGroundContact`) without simulating Unity's actual physics
   (`Fixed Timestep = 0.02`, gravity `-9.81 * 3`, `moveSpeed = 7`,
   `jumpForce = 14`, player `BoxCollider2D` `1.074 × 1.586`), script logic
   (`WaypointFollower`'s `0.1f` reversal radius), or prefab hitbox bounds. In
   `Level 3`, this left:
    - `Crystal Lift` turning around at `y = 13.6` (`2.35` units below
      `PostLift.SurfaceY = 16.0`), causing right-edge jumps to hit the island's
      side wall.
    - Both `Saw.prefab` traps (`2.145 × 2.164` collider) placed at
      `SurfaceY + 1.35`, shrinking the valid takeoff window to **0.14 units (~20
      ms — one physics frame)**.
    - A tight landing margin past the balcony spikes.
4. **Uninspected Spritesheets & Missing Asset Wiring:** The previous AI placed
   `Terrain (16x16) 1_99` and `1_100` floating at `TopTileY + 3` without viewing
   `Terrain (16x16) 1.png`; those tiles are actually the top half of a recessed
   `2×2` stone interior emblem (`99/100` + `117/118`), creating floating blocks.
   It also imported `PysankaCompass.png` without placing it in the scene, and
   called `SetWorldName("MAPLE AURORA")` against a `worldText` reference that
   does not exist in the `Level 2` template.
5. **Unmerged Tilemap Colliders (Invisible Stoppers):** Creating ground tilemaps
   with `TilemapCollider2D.usedByComposite = false` (no `CompositeCollider2D`)
   exposes internal box edges between adjacent tiles, which can snag a sliding
   box-shaped player on flat ground.
6. **Incomplete Edit → Rebuild → Verify Loop:** Editing a C# generator script
   alone leaves the existing `.unity` scene stale on disk. Without managing
   Unity's lockfile (`Temp/UnityLockfile`), executing `-batchmode`, checking the
   log for errors, and verifying the serialized scene output, changes never take
   effect in Play Mode.

---

## Required Tools & Workflow to Complete This Work

To reliably generate, fix, and verify new campaign levels without breaking the
baseline scenes, the AI needs access to:

1. **Workspace File Read / Search / Edit Tools:** To read gameplay scripts
   (`PlayerMovement`, `WaypointFollower`, `ItemCollector`, `SecretSnail`,
   `Finish`), prefabs (`Moving Platform`, `Saw`, `Spikes`), `ProjectSettings`
   (`Physics2DSettings`, `TimeManager`, `TagManager`, `EditorBuildSettings`),
   and existing Editor scripts before changing anything.
2. **Image Inspection (Multimodal Vision):** To inspect actual spritesheets
   (`Terrain (16x16) 1.png`), custom art (`Assets/Level3Art/*.png`), and Play
   Mode screenshots directly so tiles and props are placed semantically rather
   than guessed by tile index.
3. **Shell + Scripting Runtime (e.g., Python 3):** To parse `.unity`, `.prefab`,
   and `.meta` YAML files (GUIDs, collider offsets/sizes, tile coordinates),
   simulate `dt = 0.02` jump arcs and hazard overlaps across takeoff windows,
   and confirm the rebuilt scene coordinates match expectations.
4. **Unity Editor CLI (`2022.3.62f3` in `-batchmode`):** With
   `-nographics -quit -executeMethod <Class.Method> -logFile <path>`, plus
   process/lockfile checks (clean quit if open, confirm `Temp/UnityLockfile` is
   gone, inspect the batch log, reopen the project afterward) so Unity itself
   serializes valid `.unity` files.
5. **Unity C# Editor APIs (`UnityEditor`):** `EditorSceneManager`,
   `PrefabUtility`, `SerializedObject`, `Tilemap`, and `CompositeCollider2D`
   (recommended to eliminate tile-seam snags) paired with automated in-editor
   checks (route-clearance simulation + start-ground contact) run on every
   build.
6. **Git CLI:** To verify `Start Screen`, `Level 1`, `Level 2`, and `End Screen`
   remain untouched (`git diff --name-only`).
7. **Human Play Mode Testing:** Required as the final step for game feel,
   pacing,
   and edge-case physics quirks (such as invisible tilemap seam stoppers) that
   simplified offline simulations do not fully capture.

---

## Strict Rules & Non-Negotiable Constraints

1. **The "Pilot Episode" Rule (Do NOT Touch Working Base):**
    - `Start Screen`, `Level 1` (First Level), and `Level 2` (Second Level) must
      remain **100% untouched and preserved** exactly as they exist in the
      working POC.
    - All new work must be built strictly on top of these existing assets
      without breaking or modifying the working baseline.

2. **The "Zero Duplication & Human Uniqueness" Requirement:**
    - From a human player's perspective, every new level MUST feel as completely distinct, creative, and unique from prior levels as Level 3 was from Level 2 and Level 1.
    - **ABSOLUTELY ZERO STRUCTURAL DUPLICATION:** Shifting numerical coordinates, scaling platform widths, or recoloring background tiles on a cloned level structure is strictly forbidden.
    - Every new level must introduce new platforming geometries, new jump arc flows, distinct hazard arrangements, unique landmarks, and a unique background music track.

3. **Required Level Elements for Every New Stage:**
    - **Unique Platforming Geometry:** Distinct jump distances, vertical climbs,
      floating islands, or crumbling ledges.
    - **Unique Hazard & Obstacle Placements:** Saws, spikes, and moving platform
      gauntlets styled for that specific level.
    - **Unique Audio & Visual Atmosphere:** Distinct background art themes and
      audio tracks.
    - **Collectibles & Easter Eggs:** Gems, Bacon Pancakes, Secret Tomes, and
      hidden Waving Snails.

---

## Mandatory AI Self-Assessment Challenge

> **BEFORE YOU BEGIN ANY WORK OR MODIFY ANY FILES, YOU MUST ANSWER THIS
QUESTION:**
>
> *"Do you (the AI model) have the technical capability to programmatically
generate or write 100% unique, fully functional Unity scene YAML files (or C#
Editor Level Generator scripts) that produce genuinely distinct 2D level
geometries, unique tilemaps, varied jump challenges, and distinct
audio/background pairings WITHOUT duplicating existing scene files or breaking
working baseline scenes?"*

* **If YES:** State your technical strategy clearly, confirm that you will
  preserve `Level 1` and `Level 2` as untouchable baselines, and proceed with
  generating the new campaign levels.
* **If NO (or uncertain):** State your limitations explicitly upfront and **DO
  NOT ATTEMPT THE TASK**.
