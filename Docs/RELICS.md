# Relics and synergies

Relics are passive for the current dungeon run. Open a chest with **E**, then approach a floating relic and press **E** again to bind it. The Vault has a relic on the left and a weapon on the right. Relics occupy their own inventory. Press **I** or click the right stick to inspect bound relics. **I**, **Escape**, or another right-stick click closes the panel.

## Initial balance

| Relic | Rarity | Effect |
| --- | --- | --- |
| Ember Heart | Uncommon | Ignites eligible targets for 3 s on a 0.5 s schedule. The full uninterrupted burn deals 50% of base damage, rounded to whole health with a minimum of 1. |
| Fractured Mirror | Rare | Spawns two fragments at ±32° from a confirmed primary bolt hit. Each deals 50% of base damage, with 66% of reach and 75% of lifetime. Fragments skip the original enemy. |
| Thunderstep | Uncommon | An accepted dash bursts for 1 damage in a 3 × 1.6 unit area just ahead of the player. Each target can take damage once per dash. |
| Phantom Blade | Rare | The first surviving target hit by a primary attack has a 24% chance of a 60%-damage follow-up after 0.12 s. A successful roll starts a 0.40 s cooldown. The strike is canceled if the target dies, unloads, or moves behind terrain. |
| Blood Bloom | Uncommon | Eligible guard kills have a 20% chance to restore 1 health while the player is injured. The chance is skipped at full health. |
| Gravity Stone | Rare | A confirmed downward melee hit triggers one 4 × 1.25 unit burst at the target's height. It deals 65% of base damage to other eligible targets. |
| Frozen Clock | Uncommon | While bound, primary weapon hits can crit at 10% for 1.5× damage by default. Critical hits slow surviving guards' ground movement by 36% for 1.7 s. |
| Iron Soul | Common | Adds 1 maximum health and fills that point. Removing the modifier clamps current health to the original cap. |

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

Combat bonus weights are 140 relic, 60 effective weapon across the two eligible weapon entries, 95 heal, 25 mark, and 20 base supplies only. Relics therefore have a 41.2% raw category chance when the pool has eligible entries. The optional Vault reserves its relic first and keeps a weapon reward. If the mandatory route rolls zero relics, a chest from the second fight onward gains a relic. A promoted chest keeps its weapon if it already rolled one. Each generated relic reserves its ID before anyone opens a chest. Exhausted catalogs fall back to the remaining categories. Fractured Mirror has a 0.52 loot weight multiplier for melee starters and can still appear in those runs.

Chest results use seed and room ID with an independent relic-selection stream. Unclaimed drops reconstruct at the same chest-side marker on revisit. Collected drops stay consumed. Run inventory and health modifiers live on the player, room status effects on the enemies, and generated attacks under the room transient root. A transition clears pending phantom strikes and room-local objects. Death, completion, or restart clears the inventory. The Sanctuary's practice loadout uses its own scene instance.

## Author and test a relic

Create an Ashbound Relic asset, assign a stable ID, display text, rarity, weight, point-filtered icon and pickup, optional effect sprite and cue, and a managed `RelicEffect` handler. Keep handler fields as tuning. Store runtime timers or per-attack permissions on `RelicSlot`, `EnemyStatus`, or the attack token. Include the asset in the catalog and specify which damage kinds it consumes or creates. Check whether each new kind may cause a kill effect, status, secondary hit, or movement reaction.

**Ashbound → Configure Relics** imports the generated art, configures initial definitions and chests, and saves the Sanctuary and dungeon references. **F3** in the Editor and Development Builds opens the test panel. Use the individual relic buttons, **Clear all relics**, or a preset. Frost enables forced combat procs. Projectile and aerial presets select a suitable weapon in the Hall, and the weapon rack is available for other combinations. The Hall's reset button restores the dummy and clears practice attacks. A normal run always starts with an empty inventory.
