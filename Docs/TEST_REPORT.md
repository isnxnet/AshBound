# Test report

## Visual Benchmark

### Automated regression checks

All 80 existing Play Mode tests passed in the initial run. The initial Edit Mode run found that the saved Cellblock copy was included by the encounter test's asset search. The final scene clones the template in memory and the catalog contains the original 36 room assets. All 22 Edit Mode tests passed after the fix, including the thousand-floor encounter selection check.

### Game View comparison

Captured the original Cellblock look and the benchmark look at 1280 × 720 from camera position (0, 3.625, −10), with 32 PPU and the 640 × 360 pixel-art reference. The first iteration hid actor detail in shadow and put a hard edge on the new mist. The final scene restores actor visibility, softens the mist, and keeps the warm torch, cool shrine, player, and training target distinct. Stage props, floor normal detail, foreground chain, reflected shrine glow, and slash silhouettes were inspected in Play Mode. The camera retained the same framing when Upscale Render Texture reduced the intermediate to 640 × 360. At that resolution the gradients looked coarser.

All five volume presets loaded with seven volume components each. An actual sword swing hit the dummy for 2 damage, and the dummy recorded a Magic Staff hit after switching weapons. The scene rendered the impact, arrival, and boss samples through their separate visual cues. Toggling torch shadows changed the area around the cast ironwork in a matched capture. The final benchmark check reported zero active Unity Console errors or warnings.

### Light texture scale

Measured 240 Editor frames per setting after 40 warm-up frames, then repeated in reverse order, on an RTX 3070 Ti. VSync and the frame cap were off. The table reports elapsed frame time and Unity's GPU timing counter in milliseconds. The GPU times do not establish a standalone GPU budget.

| Scale | Median frame time, first / second | p95 frame time, first / second | Median GPU, first / second |
| --- | ---: | ---: | ---: |
| 0.50 | 3.52 / 3.73 | 4.05 / 5.18 | 0.32 / 0.36 |
| 0.75 | 3.94 / 3.50 | 4.62 / 4.20 | 0.33 / 0.35 |
| 1.00 | 3.66 / 3.66 | 4.45 / 4.38 | 0.30 / 0.29 |

In the locked-framing captures, both higher scales differed from 0.50 by 0.10 or less per RGB channel on average on an 8-bit scale. The timing ranges overlapped and the visible improvement was small in this scene. The existing 0.50 default stays in use. Raw timings, before and after, scale comparisons, and combat captures are in `Builds/VisualBenchmark`.

## Milestone 11 · Gameplay refinement and developer tools

### Automated checks

Unity 6000.6.11f1 passed **22 Edit Mode and 80 Play Mode tests** after the Chainwell spawn markers were realigned to the raised platform. The suite covers the five-level run, seeded encounter budgets, weapons and relics, saves, all six Warden moves, and Warden wins with each starting weapon. The spawn regression verifies inactive enemies during the warning, paused countdown, locked gates, and cleared-room persistence. The movement tests cover the shortened capsule, blocked standing and jumping, jumping from crouch, stacked platform drops, knockback, and ordinary solid collision. The spawn regression was rerun after the ember presentation pass.

### Scripted play and visual inspection

- Reused Aseprite 1.3.18.6-dev. The disposable RGBA round trip and three-frame tagged animation export passed.
- Inspected idle, greeting, purchase, and item inspection in shops generated from seeds 8241 and −1923. The fixed counter occluded the trader's body across all sampled poses. The test checked insufficient funds, a successful purchase, rejection of the sold offer, and sold stock on re-entry.
- Loaded 18 representative template categories and shapes in Empty Room mode. Each load finished with one player, camera, and room view. The Tower's encounter materialized in 0.720 seconds from the visible warning. All six ordinary archetypes spawned and were removed through the production actor path.
- Exercised all three weapon inputs while crouched in the Intake passage. The player remained low after release until the capsule cleared the passage. Flight refused a collision restore inside solid terrain and returned to a clear position on reset. Invincibility and Iron Soul grant, upgrade, downgrade, and removal used real health values.
- Inspected normal and debug views of the Warden's hammer. The active query appeared as an overlay only when the debug category was enabled. F6 opening, input capture, pause, and time restoration were tested with Editor Input System events.
- Built Windows x64 Developer and Release players. Both opened the normal title and Sanctuary Hall. In the standalone Developer player, F6 opened and closed the unobstructed developer panel. Loaded Cellblock, spawned a production Guard with the delay, and viewed terrain and character outlines. The final player also placed an immediate Guard at a floor point selected with the cursor, then removed it without a reward. Added 25 practice Marks, died in the test room, and resumed the original Intake checkpoint with 0 Marks and full health. Release assembly inspection verified that it excludes the developer console and runtime hitbox types.

The final scripted room preview checks reported zero current Unity Console errors or warnings. Game View evidence is in `Builds/Milestone11/Evidence`. Native verification used a disposable local save directory. Unassisted full runs and broad controller coverage remain open.


## Milestone 10 · Final visual refinement and application

### Aseprite verification

Verified `D:/Program Files/Aseprite/Aseprite.exe` from Codex PowerShell as `Aseprite 1.3.18.6-dev`. The executable reported batch, Lua scripting, sheet and JSON output, and animation tag options. `python Tools/verify_aseprite.py` imported an original 16 × 16 PNG, saved editable `.aseprite` files, and exported all RGBA pixels without changes. It also exported a three-frame sheet with the `flicker` tag and verified 100, 160, and 240 ms frame durations. The native GUI opened and responded to a file-dialog shortcut. The check used the existing installation and disposable workspace assets.

### Automated regression

Unity 6000.6.11f1 compiled with no script errors or warnings. All 22 Edit Mode and 79 Play Mode tests passed. Coverage includes deterministic five-level generation, corruption and interrupted-write recovery, title navigation, settings validation, pause and hit-stop ownership, a wounded run with two weapons and an upgraded relic, death invalidation, and the established combat, Hall, progression, and Warden flows.

### Checkpoints and local performance

Using assisted positioning and scripted combat clears, played seed 0 through the four descents and wrote checkpoints on each of the five levels. Each checkpoint validated the original seed and floor, two carried weapons, marks, and an upgraded relic. In a generated Merchant Room, the purchase test deducted marks and verified a sold offer and its outstanding pickup in the saved data.

A 2.2-second uncapped Editor sample in Grand Mixed-Level Prison Complex at 852 × 479 on the local RTX 3070 Ti averaged 3.8 ms per frame on High and 3.7 ms on Ultra. Editor-wide counters averaged 242 and 247 draw calls, respectively. Managed allocations were approximately 24.6 KB per frame in both samples. Room previews including fades took 279 and 274 ms. These short samples cover local Editor rendering with enemies active.

### Visual and application checks

Captured the Sanctuary Hall, five ordinary room examples across levels 1-1 through 1-5, the four special rooms, and the Warden’s chamber before and after the visual changes. The new menu reached the original Hall with keyboard input in Unity. The generated merchant room shows the trader between the stall backdrop and foreground counter. The title, settings, and example room captures are in `Builds/Milestone10/Evidence`, along with an 18-frame recording of the Trader in a generated room.

### Standalone Windows verification

Built `Builds/Milestone10/Ashbound.exe` with MainMenu, SanctuaryHall, and DungeonRun. Unity reported 170,801,372 bytes and zero build errors. The build reported 509 resource-packaging warnings, including Unity AI Inference shader variants. The player initialized Direct3D 12 and the Input System. The two native Continue checks reached the saved Level 1-5 Intake with 102 marks, Magic Staff, active Greatsword, and the upgraded relic. Closing from a safe state wrote a checkpoint, and the next process resumed it. The windowed preview changed the resolution from 1280 × 720 to 1176 × 664, prompted for confirmation, and kept the chosen resolution after a restart. Exit Game closed the test instance. Native checks used disposable save directories. Broader display and controller coverage and unassisted full runs remain open.


## Milestone 9.5 · Advanced rooms and vertical combat

### Automated generation and traversal

Unity 6000.6.11f1 compiled the project. The full run passed 19 Edit Mode and 76 Play Mode tests. Play Mode covered jump-through and drop-through input, landing on stacked decks, double jump, dash, bounce, fast falling and knockback, solid collision, enemy activation, bat collision pairs, encounter gates, rewards and the Sanctuary-to-Warden flow.

The production catalog has 17 new combat layouts and six mirrors. The traversal check passed for every new asset, checking non-overlapping geometry, supported doors, walkable decks and routes to enemy positions in both directions. It uses a conservative movement model. The generation tests checked 1,000 signed seeds across five levels, including reproducibility, all new layouts and mirrors, no repeated primary room per floor, encounter budgets and collider clearance, special room counts and the final boss gate.

### Live Unity gameplay checks

- The real Sanctuary Hall loaded DungeonRun through the gate with the Straight Sword. The live room preview exercised a supported arrival, active enemy placements, room clear, and reward interaction for each of the 23 geometry assets. Enemy defeats were scripted for this coverage.
- The Straight Sword, Greatsword, and Magic Staff each cleared the same five-enemy Vertical Prison Tower encounter without relics. The check used actual attacks and health components with assisted positioning and enemy movement paused.
- Inspected Game View captures of Staggered Platform Gallery, Vertical Prison Tower, Sunken Prison Pit, and Grand Mixed-Level Prison Complex. Captures are in `Builds/RoomPreviews`.

### Local Editor performance

Sampled 120 Editor Game View frame readings in each room with enemies active, at 1131 × 636 on the local RTX 3070 Ti. Transition time includes the fade and Editor observation delay. Draw calls and managed allocations are Editor-wide profiler counters.

| Room | Median ms | p95 ms | Draw calls | Managed bytes per frame | Transition ms | Room objects | Colliders | Lights | Shadow casters | Particle emitters |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Staggered Platform Gallery | 3.5 | 6.1 | 177 | 22,019 | 207 | 160 | 11 | 13 | 1 | 15 |
| Vertical Prison Tower | 3.2 | 4.3 | 163 | 20,513 | 262 | 115 | 18 | 4 | 1 | 6 |
| Sunken Prison Pit | 3.2 | 4.8 | 180 | 21,917 | 259 | 161 | 14 | 11 | 0 | 16 |
| Grand Mixed-Level Prison Complex | 3.8 | 5.2 | 188 | 23,879 | 259 | 254 | 25 | 19 | 2 | 18 |

All four samples were below 16.7 ms at p95. The Editor observations do not establish a standalone performance target across a complete run. See [known issues](KNOWN_ISSUES.md) for open playtest coverage.

### Windows build

Built `Builds/Milestone9.5/Ashbound.exe` with Sanctuary Hall first and DungeonRun second. Unity reported 170,360,059 bytes of output and zero errors. The 493 packaging warnings came from the Unity AI Inference shader package. The standalone process initialized Direct3D 12 and the Input System and stayed running for the seven-second startup smoke check.

## Milestone 9 · Art direction, pixel art, and 2D lighting overhaul

### Unity regression & console verification

Unity 6000.6.11f1 compiled with zero compilation errors (`compilationFailed: false`) and zero runtime console errors across Sanctuary Hall, DungeonRun, EnemyLab, and WardenLab Play Mode inspections. All **17 Edit Mode and 72 Play Mode tests (89/89) passed** (`duration: 220.76 s`, 0 failed, 0 skipped).

### Aseprite CLI verification

Verified `D:\Program Files\Aseprite\Aseprite.exe` (`Aseprite v1.3.18.6-dev`) in batch mode (`-b`): PNG → `.aseprite` conversion, Lua multi-layer/multi-tag `.aseprite` assembly, `.aseprite` → RGBA PNG export preserving native dimensions and alpha, and `--list-tags --sheet --data --format json-array` sprite-sheet metadata export. Generated editable `.aseprite` sources under `ArtSource/` across `Environment`, `Sanctuary`, `Dungeon`, `Progression`, `Movement`, `Combat`, `Weapons`, `Enemies`, `Warden`, `Relics`, and `VFX`.

### Live Editor visual inspection & performance

Captured and visually inspected before-and-after Game View frames (`1280 × 720`, `PixelPerfectCamera` `640 × 360` at `32 PPU` with `PixelSnapping`, `allowHDR = true`, `allowMSAA = false`) across Sanctuary Hall, DungeonRun (Intake Chamber, Chainwell, Wandering Trader, Lockbox Vault, Relic Forge, Lantern Refuge, Iron Descent, Level 1-5 Cellblock), Enemy Lab (all 6 archetypes), and Warden Lab.

Over 300 measured Editor frames in Level 1-5 (`Cellblock`, 5 active enemies, normal-mapped `Tilemap`, two parallax layers, flickering torches, dust motes, player visibility light, and HDR selective Bloom + Vignette), frame times averaged **3.49 ms** (**286.2 FPS**), with a median of **3.34 ms**, p95 of **4.39 ms**, and max of **16.19 ms** (all frames within the 16.67 ms 60 FPS target). Standalone Windows performance on lower-spec hardware remains unmeasured.

### Windows build

Unity built `Builds/Sanctuary/Ashbound.exe` for Windows x64 (667,136-byte launcher executable with companion data) cleanly with zero compilation or console errors (`SanctuaryHall` entry scene first, `DungeonRun` second).

## Post-Milestone 8 balance pass

### Unity regression results

Unity 6000.6.11f1 compiled with zero script errors or warnings. All **17 Edit Mode and 72 Play Mode tests passed**. The tests verify the exact Blood Bloom and Blood Bloom+ settings, replacement of the base roll, and full-health roll skipping. Both horizontal sword swings used a 1.95-unit visual footprint, with a hit at 1.90 units and a miss at 2.00. Contact tests covered the three selected enemies, knockback, shared immunity, sustained overlap, dash invulnerability, enemy death, and pogo. Earlier weapons, relic synergies, merchants, room and floor transitions, Sanctuary Hall, and all Warden patterns also passed. The documentation check resolved 112 local links across 20 Markdown files.

### Deterministic reward tests

The 50,000 ordinary rolls produced 35,012 marks, 5,012 heals of 1 HP, 2,454 relics, 4,978 weapons, and 2,544 heals of 2 HP. The 50,000 Vault rolls produced 24,875 relics and 25,125 weapons, including 8,374 copies of the starting weapon. The tests also exercised the exhausted-pool fallbacks. The tested raw category chances assume eligible items. Room-level acquisition may differ when pools are exhausted or the player skips a room.

| 140-run exploratory simulation | 1-1 | 1-2 | 1-3 | 1-4 | 1-5 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Mean marks earned | 20.28 | 29.92 | 40.58 | 57.06 | 73.19 |
| Mean chest healing capacity in HP | 0.68 | 0.97 | 1.29 | 1.27 | 1.60 |
| Mean enemies per floor | 8.62 | 15.95 | 22.32 | 32.60 | 43.65 |
| Mean relics held | 0.59 | 1.99 | 3.13 | 4.69 | 6.05 |
| Mean affordable offers per merchant | 1.54 | 3.42 | 3.50 | 3.49 | 3.51 |

The model visits every combat room and Vault before shopping and prioritizes affordable relic purchases. It measures chest healing on offer, independent of missing health, and excludes shrine healing and kill procs. One early merchant had zero affordable offers. Average income before the Warden rose from 193.97 to 221.03 marks under the exhaustive route assumption, making late stock broadly affordable.

### Live Editor run

The scripted seed 52 route entered through Sanctuary Hall, tested a real overlap and Straight Sword hit on each of the five levels, visited the available merchants, and completed the Warden reward and return flow. Each overlap dealt 1 HP and each tested sword hit dealt 2 HP. The script assisted positioning, protected the player between samples, and resolved the remaining combat and boss health directly to exercise transitions. These are verification observations rather than unassisted difficulty measurements.

| Level | Marks earned | Chest healing used | Merchant check |
| --- | ---: | ---: | --- |
| 1-1 | 21 | 0 HP | 0 of 4 affordable with 7 marks at visit |
| 1-2 | 20 | 1 HP | No merchant on this seed |
| 1-3 | 34 | 1 HP | No merchant on this seed |
| 1-4 | 56 | 0 HP | 4 of 4 affordable with 120 marks. Bought a tonic. |
| 1-5 | 75 | 0 HP | 3 of 3 affordable with 174 marks. Bought a tonic. |

## Milestone 8 · Five-level Forgotten Prison

### Unity verification

Unity 6000.6.11f1 compiled the milestone with zero script warnings or errors. All **15 Edit Mode and 68 Play Mode tests passed**. The final suite covers the four sequential descents, held and active weapon persistence, wounds and maximum health, owned and upgraded relics, accumulated marks and counters, stale-room and duplicate-transition rejection, merchant funds and sold stock, shrine and forge exhaustion, vault persistence, the Warden result, and death on every level. The upgraded staff test verified three non-recursive fragments, the extra burn damage, and extended critical frost.

### Generation and balance

Generated 1,000 complete runs and replayed all 5,000 levels with matching graphs and templates. The third special-room roll occurred on 51.4% of 1-4 floors and 47.1% of 1-5 floors. The validation covered reachability, reciprocal doors, ordinary exits on 1-1 through 1-4, the single Warden chamber on 1-5, seed extremes, and guaranteed early treasure and merchant opportunities.

| Measure | 1-1 | 1-2 | 1-3 | 1-4 | 1-5 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Mean enemies per combat room | 2.16 | 3.19 | 3.72 | 4.66 | 5.46 |
| Mean spent encounter budget | 4.31 | 6.75 | 8.37 | 11.22 | 13.00 |
| Mean marks earned | 16.99 | 25.64 | 35.34 | 50.11 | 65.89 |
| Mean relics held | 1.26 | 2.86 | 4.32 | 6.17 | 7.46 |

The 140-run economy simulation assumed complete exploration, claimed free relics, and prioritized purchase of affordable relics. Players earned a mean of 193.97 marks per run before the Warden. Across 569 shops the mean price was 23.5 marks. Every early shop had an affordable offer under this route assumption, and no early shop was fully affordable. The simulation found 24 vaults whose exhausted pool used the marks fallback. Lowering the ordinary relic weight from 19 to 10 and raising the base shop relic price from 23 to 27 reduced average owned relics on 1-4 from 7.10 to 6.17.

### Live gameplay and frame timing

A scripted Unity Editor run began in Sanctuary Hall on seed 52, opened a vault, bound its relic, bought a Field Tonic, used a healing shrine, upgraded Iron Soul, completed all four descents, and defeated the Warden with the Straight Sword. The victory summary showed five levels and 27 encounters completed, 109 enemies defeated, 169 marks earned, and 34 spent. The Warden fight took 26.6 simulated seconds with assisted positioning and damage protection. Early rooms used normal weapon attacks where possible and remaining ordinary enemies were cleared with direct scripted hits. The run returned to Sanctuary Hall. The three starting weapons each clear the first floor in the regression suite and the full-health Warden in Warden Lab.

An additional assisted run selected the Magic Staff at the Hall and started on 1-5 through the developer controls. All eight upgrades were equipped and proc rolls were forced. The build cleared all seven enemies in Jailers’ Court entirely through attacks, including 8 fragment hits, then defeated the Warden in 16.0 simulated seconds with projectile, phantom, and burn damage.

A 600-frame Editor capture in 1-5 Jailers’ Court used seven active enemies, an encounter budget of 17, and all eight upgraded relics. Over 599 analyzed frames, median CPU time was 3.23 ms, the 95th percentile was 3.86 ms, and the maximum was 10.64 ms. No analyzed frame exceeded 16.67 ms. In the five-level run, Editor-reported allocated memory immediately after each descent ranged from 1,979 to 1,980 MiB, with one active room, one player and camera. These are short Editor observations. Unassisted run length, sustained standalone performance, and subjective balance remain open.

Screenshots are available locally as `Logs/Ashbound-Trader.png`, `Logs/Ashbound-Relic-Forge.png`, `Logs/Ashbound-Healing-Shrine.png`, `Logs/Ashbound-Late-Combat.png`, and `Logs/Ashbound-Five-Level-Victory.png`.

### Windows build

Unity built `Builds/Sanctuary/Ashbound.exe` for Windows x64 with 148,552,735 reported output bytes. The executable initialized Direct3D 12 and the Input System and stayed active through a seven-second native startup check. Sanctuary Hall remains the release entry scene.

## Milestone 7 Warden encounter

### Unity tests

Unity 6000.6.11f1 compiled the Warden integration with zero script warnings or errors. All **11 Edit Mode and 63 Play Mode tests passed**.

| Check | Executed coverage |
| --- | --- |
| Assets and routing | Validated serialized attacks, the Hall-first build, Warden Lab exclusion, and 1,000 seeded floors. |
| Attacks and counterplay | Timed all six telegraphs and their matching single hits. Verified a committed charge stops at the wall, both shockwaves travel outward, leap and debris warnings stay fixed, a grounded player can reach a safe collapse gap, and jumping clears the chain. |
| Phases and damage | Tested both thresholds, a direct skip to Phase III, hit immunity, and immediate cleanup of pending damage on phase change or death. |
| Relics and weapon builds | Used all three weapons against the full-health boss. Verified burn, Frozen Clock, Iron Soul, Mirror fragment exclusion, and one legitimate Blood Bloom reward. |
| Dungeon lifecycle | Verified the entrance lock, one-time cache, guaranteed unowned relic, depleted-pool mark fallback, separate descent seal, Hall return on victory or death, and reset on a new run. |

### Live Game View

Entered from Sanctuary Hall on seed `-357305615` and followed the ordinary room gates to the boss. A script pre-cleared the ordinary encounters, captured the introduction and Prison Collapse, then resolved boss defeat and used the regular cache, relic, descent, and return interactions. The first capture showed the introduction banner against the silhouette. The revised version places the title above it. Screenshots are available locally as `Logs/Ashbound-Warden-Intro.png`, `Logs/Ashbound-Warden-Collapse.png`, and `Logs/Ashbound-Warden-Victory.png`.

### Scripted build checks

All three weapons defeated the full-health Warden without relics in the Play Mode suite. The aim and attacks used the normal combat pipeline. Scripts assisted movement positioning and protected the player from damage. A separate live Lab check started at 30 boss health and cleared the final phase with three-relic builds for Straight Sword, Greatsword, and Magic Staff. An eight-relic Magic Staff build cleared the same check. These runs verified normal melee and projectile damage, secondary burn, and Phantom Blade procs. They leave hands-on assessment of difficulty, audio, timing, and the 2–4 minute fight target open.

### Editor performance

A 600-frame Editor recording covered Prison Collapse with an eight-relic development build. Over 599 analyzed frames, the median CPU frame time was 3.09 ms, the 95th percentile was 3.54 ms, and the maximum was 6.61 ms. No analyzed frame exceeded the 16.67 ms target. This was a short Editor sample of one attack.

### Windows build

Unity built `Builds/Sanctuary/Ashbound.exe` for Windows x64 with 147,960,175 reported output bytes. The seven-second native smoke test initialized Direct3D 12 and the Input System and stayed running. The build uses Sanctuary Hall and the dungeon, with Warden Lab available in the Editor.

## Sanctuary startup fix

Unity 6000.6.11f1 compiled with zero script errors and warnings. All 10 Edit Mode tests and all four targeted Sanctuary Hall Play Mode tests passed, including starting loadout transfer and return to the Hall after death and completion.

In the live Editor, a reload from the unmodified sample scene opened Sanctuary Hall. Regenerating the enemy assets returned to the Hall. Pressing Play opened the original Hall with its three weapon choices and training dummy. Selecting the Magic Staff and using the gate entered the dungeon with eight relic definitions and all 16 formations. Opening Enemy Lab explicitly allowed all six enemies to be tested there. The Unity console reported no new runtime errors.

The rebuilt Windows executable packaged the Hall as scene 0 and the dungeon as scene 1. The process initialized graphics and input and remained responsive through the seven-second startup check.

## Milestone 6 enemy roster and encounters

### Unity tests

The unchanged Prison Guard baseline passed all 16 Combat Arena tests. Unity 6000.6.11f1 compiled the final project with zero script warnings or errors. The full suite passed **10/10 Edit Mode and 55/55 Play Mode tests**.

| Check | Executed coverage |
| --- | --- |
| Seeded formations | Validated all ten room templates and generated 1,000 floors. Encounter selection reproduced on replay, selected every authored formation, and fit its route-depth budget. |
| Bone Archer | Captured its committed target, blocked the live arrow with terrain, and verified one point of damage on an unobstructed shot. With all relics equipped, an enemy arrow produced no player fragments or status procs. |
| Iron Sentinel | Confirmed the warned sweep dealt two damage. Verified two ground waves could pass below an airborne player without damage. |
| Ash Bomber | Observed upward projectile travel, a warning-only fuse window, one initial hit, a lingering field, and cleanup. |
| Hollow Bat | Moved the player after the dive committed, watched the bat recover, then hit it with an upward sword slash and observed stagger. |
| Cursed Acolyte | Observed an arcane projectile and a fixed-position rune. Left the warning circle before activation and verified no damage. |
| Room integration | Entered all 16 authored formations in generated rooms, verified the expected roster and locked gates, dealt scripted lethal damage, and opened the resulting chests. |
| Weapon and run regression | Confirmed hits for all 18 starting-weapon and enemy combinations. Three scripted floor clears used real weapon attacks, acquired normal chest rewards, and reached the Lower Seal. Scripts controlled positioning and damage immunity. |

### Live Game View inspection

Inspected 1280 × 720 captures of the six enemies in the Editor arena, a dashed bomb fuse, a fixed diamond rune, and the Sentinel–Bomber formation in Jailers’ Court on seed 12. The screenshot route pre-cleared earlier rooms with scripted damage. The final inspection reported zero new runtime errors.

### Encounter profile

The CPU frame-time median was **4.17 ms** and the 95th percentile was **5.61 ms** in the Editor's six-enemy arena with all eight relics equipped. None of the 179 analyzed frames exceeded 16.67 ms. This is a short encounter sample. Sustained standalone performance, perceived difficulty, and the mix of overlapping cues still need hands-on evaluation.

### Windows build

Unity built `Builds/Sanctuary/Ashbound.exe` for Windows x64 with 142,546,111 bytes of reported output. The executable initialized Direct3D 12 and input and stayed responsive through the seven-second startup check. The build included the Sanctuary and dungeon scenes. The existing AI Inference shader variant warnings remained in the build log. Gameplay tests used the Editor.


## Milestone 5 relics and synergies

### Unity tests

Unity 6000.6.11f1 compiled the game with zero script errors or warnings. The suite passed **8/8 Edit Mode tests and 48/48 Play Mode tests**. The previous regression suite exercised movement, pogo, recoil, enemy reactions, dungeon generation, and the Sanctuary run flow.

| Check | Executed coverage |
| --- | --- |
| Burn and frost | Preserved a stronger burn across a weaker refresh. Measured damage and expiration. Verified critical damage, slow, recovery, and a noncritical hit. |
| Staff synergies | A live bolt kept Staff ownership after switching weapons. It created exactly two fragments, skipped its original target, ignited a different target, and triggered a spectral strike and frost. Secondary hits produced no further splits. A room transition removed both projectile kinds. |
| Greatsword and aerial builds | One Greatsword attack token produced one spectral strike across multiple targets. A downward sword hit bounced the player and produced one shockwave. Accepted dash lightning struck once during repeated dash attempts. Shockwave and lightning damage used player ownership and could ignite. |
| Healing and survival | Iron Soul raised both health values and persisted between rooms. Player-owned burn and projectile kills healed through Blood Bloom. Killing the practice dummy and striking a defeated guard granted no healing. |
| Ordinary acquisition and reset | A guaranteed Vault relic persisted through an unclaimed revisit. Binding it left weapon slots available. Swapping weapons and revisiting preserved the inventory and consumed drop. Death and the next run restored base maximum health. |
| Complete runs | Three scripted clears used the three starting weapons on different seeds. They defeated guards with weapon attacks, bound relics from regular combat chests, and reached the Lower Seal. Player positioning and damage immunity made these deterministic combat checks. |

### Loot simulation

Across 1,500 generated Straight Sword floors, opening every mandatory combat chest would expose 3,218 relics, or **2.15 per floor**. Every sampled floor had at least one. Counting all optional branches and Vaults raised the total to 5,011, or **3.34 per floor**. These are simulated availability counts. Among 7,503 mandatory chests, the main bonus was a relic for 3,216, a weapon for 1,311, healing for 2,021, a mark for 526, or base supplies for 429. Two weapon chests also received a fallback relic.

### Live Game View inspection

In seed 1 with the Magic Staff, a regular Sluice Passage chest revealed Iron Soul. Inspection showed its effect, binding it changed health from 5/5 to 6/6, and **I** opened the inventory. The visual capture used scripted damage to prepare the chest. A separate debug test equipped all eight in Jailers’ Court. A live staff hit showed a fragment flare plus burn and frost indicators on a guard. The Editor logged no runtime errors during these inspections.

### Encounter profile

In the 1280 × 720 Editor capture with all eight relics equipped, the CPU frame-time median was **5.61 ms**, the 95th percentile was **8.46 ms**, and 1 of 179 frames exceeded 16.67 ms. The short capture used slowed game time to observe overlapping effects. It does not measure sustained standalone frame rate. The original sound cues measured peak levels of −13.3 to −9.3 dBFS before runtime gain. Their balance in a full fight still needs hands-on listening.

### Windows build

Unity built `Builds/Sanctuary/Ashbound.exe` for Windows x64 with 141,256,523 bytes of reported output. The process remained responsive at the seven-second startup check with Direct3D 12 and the Input System initialized. The build emitted the existing AI Inference shader variant warnings. The full gameplay runs and relic inspection checks used the Editor.


## Milestone 4.5 gameplay refinement

### Automated checks

On Unity 6000.6.11f1, the unchanged baseline passed 6 Edit Mode and 41 Play Mode tests. The refined project compiled with zero script errors or warnings and passed **6/6 Edit Mode and 42/42 Play Mode tests**. The suite validates all ten room templates, 1,000 generated seeds, movement and guard behavior, all weapon types, terrain collision for melee and staff bolts, buffered switching with recovery preserved, projectile cleanup, loot and equipment persistence, death, completion, and repeated runs.

The scripted full-floor checks defeated guards with the Straight Sword, Greatsword, and Magic Staff on three different seeds. The script positioned the player and enabled damage immunity to verify combat and completion paths.

### Live inspection

Inspected the Sanctuary rack, Greatsword impact, Magic Staff cast, a vertical gate into a three-guard fight, the animated chest, the weapon inspection card, and the two-slot HUD. The chest capture used scripted damage to clear the room before normal chest and pickup interactions. The opened chest used the saved open sprite and remained visible. The Unity console showed no errors during this inspection.

The Unity Profiler sampled a short 1280 × 720 Jailer’s Court encounter in the Editor. Of 179 analyzed frames, the CPU median was **3.09 ms**, the 95th percentile was **3.90 ms**, and none exceeded 16.67 ms. This capture represents one encounter segment. Sustained standalone performance, subjective weapon balance, the listening mix, and physical controller feel still need hands-on testing.

### Windows build

Unity reported a successful Windows x64 build at `Builds/Sanctuary/Ashbound.exe` with 141,078,123 bytes of output. The executable remained responsive at the seven-second startup check with Direct3D 12 and input initialized. The build emitted the existing AI Inference compute-shader variant warnings. Gameplay tests ran in the Editor.

## Weapons, equipment, and loot

Unity 6000.6.11f1 compiled with zero script errors and warnings. The suite passed **6/6 Edit Mode tests and 41/41 Play Mode tests**, including 38 earlier tests for movement, combat, dungeon generation, and Sanctuary Hall.

| Check | Evidence |
| --- | --- |
| Weapon assets and loot | Edit Mode verified the original Straight Sword timing, all three definitions and their art references, repeatable weighted loot across 1,000 seeds, and exclusion of the starting weapon. |
| Practice and impacts | All three weapons hit the dummy for the configured damage exactly once per attack. The Greatsword delivered heavy knockback, and the dummy restored its health. |
| Projectiles | The staff bolt moved toward the target but stopped at intervening terrain. The room transition removed a live bolt. |
| Two slots and chest state | A scripted run collected a second weapon, switched using **Q** during recovery, and preserved the cooldown and both slots between rooms. Replacing and reclaiming a dropped weapon each left exactly one item on the floor. Backtracking preserved the drop and the opened chest. |
| Return and restart | Death and return restored the Sanctuary starting choice. The next run began with an empty second slot and zero marks. |
| Full floor with each weapon | Three scripted Play Mode runs cleared the same seeded floor with the Straight Sword, Greatsword, and Magic Staff respectively. Weapon attacks defeated the guards in at least four encounters per run. The script positioned the player and granted damage immunity to verify completion. |

### Live inspection

Inspected 1280 × 720 Game View captures while frames were advancing. The Greatsword hit the dummy for 4 damage. The Magic Staff cast produced a visible bolt. The seeded dungeon check opened a chest, inspected a physical drop and its details, collected the weapon, and switched to slot 2. Inspection led to two-line rack stats, wrapped pickup descriptions, and a smaller staff flash. The separate chest inspection used scripted damage to clear the encounter. Subjective balance, sound mix, and physical controller feel still need hands-on playtesting.

### Windows build

Unity built `Builds/Sanctuary/Ashbound.exe` for Windows x64 with 140,993,115 bytes of reported output, including the Sanctuary Hall and dungeon scenes. A hidden startup check verified that the process remained responsive after seven seconds with Direct3D 12 and the Input System initialized. The build emitted the existing AI Inference compute-shader variant warnings.

## Sanctuary Hall

Unity 6000.6.11f1 compiled the hall and run integration with zero script errors and warnings. The suite passed **4/4 Edit Mode tests and 34/34 Play Mode tests**, including the 30 movement, combat, and dungeon regressions and the 1,000-seed graph check.

| Check | Evidence |
| --- | --- |
| Initial scene and authored defaults | The enabled build entry at index zero opened the hall. The Exile and Straight Sword came from the existing movement, health, and weapon assets. |
| Safe practice | Simulated keyboard and mouse input exercised running, jumping, air jumping, dash, and an upward swing. Movement animation states advanced and hall health stayed full. |
| Station selection | Prompts appeared in range. The character and weapon panels showed the current option. A simultaneous interaction and mouse press did not start a sword swing. Escape and Enter restored input. |
| Loadout transfer | Temporary test definitions with distinct settings verified that dungeon startup applied the selected character health, movement asset, and sword. The shipped catalog contains one character and one weapon. |
| Repeat runs | The first scripted run entered a combat room, cleared it, collected a chest, died, and returned to the hall. The second entered with a fresh seed and empty run rewards, reached the Lower Seal, and returned after completion. Both returns restored starting health and the selected loadout with one player and camera. |

Inspected 1280 × 720 Game View captures of the hall, both selection cards, the gate prompt, dungeon entry, and the death screen. Scripted inspection entered the dungeon and returned to the hall with five health. The completion and repeat-run checks used direct damage to clear encounters and the normal door and gate actions. The console reported no new runtime errors. Hands-on controller response and station panel accessibility remain open.

The visual review scored palette consistency, sprite uniformity, outline depth, fighter silhouettes, HUD readability, and feedback visibility at 4/5 each. The final pass brought the full gate into the launch frame and added the directional-aim shortcut to the practice HUD.

Unity reported a successful Windows x64 build at `Builds/Sanctuary/Ashbound.exe` with 140,805,479 bytes of output. The standalone process initialized graphics and input and remained responsive after seven seconds in a hidden startup check. The package includes both hall and dungeon levels. Existing AI Inference shader variant warnings appeared during the build.

## Dungeon foundation

Unity 6000.6.11f1 compiled with zero script errors and warnings. The suite passed **3/3 Edit Mode tests and 30/30 Play Mode tests**, including all 24 movement and combat regressions.

### Graph and template validation

The Edit Mode test generated and reproduced 1,000 signed seeds and also checked both 32-bit seed limits. It verified unique cells and room IDs, a reachable final room, reciprocal compatible sockets, optional treasure placement, branching, and at least one connection on each axis. The sample contained more than 600 distinct graph layouts and included loops. A separate test checked the ten authored templates for supported arrival, spawn and reward positions, clear headroom, safe distances from guards, and feasible stair rise and gap bounds.

### Gameplay and regression tests

- Simulated keyboard movement and interaction reached the first horizontal gate. The destination locked on arrival, and defeat of its guards reopened it and enabled supplies. Returning preserved health, marks, defeated guards, and the collected cache.
- The existing motor climbed the two-step intake stair and the four-step Chainwell. The run transitioned through the up and down sockets and retained one camera. The taller initial stair needed more overhead clearance, which the passing version adds.
- An upward sword strike damaged an elevated guard in Watchmen’s Overlook. The existing arena tests covered directional hits, pogo, recoil and knockback, immunity, hit-stop input buffering, guard tactics, and movement with Gemini’s tuning.
- A scripted route collected optional treasure and reached the Lower Seal through normal gate and reward interactions. This route positioned the player at some gates and applied lethal strikes directly to guards to exercise room state. The tests also covered the limited minimap reveal, death animation, input cutoff, seeded restart, and randomized restart.

Graph validation checks the logical floor. The gameplay tests cover representative physical routes and do not measure the feel, duration, or difficulty of a human-played run.

### Live inspection

Inspected 1280 × 720 Game View captures while frames were advancing. A scripted run entered Cellblock, confirmed the guard count and red gates, cleared the encounter, and followed the route to The Lower Seal. The HUD revealed neighbors and displayed the gate prompt, room-clear notice, supply chest, and completion screen. The Unity console reported no new runtime errors.

The visual inspection scored palette consistency 4/5, sprite uniformity 4/5, outline and background depth 3/5, fighter silhouettes 4/5, HUD readability 3/5, and feedback visibility 4/5. The final layout puts clear notices above the play area so they can appear alongside the gate prompt.

Unity skill references included `unity-cli.md`, `unity-pipeline.md`, `build-run-test.md`, `playmode-verification-loop.md`, `playable-loop.md`, and `visual-scorecard.md`. The runtime uses Unity's scene loading and the existing pixel-perfect camera. [SceneManager.LoadSceneAsync](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/SceneManagement.SceneManager.LoadSceneAsync.html) · [URP Pixel Perfect Camera](https://docs.unity.com/en-us/engine/6000.6/manual/unity2d/2d-urp/2d-pixelperfect/ref)

### Windows build

Unity built `Builds/Dungeon/Ashbound.exe` for Windows x64 with 139,195,873 bytes of reported output. The executable launched with a seed argument, initialized graphics and input, and remained responsive after seven seconds. The startup check ran with a hidden window. Gameplay traversal was verified in the Editor. The build emitted the existing AI Inference compute-shader variant warnings.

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
