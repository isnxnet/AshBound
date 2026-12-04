# Development progress

## Visual Benchmark

Added a separate playable Cellblock scene with five adjustable looks, an HDR shrine, masked normal-mapped lighting, a ripple reflection, animated fog and lighting, and combat samples. Game View inspection prompted a second pass on actor visibility and mist edges. The default light texture scale remains 0.50 after testing 0.50, 0.75, and 1.00. See the [Inspector guide](VISUAL_BENCHMARK.md) and [test report](TEST_REPORT.md).

## 2026-12-03 · Milestone 11

Added foot-anchored crouching, single-press platform drops, two low stone passages, and a 0.7-second warning before ordinary enemies materialize. The Wandering Trader now animates inside a stable counter group. Warden attacks use the weapon poses, ground effects, and targeted warnings. Hammer, chain, charge, and leap damage reach were narrowed individually. Chainwell's spawn positions follow the current height of its raised perch.

The F6 panel supports player, equipment, relic, room, enemy, and Warden testing, with outlines for colliders and damage queries. Test actions use isolated practice progression. See the [developer guide](DEVELOPER_TOOLS.md) and [test report](TEST_REPORT.md).

## 2026-12-03 · Milestone 10

Added the title and pause flows, local settings and profiles, and versioned safe-room saving with Continue. New Game opens the actual Sanctuary Hall. The merchant now uses stable sprite pivots and a foreground counter. Refined the existing lighting, muted background haze, environmental motion, pixel motes, and secondary combat effects using original project art. The Windows build resumed the same Level 1-5 run across process restarts and kept the confirmed window size. All 101 Unity tests passed. Local evidence includes before-and-after room captures and a Trader animation preview. See [application and saves](APPLICATION.md), [art bible](ART_BIBLE.md), and [test evidence](TEST_REPORT.md).

## 2026-12-03 · Milestone 9.5

Implemented 17 advanced combat rooms and six seeded mirrors in the Forgotten Prison. Added one-way iron, timber, and suspended decks, per-deck drop-through, physical masonry silhouettes, geometry-aware encounters, vertical camera tracking and discovered minimap footprints. The editor room preview uses the regular dungeon’s terrain, transitions, enemies and reward logic.

All 23 geometry assets passed the doorway-to-encounter round-trip check. Live preview loaded and cleared every new asset using scripted enemy defeats. The three starting weapons each cleared the Tower in a controlled live Editor check with fixed player and enemy positions and no relics. See [room authoring](DUNGEON_ROOMS.md) and [test evidence](TEST_REPORT.md) for the seed, physics and performance coverage. Unity passed 19 Edit Mode and 76 Play Mode tests. The Windows test build is in `Builds/Milestone9.5` and the Game View captures are in `Builds/RoomPreviews`. Unassisted full runs across multiple weapons and inputs remain open.

## Environment and planning

- Preserved the existing Universal 2D project, scenes, template assets, and package versions. The open Editor uses Unity 6000.6.11f1 with URP 17.6.0, the 2D Renderer, Input System 1.20.1, Unity Pipeline 1.0.1, and Test Framework 1.8.0.
- Verified CLI 1.0.1 and the live Unity Pipeline connection by querying the Editor, compiling scripts, regenerating scenes and prefabs, running Edit Mode and Play Mode tests, entering Play Mode, capturing Game View frames, and building the standalone Windows prototype.
- Initialized local Git 2.55 and preserved prior checkpoints (`009f735`, `1685f3e`, `77a4e87`).
- Ran local asset generators (`Tools/generate_movement_art.py` and `Tools/generate_combat_assets.py`) with Python 3.15, Pillow, and NumPy. No paid external generation credits were used.

## Movement prototype

The saved `MovementCourse` scene and `AshboundPlayer` prefab support crisp acceleration and deceleration, variable jump height, coyote time, buffered jump input, a double jump, a limited air dash, terrain collision, smooth look-ahead camera following, and checkpoint recovery. All eight movement Play Mode tests pass.

## Combat prototype and polish pass

The `CombatArena` encounter now features:

- **Movement & camera smoothness**: Replaced double pixel-snapping (`CourseCamera` world rounding + `UpscaleRenderTexture`) with URP `PixelPerfectCamera` `GridSnapping.PixelSnapping` (`allowHDR = false`, `allowMSAA = false`) and unscaled smooth look-ahead tracking; synced `transform.position` in `PlayerMotor.ResetAt`; upgraded player art to an 8-frame athletic run cycle, breathing idle, landing compression, directional attack poses, hurt, and death frames driven by `AshboundPlayer.controller`.
- **Responsive sword combat**: Immediate hitbox activation (`0 ms` wind-up), `100 ms` active window, `130 ms` recovery, `250 ms` input buffer surviving hit-stop, 4-frame directional crescent/dome slash sequences, fixed downward pogo hitbox filtering (`bounds.min.y` vs `bounds.center.y`), one-per-swing horizontal recoil with brief momentum preservation, and reliable pogo bounce restoring air jump and air dash.
- **Impact feedback & audio**: URP 2D `SpriteHitFlash` shader via `MaterialPropertyBlock`, directional hit-cross and spark bursts at exact contact points, prioritized non-stacking hit-stop (`38 ms` hit / `48 ms` pogo / `75 ms` kill / `60 ms` player hurt), subtle directional camera impulse + Perlin shake, and a 6-voice pooled `AudioSource` system with 11 synthesized combat cues and subtle pitch jitter.
- **Tactical Prison Guard AI**: Full state machine (`Idle`, `Patrol`, `Alert`, `Approach`, `Position`, `Telegraph`, `Attack`, `Recovery`, `Stagger`, `Dead`) with faster telegraphed attacks (`250–310 ms` anticipation, `110 ms` active lunge, `360 ms` recovery), line-of-sight checks that ignore thin ledge floors below the guard when looking down, platform jumping and intentional ledge drop-off, decelerating directional knockback with 3-hit poise anti-stunlock, and three-guard peer separation with staggered telegraph timing.

See the [test report](TEST_REPORT.md) for verification and [known issues](KNOWN_ISSUES.md) for release gaps.

## Procedural dungeon

`DungeonRun` draws on ten Forgotten Prison room templates to generate floors of eight to eleven rooms. Horizontal gates and upper and lower hatches lead to authored arrivals. Guards lock rooms until defeated. Backtracking preserves health, marks, cleared encounters, and collected supplies. The minimap reveals the current room and its neighbors as the player explores. The Warden’s Chamber ends the floor. Completion and death offer new runs, seed replay, and specific seed entry.

The dungeon scene and guard prefab use the current arena's player, camera, enemy animations, and feedback. The original movement and combat development scenes remain available. See [room authoring](DUNGEON_ROOMS.md) and the [test report](TEST_REPORT.md).

## Sanctuary Hall

The build now opens in a safe room with the character pedestal, weapon rack, practice floor, and Forgotten Prison gate. The Exile and Straight Sword are equipped by default. Station panels suspend movement and attack input until dismissed. A short fade opens the next run. Death and completion return to a fresh hall spawn and restore starting health while retaining the selected loadout. See the [hall guide](SANCTUARY_HALL.md) and [test report](TEST_REPORT.md).

## Weapons, equipment, and loot

The Sanctuary rack offers the Straight Sword, Greatsword, and Magic Staff, with a self-resetting training target. Dungeon runs support two carried weapons and shared attack recovery across swaps. Combat and vault chests can reveal physical weapons, with chest results and discarded weapons stored in room state. Returning to the hall restores the selected starting weapon. See [weapon authoring and balance](WEAPONS_AND_LOOT.md).

All 47 Unity tests passed, including scripted floor clears with each weapon. The Windows x64 build at `Builds/Sanctuary/Ashbound.exe` passed startup. See the [test report](TEST_REPORT.md) for the live inspection and remaining playtest checks.

## Milestone 4.5 gameplay refinement

The baseline Play Mode audit identified a lost swap input during a swing, overlapping gate messages on arrival, a pickup card covering the player, and chests that vanished on opening. Source review also found that horizontal melee overlaps ignored intervening terrain, guard sight memory tracked the live position, and idle facing pulled the camera sideways.

The pass prioritized input and combat fairness, then encounter pacing and reward clarity. Weapon swaps queue until the swing closes, horizontal melee stops at terrain, and guards investigate a brief last-known position. Mid-route refuge placement and a bias toward lighter opening encounters vary the pacing. Chests open in place, remain open when revisited, and show reward-specific sparks. A top-center inspection card and new pickup, equip, and landing cues keep feedback readable. Prison bays now have subtle parallax and lantern halos. The camera look-ahead follows movement input and can scale impact shake.

The original Straight Sword timings, movement data, weapon identities, and ten room templates carry forward. The redesigned bonus weights reduce extra marks from 22.5% to 12.5%, with base supplies alone at 10%. Consecutive generated weapon rewards alternate when an eligible replacement exists. See [verification](TEST_REPORT.md), [known issues](KNOWN_ISSUES.md), and the [weapons guide](WEAPONS_AND_LOOT.md).

## Milestone 5 relics and synergies

Eight passive relics now bind from dungeon chests, with a guaranteed relic alongside the Vault weapon. The run keeps relic inventory, health modifiers, and room reservation state. Damage receipts retain ownership and explicit permissions for burn, fragments, phantoms, lightning, shockwaves, frost, and kill-based healing. The Sanctuary and dungeon expose a developer test panel, and the normal run has a compact relic strip and inspection interface. See [relic tuning and compatibility](RELICS.md).

All 56 Unity tests passed, and the Windows x64 standalone passed startup. The loot simulation and scripted full runs are recorded in the [test report](TEST_REPORT.md).

## Milestone 6 enemy roster and encounters

The Forgotten Prison now supports six enemy roles and 16 room-specific formations. The existing Guard is joined by bow, hammer, flask, dive, and arcane attacks. Area warnings and commitment timing give players space to dodge. A separate seeded encounter roll uses spawn compatibility and route depth, including the entry point of optional combat branches. Enemy projectiles and fields use the same health and transient cleanup systems as the rest of combat. [Enemy tuning and authoring](ENEMIES.md)

All 65 Unity tests passed. The Windows x64 build passed startup. See the [test report](TEST_REPORT.md) for the formation matrix, weapon checks, and live inspection.

## Sanctuary startup fix

Unity now opens Sanctuary Hall when initialization finds the project's untouched sample scene. The enemy setup restores the working scene after generating the test arena. The Ashbound menu can open the Hall directly.

## Milestone 7 Warden encounter

The terminal chamber retains its template identity and contains a three-phase Warden, six original attacks, a boss health bar, original art and audio, and a reward cache. The descent seal ends the run after the reward is claimed. The developer lab loads the production assets with weapon, relic, phase, and attack controls. See [the Warden guide](WARDEN.md) and [the test report](TEST_REPORT.md).

## Milestone 8 · Forgotten Prison progression

The game now uses the existing Sanctuary entry for a five-level run. Each generated level has a fresh minimap, a larger combat budget, and two or three optional special rooms as configured. The player keeps health, both weapons, relics, upgrades, and currency across descents. The Warden only appears on 1-5. The optional stations add persistent merchant stock, a premium vault, one relic upgrade per forge, and one healing use per shrine. See [world progression](WORLD_PROGRESSION.md) and [test evidence](TEST_REPORT.md).

## Post-Milestone 8 gameplay balance

Blood Bloom and Blood Bloom+ now heal 1 HP at 10% and 18%. Both Straight Sword horizontal swings reach 1.95 units. Ordinary chests and Vaults award one category per opening. Prison Guard, Iron Sentinel, and Hollow Bat use shared 1-HP contact damage. The [documentation index](README.md) links the current system references and historical records.

## Milestone 9 · Art direction, pixel art, and 2D lighting overhaul

- **Aseprite CLI + Pillow/NumPy pipeline**: Verified `D:\Program Files\Aseprite\Aseprite.exe` (`Aseprite v1.3.18.6-dev`) batch, Lua scripting, RGBA export, and tagged sprite-sheet/JSON export. Built `Tools/ashbound_art/pipeline.py` and five asset generators producing multi-layer `.aseprite` sources in `ArtSource/` and runtime PNGs + `_n.png` normal maps + `_e.png` HDR emission masks in `Assets/_Game/Art/`.
- **URP 2D lighting, normal maps & selective HDR bloom**: Authored `Ashbound/URP/SpriteLitFlash` (full URP 2D Lit + Normals + hit-flash + HDR emission mask support) and `Ashbound/URP/SpriteEmissiveUnlit`, plus `AshboundVolumeProfile.asset` (selective Bloom threshold `1.02`, Vignette `0.24`, Neutral Tonemapping) and `AshboundAtmosphere` / `TorchFlickerLight` / `ParallaxLayer` runtime components.
- **Modular Forgotten Prison environment**: Built a `32 × 32` normal-mapped `Tilemap` tileset (`ModularTerrainBuilder`), two-layer parallax (`parallax_far`, `parallax_mid`), clearance-aware procedural decorations (columns, cell grates, chains, tattered banners, rubble, flickering wall torches, braziers, pixel embers, dust motes), and per-level (1-1 through 1-5) + per-special-room lighting (`RoomAtmosphereBuilder`).
- **Sanctuary Hall, special rooms, actors & VFX**: Overhauled Sanctuary Hall (`Tilemap`, warm braziers, torches, banners, Exile pedestal, rack, gate), special room stations (`trader`, `forge`, `shrine`, `treasure`, `descent`), all player animations (including 4-frame idle, heavy/cast poses), all three weapons, all six enemy archetypes (including grounded death poses and front-layered Guard telegraph), all 18 Warden poses + boss ember aura, combat slashes/sparks, and unified metallic HUD borders (`AshboundUiChrome`).
- **Verification**: All **17 Edit Mode and 72 Play Mode tests (89/89) passed** with zero console errors. A 300-frame Level 1-5 Editor recording averaged **3.49 ms** (median **3.34 ms**, p95 **4.39 ms**, max **16.19 ms**, **286.2 FPS**). See [the test report](TEST_REPORT.md) and [art bible](ART_BIBLE.md).
