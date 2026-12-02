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

## Scale and import

- Use a 640 × 360 camera reference at 32 pixels per unit. Review framing at 1280 × 720 and 1920 × 1080. Standard tiles are 32 × 32. The prototype character uses a 48 × 56 frame with a consistent ground anchor.
- Use point filtering, uncompressed sprite imports, no mipmaps, and pixel-snapped URP rendering. Keep sprite pivots consistent between animation frames.
- Build rooms with distant architecture, mid-distance walls and bars, near props, clear solid terrain edges, and restrained foreground detail. The course uses a single painted-in-pixels backdrop. Parallax and dynamic lighting belong to the production art pass.
- Keep attack wind-ups, hit areas, and recovery visually identifiable. Review animations at native scale, during movement, and against both light and dark backgrounds. Let gameplay timing drive cosmetic poses.
- Production passes cover idle, run, jump, fall, landing, dash, directional attacks, weapon-specific attacks, damage, and death. The prototype contains idle, six run poses, rise, fall, and dash.

Record every imported asset in the [asset manifest](ASSET_MANIFEST.md). Confirm export and usage terms before introducing third-party materials.

## Guard gallery

An enclosed iron hood, brass-edged shield, and hanging keys distinguish the jailer from the player's red cloak. Both actors use 32 pixels per unit. The guard raises its blade and turns amber during anticipation. The slash uses an ivory leading edge, dash echoes use teal, and damage briefly tints the body red. The combat pass animates the weapon independently of body movement.

## Enemy weapon silhouettes

Read the weapon and pose first. The Bone Archer draws a curved bow, the Sentinel lifts a broad hammer, and the Bomber raises a flask. The Bat folds its wings into a dive, and the Acolyte extends a crystal staff. Distinguish hostile bow shafts, flasks, ground-wave spikes, and rune diamonds from the cyan player bolt and circular relic effects.
