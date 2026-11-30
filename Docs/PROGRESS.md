# Development progress

## Environment and planning

- Preserved the existing Universal 2D project, scenes, template assets, and package versions. The open Editor uses Unity 6000.6.11f1 with URP 17.6.0, the 2D Renderer, Input System 1.20.1, Unity Pipeline 1.0.1, and Test Framework 1.8.0. The standard renderer and template packages are sufficient for the movement milestone.
- Verified CLI 1.0.1 and the live Unity Pipeline connection by querying the Editor, compiling scripts, and invoking editor automation. The sandbox blocked local socket access, so the Editor checks used the approved local connection. The CLI update CDN was unreachable. The Editor remains pinned to the project's recorded version.
- Initialized local Git 2.55 and checkpointed the existing project as `009f735`. The private AshBound repository on GitHub is configured as `origin`.
- Ran the local art generator with Python 3.15.2 and Pillow 13.0.0. NumPy 2.5.5 imported successfully. PixelLab answered a read-only query. The prior `ToolchainAudit/Evidence` contains GIMP, Krita, PixelLab, and ImageGen exports and stays local. GIMP and Krita are installed, and FFmpeg, Aseprite, and Pixelorama were absent from the shell path. Audio generation was deferred, so ElevenLabs was not exercised.
- Preserved the original creative specification in [Game design](GAME_DESIGN.md) and established the [art bible](ART_BIBLE.md), [roadmap](ROADMAP.md), [test report](TEST_REPORT.md), and [asset manifest](ASSET_MANIFEST.md).

## Movement prototype

The saved MovementCourse scene and prefab support acceleration, variable jump height, coyote time, buffered jump input, a double jump, a limited air dash, terrain collision, camera following, and checkpoint recovery. All eight Play Mode tests passed. The Windows x64 prototype built to `Builds/Movement` and passed the startup smoke test. Use the prototype or the Unity scene to review movement feel before tuning for combat. See the [test report](TEST_REPORT.md) for verification and [known issues](KNOWN_ISSUES.md) for release gaps.

## Combat prototype

The guard gallery adapts the saved movement scene into a bounded room with two ground guards and an elevated sentry. The player starts with five health, a straight sword, and a two-swing combination. Directional attacks, pogo, dash immunity, telegraphed enemy strikes, death, room clear, and scene restart run through the normal combat scene. The first art and audio pass uses original locally generated assets. Verification is recorded in the [test report](TEST_REPORT.md).
