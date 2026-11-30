# Asset manifest

| Asset and location | Source and creator | Usage and attribution | Modifications |
| --- | --- | --- | --- |
| `Assets/_Game/Art/Movement/prison.png` | First-party art generated locally by `Tools/generate_movement_art.py` using Pillow | Original Ashbound project art. No third-party attribution. | Procedural slate masonry, bars, chains, and baked torch glows. |
| `Assets/_Game/Art/Movement/stone.png`, `ledge.png` | Same script and tool | Original Ashbound project art. No third-party attribution. | Seeded masonry texture and a repeated high-contrast ledge cap. |
| `Assets/_Game/Art/Movement/checkpoint.png`, `exit.png` | Same script and tool | Original Ashbound project art. No third-party attribution. | Separate safe and exit lantern palettes. |
| `Assets/_Game/Art/Movement/idle.png`, `run_0.png`–`run_5.png`, `rise.png`, `fall.png`, `dash.png` | Same script and tool | Original Ashbound project art. No third-party attribution. | Armored prototype character with authored movement poses in a 48 × 56 frame. |
| Course font and URP 2D shader | Unity Editor built-in LegacyRuntime font and Unity URP package | Used through Unity under the corresponding Editor and package terms. | HUD layout and a scene material reference the installed Unity assets. |
| `Assets/Settings`, `Assets/Welcome`, `Assets/Scenes/SampleScene.unity` | Existing Unity Universal 2D project template | Retained template files. | Template assets preserved. The Ashbound Windows build targets the movement course. |

PixelLab, ImageGen, ElevenLabs, and third-party game asset packs supplied no assets to this milestone. The course has no audio assets.

## Combat foundation

| Asset | Creator and source | Usage and modifications |
| --- | --- | --- |
| `Assets/_Game/Art/Combat/{guard,sword,slash,spark}.png` | Project-authored shapes drawn locally with Pillow by `Tools/generate_combat_assets.py` | Original Ashbound pixel art. Shared palette, transparent backgrounds, 32 PPU. No external attribution. |
| `Assets/_Game/Audio/Combat/{swing,impact,dash,pogo}.wav` | Local oscillator and seeded noise synthesis in the same generator | Original mono 32 kHz PCM cues. No sampled recordings or external attribution. |
| Player and prison scenery | Movement prototype art listed above | Reused with the sword, slash, recoloring, and dash afterimages. |

Python and Pillow generated the shipped assets. PixelLab answered a read-only inventory query. ImageGen and ElevenLabs integrations were available in the tool catalog. Aseprite was absent from the shell path. The milestone used no paid generation credits.
