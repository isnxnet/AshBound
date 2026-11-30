# Ashbound

Ashbound is an offline 2D action roguelite for Windows. The player descends through an underground kingdom, exploring linked platforming rooms and building a loadout before facing the floor boss. The first playable release will focus on the Forgotten Prison.

## Movement prototype

Open the project in Unity **6000.6.11f1**, then open `Assets/_Game/Scenes/MovementCourse.unity` and press Play. With a Windows build, run `Builds/Movement/Ashbound.exe` from its build folder.

| Action | Keyboard | Gamepad binding |
| --- | --- | --- |
| Move | A / D or arrows | Left stick or D-pad |
| Jump / air jump | Space | South face button |
| Dash | Left Shift | Right shoulder |
| Restart course | R | Select / View |

Hold Jump for more height. Climb to the teal checkpoint, then combine a jump, air jump, and dash across the long breach. Reach the amber lantern to finish. Falling returns you to the latest checkpoint.

## Build and test

Run **Ashbound → Build Windows Movement Prototype** from Unity. With the project closed, run `unity run . -- -executeMethod Ashbound.Editor.MovementPrototypeSetup.BuildWindows` using the Unity CLI. If the CLI cannot find the installed Editor, pass `--editor-path` with the full path to `Unity.exe` before the `--` separator. Keep the executable with its companion files when moving the build.

Run the `Ashbound.Tests.MovementCourseTests` fixture from Unity Test Runner in Play Mode. The course and prefab can be rebuilt with **Ashbound → Regenerate Movement Course**, which replaces the generated scene and prefab. Movement tuning stays in `Assets/_Game/Data/PrisonMovement.asset`. Regenerate the original PNGs with `python Tools/generate_movement_art.py` in an environment with Pillow, then regenerate the course.

See [progress](Docs/PROGRESS.md), the [test report](Docs/TEST_REPORT.md), and the [roadmap](Docs/ROADMAP.md).
