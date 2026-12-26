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

---

## Strict Rules & Non-Negotiable Constraints

1. **The "Pilot Episode" Rule (Do NOT Touch Working Base):**
    - `Start Screen`, `Level 1` (First Level), and `Level 2` (Second Level) must
      remain **100% untouched and preserved** exactly as they exist in the
      working POC.
    - All new work must be built strictly on top of these existing assets
      without breaking or modifying the working baseline.

2. **The "Zero Copy-Paste" Variety Requirement:**
    - Every single new level added to the campaign MUST maintain the **same
      degree of contrast and uniqueness** as exists between `Level 1` and
      `Level 2`.
    - **NO COPY-PASTE:** No duplicated platforming layouts, no recycled
      background art, no identical hazard placements, and no repeated background
      music tracks across new levels.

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
