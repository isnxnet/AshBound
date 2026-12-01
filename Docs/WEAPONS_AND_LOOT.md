# Weapons, equipment, and loot

Select a weapon at the Sanctuary rack, then try it on the practice target. Press **Q** or the left shoulder button to switch carried weapons in a run. **1** and **2** select a slot directly. Use **E** to open a chest, then approach the displayed weapon and press **E** again. With two occupied slots, the pickup replaces the active weapon and leaves the previous weapon on the floor.

## Starting balance

| Weapon | Damage | Cycle | Horizontal or bolt range | Horizontal hit-stop |
| --- | ---: | ---: | ---: | ---: |
| Straight Sword | 2 | 0.23 s | 2.05 units | 38 ms |
| Greatsword | 4 | 0.50 s | 2.95 units | 58 ms |
| Magic Staff | 2 | 0.40 s | 7.5 units | 24 ms |

The sword keeps its fast combo, directional slashes, recoil, and pogo. The greatsword winds up for 100 ms, reduces running speed to 68% during the swing, sweeps multiple targets, and applies 12 units of horizontal knockback and longer stagger with the guard's existing poise limit. The staff winds up for 60 ms and fires a bolt at 19 units per second. Its bolt has lower knockback and can aim up or down. The greatsword and staff forego the sword's pogo.

## Weapon authoring

Create a Weapon asset under `Assets/_Game/Data`. Set a unique ID, style, rarity, display name, description, icon, world sprite, and combat parameters. The existing StraightSword asset derives from this definition and keeps its original asset identity. Set **Starting Available** to include a weapon in the Sanctuary rack. Set **Loot Available** and add an eligible weapon entry to a chest table to make it discoverable.

The shared player attack controller handles wind-up, active time, recovery, input, and animation. Melee attacks reuse the hurtbox sweep with per-swing deduplication. The heavy swing and cast use added Animator states with the existing character frames and separate held-weapon motion. Attack and projectile events and the weapon reference on damage receipts provide hooks for later relics.

A projectile weapon references a `WeaponProjectile` prefab. Each cast fixes the owner, definition, and direction. The bolt sweeps a circle over its travel each physics step, resolves the nearest opposing hurtbox or terrain, and expires on impact, range, or lifetime. The room transition clears the shared transient effects root, including live bolts.

## Equipment and chest state

`PlayerEquipment` owns two slots and the active index. A switch pressed during wind-up or an active attack executes as soon as the hitbox closes. Switching preserves the original cooldown. A staff bolt keeps its original owner and weapon through a swap and disappears at a room transition. The player and equipment survive room transitions. The Sanctuary selection is a separate session loadout. A new run starts with that weapon and an empty second slot.

`LootTable` rolls with a separate seeded stream using floor seed, room ID, and starting weapon eligibility. Room state stores the result, whether the chest was opened, and any weapon left on its pickup point. Standard combat chests retain their authored marks and healing. The weighted bonus is 30% weapon, 12.5% +1 mark, 47.5% +1 heal, or 10% base supplies only. If adjacent weapon results in room generation order match, the second uses an eligible alternative when available. The optional vault guarantees a weapon other than the starting choice. The refuge keeps its authored heal. Rarity adjusts weapon weights without changing weapon stats.

Assign **Bonus Loot** on a room template to customize a chest, including rooms with zero fixed marks or healing. **Ashbound → Configure Weapons and Loot** imports the art, adds the weapon animations and prefabs, and connects the current dungeon and Sanctuary scenes. Run **Ashbound → Build Windows Sanctuary Prototype** to produce the Windows playtest build.
