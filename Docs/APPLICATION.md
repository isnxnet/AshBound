# Ashbound application and saves

## Title, pause, and controls

The Windows player opens Main Menu. **New Game** opens the existing Sanctuary Hall. **Continue** opens the safe checkpoint in the Forgotten Prison. Starting another game asks before closing a valid suspended run. The Hall remembers the selected character and starting weapon. All starting content is available immediately.

**Escape** or gamepad **Start** opens the pause menu. Resume, settings, controls, and loadout inspection are available during an ordinary run. **Save and Quit** writes the current safe checkpoint and exits. **Suspend to Main Menu** writes it and returns to the title screen. **Abandon run** closes the checkpoint after confirmation. A locked encounter, an open station, a transition, or the Warden chamber blocks manual saving. The older safe checkpoint remains available for an interrupted session.

Menu input owns keyboard and mouse while paused. The pause service retains the running time scale, including a hit-stop restoration that finishes while the menu is open. Gameplay and cooldowns use scaled time. Paused effects use a clock that excludes menu time.

## Settings

Display changes in the player have a twelve-second confirmation window with automatic rollback. VSync follows the display refresh rate. With VSync off, the independent frame cap supports 30, 60, 120, 144, or unlimited FPS. Keyboard and mouse bindings support conflict swaps, cancellation, and restoring defaults. Gamepad menu navigation uses the D-pad, south button, and east button. The original gameplay gamepad bindings remain available.

| Category | What it changes |
| --- | --- |
| Low | Reduced atmosphere, two background layers, fewer props and particles, fewer combat lights |
| Medium | Three background layers, sparse haze, selective shadows, moderate particle budget |
| High | Four background layers, ambient motes and light shafts, normal-mapped torches, wider visual budgets |
| Ultra | Additional background and haze layers, densest authored decoration, highest practical effect budgets |
| Audio | Master output and existing sound effects. Music and ambient settings are reserved without new content. |
| Accessibility | Camera shake, parallax movement, HUD scale, reduced flashes and reduced secondary combat particles |

Room-authored effects adopt the current quality preset on room entry. Essential telegraphs are separate from secondary effect budgets. Use the arrow keys to adjust values in settings, Tab or shoulder buttons to switch categories, and F10 or gamepad Start to apply. Return to the title or pause menu with Escape or the east button.

The rebindable Crouch action defaults to Left Ctrl. On a one-way deck it performs a single drop. On solid ground it holds the shortened stance. Existing profiles that had assigned Left Ctrl to another action get a free crouch key.

## Local storage

The Windows player uses Unity’s `Application.persistentDataPath/Save`. Editor title sessions use the project-local ignored `ToolchainAudit/EditorSave`. A build launched with `--save-dir <absolute folder>` uses a disposable local directory for QA and leaves ordinary saves untouched.

- `settings.json` stores display, graphics, audio, accessibility, and key bindings.
- `profile.json` stores the starting selection, run and victory totals, enemies defeated, rooms cleared, and best victory time.
- `checkpoint.json` stores the current floor and seed, a deterministic layout fingerprint, a supported arrival position, health, weapon slots, relic and upgrade IDs, saved relic cooldowns, currency, room and reward state, merchant stock and sold state, special room use, and run counters.
- `checkpoint-state.json` identifies the active checkpoint. Death, victory, or explicit abandonment closes the ticket before a backup can be offered through Continue.

Each document has a version, timestamp, and checksum. Writes verify a temporary document before an atomic replacement, with the previous readable document kept as `.bak`. Active checkpoints may use a valid backup for the same run. The recovery ticket fails closed if unreadable, so an old active backup cannot revive a finished run. A corrupted or incompatible checkpoint shows a message at the title screen while New Game and Settings remain available.

Autosave runs after safe room entry or clearing an encounter and after a completed station action or loot pickup once gameplay returns to a safe state. A crash during combat recovers the latest safe room, with its saved health, build, and rewards. Transient attacks, particles, physics contacts, and pending damage are outside the schema. A future version should add an explicit migration when layouts or stable definition IDs change.

## Development

**Ashbound → Application → Configure Title and Visual Refinement** wires the existing Hall and runs into the title scene. The Windows build menu uses MainMenu, SanctuaryHall and DungeonRun. The room preview and debug warps mark the session as practice and leave the normal checkpoint alone. See the [developer tools guide](DEVELOPER_TOOLS.md), [test report](TEST_REPORT.md), and [room authoring guide](DUNGEON_ROOMS.md).
