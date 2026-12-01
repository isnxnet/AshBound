# Test report

## Combat, movement, and AI polish pass

Unity 6000.6.11f1 compiled all scripts and shaders with **zero errors** and **zero script warnings**. After the final edits and scene regeneration (`CombatArena.unity` and `MovementCourse.unity`), the automated suite passed **1/1 Edit Mode test and 24/24 Play Mode tests**:

- **Edit Mode (`Ashbound.EditModeTests`)**: `1/1` passed (`CombatBuildEntryAndSwordDefinitionAreAvailable`).
- **Play Mode (`Ashbound.PlayModeTests`)**: `24/24` passed (`8/8` `MovementCourseTests` + `16/16` `CombatArenaTests`).

### Automated combat & movement checks exercised

| Check | Outcome | Evidence exercised |
| --- | --- | --- |
| Health & immunity | Passed | Friendly damage rejection, damage, post-hit immunity, healing, and max-health cap |
| Moving attack & combo | Passed | Virtual keyboard + mouse input during running swing, single hit per swing, and chained finisher |
| Duplicate-hit prevention | Passed | Repeated hitbox sampling against the same guard with immunity disabled and after end |
| Horizontal recoil & knockback | Passed | Player backward recoil on hit, guard stagger state, and guard horizontal knockback displacement |
| Miss recoil suppression | Passed | Missing an attack in empty air produces zero player recoil |
| Upward slash | Passed | Elevated guard receives upward sword damage |
| Downward pogo & miss | Passed | Missing downward attack keeps falling; mid-body downward hit damages guard, bounces player, and restores air jump & dash |
| Hit-stop input buffering | Passed | Attack queued during `Time.timeScale == 0` hit-stop fires chained finisher once time resumes |
| Guard telegraph & recovery | Passed | Faster telegraph precedes damage and transitions cleanly into recovery |
| Dash i-frames | Passed | Timed dash dodges guard attack and post-dash immunity expires cleanly |
| Guard elevated pursuit | Passed | Elevated guard on Watch platform drops down onto the floor when player approaches below |
| Multi-guard coordination | Passed | Two converging guards avoid stacking on the same coordinate and do not initiate telegraphs on the same frame |
| Guard deadzone closure | Passed | Guard standing just outside attack range (`1.75` units) closes the remaining gap and attacks a stationary player |
| Aggressive enemy start | Passed | Guard closes in and damages a stationary player who never attacks, even after a stale static telegraph timestamp |
| Room clear & restart | Passed | Defeating all three guards clears the room; restart restores 5 health and 3 guards |
| Player death & restart | Passed | Lethal damage disables controls/motor/sword until restart |
| Movement regressions (8 tests) | Passed | Keyboard/gamepad bindings, variable jump height, coyote time, buffered landing jump, air-dash recharge, wall dash stop + camera recenter, checkpoint respawn & breach traversal, and starting ledges |

### Live Play Mode visual & runtime inspection

Entered Play Mode in the Unity Editor (`CombatArena.unity`), verified `Time.frameCount` advancing (`playerLoopTicking: true`), executed scripted run/attack/pogo/up-slash sequences, and inspected captured 1280 × 720 Game View frames (`baseline`, `live_start`, `live_hit_impact`, `live_pogo_hit`, `live_up_slash`):

- Verified removal of the static floating idle sword, clean 48 × 56 player poses, animated directional horizontal crescent and dome slash sequences, crimson guard cleave arcs, bright white `SpriteHitFlash` activation, and hit-cross spark bursts.
- Live inspection caught two issues that were subsequently fixed and re-verified: `PrisonGuard.sight` (`9.5` -> `8.0`) so Guard 1 does not immediately sprint to player spawn before player input, and `CombatHud` bottom bar compacting + guard hitbox `originHeight` (`0.95`) alignment.

### Standalone Windows build

`Ashbound.Editor.CombatArenaSetup.BuildWindows` succeeded (`Builds/Combat/Ashbound.exe`, `139,072,307` bytes reported by Unity). The build log contains only pre-existing compute-shader variant warnings from `com.unity.ai.inference` (`ConvGeneric.compute`), which no Ashbound runtime code uses. A 4-second standalone launch smoke test remained alive (`aliveAfter4s=True`) without crashing.

### Limitations

Automated tests and scripted Play Mode checks verify physics, state transitions, hit-stop buffering, recoil/knockback mechanics, and visual frame output, but cannot verify subjective human feel, audio mix balance across hardware speakers, or physical controller feel. A hands-on playtest with `Builds/Combat/Ashbound.exe` is recommended.
