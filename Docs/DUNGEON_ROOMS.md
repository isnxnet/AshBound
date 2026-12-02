# Forgotten Prison room authoring

Each floor generates a route from Intake Chamber to an Iron Descent or, on 1-5, the Warden’s Chamber. Branches lead to a merchant, vault, forge, refuge, or optional fight drawn from the current level’s rules. A subset of seeds creates a shortcut among combat chambers. An upward gate in ordinary rooms sits at the top of a staircase. The final chamber puts every arrival at floor level to keep the boss arena open.

The opening fight favors one or two guards. Early refuges branch near the middle of the route. Level 1-5 favors late branch entrances so supplies remain close to the Warden. Seed replay reproduces the layout for each level.

Later combat rooms can select room-specific formations with floor, perch, and air markers. See [Forgotten Prison enemies](ENEMIES.md) for composition and clearance rules.

## Template catalog

| Template | Layout and encounter |
| --- | --- |
| Intake Chamber | Safe entry with a raised practice ledge |
| Cellblock | Open floor and one patrol |
| Watchmen’s Overlook | Stepped platforms with an elevated sentry and a floor guard |
| Chainwell | A tall alternating stairwell and a split-height fight |
| Sluice Passage | A tight floor lane beneath two offset platforms |
| Jailers’ Court | A wide room with three guards at two heights |
| Split Gallery | Multiple approaches to an elevated guard and a floor patrol |
| Lockbox Vault | Optional dead end with a premium relic, marks, and possible weapon loot |
| Lantern Refuge | Optional safe room with a one-time heal |
| Iron Descent | A safe one-way exit from levels 1-1 through 1-4 |
| The Wandering Trader | Optional merchant with persisted stock and pickups |
| The Relic Forge | Optional station for upgrading one owned relic |
| The Warden’s Chamber | A terminal boss encounter with locked entry, a victory cache, and a separate descent seal |

## Add or tune a template

Create a Room Template asset in `Assets/_Game/Data/Rooms`. Choose the room kind, a title, and the width and height in Unity units. The main floor is at y = 0 and the side walls sit outside the room's horizontal bounds. Choose a width of at least 22 units and height of at least 12 units for the 640 × 360 camera at 32 pixels per unit.

- Give each supported side one socket. Its position is the interaction point at feet height. Its arrival is a separate supported feet position. Floor markers sit about 0.055 units above the surface.
- Use the platform rectangles for authored terrain. Add a staircase to elevated upward sockets in Upper Route. Prepare each step for the default 12 u/s jump and 11 u/s air jump. The current stairs rise about 1.6 to 1.84 units per step. Leave extra headroom when a taller stair doubles back over itself.
- Place guards and supply points on walkable surfaces. Leave 1.8 units of clearance for a guard and 1.5 units for the player. Guard spawns need at least 3.5 units of separation from all supported arrivals. Keep adjacent interaction points separated by more than twice the default 1.32-unit interaction radius.
- Set the base marks supplied by the room. Combat supplies appear on clear and use the world’s bonus table. The treasure chest, merchant stall, forge, shrine, and ordinary descent use the room’s reward marker. The Warden cache uses that marker and its descent seal has a separate marker.
- Run **Ashbound → Configure World Progression** to update the serialized world catalog, and use `WorldGenerationTests` for production graph checks. Open Play Mode and walk every new route and doorway.

The scene exposes interaction radius and fade duration. The default fade takes 0.12 seconds in each direction. Floor rewards, combat spawn counts, and guard positions live on each template. Base fighter balance stays in the polished combat assets. Press **F2** in the Editor or a Development Build to show the full floor plan and enter a signed 32-bit seed.
