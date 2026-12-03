# Player movement and combat

Play from the [Sanctuary Hall](SANCTUARY_HALL.md). Move with **A/D**, jump or double-jump with **Space**, and dash with **Shift**. Attack with the left mouse button, aim up with **W**, and aim down in the air with **S**. Press **Q** to swap carried weapons. See the [controls and build guide](../README.md) for gamepad bindings.

## Movement tuning

| Mechanic | Current setting |
| --- | --- |
| Ground run | 8 units/s. Acceleration 98 and deceleration 125 units/s². |
| Air control | Acceleration 70 and deceleration 58 units/s². |
| Jump | 12 units/s from the ground and 11 for the air jump. Jump release multiplies upward speed by 0.48. |
| Gravity | Rise 30, fall 44 units/s², maximum fall speed 20 units/s. |
| Input forgiveness | 0.11 s coyote time and 0.12 s jump buffer. Minimum supporting contact normal Y is 0.64. |
| Dash | 19 units/s, 0.16 s duration, 0.26 s cooldown, up to 0.15 s immunity. |
| Hurt motion | 0.16 s control lock, horizontal drag 24 units/s², and 0.65 s shared post-hit immunity. |
| Pogo | A qualifying downward Straight Sword hit bounces at 12.2 units/s and restores the air jump and air dash. |

`PlayerControls` collects input edges, and `PlayerMotor` owns movement in fixed physics steps. Terrain is a separate physics layer. The follow camera smooths look-ahead and vertical tracking, clamps to room bounds, snaps at room changes, and applies hit impulse and shake. See [architecture](ARCHITECTURE.md) for component responsibilities and feedback.

## Attacking and taking hits

Melee attacks check the attack box against hurtboxes, deduplicate targets per swing, and stop horizontal hits at solid terrain. The slash renderer uses the same center, angle, and size as the hitbox. A confirmed hit can grant recoil or a downward bounce. Projectile casts carry their direction, owner, and original weapon through equipment changes. [Weapon statistics and equipment](WEAPONS_AND_LOOT.md)

Prison Guards, Iron Sentinels, and Hollow Bats can deal 1 HP on body contact. Their contact shape is the same body collider used for hurtbox queries. Contact damage shares the player’s dash and post-hit invulnerability with incoming attacks, and an enemy still deals contact damage during recovery and stagger. Sustained overlap becomes dangerous again when immunity expires. Attack from outside the body, jump into a downward pogo from above, or dash through the body during its immunity window. [Enemy details](ENEMIES.md)

Frozen Clock can enable critical hits according to the equipped weapon’s configured chance and multiplier. The existing three weapons use 10% and 1.5×. Relic effects resolve after an accepted health change through shared damage receipts. [Relic tuning and effect permissions](RELICS.md)
