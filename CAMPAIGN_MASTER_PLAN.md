# Campaign Master Plan: The Parallel Realm of Dim

## 1. Lore, World Setting & Artistic Vision

This game takes place in a **parallel homage universe** inspired by animated fantasy cartoons like *Adventure Time* (specifically the parallel universe concept of *Fionna and Cake*):

* **Main Hero:** **Dim** (a brave pixel hero, short for Dmytro).
* **The Setting:** Not the Land of Ooo, and not Fionna's city, but a mystical, whimsical realm of floating sky islands, ancient sun temples, crystal caverns, and enchanted mountain forests infused with **Ukrainian and Canadian cultural semantics and folklore**:
  * **Ukrainian Cultural Semantics:** Pysanka (Easter egg) Sun Compasses, Trypillian solar temple pillars, Carpathian Pine Peaks, Dnipro River Glaciers, Bandura chimes, Sunflower Glades, Tryzub Hero Flags.
  * **Canadian Cultural Semantics:** Maple-Aurora skies, Rocky Mountain Ledges, Prairie Horizon Caverns, Great Shield Granite Towers, Inuksuk landmarks, Beaver-Dam floating log platforms.
  * **Whimsical Adventure Vibe:** Playful enemy stomping, floating retro text popups (*"MATHEMATICAL!"*, *"ALGEBRAIC!"*, *"РОМБІЧНО!"*), secret waving snails, bacon pancakes, and crystal gems.

---

## 2. Campaign Progression Roadmap

The campaign builds incrementally **one level at a time**, preserving all baseline levels as untouchable "Pilot Episodes".

```
┌─────────────────┐      ┌─────────────────┐      ┌─────────────────┐
│  Start Screen   │ ───> │     Level 1     │ ───> │     Level 2     │
└─────────────────┘      │ (Grassland POC) │      │  (Pink Cake)    │
                         └─────────────────┘      └─────────────────┘
                                                           │
┌─────────────────┐      ┌─────────────────┐      ┌────────▼────────┐
│     Level 5     │ <─── │     Level 4     │ <─── │     Level 3     │
│ (Trypillian Sun)│      │(Carpathian Pines│      │ (Maple-Aurora)  │
└────────┬────────┘      └─────────────────┘      └─────────────────┘
         │
┌────────▼────────┐      ┌─────────────────┐      ┌─────────────────┐
│     Level 6     │ ───> │     Level 7     │ ───> │     Level 8     │
│ (Dnipro Glacier)│      │(Prairie Citadel)│      │ (Cosmic Aurora) │
└─────────────────┘      └─────────────────┘      └────────┬────────┘
                                                           │
                                                  ┌────────▼────────┐
                                                  │   End Screen    │
                                                  └─────────────────┘
```

---

## 3. Level Specs & Cultural Semantics

### Baseline "Pilot Episodes" (Untouchable)
* **`Start Screen`**: Title screen with start button.
* **`Level 1` (Grasslands Pilot)**: Green grassland terrain, saws, spikes, original BGM.
* **`Level 2` (Pink Cake Pilot)**: Pink cake terrain, moving platforms, original BGM.

---

### Level 3: Maple-Aurora Cavern (Completed & Released)
* **Theme:** Deep underground crystal cavern illuminated by Canadian Maple-Aurora lights (`#1b3240` sky).
* **Cultural Landmarks:** Pysanka Compass landmark and Bacon Pancake health pickup.
* **Mechanics:** Recessed crystal emblems, moving Crystal Lift over spike chasms, saw traps.
* **BGM:** Cavern chiptune melody.

---

### Level 4: Carpathian Pine Ledges (Completed & Built)
* **Theme:** High-altitude mountain pine forest overlooking misty Ukrainian Carpathian peaks (`#1a382b` deep forest sky).
* **Cultural Landmarks:** Inuksuk stone landmark, Sunflower glade, and Carpathian log platforms.
* **Mechanics:** Steep vertical staircase climbs, swaying log platforms over deep spike chasms, flying eagle hazards, and a hidden Waving Snail in a pine hollow.
* **BGM:** Upbeat folk-chiptune melody (`BGM_02.wav`).

---

### Level 5: Trypillian Sun Temple (Completed & Released)
* **Theme:** Ancient sun-worshiping temple ruins with golden clay pillars and Trypillian solar motifs (`#42291a` warm amber sky).
* **Cultural Landmarks:** Trypillian Sun Altar and Secret Tome containing ancient wisdom.
* **Mechanics:** Rotating sun-blade traps, crumbling clay platforms that collapse 1s after contact, and Pysanka compass checkpoint.
* **BGM:** Mystic ancient temple chiptune.

---

### Level 6: Dnipro Glacial Abysses (Completed & Released)
* **Theme:** Frozen glacial canyon inspired by northern Canadian shield ice and winter Dnipro river iceflows (`#1e3a4c` glacial ice sky).
* **Cultural Landmarks:** Frozen Inuksuk landmark and Ice-crystal Bacon Pancake.
* **Mechanics:** Slippery ice platform physics (`SlipperyIce.cs`), falling icicles (`FallingIcicle.cs`), fast moving ice-floe lifts, flying vulture enemies.
* **BGM:** Custom Frost chiptune melody (`compose_bgm06.py`).

---

### Level 7: Prairie Shield Citadel (Completed & Released)
* **Theme:** Massive granite fortress towering over golden Canadian prairie fields and Ukrainian wheatlands (`#3b261e` warm granite sky).
* **Cultural Landmarks:** Great Shield Granite Towers and Tryzub Hero Flagpole.
* **Mechanics:** Wall-bounce surfaces (`WallBounceSurface.cs`), high-speed moving platform gauntlets, double saw arrays, wall-bounce gaps, and bacon pancake health stations.
* **BGM:** Heroic fortress march chiptune (`compose_bgm07.py`).

---

### Level 8: Cosmic Aurora Citadel (Final Victory)
* **Theme:** Celestial floating castle in the starlit aurora sky (`#13102b` cosmic night sky).
* **Cultural Landmarks:** Cosmic Pysanka Sun Altar and Final Hero Crown.
* **Mechanics:** Multi-tiered citadel platforms, boss encounter, all 4 secret collectibles (Gems, Pancake, Secret Tome, Waving Snail), leading to the final flagpole victory transition to `End Screen`.
* **BGM:** Epic final boss & victory theme.

---

## 4. Incremental Build Rules & Testing Protocol

1. **Build One Level at a Time (Expanded Scope for 5+):**
   - Create a dedicated C# Editor Builder script for the target level.
   - **Twice the Scale & High Challenge Density (Levels 6+):** All future levels must be approximately **twice as large/long** with **high challenge density**—no level should be beatable simply by holding run and jumping. They must require active reflex timing, complex obstacle dodging, and multi-layered platforming combinations.
   - **New Hazard Variety:** Avoid overusing rotating saws; introduce new region-specific environmental obstacles (e.g., Trypillian sun-blades, frost icicles, falling debris).
   - Generate scene geometry, tilemaps, hazards, audio links, and collectibles programmatically in batch mode.
   - **Absolute Human Uniqueness Rule:** Zero duplication of platforming structures, layout flow, or mechanics. From a human player's perspective, every new level must feel as distinct, creative, and unique from prior levels as Level 3 was from Level 2 and Level 1. Changing numerical coordinates or sprite tint colors on a cloned level structure is strictly forbidden.
2. **Automated & In-Editor Verification:**
   - Run jump/hazard clearance validation and ground-contact simulation.
   - Verify that `Start Screen`, `Level 1`, `Level 2`, `Level 3`, and `End Screen` remain 100% untouched (`git diff --name-only`).
   - Ensure clean scene routing in `Finish.cs` and build indexing in `EditorBuildSettings.asset`.
3. **Bump Version & Release:**
   - Increment `bundleVersion` and `buildNumber` in `ProjectSettings.asset`.
   - Perform local Xcode run & smoke test before uploading to TestFlight.
