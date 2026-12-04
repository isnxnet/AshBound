# Architecture

## Current implementation

| Component | Responsibility |
| --- | --- |
| `PlayerControls` | Read the dedicated Input System asset and forward intent to the motor. R routes to the course restart. |
| `PlayerMotor` | Update a dynamic, continuous Rigidbody2D in fixed steps. Use capsule contact normals on the terrain layer for grounding and dash obstruction. Own coyote time, jump buffering and release, air jumps, dash, attack recoil windows, damage knockback lock, landing events, and respawn state. |
| `MovementSettings` | Store acceleration, jump, gravity, dash, and hurt knockback tuning in an editable ScriptableObject. |
| `MovementVisual` | Drive the player `Animator` (`AshboundPlayer.controller`) with zero-duration state transitions, facing flip, landing compression, combat poses, hit-flash shader properties, and post-hit invulnerability blinking. |
| `CourseCamera` | Track interpolated player movement with look-ahead in `LateUpdate`, clamp to room bounds, apply directional hit impulse and Perlin shake, and snap immediately on respawn. URP `PixelPerfectCamera` handles `PixelSnapping` at render time. |
| `MovementCourse` | Track the test course checkpoint and exit, reset fallen players, and update the small course HUD. |
| `MovementPrototypeSetup` | Import 32 PPU sprites, generate the player `AnimatorController`, clips, and `SpriteHitFlash` material, save the player prefab and course, and produce the Windows test build. Runs only in the Editor. |
| `AshboundAtmosphere` | Configure URP 2D Global/Point lights, camera HDR + post-processing `Volume`, player visibility light, and pixel ember/dust emitters across scenes and procedural rooms. |
| `ModularTerrainBuilder` | Render pixel-snapped `32 × 32` `Tilemap` stone masonry, walkable bevel lips, underside corbels, and deep cores over exact `BoxCollider2D` bounds, plus parallax layers, wall torches, and braziers. |
| `RoomAtmosphereBuilder` | Apply per-level (1-1 through 1-5) and per-room-kind (Merchant, Treasure, Forge, Rest, Exit, Final) lighting, parallax backdrops, and deterministic clearance-aware decorations in `DungeonRoomView`. |
| `EnvironmentVisualSetup` | Editor automation importing normal maps (`_n.png`) and emission masks (`_e.png`) as `SecondarySpriteTexture`s, configuring `SpriteLitFlash` / `SpriteEmissiveUnlit` materials, `AshboundVolumeProfile`, `PrisonEnvironmentStyle`, prefabs, and scenes. |

Runtime code lives under `Assets/_Game/Scripts`. The reusable player prefab can be placed in further test scenes. Its optional course reference is assigned on the scene instance. Keep gameplay authority in physics and carry frame-based input edges into the fixed-step update.

## Version 0.1 architecture

`WeaponDefinition` configures the three attack styles through the shared player attack controller. `PlayerEquipment` owns the two run slots. `WeaponProjectile` sweeps to the first valid collision and belongs to the room's transient effects root. `LootTable` resolves weighted rewards into room state, and a physical pickup presents the pending weapon. See [weapons and loot](WEAPONS_AND_LOOT.md).

### Application shell

`TitleScreen` owns title navigation and uses a serialized `ApplicationCatalog` for stable data IDs. `GameOverlay` is the single cross-scene pause coordinator. It resolves the current Hall or run when a scene loads. `GamePause` owns modal input suppression and pauses gameplay without losing an active hit-stop restoration. `GameSession` owns the settings, profile and active checkpoint ticket. `DungeonRun.Persistence` is the only path that snapshots or rehydrates authoritative dungeon state.

### Sanctuary and starting loadout

`SanctuaryHall` handles nearby actions and modal input. Reusable `ProximityInteractable` components connect the pedestal, rack, and gate through UnityEvents. The hall and dungeon recognize the same interaction input. `CharacterDefinition` holds portrait, starting health, movement, and default equipment. The existing `SwordDefinition` carries the weapon's presentation and tuning.

`StartingLoadout` holds the selected definition pair for the current application session. Single-scene loads recreate the player, camera, and feedback. The dungeon applies the pair before opening its starting room. Returning after death or victory discards the dungeon instance and reapplies the loadout at the hall spawn. See [Sanctuary Hall](SANCTUARY_HALL.md).

### Combat foundation and polish

`CombatHealth` owns faction, health, healing, immunity queries, damage, and death events. A `Strike` carries source, damage, legacy impulse, normalized strike direction, knockback force, contact point, and pogo/heavy flags. Each fighter has a `Hurtbox` on its body collider. `MeleeHitbox` queries the visible slash footprint only during active frames, computes contact points for directional VFX, remembers struck targets per swing, and drives `SlashEffect` frame sequences.

`PlayerSword` reads attack input, buffers follow-up swings across hit-stop and recovery windows, activates the hitbox immediately (`windup = 0`), locks facing only during the active swing, applies one-per-swing horizontal recoil or downward pogo bounce on confirmed hits, and triggers prioritized global impact feedback. The shared `StraightSword.asset` exposes timing, directional hitbox geometry, enemy knockback, player recoil, pogo speed, hit-stop durations, and camera impulse/shake.

`PrisonGuard` owns a tactical state machine (`Idle`, `Patrol`, `Alert`, `Approach`, `Position`, `Telegraph`, `Attack`, `Recovery`, `Stagger`, `Dead`). Line-of-sight checks ignore thin drop-off ledges beneath the guard's feet while blocking sight through solid walls. Guards pursue across ledges, jump toward reachable elevated platforms, decelerate directional knockback smoothly, resist infinite stunlock via a poise counter, and coordinate peer spacing and staggered telegraph timing across the three-guard encounter.

`CombatFeedback` owns a 6-voice `AudioSource` pool (preventing pitch-bleed and multi-hit clipping), non-stacking `Time.timeScale = 0` hit-stop, directional hit-cross/spark bursts, dash afterimages, and camera impulse calls. `CombatRoom` counts deaths and reloads the scene on restart. `CombatHud` displays room state and exposes the restart button.

| Inspector location | Tuned balance |
| --- | --- |
| `PrisonMovement.asset` | 8 u/s run, 98/125 ground accel/decel, 70/58 air accel/decel, 12 u/s jump, 11 u/s air jump, 30/44 rise/fall gravity, 19 u/s dash (0.16s, 0.26s cooldown), 0.16s hurt lock |
| `StraightSword.asset` | 2 damage, 0 ms wind-up, 100 ms active, 130 ms recovery, 250 ms buffer, 2.05×1.15 horiz (+0.15 finisher), 1.95×1.28 up/down, 7.6 horiz / 3.8 up / 3.0 down knockback, 4.6 recoil (65 ms lock), 12.2 u/s pogo, 38/48/75 ms hit-stop (hit/pogo/kill) |
| Player instance | 5 health, 650 ms post-hit immunity, up to 150 ms dash immunity |
| Guard instances | 6 health, 1 damage, 8.0 u sight, ~3.34–3.83 u/s speed, 1.65×0.92 reach, 250–310 ms anticipation, 110 ms active (3.4 u/s lunge), 360 ms recovery, 220 ms cooldown, 180 ms stagger, 30 u/s² knockback decel, 3-hit poise |
| Gallery encounter | 6-voice pooled audio with ±4–6% pitch jitter, 8 directional sparks + hit-cross on impact, 16 sparks + collapse on death |

### Dungeon foundation

`DungeonGenerator` uses its own seeded random stream to lay out a grid spine, attach optional dead ends, add an occasional combat shortcut, and choose compatible `RoomTemplate` assets. `DungeonValidation` checks topology and separately verifies physical markers and clearance. Template selection favors unused rooms of the same kind.

`DungeonRun` owns the seed, marks, elapsed time, and `RoomRuntimeState` for every node. It keeps one player and camera and replaces the active `DungeonRoomView` during brief fades. The corresponding socket supplies the arrival position. Transitions clear temporary motion and combat effects, preserve health and equipment, and update the camera bounds. Interact requires a new press at each gate. A cleared room rebuilds its terrain from the same template and reads defeated enemies and collected supplies from run state.

`RoomEncounter` instantiates the polished guard prefab at authored markers with small deterministic timing and speed differences. The remaining-enemy count drives locks and the cache. `DungeonHud` displays visited rooms and their neighbors and reads clear state from the run. Reloading the dungeon scene creates the next run or replays a supplied seed. See [room authoring](DUNGEON_ROOMS.md).

Milestone 4.5 keeps the chest animation and lantern parallax in `DungeonRoomView`. The run remains authoritative for the reward and opened state. `PlayerEquipment` buffers slot selection until the active attack ends, and `PrisonGuard` follows its last-known position briefly when sight breaks.

### Gameplay refinement and runtime testing

The player motor changes the shared body and damage capsule with foot-anchored crouch dimensions. It owns the stand-clearance query and one-way collision pairs. Combat input consults the physical stance before queueing a new swing. Room travel keeps incoming actors inactive during the fade and uses `EnemyArrival` for the scaled warning interval. Pending spawns prevent clear and checkpoint transitions.

Trader shelf, anchored visual, and foreground counter share one sorting group. The pose animation changes sprite frames and canopy light without moving the root. The F6 window shares the interface scale and pause clock. Mutating tools mark the run as practice before modifying live objects. The runtime room tester builds the production view from actual templates and uses the same travel coroutine as Preview Prison Room. The hitbox drawer reads the Physics2D solver shapes and the current damage queries.

### Advanced room geometry

`RoomTemplate` owns collision rectangles, gate and arrival feet positions, platform styles and spawn metadata. `DungeonRoomView` builds the active room’s actual collision and supplies masonry to the existing tile and lighting pipeline. `RoomGeometry` queries the same authored dimensions and footing to build or validate slots. `RoomTraversal` checks a conservative standing/jumping/drop graph in the Editor. The procedural graph continues to store logical room cells, and runtime keeps a single active room. `DungeonGenerator` chooses a compatible primary template before an independent geometry roll picks a mirror.

`PlayerMotor` owns per-deck ignored collision pairs. `OneWaySurface` supplies the effector and filters physical sight and attack queries. `RoomEncounter` owns the live-enemy count, while `DungeonHud` draws the discovered footprint and can point toward the final offscreen enemy. `CourseCamera` uses the template’s bounds and a small vertical look-ahead in taller rooms.

### World and level progression

`WorldDefinition` derives level seeds, allocates special rooms and references the active room, enemy, and reward catalogs. `LevelDefinition` sets the intended route and encounter budget. `EncounterPlanner` adapts authored formations with spawn markers filtered for terrain, entry spacing, and enemy movement. `DungeonLevelState` owns room visits, rewards, planned spawns, and special-room usage. `DungeonRun` keeps the same player, camera, feedback, and inventory while replacing the room and level state. See [world progression](WORLD_PROGRESSION.md).

The run authors stock at floor generation. The station interface delegates transactions to the run, which validates ownership, currency, and availability before applying a reward. Paid uncollected weapons live in the room’s existing pickup state. A `RelicSlot` switches to the configured improved effect while preserving identity and proc timers. Iron Soul explicitly applies the health difference on upgrade.

### Run relics

`CombatHealth` publishes a damage receipt to the owner after resolving each accepted strike. `RelicInventory` subscribes to these receipts and accepted dashes. Per-attack tokens limit effects to one activation, while the damage kind defines allowed chains. `EnemyStatus` owns a single burn and frost clock per target. `RunRewards` reserves unique relics by seed and keeps pending loot in room state. See [relics and synergies](RELICS.md).

### Warden encounter

The terminal room references a `WardenDefinition` with its kinematic boss prefab and six attack assets. `WardenBoss` accepts the normal health and relic receipts, chooses moves by range and cooldown, and owns phase transitions. `WardenMoves` locks the geometry at telegraph time and spawns shared `EnemyHazard` fields beneath a boss-owned effects root. The scripted charge and leap run in fixed time. Phase transitions and death clear hostile fields immediately.

`DungeonRun` keeps the terminal room locked, temporarily focuses the camera for the introduction, then restores player control before starting combat. The room state gates the cache and a separate completion seal. `WardenHud` is visual only. The developer scene uses the same room and encounter assets. See [the Warden guide](WARDEN.md).

### Mixed enemies

`RoomEncounter` selects compatible encounter assets, registers both controllers, and counts deaths from the existing health component. New enemy actors use distinct attack assets with shared swept projectile collision and warning/active/hazard phases. Short pressure reservations prevent simultaneous major fields. See [enemy architecture and encounter authoring](ENEMIES.md).

- Represent future weapons and relics with definitions and keep mutable run effects in runtime state. Apply secondary effect tags and bounded chains so extra projectiles or hits cannot recurse indefinitely.
- Separate permanent progression and options from run health, inventory, currency, and dungeon state. Version local saves, validate inputs, and preserve recoverable data if a read or write fails.
- Give UI and audio system events to observe. Gameplay state remains authoritative. Profile before adding pooling or more complicated loading strategies.
