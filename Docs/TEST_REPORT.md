# Test report

## Combat foundation

Unity 6000.6.11f1 compiled the scripts with zero errors and zero warnings. The final verification passed **1/1 Edit Mode test and 17/17 Play Mode tests**. The input regression tests temporarily route simulated devices to the player when the Test Runner has focus and restore the original routing afterward.

Inspected 1280 × 720 Game View captures of the starting HUD, a guard winding up, the player's death from repeated guard attacks, and Room Cleared. For the clear-screen capture, the Editor applied lethal strikes through the shared damage component. A separate automated test positioned the player beside each stationary guard and defeated all three using the sword. Other tests exercised the active guard AI. Reloading the room restored five health and three guards.

The Windows x64 build succeeded and Unity reported 138,591,383 bytes of output. A hidden standalone launch remained responsive after seven seconds with graphics and input initialized. Gameplay interaction and the end screens were exercised in Play Mode. The Windows build log contains compute-shader variant warnings from Unity's installed AI Inference package. No combat script uses those kernels.

The Edit Mode asset test checks the combat build entry and the sword's timing and damage settings. The Play Mode assembly includes the eight movement regressions and nine combat checks.

| Combat check | Evidence exercised in the saved arena |
| --- | --- |
| Health and healing | Friendly damage rejection, health reduction, post-hit immunity, healing, and the maximum health cap |
| Moving sword attack | Virtual keyboard and mouse input during a grounded swing, guard damage, and chained finisher selection |
| Duplicate hits | Repeated samples against the same guard with its immunity disabled, plus sampling after the active window |
| Upward attack | An elevated guard takes sword damage |
| Downward attack | A miss keeps falling and a successful strike damages the guard and bounces the player |
| Guard timing | Anticipation before damage and recovery after the active strike |
| Dash defense | A dash through an incoming guard strike, followed by successful damage after its immunity expires |
| Room clear | Sword strikes defeat each guard once, lower the counter to zero, and allow a fresh encounter |
| Player death | Lethal damage disables movement and attacks. Restart restores five health and three guards |

The first combat run exposed a stale ground contact immediately after teleporting the player for a downward attack. The motor now discards the previous contact set for one fixed step after repositioning. Manual feel, hardware gamepad input, and subjective audio balance still need a playtest.

## Movement milestone compilation

Unity 6000.6.11f1 compiled the project with zero reported compilation errors or warnings after the final scene changes.

## Play Mode

The final run of `Ashbound.Tests.MovementCourseTests` passed **8 of 8** tests in the Unity Editor. The fixture loads the saved scene via Unity's SceneManager and runs the normal 2D physics simulation. Its keyboard test queues Input System events, and the other tests supply motor input on fixed-step boundaries.

| Check | Outcome |
| --- | --- |
| Keyboard bindings | Move, jump, dash, and restart succeeded through the configured actions. |
| Jump height | Releasing early reduced the apex. |
| Coyote time | Jumping just beyond a ledge preserved the air jump. |
| Buffered jump | A press before landing executed on contact after both jumps were spent. |
| Air dash | Dash became available again after landing. |
| Collision and camera | A continuous Rigidbody2D dash stopped at the wall. Restart returned the camera to the start. |
| Starting traversal | The arrival ledges led to the checkpoint. |
| Checkpoint and exit | Falling returned the player to the checkpoint. The jump, air jump, and dash crossed the breach, and the exit completed the course. |

The first test run found missing settings and input references on the serialized prefab. The editor script now resolves those assets after opening the empty scene, and the regenerated prefab retains both references.

## Visual inspection

Verified advancing frames in Play Mode and inspected a 1280 × 720 capture with the status and controls HUD, character, background, and terrain. The initial capture exposed borders around the play area. The final capture filled the 16:9 view and the console reported no new runtime errors.

## Windows executable

Unity's Windows x64 build succeeded and reported 138,569,303 bytes of output. A separate process launched `Builds/Movement/Ashbound.exe` and remained responsive through a six-second startup check. Its log confirmed engine startup, Direct3D 12 device creation, and Input System initialization. The process was launched hidden for this smoke test. Course traversal was verified in the Editor.

## Remaining checks

A physical controller and a hands-on movement feel and accessibility pass are pending. The [known issues](KNOWN_ISSUES.md) document lists the remaining Version 0.1 acceptance criteria.

## Tool references

Unity skill references consulted include `unity-cli.md`, `editors-install.md`, `build-run-test.md`, `version-control.md`, `integration-advanced.md`, `playmode-verification-loop.md`, `unity-pipeline.md`, `legacy-2d-physics.md`, and `configure-2d-pixel-perfect.md`. Camera framing follows the [Unity 6.6 Pixel Perfect Camera reference](https://docs.unity.com/en-us/engine/6000.6/manual/unity2d/2d-urp/2d-pixelperfect/ref).
