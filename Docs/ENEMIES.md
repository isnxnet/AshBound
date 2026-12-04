# Forgotten Prison enemies

The six archetypes use the same health, hurtbox, damage receipt, and room-clear systems. A room can mix frontline, ranged, aerial, heavy, or area-control enemies. Attack poses, held items, spell light, and sounds communicate the attack before damage is possible. The archer's drawn bow and the bat's folded wings replace directional indicators. The bomber's held flask replaces its projected trail. Hazard landing warnings and the damaging arrows remain in play.

| Enemy | Health | Cost | Primary threat | Opening |
| --- | ---: | ---: | --- | --- |
| Prison Guard | 6 | 2 | Pursuing sword slash with a short lunge | Bait the slash, dodge, then punish recovery |
| Bone Archer | 4 | 2 | 15.5 u/s arrow after a 0.42 s draw | Close during recovery or use a platform as cover |
| Iron Sentinel | 12 | 4 | 2-damage hammer sweep or two 8.2 u/s ground waves | Dodge behind the sweep or jump over the slam |
| Ash Bomber | 5 | 3 | A lobbed flask, 0.74 s landing fuse, and 1.53 s lingering field | Leave the landing circle and pressure the thrower |
| Hollow Bat | 3 | 2 | Hover, 0.36 s warning, then a committed 13 u/s dive | Strike up or punish the pause after a dive |
| Cursed Acolyte | 5 | 3 | 10.3 u/s arcane shard and a 0.78 s fixed rune warning | Leave the rune and close the distance |

Ordinary ranged, aerial, and bomb hits deal 1 health. The Sentinel takes half the ordinary knockback, resists 26% of frost's movement penalty, and can hold its slam wind-up through a light hit. A Greatsword hit can interrupt that armor when the enemy's stagger window permits. Every archetype takes normal weapon and relic damage. Existing guard AI keeps its patrol, peer coordination, and platform traversal.

## Spawn warning

The room locks before the player regains movement. Once the fade clears, amber floor embers and violet aerial embers mark the existing encounter positions. After 0.7 seconds of gameplay time, the actors activate together and their AI begins. Contacts at birth are protected until separation with a minimum 0.18-second grace period. Pending spawns keep the gates barred, prevent reward claims, and block checkpoints. Cleared encounters, safe rooms, and the Warden use their established arrival rules.

## Body contact

Prison Guard, Iron Sentinel and Hollow Bat have `EnemyContactDamage` on their body prefab. Damage is 1 HP and the authored horizontal impulse is 5.2 units/s. The component uses the same collider as the enemy hurtbox and shares the player's post-hit and dash immunity through `CombatHealth`. Sustained overlap checks again on the next physics step after immunity expires. Attack recovery and stagger keep contact active. Dead, disabled, or unloaded actors cannot hit. Archer, Bomber, Acolyte, and the [Warden](WARDEN.md) keep their previous body behavior. See [movement and combat](PLAYER_COMBAT.md) for pogo and spacing.

## Body and movement tuning

| Archetype | Body size | Speed | Acceleration | Sight | Preferred range | Knockback resistance | Slow resistance |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Prison Guard definition | 0.90 × 1.80 | 3.60 | 12 | 11.5 | 1.30 | 1.00 | 0 |
| Bone Archer | 0.79 × 1.70 | 2.55 | 12 | 11.5 | 5.40 | 0.84 | 0 |
| Iron Sentinel | 1.16 × 2.07 | 1.95 | 12 | 11.5 | 2.08 | 2.00 | 0.26 |
| Ash Bomber | 0.83 × 1.71 | 2.53 | 12 | 11.5 | 4.20 | 0.94 | 0 |
| Hollow Bat | 1.08 × 0.82 | 4.25 | 19 | 9.2 | 1.50 | 0.71 | 0 |
| Cursed Acolyte | 0.83 × 1.74 | 2.35 | 12 | 11.5 | 5.20 | 0.90 | 0 |

Speed is in units/s, acceleration in units/s², and sight and range in units. Definition-based actors set a 0.20 s base stagger. The dedicated `PrisonGuard` controller keeps its own prefab values for pursuit, vision, poise, and timing. Its normal attack uses a 1.65 × 0.92 footprint, 250–310 ms wind-up, a 110 ms lunge, and 360 ms recovery. See [architecture](ARCHITECTURE.md) for the Guard’s tuning details.

## Attack timings

All times are in seconds. Ranges are the eligible targeting intervals in units.

| Attack | Range | Wind-up / active / recovery / cooldown | Geometry and motion |
| --- | --- | --- | --- |
| Bone Arrow | 1.2–8.5 | 0.42 / 0.15 / 0.42 / 0.72 | 15.5 units/s, 0.11 radius, 0.82 lifetime |
| Hammer Sweep | 0–2.85 | 0.53 / 0.18 / 0.62 / 0.62 | 2.75 × 1.50 box |
| Ground Slam | 0–4.2 | 0.63 / 0.44 / 0.66 / 0.70 | Two 1.12 × 0.72 waves at 8.2 units/s, 0.10 warning |
| Ash Flask | 1.5–7.8 | 0.49 / 0.18 / 0.48 / 1.48 | 8.1 units/s, 0.17 radius, 1.25 lifetime, 15.5 gravity. 3.05-unit field, 0.74 fuse, 1.53 linger, 0.65 tick |
| Claw Dive | 0.6–4.7 | 0.36 / 0.31 / 0.46 / 0.71 | 13 units/s, 0.12 sweep radius |
| Arcane Shard | 1.3–8.0 | 0.49 / 0.19 / 0.45 / 0.83 | 10.3 units/s, 0.22 radius, 1.10 lifetime |
| Cursed Rune | 1.1–7.0 | 0.44 / 0.19 / 0.50 / 1.08 | 2.75-unit field, 0.78 warning |

## Runtime ownership

`EnemyDefinition` configures the body, health, spacing, resistances, sprite poses, attack assets, and encounter cost. `EnemyActor` owns position, anticipation, commitment, active frames, recovery, and stagger for the five new archetypes. It records a direction or target point when warning begins. Each enemy references individual attack assets for timing, geometry, speed, artwork, and audio. The Guard keeps its dedicated controller and appears in the shared encounter registry.

`CombatSweep` serves staff bolts, fragments, hostile projectiles, and bat dive collision. It selects the nearest eligible hurtbox or terrain. Enemy ownership flows through the existing damage receipt, so hostile shots use normal player immunity and cannot dispatch player relics. An enemy death cancels its active projectiles and fields. Room transitions also clear their shared transient root.

`EnemyHazard` owns warning, active, and optional lingering phases. Sweeps use a box. Bombs and runes use circles. Ground waves follow floor height and stop at walls or an unsupported leading edge. Damage checks share the displayed field dimensions and respect solid terrain between the field and the player. Each blast applies one active hit, with optional separate periodic field damage subject to player immunity. The encounter reserves a single major threat window for bomb, rune, and slam attacks and spaces new queued attacks by 0.2 seconds.

## Encounter authoring

In the five-level world, fight one on 1-1 uses up to two authored guards. Other fights roll the current level’s enemy-count interval uniformly before the room cap. The cap is 5 below 25 units wide, 6 below 31 units, and 7 otherwise. Budget starts at the level’s minimum and adds one per depth beyond the first, up to the configured ceiling. See [world progression](WORLD_PROGRESSION.md) for the five profiles and roster.

When compatible authored groups exist, 75% of selections start with a uniformly chosen compatible group. Additional enemies use weighted enemy-and-marker pairs. Relative weights are 8 for an opening floor Guard, 4 for another floor Guard, 1 for a perched Guard, 8 for perched Archers or Acolytes, 7 for eligible higher-cost enemies on profiles with a minimum budget of 10 or more, and 3 otherwise. Candidate reinforcement markers must be at least 2.15 units from selected enemies and 3.5 units from an actual arrival. While adding reinforcements the per-kind caps are three Guards, one of each higher-cost archetype, and two of each other archetype. The level caps higher-cost enemies at 0 / 1 / 1 / 2 / 2.

The older standalone generation workflow uses a separate seeded roll for room-compatible variants. Fight one is a guard introduction. The next fights have budgets of 4, 6, and 8 as the route progresses. Optional combat rooms use their junction's depth plus one. Existing guard formations remain in rotation. The other combat rooms add firing lanes, elevated defenders, aerial ambushes, heavy formations, bombardment, and protected casters. A cleared room persists its encounter result and chest state.

Add an Encounter asset to the room template. Place grounded enemies on supported Floor or Perch markers. Place Sentinels on open Floor markers. Place Bats on clear Air markers within 4.65 units of floor height. Keep 3.5 units between each marker and every authored gate arrival, allow full collider clearance, and fit the expected depth budget. Run **Ashbound → Validate Dungeon Templates** to check markers and 1,000 seeds. Walk valid routes in Play Mode to check accessibility and pressure.

## Advanced layouts

Floor slots have load-bearing masonry and support frontline enemies. Perches may use stone or a one-way deck. The planner rechecks the actual body footprint, standing width and door separation after the room’s sockets are connected. Archers and Acolytes need a firing lane. Bombers also need overhead room, and check their actual projectile arc before committing. Sentinels need at least eight units of broad structural ground and 3.15 units of clearance. A Sentinel wave stops when its horizontal supporting surface changes elevation.

Guards use local ground and ceiling probes to jump toward higher ledges, cross short gaps or descend at an edge. Ranged enemies keep their existing movement roles and can stand on catwalks. Acolyte runes anchor to nearby terrain beneath the committed target. Bats follow the player’s elevation, can fly through thin decks, and steer around masonry. An actor outside the room’s bounds returns to its authored spawn without awarding a kill. The room stays locked until every enemy is defeated.

## Development tools

Open `Assets/_Game/Scenes/EnemyLab.unity` in Unity and press Play. Use **F4** to open the enemy panel. Select an enemy and spawn it on the open floor or Watch ledge. Mix repeated spawns, switch weapons, or clear the arena and restore health. **F3** opens the existing relic presets. Selected actors display sight and preferred-distance guides in Scene View, and the lab shows the latest actor's state. The scene is excluded from standalone builds.

To add a new role, create an Enemy Definition and its body prefab with CombatHealth, Hurtbox, a Rigidbody2D, and a collider. Supply recognizable state poses and at least one Enemy Attack asset, then add the definition to applicable encounter assets. Reuse shared geometry and damage ownership when introducing another attack pattern.
