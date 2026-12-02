# Forgotten Prison room authoring

The floor generates a route from Intake Chamber to the Warden’s Chamber. Branches lead to a supply vault, a refuge, and sometimes another fight. A subset of seeds creates a shortcut among combat chambers. An upward gate in ordinary rooms sits at the top of a staircase. The final chamber puts every arrival at floor level to keep the boss arena open.

The first fight favors compatible single- and two-guard templates. The refuge branches from the available chamber nearest the middle of the route. Seed replay reproduces the layout under the current generator.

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
| Lockbox Vault | Optional dead end with healing and three prison marks |
| Lantern Refuge | Optional safe room with a one-time heal |
| The Warden’s Chamber | A terminal boss encounter with locked entry, a victory cache, and a separate descent seal |

## Add or tune a template

Create a Room Template asset in `Assets/_Game/Data/Rooms`. Choose the room kind, a title, and the width and height in Unity units. The main floor is at y = 0 and the side walls sit outside the room's horizontal bounds. Choose a width of at least 22 units and height of at least 12 units for the 640 × 360 camera at 32 pixels per unit.

- Give each supported side one socket. Its position is the interaction point at feet height. Its arrival is a separate supported feet position. Floor markers sit about 0.055 units above the surface.
- Use the platform rectangles for authored terrain. Add a staircase to elevated upward sockets in Upper Route. Prepare each step for the default 12 u/s jump and 11 u/s air jump. The current stairs rise about 1.6 to 1.84 units per step. Leave extra headroom when a taller stair doubles back over itself.
- Place guards and supply points on walkable surfaces. Leave 1.8 units of clearance for a guard and 1.5 units for the player. Guard spawns need at least 3.5 units of separation from all supported arrivals. Keep adjacent interaction points separated by more than twice the default 1.32-unit interaction radius.
- Set the healing and marks supplied by the room. Combat supplies appear on clear. Treasure and rest supplies are available on entry. The final room uses the reward marker as its descent seal.
- Run **Ashbound → Validate Dungeon Templates** for geometry and graph checks. Run **Ashbound → Regenerate Dungeon Scene** to include new assets in the scene catalog. Existing template assets retain their values when the scene is regenerated. Open Play Mode and walk every new route and doorway.

The scene exposes interaction radius and fade duration. The default fade takes 0.12 seconds in each direction. Floor rewards, combat spawn counts, and guard positions live on each template. Base fighter balance stays in the polished combat assets. Press **F2** in the Editor or a Development Build to show the full floor plan and enter a signed 32-bit seed.
