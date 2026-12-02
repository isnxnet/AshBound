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
| Lockbox Vault | Open the premium chest for a reserved unowned relic, base marks, and possible existing weapon loot. An exhausted relic pool converts the premium reward into ten additional marks. |
| Relic Forge | Inspect owned relics and buy one upgrade for that forge. Successful use cools the forge. An unowned or already upgraded relic cannot consume the station. |
| Lantern Refuge | Drink from the shrine to restore about 30% of maximum health, rounded to whole units. Full health leaves the shrine unused. Successful use exhausts it. |

The trader charges 9 marks for one health, 17 for two, and 25 for a full draught when the ordinary stock pool is exhausted. Weapons start at 22 and relics at 27, with 8 marks added per rarity tier. Forge prices start at 25, with 6 marks added per relic rarity tier. Combat chests keep their base marks and roll one bonus. The base weight for no bonus is 64, extra marks 30, one health 23, and a relic 10. Eligible weapons add weight according to the loot asset. A run-wide owned list and current floor reservations keep relic rewards distinct. Shop and forge failures preserve the item and balance.

## Relic improvements

A slot keeps the same relic identity and swaps to its configured upgraded effect. Weapon and relic event ownership, per-action tokens, pending strikes, and cooldowns still pass through the existing inventory.

| Upgrade | Effect |
| --- | --- |
| Ember Heart+ | Adds one total damage to each refreshed burn. |
| Fractured Mirror+ | Adds a third fragment with the existing original-target and recursion exclusions. |
| Thunderstep+ | Adds one damage to a qualifying dash strike. |
| Phantom Blade+ | Raises the proc chance to 36%. |
| Blood Bloom+ | Raises the healing chance from legitimate kills to 32%. |
| Gravity Stone+ | Widens the downward-hit shockwave by 35%. |
| Frozen Clock+ | Extends the slow by 40%. The Warden retains partial slow resistance. |
| Iron Soul+ | Adds one more point to current and maximum health once. |

## Ownership and authoring

`WorldDefinition` owns the ordered levels, room and opponent catalogs, special weights, loot and prices, and an optional future world reference. Each `LevelDefinition` configures the room counts, roster and budget, atmosphere, and terminal role. The master seed derives separate streams for level layout, room templates, encounter plans, special selection, loot, and stock. Generation validates unique connected cells, reciprocal sockets, optional branches, and the minimum route to the terminal. Retry attempts are bounded.

`DungeonRun` keeps the player, both slots and active slot, relics and proc timers, currency, counters, and master seed. `DungeonLevelState` owns the graph and current room state. Descending replaces that state and clears room-scoped objects, projectiles, and pending relic strikes. Player health and active upgrades survive the handoff. Defeat or victory clears temporary build state and returning to Sanctuary Hall reconstructs the chosen starting loadout.

Run `python Tools/generate_progression_art.py` with Pillow, then choose **Ashbound → Configure World Progression** to regenerate serialized references, art imports, room assets, and authored relic upgrades. The normal scene entry remains Sanctuary Hall. While testing a debug build, **F2** exposes the seed, level quick starts, map travel, balance controls, station reset, and generation diagnostics. **F3** grants relic presets and upgrades owned relics. **Ashbound → Open Warden Lab** runs the boss on its own.

See [test evidence](TEST_REPORT.md), [asset provenance](ASSET_MANIFEST.md), and [known issues](KNOWN_ISSUES.md).
