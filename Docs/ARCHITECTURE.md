# Architecture

## Current implementation

| Component | Responsibility |
| --- | --- |
| `PlayerControls` | Read the dedicated Input System asset and forward intent to the motor. R routes to the course restart. |
| `PlayerMotor` | Update a dynamic, continuous Rigidbody2D in fixed steps. Use capsule contact normals on the terrain layer for grounding and dash obstruction. Own coyote time, jump buffering and release, air jumps, dash, velocity and respawn state. |
| `MovementSettings` | Store acceleration, jump, gravity, and dash tuning in an editable ScriptableObject. |
| `MovementVisual` | Read motor state for facing and sprite poses. Own cosmetic playback timing. |
| `CourseCamera` | Track interpolated movement, ease within world bounds, and snap immediately on respawn. URP provides the pixel-perfect camera. |
| `MovementCourse` | Track the test course checkpoint and exit, reset fallen players, and update the small course HUD. |
| `MovementPrototypeSetup` | Import 32 PPU sprites, save the player prefab and course, and produce the Windows test build. Runs only in the Editor. |

Runtime code lives under `Assets/_Game/Scripts`. The reusable player prefab can be placed in further test scenes. Its optional course reference is assigned on the scene instance. Keep gameplay authority in physics and carry frame-based input edges into the fixed-step update.

## Version 0.1 architecture

### Combat foundation

`CombatHealth` owns faction, health, healing, immunity, damage, and death events. A `Strike` carries source, damage, and impulse. Each fighter has a `Hurtbox` on its body collider. `MeleeHitbox` queries the visible slash footprint only during active frames and remembers successful targets until the next swing.

`PlayerSword` reads attack input, buffers the next swing, and samples the hitbox in fixed steps. The shared `StraightSword.asset` controls damage, timing, range, knockback, finisher reach, and pogo speed. The motor retains movement authority and emits a dash-start event. The player sword's dash immunity is capped by the dash duration. The character's health component sets post-hit immunity separately.

`PrisonGuard` owns patrol, approach, wind-up, strike, recovery, stagger, and death. Each guard exposes sight, speed, range, attack timings, and damage in the Inspector. Terrain probes govern its movement near walls and ledges. `CombatFeedback` controls hit-stop, camera shake, particles, afterimages, and sound. `CombatRoom` counts deaths and reloads the scene on restart. `CombatHud` displays room state and exposes the restart button.

| Inspector location | Starting balance |
| --- | --- |
| StraightSword asset | 2 damage, 1.85 units reach, 0.20 extra reach on the return cut, 45 ms wind-up, 110 ms active, 150 ms recovery, 150 ms input buffer, 11.5 units/s pogo |
| Player instance | 5 health, 650 ms post-hit immunity, up to 130 ms dash immunity |
| Guard instances | 6 health, 1 damage, 1.55 units reach, 580 ms anticipation, 140 ms active, 680 ms recovery, 190 ms stagger |
| Gallery encounter | 36 ms hit-stop, 0.06 units of camera shake, six sparks on hit and twelve on death |

- Add damage, health, hit detection, weapon behavior, enemies, and effect dispatch as separate components. Represent weapons and relics with definitions and keep mutable run effects in runtime state. Apply secondary effect tags and bounded chains so extra projectiles or hits cannot recurse indefinitely.
- Generate a seeded room graph before selecting room templates or instantiating a scene. Validate topology, ports, and spawn and exit access. Keep room identity and mutable encounter state outside instantiated visuals so revisits preserve rewards and cleared doors.
- Separate permanent progression and options from run health, inventory, currency, and dungeon state. Version local saves, validate inputs, and preserve recoverable data if a read or write fails.
- Give UI and audio system events to observe. Gameplay state remains authoritative. Profile before adding pooling or more complicated loading strategies.
