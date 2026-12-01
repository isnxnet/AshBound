# Known issues and release gaps

## Movement and combat polish pass

- **Manual interactive playtest**: Automated tests and live Editor Play Mode script runs verified state transitions, frame captures, recoil, knockback, pogo, hit-stop buffering, and guard AI behaviors, and the standalone Windows executable passed a hidden startup smoke test. A human hands-on mouse/keyboard and physical controller playtest is still recommended to evaluate subjective feel, audio volume mix, and multi-guard pressure tuning.
- **Provisional UI & room content**: `CombatHud` uses Unity `OnGUI` overlay panels for health, guard count, and controls; production UI Toolkit / uGUI HUD, pause menu, and screen-shake accessibility toggle remain scheduled for later milestones.
- **Scope**: By design for this combat polish milestone, dungeon generation, additional enemy archetypes (Bone Archer, Hollow Bat, Warden), additional weapons, relics, and persistence remain unimplemented until Milestones 3–9.

## Version 0.1 acceptance gaps

| Acceptance area | Remaining |
| --- | --- |
| Launch and menus | Build and verify the Version 0.1 release executable, main menu, and entry into a new run. |
| Movement and combat | Tune the straight sword through a full run. Add the greatsword, magic staff, and eight relics in their scheduled milestones. |
| Dungeon and rewards | Generate validated connected rooms, preserve room state, lock and unlock combat doors, reveal the minimap, and collect equipment and rewards. |
| Enemies and end states | Add the Bone Archer, Hollow Bat, and Warden, then validate full-run victory, defeat, summaries, and replay. |
| Persistence | Persist settings and progression, including invalid-save recovery. |
| Presentation | Produce final production pixel art tiles/parallax, menus, music, and audio settings. |
| Validation and records | Test the full release and maintain the documentation and asset records as features and assets are added. |
