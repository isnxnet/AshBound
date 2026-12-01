# Known issues and release gaps

## Sanctuary Hall

- Selection lives for the current application session. Permanent unlocks and save data are scheduled for later milestones.
- The practice floor supports the existing move set and attack effects. A training target and production audio ambience are future additions.
- Subjective controller feel and accessibility of the temporary station panels still need hands-on review.

## Movement and combat polish pass

- **Manual interactive playtest**: Automated tests and live Editor Play Mode script runs verified state transitions, frame captures, recoil, knockback, pogo, hit-stop buffering, and guard AI behaviors, and the standalone Windows executable passed a hidden startup smoke test. A human hands-on mouse/keyboard and physical controller playtest is still recommended to evaluate subjective feel, audio volume mix, and multi-guard pressure tuning.
- **Provisional UI & room content**: `CombatHud` uses Unity `OnGUI` overlay panels for health, guard count, and controls; production UI Toolkit / uGUI HUD, pause menu, and screen-shake accessibility toggle remain scheduled for later milestones.

## Dungeon prototype

- The Lower Seal is the temporary floor objective. The Warden, additional weapon and enemy types, relics, and permanent progression are scheduled for later milestones.
- Room and reward state lasts for the current run. Seed replay reconstructs the layout and starts with a fresh player and encounters. Mid-run save and resume are pending.
- The current gates use a proximity interaction. The minimap shows a newly discovered room and its exits as the player visits it. The art uses provisional dungeon props and the existing prison backdrop.
- Scripted traversal exercises gates, stairs, encounters, and end states. Run duration, route balance, audio, and physical controller input still need hands-on playtesting across several floors.

## Version 0.1 acceptance gaps

| Acceptance area | Remaining |
| --- | --- |
| Launch and menus | Build and verify the Version 0.1 release executable, main menu, and entry into a new run. |
| Movement and combat | Tune the straight sword through a full run. Add the greatsword, magic staff, and eight relics in their scheduled milestones. |
| Dungeon and rewards | Tune the Forgotten Prison layouts through complete playtests. Add equipment and relic drops in their scheduled milestones. |
| Enemies and end states | Add the Bone Archer, Hollow Bat, and Warden, then validate full-run victory, defeat, summaries, and replay. |
| Persistence | Persist settings and progression, including invalid-save recovery. |
| Presentation | Produce final production pixel art tiles/parallax, menus, music, and audio settings. |
| Validation and records | Test the full release and maintain the documentation and asset records as features and assets are added. |
