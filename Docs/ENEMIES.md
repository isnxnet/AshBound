# Forgotten Prison enemies

The six archetypes use the same health, hurtbox, damage receipt, and room-clear systems. A room can mix frontline, ranged, aerial, heavy, or area-control enemies. Attack poses, warning geometry, and sounds communicate the attack before damage is possible.

| Enemy | Health | Cost | Primary threat | Opening |
| --- | ---: | ---: | --- | --- |
| Prison Guard | 6 | 2 | Pursuing sword slash with a short lunge | Bait the slash, dodge, then punish recovery |
| Bone Archer | 4 | 2 | 15.5 u/s arrow after a 0.42 s draw | Close during recovery or use a platform as cover |
| Iron Sentinel | 12 | 4 | 2-damage hammer sweep or two 8.2 u/s ground waves | Dodge behind the sweep or jump over the slam |
| Ash Bomber | 5 | 3 | A lobbed flask, 0.74 s landing fuse, and 1.53 s lingering field | Leave the landing circle and pressure the thrower |
| Hollow Bat | 3 | 2 | Hover, 0.36 s warning, then a committed 13 u/s dive | Strike up or punish the pause after a dive |
| Cursed Acolyte | 5 | 3 | 10.3 u/s arcane shard and a 0.78 s fixed rune warning | Leave the rune and close the distance |

Ordinary ranged, aerial, and bomb hits deal 1 health. The Sentinel takes half the ordinary knockback, resists 26% of frost's movement penalty, and can hold its slam wind-up through a light hit. A Greatsword hit can interrupt that armor when the enemy's stagger window permits. Every archetype takes normal weapon and relic damage. Existing guard AI keeps its patrol, peer coordination, and platform traversal.

## Runtime ownership

`EnemyDefinition` configures the body, health, spacing, resistances, sprite poses, attack assets, and encounter cost. `EnemyActor` owns position, anticipation, commitment, active frames, recovery, and stagger for the five new archetypes. It records a direction or target point when warning begins. Each enemy references individual attack assets for timing, geometry, speed, artwork, and audio. The Guard keeps its dedicated controller and appears in the shared encounter registry.

`CombatSweep` serves staff bolts, fragments, hostile projectiles, and bat dive collision. It selects the nearest eligible hurtbox or terrain. Enemy ownership flows through the existing damage receipt, so hostile shots use normal player immunity and cannot dispatch player relics. An enemy death cancels its active projectiles and fields. Room transitions also clear their shared transient root.

`EnemyHazard` owns warning, active, and optional lingering phases. Sweeps use a box. Bombs and runes use circles. Ground waves follow floor height and stop at walls or an unsupported leading edge. Damage checks share the displayed field dimensions and respect solid terrain between the field and the player. Each blast applies one active hit, with optional separate periodic field damage subject to player immunity. The encounter reserves a single major threat window for bomb, rune, and slam attacks and spaces new queued attacks by 0.2 seconds.

## Encounter authoring

`RoomEncounter` uses a separate seeded roll for room-compatible variants. Fight one is a guard introduction. The next fights have budgets of 4, 6, and 8 as the route progresses. Optional combat rooms use their junction's depth plus one. Existing guard formations remain in rotation. The other combat rooms add firing lanes, elevated defenders, aerial ambushes, heavy formations, bombardment, and protected casters. A cleared room persists its encounter result and chest state.

Add an Encounter asset to the room template. Place grounded enemies on supported Floor or Perch markers. Place Sentinels on open Floor markers. Place Bats on clear Air markers within 4.65 units of floor height. Keep 3.5 units between each marker and every authored gate arrival, allow full collider clearance, and fit the expected depth budget. Run **Ashbound → Validate Dungeon Templates** to check markers and 1,000 seeds. Walk valid routes in Play Mode to check accessibility and pressure.

## Development tools

Open `Assets/_Game/Scenes/EnemyLab.unity` in Unity and press Play. Use **F4** to open the enemy panel. Select an enemy and spawn it on the open floor or Watch ledge. Mix repeated spawns, switch weapons, or clear the arena and restore health. **F3** opens the existing relic presets. Selected actors display sight and preferred-distance guides in Scene View, and the lab shows the latest actor's state. The scene is excluded from standalone builds.

To add a new role, create an Enemy Definition and its body prefab with CombatHealth, Hurtbox, a Rigidbody2D, and a collider. Supply recognizable state poses and at least one Enemy Attack asset, then add the definition to applicable encounter assets. Reuse shared geometry and damage ownership when introducing another attack pattern.
