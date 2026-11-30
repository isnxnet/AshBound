# Known issues and release gaps

## Movement prototype

- The course uses provisional sprites, a single background layer, baked light, and basic pose playback. Production art, ambient audio, and combat feedback are scheduled later.
- The Input System asset includes gamepad bindings. Physical controller behavior and player-facing rebinding are pending verification and implementation respectively.
- A human playtest is still needed for perceived responsiveness, readability during fast traversal, and comfortable jump and dash timing. Automated tests cover the movement rules.
- The standalone deliverable is the movement course. Its finish state is a course objective, and the application exits through normal Windows window controls.

## Version 0.1 acceptance gaps

| Acceptance area | Remaining |
| --- | --- |
| Launch and menus | Build and verify the Version 0.1 release executable, main menu, and entry into a new run. |
| Movement and combat | Tune movement through a full run. Implement attacks, damage, death, three weapons, and eight relics. |
| Dungeon and rewards | Generate validated connected rooms, preserve room state, lock and unlock combat doors, reveal the minimap, and collect equipment and rewards. |
| Enemies and end states | Implement three enemies and the Warden, then validate victory, defeat, summaries, and starting another run. |
| Persistence | Persist settings and progression, including invalid-save recovery. |
| Presentation | Produce detailed pixel art, complete player and enemy animation, music, and sound effects. |
| Validation and records | Test the full release and maintain the documentation and asset records as features and assets are added. |
