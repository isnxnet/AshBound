# Known issues and release gaps

## Visual Benchmark

- Captures and timings cover one Cellblock at 1280 × 720 on the local RTX 3070 Ti. The benchmark still needs standalone GPU profiling, non-integer window sizes, and worst-case combat load checks.
- The water implementation reflects a placed sprite and distorts its texture. Full-scene refraction and reflections need a separate Renderer2D design and performance pass.
- The visual presets are available for authoring. Warden and ordinary enemy warnings still need a playtest under the new palette before broader use.

## Milestone 11 playtest follow-up

- The regression suite and scripted captures cover crouch, stacked drops, spawn timing and room state, generated trader rooms, supplied weapons, and the Warden laboratory. A full unassisted run, a longer evaluation of enemy arrival readability, and a controller pass remain open.
- Runtime debug hitboxes render Physics2D query geometry and collider outlines. Composite polygons can show piece boundaries. One-tick relic areas briefly retain a dashed trace after the query fires. Spawn and interaction marks are data overlays.
- Opening practice from a locked encounter uses the previous safe checkpoint as the recovery point. Practice itself ends when the player returns to the title or Hall.

## Milestone 10 application and visual follow-up

- Checkpoints resume the last completed safe state. Active fights and the Warden chamber have no mid-combat snapshot. Editing a generated layout or changing stable IDs can require a save migration.
- Graphics presets rebuild the room’s decorative effects on room entry. The settings preview applies display modes only in the standalone player.
- Keyboard and mouse bindings are editable, while gamepad controls use the existing mapping. Original music, dedicated sound design, and permanent progression are deferred.
- High/Ultra measurements use the local Editor. Long-session memory, broad monitor and controller coverage, and unassisted full runs remain open.

## Advanced rooms and walkways

- The automated route model verifies conservative single-jump and drop paths between sampled standing positions. It does not exercise every route with real inputs. The live room check used one selected arrival per geometry asset and scripted enemy defeats.
- The three starting weapons were exercised against the Tower encounter with assisted positioning. Full hands-on runs with all three weapons, vertical encounter difficulty on multiple seeds, and dedicated controller testing remain open.
- Frame timings cover four representative rooms in the local Editor Game View. Standalone frame pacing, memory over long sessions and low-end hardware remain unmeasured.

## Current balance observations

- The full-exploration simulation earns an average of 221.03 marks before the Warden and can afford about 3.5 offers at later traders. Ordinary routes, skipped rooms, and earlier healing purchases affect purchasing power.
- Body contact raises the cost of overcommitting at close range. Hands-on runs still need to judge whether the 15% combined chest healing probability and the revised Blood Bloom are enough for players learning later floors.

## Five-level progression

- Test runs use scripted positioning and may protect the player or clear intermediate encounters directly. Unassisted playtests still need to measure the 25–45-minute run target, late-floor pressure, store pricing, drop frequency, controller usability, and the audio mix.
- The economy simulation assumes a player visits every combat room and special room. Actual income and purchasing vary with route choice, health, and equipment.

## The Warden

- Scripted tests use assisted positioning and, for the full-health clears, player damage immunity. Hands-on keyboard and controller runs still need to judge difficulty, weapon balance, fight length, telegraph readability, and the sound mix.
- The Warden has a single armored hurtbox and authored poses. Further animation polish and accessibility tuning are part of the presentation pass.

## Enemy roster and encounters

- Formation tests verify spawn safety, gates, and rewards. Scripted floor clears verify weapon reach and completion. Difficulty, target priority, and audio readability still need hands-on runs across several mixed floors.
- New grounded actors use local floor, wall, and ledge checks. Authored stairs and perches keep them reachable for the player, and the existing Guard supplies longer platform pursuit.

## Relics and synergies

- Scripted runs verified the effect chains and ordinary chest acquisition. Hands-on runs still need to assess how often combinations feel rewarding, the readability of dense fights, and the mix of overlapping cues.
- Relic effects last for the current run. Permanent discovery history, unlocks, and mid-run saving remain outside the current milestone.

## Gameplay refinement

- The three full-floor checks use scripted positioning and damage immunity. Hands-on runs are still needed to assess pressure, pacing, the audio mix, and whether each weapon offers a fair route across difficult seeds.
- The performance capture covers a short Editor encounter. Full-session standalone and lower-spec hardware performance remain unmeasured.

## Weapons, equipment, and loot

- Scripted combat cleared the same seeded floor with each weapon. Hands-on runs across several seeds are still needed to compare weapon difficulty, audio mix, and controller feel.
- Weapon rarity affects loot weighting and display. Weapons have fixed stats, with run passives supplying the additional build behavior.

## Sanctuary Hall

- Selection lives for the current application session. Permanent unlocks and save data are scheduled for later milestones.
- The practice target reports damage and resets after a pause. Production Sanctuary ambience remains a future addition.
- Subjective controller feel and accessibility of the temporary station panels still need hands-on review.

## Movement and combat polish pass

- **Manual interactive playtest**: Automated tests and live Editor Play Mode script runs verified state transitions, frame captures, recoil, knockback, pogo, hit-stop buffering, and guard AI behaviors, and the standalone Windows executable passed a hidden startup smoke test. A human hands-on mouse/keyboard and physical controller playtest is still recommended to evaluate subjective feel, audio volume mix, and multi-guard pressure tuning.
- **Provisional UI & room content**: `CombatHud` uses Unity `OnGUI` overlay panels for health, guard count, and controls; production UI Toolkit / uGUI HUD, pause menu, and screen-shake accessibility toggle remain scheduled for later milestones.

## Dungeon prototype

- Room and reward state lasts for the current run. Seed replay reconstructs the layout and starts with a fresh player and encounters. Mid-run save and resume are pending.
- The current gates use a proximity interaction. The minimap shows a newly discovered room and its exits as the player visits it.
- Scripted traversal exercises gates, stairs, encounters, and end states. Run duration, route balance, audio, and physical controller input still need hands-on playtesting across several floors.

## Milestone 9 visual notes

- **Relic icons & developer scene backdrops**: The eight 32 × 32 relic icons (`Assets/_Game/Art/Relics/`) retain their existing pixel silhouettes alongside the updated `pickup_halo.png` and emissive FX material. `EnemyLab.unity` and `CombatArena.unity` retain their simpler standalone floor/backdrop sprites for isolated developer testing, while `SanctuaryHall.unity`, `DungeonRun.unity` (all five levels and special rooms), and `WardenLab.unity` use the modular `Tilemap`, parallax layers, procedural decorations, and full URP 2D lighting.
- **Standalone & lower-spec profiling**: Frame-time measurements (3.49 ms average / 286.2 FPS) were captured in the Unity Editor on development hardware; standalone player frame pacing across diverse GPUs remains to be profiled.
- **Provisional HUD framework**: HUD panels use unified `AshboundUiChrome` metallic borders over Unity `OnGUI`; full UI Toolkit/uGUI menu rewrite, settings screen, and audio cues remain scheduled for the upcoming Audio, UI, and Progression milestone.

## Version 0.1 acceptance gaps

| Acceptance area | Remaining |
| --- | --- |
| Launch and menus | Build and verify the Version 0.1 release executable, main menu, and entry into a new run. |
| Movement and combat | Playtest and tune all three weapons and relic combinations across complete runs. |
| Dungeon and rewards | Tune Forgotten Prison layouts, relic frequency, and chest rewards through complete playtests. |
| Enemies and end states | Assess mixed encounters and the Warden in unassisted runs, including the victory and defeat screens. |
| Persistence | Persist settings and progression, including invalid-save recovery. |
| Presentation | Complete main/pause menus, music, and audio settings (Milestone 9 completed production pixel art, parallax, VFX, and 2D lighting). |
| Validation and records | Test the full release and maintain the documentation and asset records as features and assets are added. |
