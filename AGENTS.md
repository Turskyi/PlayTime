# Agent Guidelines

- **Do it yourself:** Do not ask the user to perform steps you can safely
  execute yourself (for example: running builds, regenerating Unity scenes in
  batch mode, running tests or verification scripts, or restarting an app to
  release a lock when safe to do so). Only hand off steps that genuinely require
  human input, credentials, hardware, or interactive playtesting/judgment.
- **NEVER COMMIT ANYTHING!!!!!** Do not run `git commit` or automatically commit changes unless the user explicitly asks you to do so.
- **Preserve baseline scenes:** Keep `Start Screen`, `Level 1`, `Level 2`, `Level 3`,
  and `End Screen` untouched unless the user explicitly asks to modify them.
- **Absolute Human Uniqueness Rule:** Zero duplication of platforming structures,
  layout flow, or mechanics. From a human player's perspective, every new level
  must feel as distinct, creative, and unique from prior levels as Level 3 was
  from Level 2 and Level 1. Changing numerical coordinates or sprite tint colors
  on a cloned level structure is strictly forbidden.
- **Unity scene safety:** When rebuilding scenes via C# Editor scripts in batch
  mode, close Unity cleanly (never force-kill unless hung), confirm
  `Temp/UnityLockfile` is gone, inspect the batch log for errors, and reopen the
  project if the user was working in it.

---

## Project Facts (verify against the code if anything looks stale)

(The detailed notes below were added after building Level 4; trim older entries
if the file approaches its 200-line cap.)

**Physics & jump windows** (`PlayerMovement`: `moveSpeed=7`, `jumpForce=14`;
`Physics2D.gravity.y * gravityScale` with gravity scale 3 = `-29.43`; `dt=0.02`;
player `BoxCollider2D` 1.074 x 1.586; hold jump; releasing cuts vy in half):
- Certified held-jump windows (takeoff offsets -1.0..+1.5 from an edge):
  rise 2 -> gap 3.2..4.8; rise 1 -> gap 2.5..5.5; rise 0 -> gap <= 6.1.
- Max rise 3.33; **rise 3 is not practically feasible** for late takeoffs.
- **A ledge sitting in the x-range of a jump arc must clear >= 5 units above the
takeoff surface** (arc apex 3.33 + player height 1.59). Tight zig-zag ladders and
stacked overhangs get blocked by the target-above; that is not a level bug, it is physics.
- Tilemap grounds need `CompositeCollider2D` (`usedByComposite = true`) on the
`Ground` layer or tile seams snag the player.

**Moving platforms** (`Moving Platform.prefab`, `WaypointFollower`):
- Prefab solid `BoxCollider2D` is 2.0 wide, `offset.y = -0.035602927`, height
`0.17957377`; prefab body is 2 units wide. Scale X=2 for a 4-wide platform.
- `WaypointFollower` reverses when `Vector2.Distance < 0.1` of a waypoint, so a
platform reaches about `wp.y - 0.1` at the top and `wp.y + 0.1` at the bottom.
For a flush peak: `upperWpY = surfaceY - PlatformTopOffset + 0.1`. For a flush
lower stop: `lowerWpY = surfaceY - PlatformTopOffset - 0.1`.
- Horizontal ferries: the turnaround offset applies in X (waypoint y fixes the
platform top exactly). Board/step by walking when the edge is within ~0.1 of the shore.
- `WaypointFollower` supports any waypoint count -> use diagonal lifts (2 waypoints)
liberally; they are unused in L1-L3.

**Hazards / prefabs**
- `Saw.prefab` collider ~2.145 x 2.164, placed in chasms ~1.5-3 units below the
arc; centered in the chasm (not intersecting ledges).
- `Spikes.prefab` collider ~0.840 x 0.354; place on a wide ledge with side margin,
and validate a jump that clears them and still lands.
- `PlayerLife` kills on tag `Trap` or a name containing `Spike`/`Saw`/`Trap`.
- Flying hazards: build an eagle from
`Assets/SunnyLand Artwork/Sprites/Enemies/eagle/eagle-attack-1.png` (reimport as
Single, 32 PPU), `SpriteRenderer` + `BoxCollider2D` (not trigger) +
`EnemyController` with `isFlying=true`, `waypoints` = two transforms. Player takes
`TakeDamage` on touch and can stomp it.

**Assets & imports**
- Terrain tiles: `Assets/Pixel Adventure 1/Assets/Terrain/Tiles/Terrain (16x16) 1_N.asset`.
Green grass-topped set: tops 0/1/2 (+corner variants 3/4), middle 18-20, bottom 36-38;
cyan stone set used by Level 3: 96-98 / 114-118 / 132-134. Set `Tile.colliderType =
Grid`.
- Background tile assets only exist for `Blue`, `Pink`, `Yellow` (`Background/Tiles/*_0..15`).
No Green/Brown slice set: tint tiles via `Tilemap.SetTileFlags(cell, TileFlags.None)` +
`SetColor(cell, ...)` (`TilemapRenderer` has no color property).
- `Level4Art/`: `InuksukLandmark.png`, `SunflowerGlade.png`, `SecretTome.png`,
`BaconPancake.png`, `WavingSnail.png`; import as Single sprite at 32 PPU.
- BGM tracks: `Assets/CasualGameBGM05/BGM_01..04.wav`. Each level references a GUID;
Level 4 should keep `BGM_04.wav`. Audio node pattern: `AudioSource` (playOnAwake,
loop, `spatialBlend=0`).
- Template scene is `Assets/Scenes/Level 2.unity`; it has root objects `Player`,
`Main Camera`, `Canvas`, `EventSystem`. Keep those, destroy the rest.
- `RetroHUD`/`worldText` does NOT exist in the Level 2 template, so `SetWorldName` is
a no-op (same as Level 3).
- Camera: template camera preserved; set orthographic + `backgroundColor`; attach
`CameraController` with `player` ref. Ortho size is ~5 (10 units tall).

**Scene build/verify workflow**
- Unity binary: `/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents/MacOS/Unity`.
- Run: `Unity -batchmode -nographics -quit -projectpath "$PWD" -executeMethod
  Level4Builder.GenerateLevel4 -logFile /tmp/<name>.log`; then grep the log for
  `error CS|Exception|Created Level|<verify message>`.
- A stale `Temp/UnityLockfile` often remains after a `-batchmode` exit. Confirm no
  `Unity.app` process and no `lsof` holder, then `rm -f Temp/UnityLockfile` before rerunning.
- Verify-scene-independent: extract tilemap `- first: {x:, y:, z:}` entries and
  `m_Name` from the saved `.unity` with a small Python YAML splitter to check
  the exact geometry; prefab instances appear as `PrefabInstance` (`--- !u!1001`),
  not under GameObject `m_Name`.
- `EditorBuildSettings.asset` may already list Level 4 (a prior pass added it);
  confirm the scene GUID in `Assets/Scenes/Level 4.unity.meta` matches before editing.
- Version bumps: `ProjectSettings.asset` `bundleVersion`, `buildNumber.Standalone`,
  `AndroidBundleVersionCode` (HEAD may lag the working-tree bump; increment the
  working value).
- `Level5Builder.cs` + `Assets/Scenes/Level 5.unity` (Trypillian Sun Temple) exist:
  no saws; hazards are Trypillian Sun-Blades (`SunBladeSpin`, tag `Trap`, trigger
  1.9x1.9) and Crumbling Clay slabs (`CrumblingClay`, collapses 1s after contact,
  layer `Ground`, 11 slabs). Gold-clay terrain set: 51-53/70-72/87-89; emblems
  104-105/122-123. `Level5Art/` = TrypillianSunAltar, GoldenClayPillar,
  CrumblingClayPlatform, SunBlade. BGM `BGM_05.wav` (unique track, composed via
  `Tools/compose_bgm05.py`; L1=BGM_03, L2=BGM_02, L3=BGM_01, L4=BGM_04). Route: SunGate(-4..10) ..
  SunAltar(178..190) .. TomeDais(194..201), ferry from AltarLanding(134..142)
  to AltarRoof(146..154). Finish routes Level 4->5->End Screen; version 1.1.9.
- `Level6Builder.cs` + `Assets/Scenes/Level 6.unity` (Dnipro Glacial Abysses) exist:
  4-act plunging/rising frozen canyon (`x=[-11..340]`, span 351 >3x L1-L4), sky `#1e3a4c`,
  granite tiles 56-58/76-77/90-91 (+78/92 odd edge), 14 `SlipperyIce` slabs (`PlayerMovement`
  checks grounded collider for `SlipperyIce`; zero change in L1-L5), 12 `FallingIcicle` traps
  (telegraph 0.38s, anti-coast trigger 5.6u), 9 animated `Vulture` patrols (`vulture1.controller`),
  6 fast ice-floes incl. counter-phase twin ferries & 4-WP diamond circuit, 3 checkpoints.
  `Level6Art/` = FrozenInuksuk, DniproIceArch, IceBaconPancake, SlipperyIceSlab, FallingIcicle,
  FrostSecretTome, FrostWavingSnail. BGM `BGM_06.wav` (`Tools/compose_bgm06.py`).
  Finish routes Level 5->6->End Screen; version 1.2.0 (build 21).
- `Level7Builder.cs` + `Assets/Scenes/Level 7.unity` (Prairie Shield Citadel) exist:
  4-act fortress (`x=[-10..366]`, span 376), sky `#3b261e`, bronze-granite tiles 10-12/27/30
  (+brass trim 14-16), 3 riveted wall-bounce chimneys (`WallBounceSurface`, opt-in in
  `PlayerMovement`, zero change in L1-L6), 6 counter-phase moving saws (3 double arrays) +
  7 chasm saws + 6 spikes, 7 high-speed platforms (4.6-5.6 u/s, incl. diagonal descent),
  9 animated `Bear`/`Bat` guards, 3 checkpoints. `Level7Art/` = GraniteShieldTower,
  TryzubFlagpole, PrairieWheatBanner, PrairieBaconPancake, CitadelSecretTome, CitadelWavingSnail,
  WallBouncePanel. BGM `BGM_07.wav` (`Tools/compose_bgm07.py`).
  Finish routes Level 6->7->End Screen; version 1.2.1 (build 22).
- `Level8Builder.cs` + `Assets/Scenes/Level 8.unity` (Cosmic Aurora Citadel — Finale) exist:
  4-act celestial citadel (`x=[-12..396]`, span 408), sky `#13102b` + starfield/aurora curtains,
  gilded riveted plates 110-112/128-130/141-142 (+spiral emblems 49-50/68-69),
  6 `AuroraBouncePad` launchers, 6 out-of-phase `StarlightPhasePlatform` bridges,
  5 `CometPendulum` traps (12-13/24 clear windows), diagonal + 4-WP orbit cosmic lifts,
  10 unused animated `Dino`/`Slimer`/`Eagle Dive Attack` guards, 3-HP `AuroraSentinelBoss`
  (Astral Knyaz) gating the `Aurora Gate Barrier`, `FinalHeroCrown`, 48 gems, 3 pancakes,
  secret tome, hidden waving snail, 3 checkpoints. `Level8Art/` (16 sprites,
  `Tools/generate_level8_art.py`), BGM `BGM_08.wav` (`Tools/compose_bgm08.py`).
  Note: in Unity 2022.3 batchmode, cycle `tileCol.usedByComposite` + `ProcessTilemapChanges()`
  before `CompositeCollider2D.GenerateGeometry()` or row `y=0` can be deferred.
  Finish routes Level 7->8->End Screen; version 1.2.2 (build 23).
- `Finish.cs` routing branches on `SceneManager.GetActiveScene().name`; keep the
  `Level N` -> `Level N+1` -> `End Screen` chain.
- Do not commit or `git add` unless asked; the working tree may already contain
  pre-staged changes from past sessions — leave unrelated ones alone.

---

# This file should never exceed 200 lines of code, meaning, this line should never be below line number 200. This rule should be always the last one, so we could check that it does not go bellow line 200. If we need to add something to this file, we simply have to remove something less critical.
