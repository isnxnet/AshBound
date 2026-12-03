# Weapons, equipment, and loot

Select a weapon at the Sanctuary rack, then try it on the practice target. Press **Q** or the left shoulder button to switch carried weapons in a run. **1** and **2** select a slot directly. Use **E** to open a chest, then approach the displayed weapon and press **E** again. With two occupied slots, the pickup replaces the active weapon and leaves the previous weapon on the floor.

## Current weapon tuning

| Weapon | Damage | Cycle | Horizontal or bolt range | Horizontal hit-stop |
| --- | ---: | ---: | ---: | ---: |
| Straight Sword | 2 | 0.23 s | 1.95 units | 38 ms |
| Greatsword | 4 | 0.50 s | 2.95 units | 58 ms |
| Magic Staff | 2 | 0.40 s | 7.5 units | 24 ms |

The Straight Sword uses 1.95 × 1.15 units for both horizontal swings and 1.95 × 1.28 units for the upward and downward slashes. The slash scales to the same footprint. It keeps its fast combo, directional slashes, recoil, and pogo. The greatsword winds up for 100 ms, reduces running speed to 68% during the swing, sweeps multiple targets, and applies 12 units of horizontal knockback and longer stagger with the guard's existing poise limit. The staff winds up for 60 ms and fires a bolt at 19 units per second. Its bolt has lower knockback and can aim up or down. The greatsword and staff forego the sword's pogo.

| Detail | Straight Sword | Greatsword | Magic Staff |
| --- | --- | --- | --- |
| Wind-up / active / recovery | 0 / 0.10 / 0.13 s | 0.10 / 0.12 / 0.28 s | 0.06 / 0.08 / 0.26 s |
| Attack buffer / combo window | 0.25 / 0.40 s | 0.25 / 0.40 s | 0.25 / 0.40 s |
| Knockback | 7.6 horizontal, 3.8 up, 3 down | 12 horizontal, 6.1 up, 4.8 down | 3.3 from a bolt |
| Melee sizes | 1.95 × 1.15 horizontal, 1.95 × 1.28 vertical | 2.95 × 1.60 horizontal, 2.45 × 1.58 vertical | 0.15-unit radius, 19 units/s, 0.55 s maximum lifetime |
| Recoil / pogo | 4.6 recoil, 0.065 s lock, 12.2-unit/s pogo | 2.8 recoil, 0.065 s lock | Directional bolt |
| Critical chance / multiplier with Frozen Clock | 10% / 1.5× | 10% / 1.5× | 10% / 1.5× |
| Hit / kill hit-stop | 38 / 75 ms, 48 ms on pogo | 58 / 92 ms | 24 / 55 ms |

See [movement and combat](PLAYER_COMBAT.md) for invulnerability and movement settings.

## Weapon authoring

Create a Weapon asset under `Assets/_Game/Data`. Set a unique ID, style, rarity, display name, description, icon, world sprite, and combat parameters. The existing StraightSword asset derives from this definition and keeps its original asset identity. Set **Starting Available** to include a weapon in the Sanctuary rack. Set **Loot Available** and add an eligible weapon entry to a chest table to make it discoverable.

The shared player attack controller handles wind-up, active time, recovery, input, and animation. Melee attacks reuse the hurtbox sweep with per-swing deduplication. The heavy swing and cast use added Animator states with the existing character frames and separate held-weapon motion. Attack and projectile events and the weapon reference on damage receipts provide hooks for later relics.

A projectile weapon references a `WeaponProjectile` prefab. Each cast fixes the owner, definition, and direction. The bolt sweeps a circle over its travel each physics step, resolves the nearest opposing hurtbox or terrain, and expires on impact, range, or lifetime. The room transition clears the shared transient effects root, including live bolts.

## Equipment and chest state

`PlayerEquipment` owns two slots and the active index. A switch pressed during wind-up or an active attack executes as soon as the hitbox closes. Switching preserves the original cooldown. A staff bolt keeps its original owner and weapon through a swap and disappears at a room transition. The player and equipment survive room transitions. The Sanctuary selection is a separate session loadout. A new run starts with that weapon and an empty second slot.

### Current five-level chest rolls

The seeded category roll uses floor seed and room ID. Room state stores the selected reward, the opened flag, and any unclaimed pickup. Each chest awards exactly one category.

| Ordinary room-clear chest | Configured probability |
| --- | ---: |
| Marks | 70% |
| Heal 1 HP | 10% |
| Relic | 5% |
| Weapon | 10% |
| Heal 2 HP | 5% |

The existing marks payout is preserved at 4 marks (1 authored mark plus 3 from the Marks result). An unavailable relic or weapon converts to that same marks payout. Healing is capped at missing health. A healing roll opened at full health is consumed with no healing.

The Vault rolls 50% unowned relic and 50% weapon. An exhausted relic pool converts the relic roll to a weapon. The entire loot-enabled weapon pool is eligible, including the equipped or previously collected weapon. A physical pickup matching a weapon already carried remains on the floor under the ordinary two-slot rules. There is no second item or marks payout from the Vault. The Warden’s cache remains separate and uses its [boss reward rules](WARDEN.md). The shrine uses its [one-time heal](WORLD_PROGRESSION.md).

| Weapon | Ordinary raw / effective weight | Vault raw / effective weight |
| --- | ---: | ---: |
| Straight Sword | 16 / 16 | 30 / 30 |
| Greatsword | 48 / 24 | 60 / 30 |
| Magic Staff | 72 / 24 | 90 / 30 |

Weapon weights apply after a weapon category wins. Effective weights divide raw weights by 1 plus rarity index. Ordinary rolls exclude the starter and avoid repeating the previous generated weapon drop when another eligible weapon exists. Vault weapon weights are equal after adjustment. Relic identity uses a separate [weighted eligible pool](RELICS.md).

### Prison marks, shops, and the forge

Regular enemy kills grant 1 mark and an Iron Sentinel grants 3. Shops always stock a 1-HP Field Tonic for 9 marks. They add one uniformly selected eligible weapon, excluding carried weapons at level generation, and one weighted eligible relic when available. If both slots are filled by those categories, a 2-HP Strong Tonic appears at 55%. Otherwise, it fills stock to at least three offers when possible. With neither eligible item, a full draught for 25 marks fills the third slot. The Strong Tonic costs 17 marks. Weapon price is 22 plus 8 per rarity tier and relic price is 27 plus 8 per tier. Forge upgrades cost 25 plus 6 per tier. Stock and purchased pickups persist until descent. [Special rooms and floor rules](WORLD_PROGRESSION.md)

The legacy prototype assigns **Bonus Loot** per template. The five-level world references separate combat and treasure tables with category weights and weapon entries. The balance editor command saves current authored values. **Ashbound → Configure Weapons and Loot** imports the art, adds the weapon animations and prefabs, and connects the current dungeon and Sanctuary scenes. Run **Ashbound → Build Windows Sanctuary Prototype** to produce the Windows playtest build.
