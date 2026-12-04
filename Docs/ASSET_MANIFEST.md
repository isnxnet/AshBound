# Asset manifest

Milestone 11 crouch frames and revised trader animation are original Ashbound pixel art. Editable Aseprite sources are in `ArtSource/Movement/exile_crouch.aseprite` and `ArtSource/Progression/merchant_npc.aseprite`. Runtime PNGs and their normal and emission maps were exported with the existing Aseprite pipeline. Enemy arrivals reuse the project's own ash and light effects.

## Visual Benchmark

The volume profiles, light prefabs, material assets, cues, and water and weapon trail shaders are original Ashbound project content. The masked font uses the existing shrine sprite, normal map, and emission map. Its linear lighting mask is a copy of the existing shrine emission image. The scene reuses the Cellblock template, torches, backgrounds, particles, ironwork, and the training dummy. These assets are in `Assets/_Game/VisualBenchmark`, `Assets/_Game/Scenes/VisualBenchmark.unity`, and `Assets/_Game/Shaders`.

## Milestone 9 · Detailed pixel art, Aseprite sources, normal maps, and 2D lighting

Original Ashbound dark-fantasy pixel art authored and exported through the reusable Aseprite CLI + Pillow/NumPy pipeline (`Tools/ashbound_art/pipeline.py`, Aseprite `1.3.18.6-dev`). Editable `.aseprite` source files (multi-layer diffuse/normal/emission and tagged animation sheets) live in `ArtSource/` outside `Assets/`. Runtime RGBA PNGs, `_n.png` tangent-space normal maps, and `_e.png` HDR emission masks live in `Assets/_Game/Art/` with point filtering and 32 PPU. No third-party art or paid external generation credits were used.

| Category | Generator and source | Runtime output & key assets |
| --- | --- | --- |
| Modular Environment & VFX | `Tools/generate_environment_art.py` → `ArtSource/Environment/*.aseprite`, `ArtSource/VFX/pixel_particle.aseprite` | `Assets/_Game/Art/Environment/` (`tile_top_0..3`, `tile_top_left/right`, `tile_body_0..3`, `tile_cracked`, `tile_iron`, `tile_core_0..1`, `tile_under_0..1`, `tile_wall_left/right`, `tile_slab`, `parallax_far`, `parallax_mid`, `pillar_column`, `cell_door_bg`, `chain_long/short`, `fg_chain`, `torch_sconce`, `torch_flame_0..3`, `brazier`, `banner_tattered/warden`, `rubble_0..2` + `_n`/`_e` maps) and `Assets/_Game/Art/VFX/pixel_particle.png`. |
| Sanctuary & Special Rooms | `Tools/generate_sanctuary_and_special_art.py` → `ArtSource/{Sanctuary,Dungeon,Progression}/*.aseprite` | `Assets/_Game/Art/Sanctuary/{hall,pedestal,rack,entry}`, `Dungeon/{gate,hatch,seal,chest,chest_open}`, `Progression/{trader,forge,forge_cold,shrine,shrine_dry,treasure,treasure_open,descent}` + `_n`/`_e` maps. |
| Player, Weapons & Guard | `Tools/generate_player_and_weapons_art.py` → `ArtSource/{Movement,Combat,Weapons}/*.aseprite` | `Assets/_Game/Art/Movement/` (4-frame `idle`, 8-frame `run`, `rise`, `fall`, `land`, `dash`, directional attacks, `heavy_prep/strike`, `cast_prep/release`, `hurt`, `death_0..1`), `Weapons/{greatsword,staff,bolt,training_target}`, `Combat/{sword,guard,guard_walk_0..3,guard_telegraph,guard_attack,guard_recover,guard_hurt,guard_death_0..1}` + `_n`/`_e` maps. |
| Enemies & The Warden | `Tools/generate_enemies_and_warden_art.py` → `ArtSource/{Enemies,Warden}/*.aseprite` | `Assets/_Game/Art/Enemies/` (all 5 archetypes: `archer`, `sentinel`, `bomber`, `bat`, `acolyte` across all poses including grounded collapse death poses) & `Assets/_Game/Art/Warden/` (all 18 Warden poses) + `_n`/`_e` maps. |
| Combat VFX & Boss Props | `Tools/generate_vfx_and_items_art.py` → `ArtSource/{Combat,Weapons,Warden,Relics}/*.aseprite` | `Combat/{slash,slash_horiz_0..3,slash_dome_0..3,guard_slash_0..2,spark,hit_cross}`, `Weapons/{heavy_slash_0..3,heavy_impact,magic_impact}`, `Warden/{warden_gate,cache_closed,cache_open,debris}`, `Relics/pickup_halo`. |
| Shaders & Profiles | Project-authored URP 2D HLSL shaders and Volume profile | `Assets/_Game/Shaders/SpriteLitFlash.shader`, `Assets/_Game/Shaders/SpriteEmissiveUnlit.shader`, `Assets/_Game/Data/{MovementSprites,SpriteHitFlash,SpriteEmissiveUnlit,PixelParticleAdditive,PixelParticleAlpha}.mat`, `Assets/_Game/Data/AshboundVolumeProfile.asset`, `Assets/_Game/Data/PrisonEnvironmentStyle.asset`, `Assets/_Game/Data/Tiles/*.asset`. |

## Milestone 10 · Atmospheric and merchant refinements

The title layers reuse Ashbound’s original Forgotten Prison backgrounds, chain, sconce, flames, stone slab, and Exile portrait. Its wordmark uses the installed Windows serif font when available. The game does not bundle that font. The foreground trader counter is derived from the project’s existing trader art. The mist veil, irregular mote atlas, and impact shard are original pixel assets made by `Tools/refine_visual_art.py`. Their editable Aseprite sources are in `ArtSource`. `Tools/verify_aseprite.py` checks RGBA round trips and tagged frame exports in a disposable folder.

## Milestone 9.5 · Structural room artwork

The new designs reuse the original Forgotten Prison stone tiles, parallax, fog, chains, pillars, `catwalk_bg`, `beam_horizontal`, and `iron_pole` sprites described above. The walkway variants use authored sprite dimensions and support placement with the same URP-lit materials. The room assets and their mirrored variants were authored for Ashbound. No third-party sprites were added for the expansion.

## Progression and special rooms

`Tools/generate_progression_art.py` generates original 32-PPU trader, forge, shrine, vault, descent, and icon sprites in `Assets/_Game/Art/Progression` using Pillow. It includes open or exhausted variants where applicable. Dungeon, relic, combat, and Warden audio assets supply interaction feedback. Existing stone, lanterns, and prison backdrop remain the shared environment. No third-party art or paid asset generation was used.

## The Warden

`Tools/generate_warden_assets.py` creates the original Warden poses, attack shapes, falling stones, gate, chamber backdrop, and cache in `Assets/_Game/Art/Warden`. It synthesizes the battle loop and combat cues in `Assets/_Game/Audio/Warden` using Python and Pillow. The artwork uses original Ashbound designs and 32-PPU point filtering. The floor, vault, lanterns, and completion seal reuse existing first-party project art. No third-party source or attribution is required.

## Forgotten Prison enemy roster

`Tools/generate_enemy_art.py` creates the original 32-PPU body poses, hostile projectile silhouettes, warning shapes, and impact sprites in `Assets/_Game/Art/Enemies`. It synthesizes the warning, release, impact, and fall cues in `Assets/_Game/Audio/Enemies`. Existing Prison Guard visuals and sounds use their earlier project assets. The new art and cues use local Python and Pillow.

## Relics

`Tools/generate_relic_art.py` generates eight original 32 × 32 icons reused as pickups, seven effect sprites, a pickup halo, and nine original mono cues in the Relics art and audio folders. The sprites use 32 PPU and point filtering. No third-party source or paid generation was used.

## Weapons and training

`Tools/generate_weapon_art.py` produces the original weapon, bolt, heavy sweep, impact, and training target sprites under `Assets/_Game/Art/Weapons` and four synthesized attack and impact cues under `Assets/_Game/Audio/Weapons`. The sprites use point-filtered 32 PPU imports. The new player animation clips reuse the existing character frames. No external asset charges were incurred.

`Tools/generate_dungeon_art.py` also creates the open chest and lantern halo sprites under `Assets/_Game/Art/Dungeon` and four short synthesized cues under `Assets/_Game/Audio/Dungeon`. The sprites reuse the prison palette and point-filtered 32 PPU imports. All six assets are original.

## Sanctuary Hall

`Tools/generate_sanctuary_art.py` draws the four original textures in `Assets/_Game/Art/Sanctuary` with Pillow. The backdrop, pedestal, rack, and gate use 32 pixels per unit and point filtering. The character panel reuses the player's idle sprite. The weapon panel reuses the straight sword sprite, and the gate uses an existing audio cue.

## Dungeon prototype

The four originals in `Assets/_Game/Art/Dungeon` are generated with Pillow by `Tools/generate_dungeon_art.py`. The gates, upper or lower hatches, seal, and supply chest use the existing prison palette, transparent backgrounds, and 32 pixels per unit. Existing stone, rim, prison backdrop, and lantern sprites form the dungeon rooms. Existing combat cues supply gate and cache sounds. No third-party assets or paid generation were used for this milestone.

| Asset and location | Source and creator | Usage and attribution | Modifications |
| --- | --- | --- | --- |
| `Assets/_Game/Art/Movement/prison.png` | First-party art generated locally by `Tools/generate_movement_art.py` using Pillow | Original Ashbound project art. No third-party attribution. | Procedural slate masonry, bars, chains, and baked torch glows. |
| `Assets/_Game/Art/Movement/stone.png`, `ledge.png` | Same script and tool | Original Ashbound project art. No third-party attribution. | Seeded masonry texture and a repeated high-contrast ledge cap. |
| `Assets/_Game/Art/Movement/checkpoint.png`, `exit.png` | Same script and tool | Original Ashbound project art. No third-party attribution. | Separate safe and exit lantern palettes. |
| `Assets/_Game/Art/Movement/idle.png`, `idle_1.png`, `run_0.png`–`run_7.png`, `rise.png`, `fall.png`, `land.png`, `dash.png`, `attack_horiz_0.png`, `attack_horiz_1.png`, `attack_up.png`, `attack_down.png`, `hurt.png`, `death_0.png`, `death_1.png` | Same script and tool | Original Ashbound project art. No third-party attribution. | Armored prototype character in 48 × 56 frames with 8-frame athletic run, cloak motion, landing, directional sword poses, hurt, and death frames. |
| `Assets/_Game/Shaders/SpriteHitFlash.shader`, `Assets/_Game/Data/SpriteHitFlash.mat` | Project-authored URP 2D HLSL shader | Original Ashbound shader based on URP 2D Sprite-Unlit-Default layout. | Supports per-renderer `_FlashColor` and `_FlashAmount` via `MaterialPropertyBlock`. |
| `Assets/_Game/Data/AshboundPlayer.controller`, `Assets/_Game/Data/Clips/*.anim` | Generated by `MovementPrototypeSetup` Editor tool | Original Ashbound animation assets. | Zero-duration `AnyState` transitions for responsive movement and combat poses. |
| Course font and URP 2D shader | Unity Editor built-in LegacyRuntime font and Unity URP package | Used through Unity under the corresponding Editor and package terms. | HUD layout and a scene material reference the installed Unity assets. |
| `Assets/Settings`, `Assets/Welcome`, `Assets/Scenes/SampleScene.unity` | Existing Unity Universal 2D project template | Retained template files. | Template assets preserved. |

PixelLab, ImageGen, ElevenLabs, and third-party game asset packs supplied no assets to this milestone.

## Combat foundation and polish

| Asset | Creator and source | Usage and modifications |
| --- | --- | --- |
| `Assets/_Game/Art/Combat/{guard,guard_walk_0..3,guard_telegraph,guard_attack,guard_recover,guard_hurt,guard_death_0..1,guard_slash_0..2,sword,slash,slash_horiz_0..3,slash_dome_0..3,spark,hit_cross}.png` | Project-authored shapes drawn locally with Pillow by `Tools/generate_combat_assets.py` | Original Ashbound pixel art. Shared palette, transparent backgrounds, 32 PPU, point filtering. No external attribution. |
| `Assets/_Game/Audio/Combat/{swing,swing_alt,impact,impact_alt,kill_impact,dash,pogo,guard_telegraph,guard_swing,guard_death,player_hurt}.wav` | Local NumPy + PCM synthesis in `Tools/generate_combat_assets.py` | Original 32 kHz mono 16-bit PCM cues. No sampled recordings or external attribution. |
| Player and prison scenery | Movement prototype art listed above | Integrated with `AshboundPlayer.controller`, `SpriteHitFlash.mat`, and dash afterimages. |
