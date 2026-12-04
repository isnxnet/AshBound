# The Forgotten Prison

Start in Sanctuary Hall, choose a weapon, and enter the gate. Each of the first four levels ends at an Iron Descent. Press **E** there when you are ready to leave. All earlier rooms remain accessible until you descend. Level 1-5 ends in the Warden’s Chamber. Claim the Warden’s cache and open the descent seal to finish the run.

| Level | Combat rooms | Special rooms | Encounter budget | Typical party | Terminal |
| --- | ---: | ---: | ---: | ---: | --- |
| 1-1 · Prison Entrance | 4 | 2 | 4–6 | 2–3 | Iron Descent |
| 1-2 · Detention Block | 5 | 2 | 6–9 | 3–4 | Iron Descent |
| 1-3 · Lower Cells | 6 | 2 | 8–12 | 3–5 | Iron Descent |
| 1-4 · Execution Chambers | 7 | 2–3 | 11–16 | 4–6 | Iron Descent |
| 1-5 · The Warden’s Domain | 8 | 2–3 | 14–20 | 5–7 | Warden |

The first level uses Guards, Archers, and Bats. The second adds Bombers, and all six archetypes participate from 1-3. Later layouts allow more optional fights and links. A narrow template limits group size, available positions, and the number of major threats. Enemy health, damage, and timing still use each archetype’s original tuning. A regular enemy is worth one prison mark and an Iron Sentinel is worth three.

## Special rooms and economy

Distinct special rooms branch off combat chambers. Weighted selection starts at Merchant 35, Treasure 30, Forge 20, and Rest 15. A forge becomes eligible from 1-2. Seeded reservations ensure an early merchant and treasure across 1-1 and 1-2, plus a later merchant across 1-4 and 1-5. Level 1-4 and 1-5 each roll a 50% chance for a third special room. The final floor favors later branch entrances for final preparation.

| Room | Interaction |
| --- | --- |
| Wandering Trader | Press **E** to view three or four offers. Buy from the panel, then collect paid weapons beside the stall. Weapon collection uses the normal two-slot and replacement rules. Stock and purchased pickups persist until descent. |
| Lockbox Vault | Open the premium chest for one reward. The roll is 50% unowned relic and 50% weapon, with a weapon fallback when relics are exhausted. |
| Relic Forge | Inspect owned relics and buy one upgrade for that forge. Successful use cools the forge. An unowned or already upgraded relic cannot consume the station. |
| Lantern Refuge | Drink from the shrine to restore about 30% of maximum health, rounded to whole units. Full health leaves the shrine unused. Successful use exhausts it. |

The trader charges 9 marks for one health, 17 for two, and 25 for a full draught when the ordinary stock pool is exhausted. Weapons start at 22 and relics at 27, with 8 marks added per rarity tier. Forge prices start at 25, with 6 marks added per relic rarity tier. Ordinary combat chests grant one reward. Marks are 70%, healing 1 HP is 10%, a relic is 5%, a weapon is 10%, and healing 2 HP is 5%. See [loot and merchant probabilities](WEAPONS_AND_LOOT.md). A run-wide owned list and current floor reservations keep relic rewards distinct. Shop and forge failures preserve the item and balance.

The stall's rear shelves, trader visual, and counter are layered in one sorting group. The original trader pose was positioned from the stall bounds while the foreground counter used the painted lip on the texture. The shared stall anchor now locates the bottom of every trader frame at row 135 of the 144-pixel stall, with the counter lip at row 113. Only pose swaps and the accent light animate. Stock, interaction range, and transactions continue through the room economy.

## Relic improvements

See [normal and upgraded relic tuning](RELICS.md) for complete effect statistics and proc rules.

A slot keeps the same relic identity and swaps to its configured upgraded effect. Weapon and relic event ownership, per-action tokens, pending strikes, and cooldowns still pass through the existing inventory.

| Upgrade | Effect |
| --- | --- |
| Ember Heart+ | Adds one total damage to each refreshed burn. |
| Fractured Mirror+ | Adds a third fragment with the existing original-target and recursion exclusions. |
| Thunderstep+ | Adds one damage to a qualifying dash strike. |
| Phantom Blade+ | Raises the proc chance to 36%. |
| Blood Bloom+ | Replaces the base 10% healing chance with 18%. A success heals 1 HP. |
| Gravity Stone+ | Widens the downward-hit shockwave by 35%. |
| Frozen Clock+ | Extends the slow by 40%. The Warden retains partial slow resistance. |
| Iron Soul+ | Adds one more point to current and maximum health once. |

## Generation probabilities

| Level | Optional combat rooms | Loop attempt | Third special room |
| --- | ---: | ---: | ---: |
| 1-1 | 0 | 0% | 0% |
| 1-2 | 1 | 18% | 0% |
| 1-3 | 1 | 26% | 0% |
| 1-4 | 1 | 40% | 50% |
| 1-5 | 1 | 48% | 50% |

A loop requires a legal adjacent connection that preserves the route minimum, so the realized rate depends on layout. Each early reservation chooses between 1-1 and 1-2 at equal probability. The late merchant reservation chooses between 1-4 and 1-5 at equal probability. Remaining unique types are drawn by eligible weight, following the documented availability rules. Dungeon directions are selected equally between each axis’s two orientations, with subsequent path steps selecting equally between those axes. The first combat template has a two-thirds chance to use the lighter compatible selection. [Encounter weights and budgets](ENEMIES.md)

## Advanced room selection

The level’s combat count, specials, terminal room and budget still come from the existing floor profile. Advanced templates begin at an explicit eligible level and get more weight near their preferred level. The planner favors different shapes across consecutive fights, keeps some legacy grounded layouts in the mix and avoids reusing a primary room when a fresh compatible layout is available. A mirror shares its original’s identity. Room selection, mirrored geometry, enemy composition, enemy placement, scenery and loot each use their own seeded randomness.

## Ownership and authoring

`WorldDefinition` owns the ordered levels, room and opponent catalogs, special weights, loot and prices, and an optional future world reference. Each `LevelDefinition` configures the room counts, roster and budget, atmosphere, and terminal role. The master seed derives separate streams for level layout, room templates, encounter plans, special selection, loot, and stock. Generation validates unique connected cells, reciprocal sockets, optional branches, and the minimum route to the terminal. Retry attempts are bounded.

`DungeonRun` keeps the player, both slots and active slot, relics and proc timers, currency, counters, and master seed. `DungeonLevelState` owns the graph and current room state. Descending replaces that state and clears room-scoped objects, projectiles, and pending relic strikes. Player health and active upgrades survive the handoff. Defeat or victory clears temporary build state and returning to Sanctuary Hall reconstructs the chosen starting loadout.

Run `python Tools/generate_progression_art.py` with Pillow, then choose **Ashbound → Configure World Progression** to regenerate serialized references, art imports, room assets, and authored relic upgrades. The normal scene entry remains Sanctuary Hall. While testing a debug build, **F2** exposes the seed, level quick starts, map travel, balance controls, station reset, and generation diagnostics. **F3** grants relic presets and upgrades owned relics. **Ashbound → Open Warden Lab** runs the boss on its own.

See [test evidence](TEST_REPORT.md), [asset provenance](ASSET_MANIFEST.md), and [known issues](KNOWN_ISSUES.md).
