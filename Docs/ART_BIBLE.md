# Art bible

## Forgotten Prison special rooms

A rust-red canopy frames the Wandering Trader and their warm shelves. The Lockbox keeps a gold lid and dark wood base. Violet inlaid runes mark the forge, while the shrine’s mint cross and water distinguish healing. The Iron Descent uses a teal double chevron and a recessed stair silhouette. These motifs carry through the minimap and gate emblems. Each level changes the prison backdrop tint subtly as the player descends.

## The Warden

The Warden is an iron-armored jailer with a barred ember visor, brass rivets, torn cloth, and a prison hammer. A consistent foot pivot keeps its original 32-PPU poses grounded; aim and silhouette change before each committed attack. Red charge lanes, violet landing marks, and amber chain reach follow the authored damage footprints. The chamber’s muted Gothic bays, candlelight, and hanging chains keep the warning shapes readable against the floor.

## Sanctuary Hall

Warm torch pools, tall stone arches, and brass fixtures distinguish the safe hub from the cooler prison. The character pedestal, timber weapon rack, and broad brass-marked gate remain distinct at gameplay zoom. These props use the existing 32-pixel density.

## Dungeon wayfinding

Modular stone, a contrasting lip, and prison bays carry the same 32-pixel density as the fighters. Brass identifies horizontal gates and supplies. Teal identifies vertical transitions. Guard locks tint gates red, and the minimap frames the current room in brass. A distinct seal marks the floor exit.

The prison bays follow a small fraction of the camera movement. Warm pixel halos flicker behind lanterns, and the refuge and vault use distinct background tints. Open supply chests retain their silhouette and inventory cards stay at the top of the screen to leave the floor clear.

## Weapons and practice

Keep the Straight Sword's narrow silhouettes and quick directional slashes. The Greatsword uses a broad iron blade and an amber sweep with a readable wind-up. The Magic Staff uses a cyan crystal, a compact casting flash, a bright moving bolt, and a brief rune ring at impact. Distinguish these effects by shape and timing so they read against guards' crimson arcs and the prison backdrop.

Weapon icons and held sprites share the 32-pixel density and point-filtered imports. In the dungeon, drops keep their weapon silhouette, and the pickup card carries the name and rarity. Straw, wood, and brass make the Sanctuary dummy recognizable as a practice target.

## Relics

Relic icons use 32 × 32 silhouettes with upper-left highlights, a plum outline, and localized accent colors. A floating ring identifies the physical pickup. Combat status icons and proc effects stay compact and preserve guard telegraphs.

## Forgotten Prison

Use detailed, hand-authored-looking dark fantasy pixel art. Set iron bars, chains, timber, and chipped masonry against purple slate recesses and blue shadows. Reserve warm amber for torchlight and the player visor. Use teal sparingly for safe interactables and keep enemies and hazards readable in low light. The movement course uses an original procedural backdrop, tiles, lanterns, and a provisional armored character with a red cloak.

| Role | Starting colors |
| --- | --- |
| Recesses | `#101420`, `#222838` |
| Platform face and lip | `#4F485B`, `#B69D82` |
| Iron and armor | `#68627A`, `#A29AAB` |
| Cloth | `#833D4D`, `#B85959` |
| Warm light | `#E5AC69`, `#F5BB77` |
| Safe marker | `#64BEB2` |

## Walkways and irregular rooms

Keep load-bearing masonry thick and aligned to the stone tiles. Jump-through iron decks use the open grate silhouette, timber uses the horizontal beam lip, and suspended decks add chains anchored at the nearest actual ceiling above the span. Iron posts and timber supports sit behind the deck and follow the nearest masonry floor beneath them. Supports have no collision and leave the deck’s top edge clearly visible. Keep overhead lights and ornaments clear of elevated doors. Wall, chain, fog, particle, and parallax assets come from the existing Forgotten Prison set.

## Milestone 10 atmosphere and interface

Give hanging objects a fixed top attachment and scale back motion on longer chains. Flames and illumination use separate timings. Keep mote silhouettes tiny and irregular, with sparse emissions and soft lifetime fades. Use local cool haze behind the playable planes and reserve soft warm highlights for visible light sources. Leave attack warnings and platform top edges legible.

The title and settings use dark slate, warm ivory, and restrained brass lines with an original wordmark. Preserve the original Hall, stall, and character artwork. The merchant body is drawn between the existing shelves and a separate foreground counter using the same 32 px/unit scale. Its animation frames share a stable baseline under the counter lip.

## Scale and import

- Use a 640 × 360 camera reference at 32 pixels per unit (`PixelPerfectCamera` with `GridSnapping.PixelSnapping`, `allowHDR = true`, `allowMSAA = false`, `upscaleRT = false`). Review framing at 1280 × 720 and 1920 × 1080. Standard tiles are 32 × 32. The Exile character uses 48 × 56 frames with a consistent ground anchor, enemies use 76 × 80 (Guard 54 × 64), and The Warden uses 268 × 168.
- Use point filtering, uncompressed RGBA sprite imports, no mipmaps, and `FullRect` mesh mode. Bind matching `_NormalMap` (`*_n.png`, imported as uncompressed Point NormalMap) and `_EmissionMap` (`*_e.png`, imported as uncompressed Point RGBA) secondary sprite textures via `VisualPipelineUtility`. Keep sprite pivots consistent between animation frames.
- **2D Lighting & Atmosphere**: All world masonry, architecture, characters, enemies, and props render with `Ashbound/URP/SpriteLitFlash` (`MovementSprites.mat` / `SpriteHitFlash.mat`) under URP `Renderer2D` (`Global Light 2D` per level 1-1 through 1-5 and per special room kind + flickering point `Light2D` sources on wall torches, standing braziers, stations, and boss aura + a restrained personal visibility light on the player).
- **Selective HDR Bloom & Emissive VFX**: Combat slashes, magic bolts, sparks, telegraphs, and emissive pixel masks (`_e.png`) use `Ashbound/URP/SpriteEmissiveUnlit` (`SpriteEmissiveUnlit.mat`) paired with `AshboundVolumeProfile.asset` (Bloom threshold `1.02`, intensity `0.42`, scatter `0.55`; Vignette `0.24`; Neutral Tonemapping) so glowing cores bloom cleanly without blurring pixel-art edges.
- **Multi-Layer Parallax & Modular Masonry**: Rooms render distant cavern towers & cold volumetric shafts (`parallax_far`, sorting `-55`), midground Gothic prison bays (`parallax_mid`, sorting `-35`), deterministic clearance-aware room props (columns, barred cell doors, hanging chains, tattered banners, rubble, flickering torches, braziers), a modular `32 × 32` `Tilemap` (beveled ash-stone walkable top caps, outer corners, underside corbels, weathered stone masonry, iron bands, and recessed dark cores), and restrained foreground edge chains (`+16`).
- Keep attack wind-ups, hit areas, and recovery visually identifiable. Review animations at native scale, during movement, and against both light and dark backgrounds. Let gameplay timing drive cosmetic poses.
- Production passes cover idle (4-frame cloak breath), 8-frame run, rise, fall, landing, dash, directional attacks, heavy/cast poses, hurt, and death.

## Aseprite Asset Pipeline

- Editable `.aseprite` multi-layer sources (`diffuse`, `normal`, `emission`) and tagged animation sheets reside in `ArtSource/` (separate from runtime exports in `Assets/_Game/Art/`).
- `Tools/ashbound_art/pipeline.py` drives Aseprite CLI (`ASEPRITE_EXE` or `D:\Program Files\Aseprite\Aseprite.exe`, v1.3.18.6-dev) via batch/Lua scripting to assemble `.aseprite` sources, validate RGBA/dimensions, export sprite sheets + JSON metadata, and export runtime PNGs.
- Generator scripts: `Tools/generate_environment_art.py`, `Tools/generate_sanctuary_and_special_art.py`, `Tools/generate_player_and_weapons_art.py`, `Tools/generate_enemies_and_warden_art.py`, `Tools/generate_vfx_and_items_art.py`.
- Unity integration: **Ashbound → Visual Pipeline → Configure Environment & Lighting** (`EnvironmentVisualSetup.cs`) imports all sprites, binds `_NormalMap`/`_EmissionMap` secondary textures, updates materials/volume, updates player clips, and wires prefabs and scenes.

Record every imported asset in the [asset manifest](ASSET_MANIFEST.md). Confirm export and usage terms before introducing third-party materials.

## Milestone 11 poses and arrival light

The Wandering Trader uses a stable 72 × 56 canvas above the shared stall anchor. Idle breathing and blink poses alternate with a greeting, item inspection and a purchase nod. The Exile's 48 × 56 crouch frames preserve the visor, red cloak, and foot line while bending the greaves. Amber ground lights and violet airborne lights are paired with sparse ash motes. The Warden's charge and hammer communicate through pose and sparks, with focused ground lights and debris at targeted landings.

## Guard gallery

An enclosed iron hood, brass-edged shield, and hanging keys distinguish the jailer from the player's red cloak. Both actors use 32 pixels per unit. The guard raises its blade and turns amber during anticipation. The slash uses an ivory leading edge, dash echoes use teal, and damage briefly tints the body red. The combat pass animates the weapon independently of body movement.

## Enemy weapon silhouettes

Read the weapon and pose first. The Bone Archer draws a curved bow, the Sentinel lifts a broad hammer, and the Bomber raises a flask. The Bat folds its wings into a dive, and the Acolyte extends a crystal staff. Distinguish hostile bow shafts, flasks, ground-wave spikes, and rune diamonds from the cyan player bolt and circular relic effects.
