# Relics and synergies

Relics are passive for the current dungeon run. Open a chest with **E**, then approach a floating relic and press **E** again to bind it. The Vault yields one reward. Relics appear to the left of the chest and weapons to the right. Relics occupy their own inventory. Press **I** or click the right stick to inspect bound relics. **I**, **Escape**, or another right-stick click closes the panel.

## Normal and upgraded effects

| Relic | Rarity | Normal effect | Upgraded effect | Forge price |
| --- | --- | --- | --- | --- |
| Ember Heart | Uncommon | Ignites eligible targets for 3 s on a 0.5 s schedule. The full uninterrupted burn deals 50% of base damage, rounded to whole health with a minimum of 1. | Adds 1 total damage to each refreshed burn. | 31 marks |
| Fractured Mirror | Rare | Spawns two fragments at ±32° from a confirmed primary bolt hit. Each deals 50% of base damage, with 66% of reach and 75% of lifetime. Fragments skip the original enemy. | Fires three fragments at −32°, 0°, and +32° with the same limits. | 37 marks |
| Thunderstep | Uncommon | An accepted dash bursts for 1 damage in a 3 × 1.6 unit area just ahead of the player. Each target can take damage once per dash. | Deals 2 damage in the same area. | 31 marks |
| Phantom Blade | Rare | The first surviving target hit by a primary attack has a 24% chance of a 60%-damage follow-up after 0.12 s. A successful roll starts a 0.40 s cooldown. The strike is canceled if the target dies, unloads, or moves behind terrain. | Raises the proc chance to 36%. Damage, delay, and cooldown remain the same. | 37 marks |
| Blood Bloom | Uncommon | Eligible player-owned kills have a 10% chance to restore 1 health while injured. Full health skips the roll. | Replaces the 10% roll with an 18% roll. Each success heals 1 HP. | 31 marks |
| Gravity Stone | Rare | A confirmed downward melee hit triggers one 4 × 1.25 unit burst at the target's height. It deals 65% of base damage to other eligible targets. | Widens the burst to 5.4 × 1.25 units, preserving normal pogo. | 37 marks |
| Frozen Clock | Uncommon | While bound, primary weapon hits can crit at 10% for 1.5× damage by default. Critical hits slow surviving guards' ground movement by 36% for 1.7 s. | Extends the slow to 2.38 s. Slow strength, critical chance, and boss resistance use the same rules. | 31 marks |
| Iron Soul | Common | Adds 1 maximum health and fills that point. Removing the modifier clamps current health to the original cap. | Adds 2 maximum health total and fills the single additional point once. | 25 marks |

Damage percentages use base weapon damage and round to whole units at resolution. Ember keeps one burn per enemy. A refresh extends the timer, preserves tick cadence and accrued damage, and keeps the stronger potency and its source. Frost refreshes one timer and keeps the strongest active slow. Guard knockback, jump impulses, telegraphs, and attacks keep their original timing.

## Effect permissions

| Source | Ignite | Split | Phantom | Critical frost | Gravity | Eligible Blood Bloom kill |
| --- | --- | --- | --- | --- | --- | --- |
| Primary melee | Yes |  | One roll per attack | On crit | Downward hit | Yes |
| Primary bolt | Yes | Yes | One roll per attack | On crit |  | Yes |
| Mirror fragment | Yes |  |  |  |  | Yes |
| Phantom | Yes |  |  |  |  | Yes |
| Thunderstep | Configurable, on |  |  |  |  | Yes |
| Gravity shockwave | Configurable, on |  |  |  |  | Yes |
| Burn |  |  |  |  |  | Yes |

A confirmed `DamageReceipt` identifies the owner, target, kill, weapon, direction, base and resolved damage, kind, and critical flag. Each primary attack has a token for once-per-action effects. Projectiles carry their launch-time context through a swap. The health system publishes receipts after accepting damage. Direct weapon attacks retain ordinary immunity and impact feedback. Relic damage can follow a primary hit through guard immunity and uses light feedback without starting a new stagger, granting recoil, or extending global hit-stop. Player damage keeps its normal immunity rules. Dummies and unloading objects cannot award Blood Bloom healing.

## Loot and persistence

Combat chests roll a 5% relic category and the Lockbox Vault rolls a 50% relic category. An exhausted pool falls back to marks in combat chests and to a weapon in the Vault. The Warden cache keeps its separate reward. Eligible results are weighted by base weight × starter compatibility ÷ (1 + rarity index), then normalized across the eligible pool. Rarity indices are Common 0, Uncommon 1, and Rare 2. The only compatibility adjustment is a 0.52 multiplier for Fractured Mirror with a melee starter.

| Relic | Base weight | Effective weight with staff starter | Effective weight with melee starter |
| --- | ---: | ---: | ---: |
| Ember Heart | 26 | 13 | 13 |
| Fractured Mirror | 24 | 8 | 4.16 |
| Thunderstep | 22 | 11 | 11 |
| Phantom Blade | 25 | 25/3 | 25/3 |
| Blood Bloom | 22 | 11 | 11 |
| Gravity Stone | 25 | 25/3 | 25/3 |
| Frozen Clock | 22 | 11 | 11 |
| Iron Soul | 15 | 15 | 15 |

Upgrade a bound relic at a forge once per station. The existing slot changes effect and retains its identity, cooldown, pending strikes, eligibility, and proc tokens. Death and completion clear both versions. See [chest and merchant rules](WEAPONS_AND_LOOT.md) and [forge placement](WORLD_PROGRESSION.md).

### Historical prototype loot

Milestone 5 combat bonus weights were 140 relic, 60 effective weapon across the two eligible weapon entries, 95 heal, 25 mark, and 20 base supplies only. Relics therefore have a 41.2% raw category chance when the pool has eligible entries. The optional Vault reserves its relic first and keeps a weapon reward. If the mandatory route rolls zero relics, a chest from the second fight onward gains a relic. A promoted chest keeps its weapon if it already rolled one. Each generated relic reserves its ID before anyone opens a chest. Exhausted catalogs fall back to the remaining categories. Fractured Mirror has a 0.52 loot weight multiplier for melee starters and can still appear in those runs.

Chest results use seed and room ID with an independent relic-selection stream. Unclaimed drops reconstruct at the same chest-side marker on revisit. Collected drops stay consumed. Run inventory and health modifiers live on the player, room status effects on the enemies, and generated attacks under the room transient root. A transition clears pending phantom strikes and room-local objects. Death, completion, or restart clears the inventory. The Sanctuary's practice loadout uses its own scene instance.

## Author and test a relic

Create an Ashbound Relic asset, assign a stable ID, display text, rarity, weight, point-filtered icon and pickup, optional effect sprite and cue, and a managed `RelicEffect` handler. Keep handler fields as tuning. Store runtime timers or per-attack permissions on `RelicSlot`, `EnemyStatus`, or the attack token. Include the asset in the catalog and specify which damage kinds it consumes or creates. Check whether each new kind may cause a kill effect, status, secondary hit, or movement reaction.

**Ashbound → Configure Relics** imports the generated art, configures initial definitions and chests, and saves the Sanctuary and dungeon references. **F3** in the Editor and Development Builds opens the test panel. Use the individual relic buttons, **Clear all relics**, or a preset. **Upgrade all bound relics** exercises the upgraded effects. Frost enables forced combat procs. Projectile and aerial presets select a suitable weapon in the Hall, and the weapon rack is available for other combinations. The Hall's reset button restores the dummy and clears practice attacks. A normal run always starts with an empty inventory.
