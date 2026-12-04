# The Warden of the Forgotten Prison

Level 1-5 of the Forgotten Prison always ends in the Warden’s Chamber. Enter through the marked gate, survive three phases, claim the Warden’s cache, and open the descent seal. The gate behind the player stays barred until the run ends. The level’s selected special rooms remain available before entry.

## Attack presentation and reach

Weapon preparation and impact effects communicate the hammer, the chain, and the charge. Ground sparks mark Rupture. Targeted leap landings and falling debris use a warm ground light with ash and falling stone. The F6 Hitboxes tab can overlay the corresponding active and anticipated damage queries in developer builds.

Sweep and lash keep their inside edge anchored to the weapon side. The leap and charge keep their centerline and floor clearance. Rupture and Collapse retain their authored damage footprints.

## Arena and phases

The chamber is 38 × 13 world units with a flat floor, room bounds on both sides, and four compatible arrival markers. The Warden starts at the center. The first introduction lasts 2.65 seconds. Later visits during the same play session use a 0.9-second introduction. Combat waits for the player's controls and camera to return.

| Phase | Health | Pattern |
| --- | --- | --- |
| I · The Jailer’s Judgment | Above 65% | Hammer Sweep, Ground Rupture, Executioner’s Charge |
| II · Broken Shackles | 65% to above 30% | Adds Leaping Execution and Chain Lash. The Warden walks faster and favors leaping toward distant or airborne targets. |
| III · The Last Execution | 30% or below | Adds Prison Collapse, shortens recovery and positioning pauses, keeps the original wind-ups, and schedules Collapse after three other eligible moves. |

A weighted, seeded selection considers range, height, approach space, per-move cooldown, and recent repeats. It permits at most two copies of a move in succession. The Warden has 150 health, brief hit immunity, and anchored movement. Hits flash the armor and preserve player recoil, hit-stop, and downward pogo. Legitimate weapon and relic damage can skip a phase. A transition clears hostile fields, lasts 0.85 seconds, and never refills health. Damage can still resolve while the Warden transitions.

## Attack data

Timing is in seconds. Recovery is the Phase I/II value. Phase III multiplies recovery by 0.9. Inspect the six `EnemyAttack` assets and the `Warden` definition in `Assets/_Game/Data/Warden` for visual, cooldown, reach, and attack selection tuning.

| Attack | Wind-up | Execution | Recovery | Damage | Read and respond |
| --- | --- | --- | --- | --- | --- |
| Hammer Sweep | 0.46 | 0.16 active | 0.62 | 2 | The backswept hammer signals a committed 3.80 × 1.64 swing. Back away, dash through, or clear its height. |
| Ground Rupture | 0.70 | 0.92 wave travel | 0.75 | 1 | The hammer rises overhead. Two 1.55 × 0.83 waves move left and right at 10 units per second. Jump over a wave and approach during recovery. |
| Executioner’s Charge | 0.53 | Up to 0.80 travel | 0.80 | 2 | A shoulder-led stance and trailing sparks show the committed direction. The 2.61 × 2.14 damage area follows the charge at 17 units per second. The Warden brakes before the wall. |
| Leaping Execution | 0.53 | 0.68 flight + 0.20 active | 0.86 | 2 | A fixed ground glow marks a 3.83 × 1.72 landing area. Leave that area before the boss lands. |
| Chain Lash | 0.45 | 0.18 active | 0.61 | 1 | The Warden draws out the chain. The 5.92 × 0.95 footprint is wider and lower than the hammer. Jump the chain and close the distance. |
| Prison Collapse | 1.04 | 0.22 active | 0.90 | 2 | Three fixed 3.10 × 4.15 zones mark falling debris. Each pair leaves at least 3.5 units of open space. Move into a gap while the stones fall. |

Hammer width decreased 12% and height 9%. Chain width decreased 11%. Charge width and height decreased 10% and 11%. Leap width and height decreased 10% and 12%. The saved attack definitions still own timing, damage, and cooldown. The move controller applies these adjustments before requesting the damage area.

## Attack selection weights

| Attack | Base weight | Horizontal distance | Highest target offset | Cooldown | Knockback impulse |
| --- | ---: | --- | ---: | ---: | ---: |
| Hammer Sweep | 2.20 | 0–4.65 | 2.0 | 0.55 s | 7.75 |
| Ground Rupture | 1.15 | 0–12 | 5.6 | 2.20 s | 5.50 |
| Executioner’s Charge | 1.15 | 4.8–17 | 3.1 | 2.70 s | 7.75 |
| Leaping Execution | 1.20 | 0–17 | 9.0 | 2.70 s | 7.75 |
| Chain Lash | 1.25 | 2.2–7.1 | 2.6 | 1.60 s | 5.50 |
| Prison Collapse | 1.60 | 0–40 | 12.0 | 4.60 s | 7.75 |

Eligible attacks use normalized relative weights. Hammer doubles within 4 units, leap doubles beyond 7 units or above a 1.8-unit target offset, charge multiplies by 1.6 beyond 8 units, and chain multiplies by 1.5 beyond 4.5 units. A repeat uses 24% of its weight. Charge needs at least 4 units of travel space. After Collapse, at least two other choices must pass before Collapse can enter the roll. It takes priority after three when eligible. The Warden’s body remains harmless on contact.

## Lifecycle and relics

`WardenBoss` handles phases, selection, movement, hit feedback, and lifecycle. `WardenMoves` commits each attack and uses shared `EnemyHazard` for warning, active shape, terrain checks, damage ownership, and immunity. A boss-owned effects root lets transitions, death, or scene unloading remove boss hazards while the corresponding player effects can finish. Arena and run state stay in `RoomTemplate` and `DungeonRun`.

Straight Sword can punish from either side or use downward pogo. Greatsword can land a full swing during recovery. Magic Staff can reach across the floor, while charge and leap pressure it at range. Ember Heart can continue burning during phase transitions. Frozen Clock modifies positioning speed at 45% of its usual slow, leaving committed timings unchanged. Fractured Mirror fragments exclude the original target. A valid lethal hit can trigger Blood Bloom once. Iron Soul lasts through the encounter. The player's death stops the boss and prevents any reward.

After a 1.2-second defeat beat, the cache awards six prison marks and offers a seeded unowned relic from the existing catalog. An exhausted catalog changes the cache to ten marks. Claim the dropped relic before opening the seal. Victory shows fight time, run time, encounters cleared, marks, relic count, and seed. **Return to Hall** restores the selected starting loadout for a new run.

## Developer arena

Choose **Ashbound → Open Warden Lab** and press Play. **F5** toggles controls. Choose a starter and optional second weapon, switch with **Q**, and use **F3** for individual relics or presets. Hold automatic selection to isolate a move. The panel shows state, phase, health, and attack cooldowns. Enable **Draw combat bounds** and the Game View’s **Gizmos** to inspect the collider and warning or active bounds. **R** retries with the current build. **Clear build and retry** resets the weapons and relics. The lab uses the production prefab, attack assets, and room.

To extend the system, author a boss definition and prefab plus an arena template, add committed move geometry in the controller's move module, and validate all entrances. Keep transition and death cleanup scoped to that boss's hazards. Test fixed warning positions, skips, immunity, and the full reward route before adding another chamber.

Run `python Tools/generate_warden_assets.py` with Pillow to regenerate the original art and audio. **Ashbound → Configure Warden Assets** configures imports and serialized assets using Unity. See [test evidence](TEST_REPORT.md), [asset provenance](ASSET_MANIFEST.md), and [remaining playtest gaps](KNOWN_ISSUES.md).
