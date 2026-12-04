# In-game developer tools

Press **F6** or click **Developer tools** in Sanctuary Hall or a dungeon room. F6, Escape, or Close dismisses the panel. The panel blocks gameplay input and pauses gameplay by default. Turn off **Pause while open** to watch the game run next to the controls. Tools that change gameplay mark the run as practice. Continue from the title screen to recover the last legitimate safe checkpoint.

| Tab | How to use it |
| --- | --- |
| Player | Toggle invincibility or fly mode. In flight, W/A/S/D moves, Left Shift doubles speed, and the slider sets base speed. Fly can be disabled in clear space. Reset Debug State can return to the last clear position. The health controls edit actual HP and base max HP including currently equipped relic bonuses. The Marks buttons edit the run balance. |
| Gear | Use the arrows to cycle through weapons and relics. Replace the primary or secondary slot, switch, or drop a physical pickup at the room's supply position. Use the selected relic controls for grant, remove, upgrade, and downgrade. The presets use existing effects. |
| Rooms | In the Hall, open a practice dungeon first. Search by template title, type, or shape. Cycle layouts, floor profiles, and entrances. Enter a seed and encounter depth. Empty Room skips enemies and the Warden. Load Selected also resets the current selection. New Seed rerolls it. Random Room picks from the filtered entries. |
| Enemies | Cycle through the production roster. Use Nearby, At Cursor, Room Marker, or Random. Click in the game to place a cursor spawn, or use right-click to cancel. The default warning uses the same 0.7-second delay as regular encounters. Defeat or remove test enemies independently of the room's encounter. |
| The Warden | Select The Warden in Enemies, then load its chamber. Manual Attacks stops automatic move selection. Set phase or HP, force the selected attack, or reload the arena. |
| Hitboxes | Toggle individual outlines or Show All. Shared body and hurtbox shapes occupy the same boundary. Dashed lines indicate warnings and recent one-tick queries. |
| Diagnostics | Read frame time, seeds, room and encounter details, active and pending counts, and player state. Reset Debug State restores debug toggles and removes test enemies. The practice flag lasts until the session ends. |

Room tests use the production room view, DungeonRun transitions, reward setup, AI, and encounter planner. A test graph links the selected template to safe arrivals for its sockets. Floor and depth control enemy rolls. A room requiring an unsupported spawn configuration displays the planner's error. Ordinary room locking can be disabled for room tests. Enemy tests cap each batch at eight and the room at 24 live or queued test actors. Positions use production spawn validation and snap to clear supported positions within three units of a cursor placement.

Hitbox outlines read Physics2D's collider shapes and the geometry used by melee, projectile, hazard, and relic damage queries. Circle and capsule arcs are rendered as line segments. Terrain can include interior seams of composite polygon pieces. Interaction rings and spawn marks come from the room's gameplay data.

## Builds and checkpoints

The menu **Ashbound → Application → Build Milestone 11 Windows Developer** creates `Builds/Milestone11/Developer/Ashbound.exe`. Unity Play Mode, development and instrumented builds, and builds compiled with `ASHBOUND_DEVELOPER` expose the tools. **Build Milestone 11 Windows Release** uses the standard release configuration.

Observation and opening the window leave the run eligible for saves. Before changing a live run, the tools capture it if it currently meets safe checkpoint rules. In a locked encounter the previous safe checkpoint remains available. Practice sessions suppress run checkpoints and profile statistics, including death and victory. **Return to title** on the Rooms tab leaves the practice session. To dedicate a save directory to native build testing, pass `--save-dir` with an absolute path.
