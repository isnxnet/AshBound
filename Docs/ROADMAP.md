# Development roadmap

Version 0.1 targets one playable character, the Forgotten Prison, 30 primary room templates, three weapons, eight relics, six regular enemies, the Warden, and a 25–45-minute playtest target on Windows.

| Milestone | Deliverable |
| --- | --- |
| 0. Environment and planning | Record Editor, package, Git, and asset tools. Preserve the specification and define acceptance and asset standards. |
| 1. Movement prototype | Test responsive running, variable jump, jump buffer, coyote time, air jump, dash, collision, and the follow camera in the saved movement course. |
| 2. Combat prototype | Add health, damage, inspectable hurtboxes and hitboxes, the straight sword and directional attacks, downward bounce, a test enemy, and hit feedback. |
| 3. Dungeon foundation | Play the seeded Forgotten Prison floor with ten authored templates, optional supplies, persistent encounters, vertical and horizontal gates, and an incremental minimap. |
| Sanctuary Hall | Prepare in a permanent launch hub, inspect the default character and sword, enter the dungeon, and return after death or completion. |
| 4. Weapons, equipment, and loot | Select and practice with three weapons, equip two per run, and find or replace weapons in seeded chest drops. |
| 4.5. Gameplay refinement | Improve input, guard reactions, room pacing, loot feedback, camera, atmosphere, and interface readability across the existing build. |
| 5. Relics and synergies | Add eight run passives, seeded relic drops, a relic HUD, and bounded combat effects. |
| 6. Enemies and encounters | Integrate the six enemy types, readable attack patterns, and seeded mixed encounters. |
| 7. The Warden | Fight a three-phase Warden in the terminal chamber, claim its cache, and complete the floor through the descent seal. |
| 8. World progression | Descend through five Forgotten Prison levels, trade for supplies, upgrade relics, and face the Warden at the end. |
| Detailed pixel art | **Completed (Milestone 9)** — Built the Aseprite + Pillow/NumPy pipeline (`ArtSource/` + `Tools/ashbound_art/`), URP 2D `SpriteLitFlash` + `SpriteEmissiveUnlit` shaders, normal-mapped modular Forgotten Prison tileset, multi-layer parallax, procedural room decorations & flickering 2D lighting, Sanctuary Hall & special-room overhauls, original pixel art for The Exile, weapons, all six enemy archetypes, The Warden, combat VFX, and unified HUD chrome. |
| 9.5. Advanced rooms and vertical combat | Add jump-through walkways, irregular geometry, 17 new combat templates and six mirrors, geometry-aware encounters and the room preview tool. |
| 10. Visual refinement and application | Refine atmosphere and the merchant, add the title, pause, settings, and versioned local checkpoints. |
| 11. Gameplay refinement and runtime tools | Fix trader occlusion, add crouch and delayed encounters, refine Warden attack presentation, and add the developer console with room and enemy testers. |
| Testing and polish | Play full runs, test seeds and persistence, tune readability and balance, review performance, and fix blocking issues. |
| First playable release | Verify the standalone Windows build and all §54 criteria in the [game design](GAME_DESIGN.md). Record known limitations and ship playtest instructions. |

## Next playtest

Milestone 9.5 expands the existing five-level run with traversal and encounter variety. See the [room authoring guide](DUNGEON_ROOMS.md) and [test report](TEST_REPORT.md).

Play complete five-level runs and record how route choice, shop spending, healing, and early equipment affect the Warden fight. The Enemy Lab and Warden Lab support isolated combat tuning.

## Deferred from Version 0.1

Dedicated sound design and an original soundtrack are deferred. Existing audio remains in the game with master and sound-effects settings. Permanent progression, character and weapon unlocks, permanent upgrade trees and currencies, and achievement-based unlocks are also deferred. The profile records basic run results.

## After Version 0.1

The hall can grow to include character and weapon unlocks, relic displays and discovery history, a relic encyclopedia, permanent upgrades, a blacksmith or merchant, training, difficulty and biome selection, run statistics, lore, and achievements.

Preserve the Hollow Gardens, Ironworks, Silent Cathedral, and Abyss, plus the Rootmother, Automaton, and Nameless One. Expand toward four characters, 100+ room templates, 40+ weapons, 80+ relics, 25+ enemies, 8–12 bosses, roughly three merchant types, complete controller support, and 25–45-minute runs. Keep biome variants, unlocks, lore, and difficulty modifiers aligned with build variety and exploration. The complete backlog remains in the [game design](GAME_DESIGN.md).
