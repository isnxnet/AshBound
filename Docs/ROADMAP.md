# Development roadmap

Version 0.1 targets one playable character, the Forgotten Prison, approximately ten room templates, three weapons, eight relics, three regular enemies, the Warden, and 5–15-minute runs on Windows. Include a simple merchant if playtesting and stability allow.

| Milestone | Deliverable |
| --- | --- |
| 0. Environment and planning | Record Editor, package, Git, and asset tools. Preserve the specification and define acceptance and asset standards. |
| 1. Movement prototype | Test responsive running, variable jump, jump buffer, coyote time, air jump, dash, collision, and the follow camera in the saved movement course. |
| 2. Combat prototype | Add health, damage, inspectable hurtboxes and hitboxes, the straight sword and directional attacks, downward bounce, a test enemy, and hit feedback. |
| 3. Dungeon foundation | Generate seeded, validated room graphs using authored templates, lock and clear combat rooms, preserve room state on return, and reveal the minimap incrementally. |
| 4. Weapons and relics | Add the greatsword and magic staff, eight relics and bounded synergies, and reward acquisition and equipment swaps. |
| 5. Enemies and boss | Add Prison Guard, Bone Archer, Hollow Bat, and the Warden. Verify readable attack patterns and recovery windows. |
| 6. Detailed pixel art | Build the Forgotten Prison tiles, props, backgrounds, original character and enemy sprites, animation, VFX, and 2D lighting. |
| 7. Audio, UI, and progression | Add audio, menus, settings, readable HUD, run summaries, and versioned local progression. |
| 8. Testing and polish | Play full runs, test seeds and persistence, tune readability and balance, review performance, and fix blocking issues. |
| 9. First playable release | Verify the standalone Windows build and all §54 criteria in the [game design](GAME_DESIGN.md). Record known limitations and ship playtest instructions. |

## After Version 0.1

Milestone 2 delivers the guard gallery for combat playtesting. Record observations about sword reach, pogo timing, and the guard's anticipation before tuning the first procedural encounters.

Preserve the Hollow Gardens, Ironworks, Silent Cathedral, and Abyss, plus the Rootmother, Automaton, and Nameless One. Expand toward four characters, 100+ room templates, 40+ weapons, 80+ relics, 25+ enemies, 8–12 bosses, roughly three merchant types, complete controller support, and 25–45-minute runs. Keep biome variants, unlocks, lore, and difficulty modifiers aligned with build variety and exploration. The complete backlog remains in the [game design](GAME_DESIGN.md).
