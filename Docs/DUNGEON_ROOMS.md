# Forgotten Prison room authoring

Each floor generates a route from Intake Chamber to an Iron Descent or, on 1-5, the Warden’s Chamber. Branches lead to a merchant, vault, forge, refuge, or optional fight drawn from the current level’s rules. A subset of seeds creates a shortcut among combat chambers. Legacy upward gates use stairs. Advanced rooms can place any logical socket at a different elevation, including side gates on balconies and lower gates in pits. The final chamber puts every arrival at floor level to keep the boss arena open.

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
| Lockbox Vault | Optional dead end with one premium relic or weapon |
| Lantern Refuge | Optional safe room with a one-time heal |
| Iron Descent | A safe one-way exit from levels 1-1 through 1-4 |
| The Wandering Trader | Optional merchant with persisted stock and pickups |
| The Relic Forge | Optional station for upgrading one owned relic |
| The Warden’s Chamber | A terminal boss encounter with locked entry, a victory cache, and a separate descent seal |

## Advanced combat rooms

| Template | First level | Routes and encounter space |
| --- | --- | --- |
| Vertical Prison Tower | 1-3 | Seven tiers, stone landings, suspended decks, and open air lanes |
| Grand Pillared Hall | 1-3 | Long iron walks over broad Sentinel ground |
| Detention Chamber | 1-2 | Low west wing with a taller east wing and balcony gate |
| Overhanging Cell Wing | 1-3 | Inverted L with a high western entrance and lower east wing |
| Cross Vault | 1-3 | Raised wings, a lower channel, and a central upper stack |
| Sunken Prison Pit | 1-2 | Flanking galleries overlook the basin and its two return routes |
| Staggered Platform Gallery | 1-1 | Alternating long decks with space to fight underneath |
| Suspended Chain Bridge | 1-2 | Split bridge with catwalks above and floor access underneath |
| Multi-Level Cell Block | 1-3 | Four main prison decks and upper watch positions |
| Twin-Tower Chamber | 1-3 | Opposed towers, an airy center, and a crossing bridge |
| Stepped Stone Chamber | 1-2 | Rising stone terraces and an elevated bypass |
| Great Execution Arena | 1-4 | Open heavy-enemy ground with escape ledges at the perimeter |
| Narrow Ascending Passage | 1-1 | Short staggered decks, restricted waves, and a clear lower lane |
| T-Shaped Guard Chamber | 1-3 | Central lower stem, high lateral approaches, and upper catwalks |
| Broken Walkway Chamber | 1-1 | Gapped decks over a safe ground route |
| Grand Mixed-Level Prison Complex | 1-4 | Raised side wings, multiple return routes, and mixed firing positions |
| Square Watch Court | 1-2 | Square arena with an open ground lane and catwalks above both flanks |

Detention Chamber, Overhanging Cell Wing, Sunken Prison Pit, Stepped Stone Chamber, T-Shaped Guard Chamber, and the Grand Complex have mirrored assets. The asset’s `primary` reference makes the original and mirror count as one room for selection.

## Low passages and live room tests

Intake Chamber and Lantern Refuge have an optional passage beneath solid masonry with 1.09 units of clearance. Standing-route validation still uses the full-height capsule, so author low passages alongside routes the standing player can complete. Give the player room to release crouch at both ends. Keep required encounter markers outside these passages.

Use **F6 → Rooms** to load the same production geometry with or without encounters. The viewer exposes floor profiles, seeds, mirrored templates, entrances, and combat locking. Use **Hitboxes** to see the terrain, supporting decks, and changing player capsule. [Developer tools](DEVELOPER_TOOLS.md)

## Add or tune a template

Create a Room Template asset in `Assets/_Game/Data/Rooms`. Choose the room kind, a title, and the width and height in Unity units. The foundation is at y = 0 and the side walls sit outside the room bounds. Advanced rooms use a minimum size of 16 × 12 Unity units. The 640 × 360 camera keeps 32 pixels per unit and follows within those bounds.

- Give each supported side one socket. Its position is the interaction point at feet height. Its arrival is a separate supported feet position. Floor markers sit about 0.055 units above the surface.
- Enable **Advanced** and choose a shape, first eligible level, preferred level, and encounter capacity. **Restricted** limits heavy and area-pressure enemies in tight rooms. Build the playable silhouette with non-overlapping **Masonry** rectangles. Lower masses raise the floor, upper masses lower the local ceiling, and the gaps between masses are the playable areas. Whole-unit masonry edges align to the stone Tilemap. Physical rooms are separate instances, while the minimap shows each discovered footprint inside its logical node.
- Add **Solid** platforms for stone ledges. **Iron**, **Timber**, and **Suspended** use jump-through decks. Start with gaps of roughly 1.8–2.0 units vertically and overlap decks that form a required climb. Keep standing paths at least 1.6 units high and add horizontal room to approach solid ledges from the side. Keep legacy stairs in **Upper Route**.
- Use `RoomGeometry` to check full collider clearance, platform widths and standing support. The single-jump validator uses the serialized 12 u/s jump, 30 u/s² rising gravity, 44 u/s² falling gravity and 8 u/s speed with a safety margin. Its walking, jumping and drop edges must connect doors, supplies and enemy approaches in both directions. No relic, pogo, dash or air jump is required by that model.
- Place guards and supply points on walkable surfaces. Leave 1.8 units of clearance for a guard and 1.5 units for the player. Guard spawns need at least 3.5 units of separation from all supported arrivals. Keep adjacent interaction points separated by more than twice the default 1.32-unit interaction radius.
- Set the base marks supplied by the room. Combat supplies appear on clear and use the world’s single-reward category table. The treasure chest, merchant stall, forge, shrine, and ordinary descent use the room’s reward marker. The Warden cache uses that marker and its descent seal has a separate marker.
- Author floor, perch and air slots, with `surfaceWidth`, `clearance`, `firingLane` and `heavy` for grounded eligibility. Provide several positions for each role the room supports. The shipped authoring utility builds candidate markers and lantern positions from the explicit layout and validates the marker’s body size again at plan time. Its **Author Advanced Prison Rooms** menu regenerates the shipped assets from source geometry.
- Add the primary template to `ForgottenPrison.rooms`, and assign mirrored or alternate assets to its **Variants** list. Set each mirror’s **Primary** reference. Run **Ashbound → Validate Dungeon Templates** or `AdvancedRoomTests` and `WorldGenerationTests`. Open **Ashbound → Rooms → Preview Prison Room** to choose the asset, mirror, level profile, seed and arrival. **Load room / reset encounter** uses the production room builder, enemy planner and rewards. Select the room root in the Scene view to see sockets, compatible spawn positions, walkable samples and the camera center bounds.

The scene exposes interaction radius and fade duration. The default fade takes 0.12 seconds in each direction. Floor rewards, combat spawn counts, and guard positions live on each template. Base fighter balance stays in the polished combat assets. Press **F2** in the Editor or a Development Build to show the full floor plan and enter a signed 32-bit seed. Press **Tab** during a run to expand the discovered map. Advanced rooms show a directional hint when one remaining enemy is outside the viewport.
