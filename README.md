# Ashbound

[Documentation index](Docs/README.md)

Ashbound is an offline 2D action roguelite for Windows. The player descends through an underground kingdom, exploring linked platforming rooms and building a loadout before facing the world boss. The first playable release will focus on the Forgotten Prison.

## Build and test

Run **Ashbound → Build Windows Movement Prototype** from Unity. With the project closed, run `unity run . -- -executeMethod Ashbound.Editor.MovementPrototypeSetup.BuildWindows` using the Unity CLI. If the CLI cannot find the installed Editor, pass `--editor-path` with the full path to `Unity.exe` before the `--` separator. Keep the executable with its companion files when moving the build.

Run the `Ashbound.Tests.MovementCourseTests` fixture from Unity Test Runner in Play Mode. The course and prefab can be rebuilt with **Ashbound → Regenerate Movement Course**, which replaces the generated scene and prefab. Movement tuning stays in `Assets/_Game/Data/PrisonMovement.asset`. Regenerate the original PNGs with `python Tools/generate_movement_art.py` in an environment with Pillow, then regenerate the course.

Press **F6** in the Editor or developer build to open the [runtime testing tools](Docs/DEVELOPER_TOOLS.md). Build the current Windows packages from **Ashbound → Application**.

See [progress](Docs/PROGRESS.md), the [test report](Docs/TEST_REPORT.md), and the [roadmap](Docs/ROADMAP.md).
