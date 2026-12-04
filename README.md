# Ashbound

[Documentation index](Docs/README.md)

Ashbound is an offline 2D action roguelite for Windows. The player descends through an underground kingdom, exploring linked platforming rooms and building a loadout before facing the world boss. The first playable release will focus on the Forgotten Prison.

## Start Ashbound

Launch `Builds/Milestone10/Ashbound.exe` with its companion files, or open `Assets/_Game/Scenes/MainMenu.unity` in Unity 6000.6.11f1 and press Play. Choose **New Game** to enter Sanctuary Hall or **Continue** to resume the latest safe checkpoint. Press **Escape** or gamepad **Start** in the dungeon to pause. [Menus, settings, and saves](Docs/APPLICATION.md)

## Sanctuary Hall

You can also open the original Hall directly with **Ashbound → Open Sanctuary Hall**. The Exile and Straight Sword are equipped when play begins. Press **E** by the pedestal or weapon rack to inspect them. **Escape** closes the station panel.

Browse the Straight Sword, Greatsword, and Magic Staff at the rack, then try them on the practice target. Press **E** at the gate to enter the Forgotten Prison. In a run, press **E** to open a chest and again near a weapon to collect it. **Q** switches between the two carried weapons. Choose **Return to Hall** after death or completion. [Weapons and loot guide](Docs/WEAPONS_AND_LOOT.md)

## Dungeon prototype

Watch for weapon poses and warning shapes in mixed encounters. Jump over the Sentinel's ground waves, leave the Bomber's dashed fuse circle, and step clear of the Acolyte's diamond rune. Open `Assets/_Game/Scenes/EnemyLab.unity` in Unity to test the roster with **F4** and relics with **F3**. [Enemy guide](Docs/ENEMIES.md)

Bind discovered relics with **E**. Press **I** to inspect your bound relics. The optional Vault contains one relic or weapon. [Relic guide](Docs/RELICS.md)

Explore levels **1-1 through 1-5**. Press **E** at each Iron Descent to advance, keeping your health, weapons, relics, and marks. Spend marks with the Wandering Trader or at a Relic Forge, and use the Lantern Refuge for limited healing. The Warden is on 1-5. Defeat it, claim the cache, and use the descent seal to finish. Press **Tab** to expand the minimap or **R** to restart. In Unity, **Ashbound → Open Warden Lab** opens the dedicated test scene. [Warden guide](Docs/WARDEN.md)

Move with **A/D**, jump or air jump with **Space**, and dash with **Left Shift**. Click **left mouse** to slash. Hold **W** to swing up or **S** in the air to swing down and bounce on a hit. Jump through thin iron, timber, and chain-supported walkways. Hold **Left Ctrl** to crouch on stone. Press it on a one-way deck to drop one level. Release and press it again to drop through another deck. The down-plus-jump chord is also available.

Use **New run**, **Replay seed**, or the signed seed field on either end screen. To start a standalone run at a specific seed, pass `--seed 12345` to the executable. In Unity Play Mode, **F2** opens the seed and full-map tools.

Use **Ashbound → Application → Build Milestone 10 for Windows** for the title-to-Hall-to-dungeon loop. **Ashbound → Rooms → Preview Prison Room** opens the editor room tester. **Ashbound → Validate Dungeon Templates** checks the catalog and 1,000 five-level seeds. See the [room authoring guide](Docs/DUNGEON_ROOMS.md) for template setup.

## Combat prototype

Launch `Builds/Combat/Ashbound.exe` with its companion files, or open `Assets/_Game/Scenes/CombatArena.unity` and press Play. Defeat all three Prison Guards. Watch for the raised blade and amber armor before a guard strikes.

Move with **A/D**, jump or air jump with **Space**, and dash with **Left Shift**. Click the **left mouse button** to slash. Click again during recovery to chain a second swing. Hold **W** to attack upward or hold **S** in the air to strike downward. A downward hit restores the air jump and air dash and bounces you upward. Press **R** to restart at any time. Both end screens also have a Restart button.

Use **Ashbound → Build Windows Combat Prototype** for a Windows build and **Ashbound → Regenerate Combat Arena** to recreate the authored room from the movement scene. Sword tuning lives in `Assets/_Game/Data/StraightSword.asset`. Run the Ashbound Edit Mode and Play Mode test assemblies through Unity Test Runner.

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

Press **F6** in the Editor or developer build to open the [runtime testing tools](Docs/DEVELOPER_TOOLS.md). Build the current Windows packages from **Ashbound → Application**.

See [progress](Docs/PROGRESS.md), the [test report](Docs/TEST_REPORT.md), and the [roadmap](Docs/ROADMAP.md).
