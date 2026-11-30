# Known issues and release gaps

## Movement prototype

- The course uses provisional sprites, a single background layer, baked light, and basic pose playback. Production art, ambient audio, and combat feedback are scheduled later.
- The Input System asset includes gamepad bindings. Physical controller behavior and player-facing rebinding are pending verification and implementation respectively.
- A human playtest is still needed for perceived responsiveness, readability during fast traversal, and comfortable jump and dash timing. Automated tests cover the movement rules.
- The movement course remains available as a regression scene. The current standalone prototype opens the combat arena.

## Combat playtest

The guard uses a single body sprite with runtime motion, weapon poses, hit flashes, and death particles. Dedicated hand-drawn attack and death frame sets are pending. A hands-on pass should assess the reaction window when two guards converge, the reach of upward and downward cuts, impact sound levels, and camera shake. Physical controller testing remains open.

## Version 0.1 acceptance gaps

| Acceptance area | Remaining |
| --- | --- |
| Launch and menus | Build and verify the Version 0.1 release executable, main menu, and entry into a new run. |
| Movement and combat | Tune the straight sword through a full run. Add two further weapons and eight relics in their scheduled milestones. |
| Dungeon and rewards | Generate validated connected rooms, preserve room state, lock and unlock combat doors, reveal the minimap, and collect equipment and rewards. |
| Enemies and end states | Add the Bone Archer, Hollow Bat, and Warden, then validate full-run victory, defeat, summaries, and replay. |
| Persistence | Persist settings and progression, including invalid-save recovery. |
| Presentation | Produce detailed pixel art, complete player and enemy animation, music, and sound effects. |
| Validation and records | Test the full release and maintain the documentation and asset records as features and assets are added. |
