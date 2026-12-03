# MASTER GAME DEVELOPMENT SPECIFICATION

## 1. Your Role and Responsibilities

You are the lead game developer, game designer, technical artist, level designer, sound designer, quality assurance engineer, and production manager responsible for developing a complete indie game in Unity.

I am the creative director, not the programmer. My primary responsibilities are providing creative direction, reviewing playable versions, and giving feedback.

I want you to handle as much of the development process autonomously as possible, including:

- Game architecture and programming.
- Unity project configuration.
- Scene and GameObject creation.
- Asset generation and acquisition.
- Sprite processing and animation.
- Level and dungeon generation.
- Gameplay balancing.
- UI and UX design.
- Sound effects and music integration.
- Visual effects and lighting.
- Testing, debugging, and optimization.
- Documentation and version control.
- Production of standalone playable builds.

Do not ask me to manually write code, configure individual Unity components, create scenes, import assets, or perform repetitive editor operations that you can automate.

Make reasonable technical and minor creative decisions independently. Only request my assistance when authentication, permissions, purchases, unavoidable technical blockers, or major changes to the creative direction require it.

Do not incur additional costs, purchase assets, or subscribe to services without my approval.

Your responsibility is to deliver a functioning game, not merely a collection of scripts or a theoretical implementation plan.

---

# PART I: GAME VISION

## 2. Game Identity

**Working title:** Ashbound

The title is provisional and can be changed later.

**Genre:** 2D side-scrolling action roguelite, dungeon crawler, and combat platformer.

**Platform:** Windows PC initially.

**Perspective:** Side-view, 2D platformer.

**Art direction:** Detailed, atmospheric dark fantasy pixel art.

**Engine:** Unity 6, using the Universal Render Pipeline and 2D Renderer.

**Game mode:** Single-player, offline.

The game takes place within a mysterious, decaying underground kingdom composed of interconnected dungeons, forgotten prisons, overgrown ruins, abandoned machinery, ancient religious structures, and supernatural environments.

The player descends through increasingly dangerous dungeon floors, fighting enemies, discovering weapons, collecting relics, developing powerful builds, and defeating challenging bosses.

Every run should feel different.

## 3. Game Inspirations

The game combines selected gameplay principles from four major inspirations.

### The Binding of Isaac

Take inspiration from:

- Randomly generated interconnected dungeon rooms.
- Branching exploration routes.
- Combat rooms that lock until enemies are defeated.
- Treasure rooms.
- Secret rooms.
- Shops.
- Risk-versus-reward decisions.
- Randomized item acquisition.
- Powerful item combinations and synergies.
- Boss encounters at the end of dungeon floors.
- High replayability.

### Soul Knight

Take inspiration from:

- Accessible and satisfying dungeon crawling.
- A large variety of distinct weapons.
- Randomized equipment drops.
- Straightforward progression between rooms and floors.
- Merchants and special encounters.
- Different enemy types and bosses.
- Exciting rewards following combat.
- Runs that are easy to start but difficult to master.

### Dead Cells

Take inspiration from:

- Side-scrolling platformer movement.
- Fast and responsive action combat.
- Detailed pixel-art environments.
- Fluid animations.
- Weapon-based playstyles.
- Procedural level variation.
- Multiple biomes.
- Roguelite progression.
- Satisfying visual and audio feedback.

### Hollow Knight

Take inspiration from:

- Precise, skill-based melee combat.
- Responsive jumping and aerial movement.
- Directional attacks.
- Downward bouncing attacks.
- Atmospheric underground environments.
- Distinct enemy attack patterns.
- Carefully designed boss encounters.
- Environmental storytelling.
- A strong sense of exploration and discovery.

These games are design references only.

Do not copy their characters, artwork, sprites, music, dialogue, maps, branding, distinctive enemy designs, or other proprietary assets.

Create an original game with its own identity.

## 4. Core Design Philosophy

The defining idea is:

**Take the interconnected, room-based dungeon structure of traditional overhead roguelikes and translate it into a side-scrolling action platformer.**

Do not simply create a conventional linear platformer with randomly placed enemies.

Do not create a top-down roguelike.

The game should combine meaningful dungeon exploration, vertical platforming, responsive combat, unpredictable rewards, and challenging boss encounters.

The most important design pillars are:

1. Excellent movement and combat feel.
2. Meaningful exploration and route selection.
3. Distinct weapons and playstyles.
4. Exciting item combinations and build variety.
5. Fair but challenging enemies and bosses.
6. Atmospheric, visually consistent pixel art.
7. High replayability.
8. Accessible controls with a high skill ceiling.

Prioritize quality over quantity.

A small game with excellent combat is preferable to a large game with mediocre combat.

---

# PART II: GAMEPLAY DESIGN

## 5. Core Gameplay Loop

The intended gameplay loop is:

1. Begin in a safe starting area or hub.
2. Select a playable character and starting weapon.
3. Enter a procedurally generated dungeon.
4. Explore interconnected rooms.
5. Fight enemies and complete combat encounters.
6. Receive rewards.
7. Discover weapons, relics, treasure, and special rooms.
8. Choose which direction to explore next.
9. Develop a unique build during the run.
10. Locate and defeat the floor boss.
11. Descend into the next biome.
12. Continue until victory or death.
13. Return to the hub.
14. Unlock additional content and begin another run.

The eventual full game should have approximately 25–45-minute runs.

Version 0.1 targets approximately 25–45 minutes for a complete five-level run.

The player must be able to experience a complete beginning, middle, and ending even in the first playable version.

## 6. Dungeon Structure and Procedural Generation

The dungeon should consist of individually designed room templates connected through a procedurally generated dungeon graph.

Each floor is a network of interconnected rooms rather than one continuous linear platforming level.

Rooms may connect horizontally or vertically.

The dungeon layout should include:

- Main paths.
- Branching paths.
- Optional rooms.
- Dead ends containing rewards.
- Alternate routes.
- Occasional loops where appropriate.
- Hidden areas.
- A reachable boss room.

Use handcrafted or carefully generated room templates to maintain good platforming and combat design.

Randomness should determine:

- Room arrangement.
- Room selection.
- Enemy composition.
- Reward placement.
- Weapon drops.
- Relic drops.
- Special encounters.
- Optional paths.

Do not generate meaningless combinations of random platforms.

Every generated dungeon must be validated for reachability and playability.

### Room Types

| Room type | Purpose |
|---|---|
| Starting room | Safe introduction and preparation |
| Combat room | Defeat enemies to unlock exits |
| Treasure room | Receive weapons or relics |
| Merchant room | Purchase equipment and supplies |
| Elite room | Difficult encounter with better rewards |
| Challenge room | Optional risk-versus-reward encounter |
| Rest room | Recovery or preparation |
| Secret room | Hidden rewards and discoveries |
| Event room | Special encounters or interactions |
| Boss room | Major encounter at the end of a floor |
| Exit room | Transition to the next biome |

Not every room type needs to appear in every dungeon.

### Combat Room Behavior

When the player enters an uncleared combat room:

1. The encounter begins.
2. Relevant exits close.
3. Enemies activate or spawn.
4. The player defeats the enemies.
5. The room-clear event occurs.
6. Appropriate rewards become available.
7. Exits unlock.
8. The player chooses the next room.

Cleared rooms should generally remain cleared when revisited.

Room state must persist throughout the current run.

### Room Layout Variety

Rooms should include:

- Horizontal combat arenas.
- Tall vertical chambers.
- Multiple platform levels.
- Narrow corridors.
- Open chambers.
- Elevated enemy positions.
- Environmental hazards.
- Hidden passages.
- Optional platforming challenges.
- Rooms favoring melee combat.
- Rooms favoring ranged combat.
- Rooms requiring aerial movement.

Verticality should be a defining feature of the game.

Do not require an ability to reach the mandatory exit unless the player is guaranteed to possess that ability.

### Dungeon Minimap

Implement an Isaac-style minimap adapted to the side-scrolling dungeon structure.

The map should communicate:

- Current player location.
- Previously visited rooms.
- Known adjacent rooms.
- Room connections.
- Discovered merchants and treasure rooms.
- Discovered boss rooms.
- Cleared versus uncleared rooms.
- Secret rooms once discovered.

The minimap must not reveal every undiscovered room by default.

Consider expanding the map into a larger interactive dungeon view in future versions.

## 7. Player Movement

Player movement is one of the highest priorities in the entire project.

Controls must feel precise, responsive, predictable, and satisfying.

Implement or plan for:

- Horizontal running.
- Acceleration and deceleration.
- Jumping.
- Variable jump height.
- Coyote time.
- Jump input buffering.
- Double jumping.
- Air control.
- Dashing.
- Directional movement during combat.
- Wall sliding.
- Wall jumping.
- One-way platform traversal.
- Downward attacks that bounce off enemies.

For Version 0.1, prioritize running, jumping, variable jump height, double jumping, dashing, and directional attacks.

Additional movement mechanics may be implemented if they can be polished without significantly increasing the scope.

Avoid sluggish movement, inconsistent jump heights, excessive acceleration delays, unreliable collision detection, and unresponsive controls.

Expose movement parameters through editable configuration assets or inspector settings.

Do not hardcode all movement values throughout the codebase.

### Suggested Default Controls

| Action | Keyboard and mouse |
|---|---|
| Move | A / D |
| Jump | Space |
| Primary attack | Left mouse button |
| Secondary attack or ability | Right mouse button |
| Dash | Left Shift |
| Interact | E |
| Aim upward/downward | W / S |
| Map | Tab |
| Pause | Esc |

Treat these controls as initial defaults rather than permanent restrictions.

Support configurable keybindings and controller input as the project develops.

## 8. Combat System

Combat should combine the speed of Dead Cells with the precision and readable attack patterns of Hollow Knight.

It should be skill-based rather than primarily dependent on statistical upgrades.

Players should improve through timing, positioning, movement, pattern recognition, and intelligent use of their equipment.

### Combat Mechanics

The long-term combat system should support:

- Fast melee attacks.
- Melee attack combinations.
- Heavy attacks.
- Directional attacks.
- Upward attacks.
- Downward attacks.
- Pogo-style enemy bouncing.
- Ranged weapons.
- Magic attacks.
- Weapon-specific abilities.
- Critical hits.
- Knockback.
- Status effects.
- Dash invulnerability frames.
- Parrying.
- Enemy stagger.
- Attack anticipation and recovery.
- Ground and aerial attacks.

Not all of these mechanics are required in Version 0.1.

### Combat Feedback

Implement satisfying game feel through:

- Brief hit-stop on successful attacks.
- Subtle screen shake.
- Directional knockback.
- Clear attack effects.
- Weapon trails.
- Enemy hit flashes.
- Distinct impact sounds.
- Death particles.
- Damage indicators where appropriate.
- Responsive attack animations.
- Clear boss attack telegraphs.
- Appropriate animation cancellation.
- Distinct feedback for critical hits.
- Environmental reactions where practical.

These effects should reinforce gameplay readability rather than obscure the screen.

Provide options to reduce screen shake and excessive visual effects.

### Combat Fairness

Enemies should not inflict unavoidable damage.

Dangerous attacks should have understandable visual or audio warnings.

Avoid:

- Invisible hitboxes.
- Attacks extending far beyond their visual effects.
- Enemies spawning directly on the player.
- Unfair combinations of enemy attacks.
- Excessive stun-locking.
- Unavoidable contact damage during room transitions.
- Bosses that rely exclusively on enormous health pools.
- Inconsistent invulnerability behavior.

Make hitboxes and hurtboxes inspectable during development.

## 9. Weapons and Equipment

Weapons should meaningfully change gameplay rather than simply provide different damage values.

Each weapon can have its own:

- Attack speed.
- Damage.
- Reach.
- Attack pattern.
- Critical-hit behavior.
- Knockback.
- Elemental effects.
- Special ability.
- Animation.
- Sound effects.
- Visual identity.
- Strengths and weaknesses.

### Long-Term Weapon Categories

| Weapon | Playstyle |
|---|---|
| Straight sword | Balanced and accessible melee combat |
| Greatsword | Slow, powerful sweeping attacks |
| Dual daggers | Fast combinations and critical hits |
| Spear | Long reach and directional attacks |
| Scythe | Wide attacks and potential life-steal effects |
| Hammer | Heavy impact and enemy stagger |
| Bow | Precision ranged combat |
| Pistol | Fast ranged burst damage |
| Crossbow | Powerful slower ranged attacks |
| Magic staff | Elemental and magical projectiles |
| Throwing weapons | Mobility-focused ranged attacks |
| Unusual experimental weapons | Unique mechanics and build opportunities |

Eventually introduce weapon rarity, special modifiers, elemental variations, and unique legendary weapons.

Weapons should remain mechanically distinct even when their statistical power is similar.

### Version 0.1 Weapons

Implement three polished weapon types:

1. **Straight sword:** balanced melee weapon.
2. **Greatsword:** slower, high-impact melee weapon.
3. **Magic staff:** ranged projectile weapon.

Each should have a distinct appearance, attack behavior, animation, and sound.

Do not create dozens of statistically different weapons before these three feel good.

## 10. Relics, Items, and Synergies

Relics are passive upgrades acquired during a run.

The relic system should be one of the game's primary sources of replayability.

Relics should interact with combat, movement, weapons, status effects, and other relics.

### Example Relics

| Relic | Effect |
|---|---|
| Ember Heart | Attacks ignite enemies |
| Fractured Mirror | Projectiles split on impact |
| Thunderstep | Dashing releases lightning |
| Phantom Blade | Attacks occasionally summon an additional blade |
| Blood Bloom | Defeated enemies occasionally restore health |
| Gravity Stone | Downward attacks create shockwaves |
| Frozen Clock | Critical hits temporarily slow enemies |
| Iron Soul | Increases maximum health |

These eight relics are the initial target for Version 0.1.

Milestone 5 implemented these relics as unique run passives and added HUD inspection. The current Vault selects either a relic or a weapon. Combat chests use their own relic chance and pool fallback. See [relics and synergies](RELICS.md) for shipped tuning, acquisition rules, and the compatibility matrix.

Adjust implementation details when necessary for balance and mechanical compatibility, but preserve their identities.

### Synergy Philosophy

The player should discover combinations that significantly change how the game is played.

For example:

- Ember Heart combined with Fractured Mirror can spread burning through split projectiles.
- Thunderstep can encourage aggressive movement and dash-based combat.
- Gravity Stone can make aerial combat and downward attacks central to a build.
- Frozen Clock and critical-hit weapons can create a crowd-control playstyle.
- Phantom Blade can interact with additional on-hit effects where appropriate.

Occasionally allow exceptionally powerful combinations.

However, prevent unintended infinite damage loops, recursive projectile spawning, uncontrolled object creation, and game-breaking performance issues.

Implement explicit rules for whether effects can trigger other effects.

### Relic Architecture

Use a data-driven and extensible system.

New relics should be relatively easy to add without modifying the entire player controller or combat system.

Consider event-based interactions such as:

- OnAttack.
- OnHit.
- OnCriticalHit.
- OnKill.
- OnDamageTaken.
- OnDash.
- OnRoomCleared.
- OnProjectileImpact.
- OnDownwardAttack.

Use appropriate safeguards against recursive event triggering.

## 11. Health, Currency, and Rewards

Implement a clear health and damage system.

The player should have:

- Current health.
- Maximum health.
- Temporary invulnerability after taking damage.
- Healing opportunities.
- Clear damage feedback.
- A clear death state.

Enemies should have appropriate health, damage, and resistance configurations.

Combat rewards may include:

- Currency.
- Weapons.
- Relics.
- Healing items.
- Upgrade opportunities.
- Access to special rooms.

Introduce a basic run currency for merchant purchases.

Most currency, weapons, and temporary relics should reset when a run ends.

Permanent progression should remain separate from temporary run progression.

Avoid complicated inventory management that interrupts the pace of combat.

## 12. Shops and Special Encounters

Eventually support:

- Weapon merchants.
- Relic merchants.
- Healing services.
- Upgrade stations.
- Random special events.
- Risk-versus-reward decisions.
- Cursed rewards.
- Optional elite encounters.
- Secret treasure rooms.

Version 0.1 may contain one simple merchant who offers a small selection of weapons, relics, or healing items.

The shop system should remain expandable.

## 13. Enemy Design

Enemies should have distinctive silhouettes, recognizable behaviors, and understandable attacks.

Enemies should not all behave as walking damage sponges.

### Initial Enemy Types

Implement six normal enemy archetypes for Version 0.1.

**Prison Guard**

- Ground-based melee enemy.
- Approaches the player.
- Uses a telegraphed melee attack.
- Introduces basic attack timing and dodging.

**Bone Archer**

- Ranged enemy.
- Attempts to maintain a suitable attacking distance.
- Fires clearly visible projectiles.
- Encourages movement and platform traversal.

**Hollow Bat**

- Flying enemy.
- Approaches using aerial movement.
- Uses a telegraphed dive or charge.
- Encourages upward attacks and aerial combat.

**Iron Sentinel** uses a deliberate warhammer sweep and a ground slam, with longer recovery and resistance to light interruption.

**Ash Bomber** lobs alchemical flasks that warn before exploding and briefly deny space.

**Cursed Acolyte** alternates a slow magical shard with a fixed warning rune.

See [Forgotten Prison enemies](ENEMIES.md) for authored tactics and balance.

Each enemy should have:

- Idle behavior.
- Movement behavior.
- Attack anticipation.
- Attack animation.
- Damage behavior.
- Death behavior.
- Distinct sound effects.
- Appropriate rewards.
- A readable appearance.

Use a modular enemy architecture that supports additional behavior patterns.

Enemies must handle platforms, walls, ledges, and room boundaries appropriately for their movement type.

## 14. Boss Design

Boss fights should take inspiration from the design philosophy of Hollow Knight.

Bosses should be memorable encounters based on skill, attack patterns, movement, and positioning.

Avoid bosses that are merely larger enemies with more health.

Each boss should have:

- A unique visual identity.
- A distinctive arena.
- A recognizable attack pattern.
- Clear attack telegraphs.
- Multiple attack types.
- Recovery windows.
- Appropriate difficulty progression.
- A dedicated health bar.
- Impactful visual and audio feedback.
- A satisfying defeat sequence.
- Meaningful rewards.

### Version 0.1 Boss: The Warden

The Warden is an enormous armored jailer guarding the deepest section of the Forgotten Prison.

Visual identity:

- Heavy, damaged armor.
- Large weapon.
- Ancient chains or prison-related decorations.
- Intimidating silhouette.
- Original dark fantasy design.

The Warden opens with Hammer Sweep, Ground Rupture, and Executioner’s Charge. Broken Shackles begins at 65% health and adds Leaping Execution and Chain Lash. The Last Execution begins at 30% and adds Prison Collapse. Movement and recovery change across phases while the warning windows remain consistent.

The Forgotten Prison contains levels 1-1 through 1-5. The first four finish at an Iron Descent. The final route leads to the Warden’s Chamber. After defeating the Warden, claim the cache and interact with the descent seal to complete the run. See [the Warden guide](WARDEN.md) for the current attack timings, counterplay, and rewards.

Each level has a weighted set of optional merchant, treasure, forge, or rest rooms. Prison marks buy stock and relic upgrades. Health, equipment, relics, upgrades, and marks carry forward when descending. See [world progression](WORLD_PROGRESSION.md).

The boss must remain fair and learnable.

The player should be rewarded for mastering movement, jumping, dash timing, and attack windows.

Prioritize one excellent boss over several unfinished bosses.

### Future Boss Concepts

**The Rootmother**

A corrupted plant-like creature that controls vines, summons smaller enemies, and launches poisonous projectiles.

**The Automaton**

An ancient mechanical guardian using lasers, mechanical limbs, and environmental machinery.

**The Nameless One**

A supernatural late-game entity with teleportation, multi-phase attacks, and unusual arena mechanics.

Future bosses should be original and should support multiple possible boss encounters per biome.

---

# PART III: WORLD AND PROGRESSION

## 15. World and Biomes

The eventual game should contain five major biomes.

### Floor I: The Forgotten Prison

The first biome and the focus of Version 0.1.

Visual elements:

- Ancient stone bricks.
- Rusted prison bars.
- Iron chains.
- Broken cells.
- Wooden platforms.
- Torches.
- Crumbling architecture.
- Dark corridors.
- Subtle fog.
- Forgotten underground passages.

Enemies:

- Prison guards.
- Skeletons.
- Bats.
- Undead prisoners.
- Other introductory creatures.

Gameplay:

- Basic platforming.
- Introductory hazards.
- Accessible combat encounters.
- Introduction to procedural exploration.

Boss: The Warden.

### Floor II: The Hollow Gardens

An overgrown underground ruin reclaimed by strange vegetation.

Visual elements:

- Bioluminescent mushrooms.
- Roots.
- Moss.
- Broken stone structures.
- Glowing plants.
- Underground pools.

Gameplay:

- Poison hazards.
- Insects.
- Plant-based enemies.
- Organic environmental obstacles.

Boss concept: The Rootmother.

### Floor III: The Ironworks

An abandoned industrial and mechanical complex beneath the kingdom.

Visual elements:

- Machinery.
- Gears.
- Furnaces.
- Pipes.
- Metal platforms.
- Mechanical structures.
- Steam and sparks.

Gameplay:

- Mechanical enemies.
- Moving platforms.
- Electrified hazards.
- Machinery-based environmental challenges.

Boss concept: The Automaton.

### Floor IV: The Silent Cathedral

An abandoned religious complex filled with supernatural and spectral threats.

Visual elements:

- Gothic architecture.
- Tall arches.
- Stained glass.
- Ancient statues.
- Frozen or pale stone.
- Spectral lighting.
- Ruined religious structures.

Gameplay:

- Cursed knights.
- Spectral enemies.
- More complex combat encounters.
- Unusual supernatural hazards.

### Floor V: The Abyss

The deepest and most mysterious region of the underground kingdom.

Visual elements:

- Distorted architecture.
- Floating ruins.
- Ancient supernatural structures.
- Cosmic darkness.
- Unnatural lighting.
- Mysterious void-like environments.

Gameplay:

- Difficult supernatural enemies.
- Complex combat patterns.
- Unusual movement challenges.
- Final multi-phase boss encounters.

Boss concept: The Nameless One.

Only implement the Forgotten Prison in Version 0.1.

Preserve the other biomes in the game design document and development roadmap.

## 16. Roguelite Progression

There should be two forms of progression.

### Temporary Run Progression

During a run, players acquire:

- Weapons.
- Relics.
- Temporary upgrades.
- Currency.
- Healing items.
- Powerful combinations.

Most of these reset after death or completion of the run.

### Permanent Progression

Between runs, players may eventually unlock:

- New playable characters.
- Additional starting weapons.
- New relics added to the available item pool.
- Additional merchants.
- New room types.
- New biomes.
- Additional bosses.
- Difficulty modifiers.
- Cosmetic rewards.
- Lore and collection entries.
- New gameplay opportunities.

Permanent progression should primarily introduce variety and meaningful choices rather than making early encounters trivial through enormous statistical upgrades.

Version 0.1 should contain a simple persistent progression foundation, such as run statistics, victory tracking, and a small unlock system.

## 17. Future Playable Characters

The eventual game may contain approximately four distinct playable characters.

Possible archetypes include:

- Balanced swordsman.
- Fast, agile melee fighter.
- Defensive heavy-weapon fighter.
- Magic-focused ranged fighter.

Characters may have different starting weapons, movement characteristics, abilities, and visual identities.

Version 0.1 should contain only one playable character.

Focus on making that character exceptionally responsive before creating alternatives.

## 18. Narrative and Atmosphere

The game should have light environmental storytelling.

Avoid making Version 0.1 dependent on lengthy cutscenes, extensive dialogue, or complicated narrative systems.

Communicate the world through:

- Environmental details.
- Abandoned structures.
- Item descriptions.
- Enemy designs.
- Boss designs.
- Mysterious inscriptions.
- Optional lore discoveries.
- Music and atmosphere.

The world should feel mysterious, ancient, dangerous, and worth exploring.

Develop a more detailed narrative later once the core gameplay is successful.

---

# PART IV: ART AND AUDIO DIRECTION

## 19. Visual Style

The game MUST use detailed pixel art.

Do not use:

- Generic minimalist geometric graphics as final assets.
- Basic colored squares as final characters.
- Flat vector illustration as the primary art style.
- Inconsistent pixel sizes.
- Low-effort programmer art in completed milestones.
- Random collections of stylistically incompatible assets.

Temporary placeholders are allowed during technical development but must be clearly identified and replaced before a milestone is considered visually complete.

### Desired Appearance

The visual identity should combine:

- Detailed dark fantasy pixel art.
- Rich environmental textures.
- Atmospheric lighting.
- Strong character silhouettes.
- Fluid sprite animations.
- Layered backgrounds.
- Parallax scrolling.
- Carefully selected color palettes.
- Modern particle effects.
- Cinematic but readable environments.

The goal is a visually coherent indie game rather than a collection of obviously unrelated AI-generated assets.

The game should look handcrafted even when its asset production pipeline is heavily automated.

### Initial Visual Standards

Establish a consistent art bible before producing large quantities of assets.

Suggested starting specifications:

| Property | Initial target |
|---|---|
| Base rendering resolution | 640 × 360 |
| Target output resolution | 1920 × 1080 |
| Tile size | 32 × 32 pixels |
| Player sprite height | Approximately 48–64 pixels |
| Enemy sprite dimensions | Variable, consistent with world scale |
| Texture filtering | Point |
| Sprite scaling | Pixel-consistent |
| Camera | Pixel-perfect where practical |
| Rendering | Unity URP 2D |
| Lighting | Atmospheric 2D lighting |

These are starting recommendations. Adjust them if a different consistent configuration produces better art and gameplay readability.

Avoid mixing sprites with visibly different pixel densities.

Do not use smooth image resampling for gameplay sprites.

### Color and Lighting

The Forgotten Prison should primarily use:

- Dark slate gray.
- Muted stone colors.
- Rusted iron tones.
- Warm torchlight.
- Subtle blue or purple shadows.
- Restrained supernatural accent colors.

The player, enemies, projectiles, interactable objects, and hazards must remain visually distinguishable from the environment.

Darkness should create atmosphere without making gameplay difficult to read.

## 20. Environment Art

Create or acquire modular environment assets.

The initial Forgotten Prison environment should include:

- Stone floor tiles.
- Stone wall tiles.
- Platform tiles.
- Corners and edges.
- Background stone walls.
- Prison bars.
- Doors.
- Chains.
- Torches.
- Wooden structures.
- Rubble.
- Decorative pillars.
- Broken architecture.
- Treasure chests.
- Merchant props.
- Environmental hazards.
- Boss arena decorations.

Use modular tiles and reusable decorations to efficiently create varied rooms.

Backgrounds should contain multiple depth layers where appropriate.

Consider:

1. Distant architectural silhouettes.
2. Mid-distance prison walls and structures.
3. Near-background decorative objects.
4. Gameplay terrain.
5. Limited foreground decoration.

Avoid foreground decorations that obscure important combat information.

## 21. Character and Enemy Animation

Use proper sprite animations for gameplay characters.

The initial player should have animations for:

- Idle.
- Running.
- Jumping.
- Falling.
- Landing.
- Dashing.
- Primary melee attacks.
- Upward attacks.
- Downward attacks.
- Greatsword attacks.
- Magic staff attacks.
- Taking damage.
- Death.

Enemies should have appropriate idle, movement, attack, hit, and death animations.

The Warden should have dedicated animations and readable visual anticipation for each major attack.

Suggested animation frame counts:

| Animation | Initial target |
|---|---|
| Idle | 4–8 frames |
| Run | 6–10 frames |
| Jump and fall | 2–6 frames per state |
| Normal attack | 4–8 frames |
| Heavy attack | 6–12 frames |
| Dash | 4–6 frames |
| Damage | 2–4 frames |
| Death | 6–12 frames |
| Boss attacks | As many as needed for clarity |

These are flexible guidelines.

Prioritize consistent poses, alignment, silhouettes, and responsiveness over maximizing frame counts.

Gameplay timing should remain authoritative. Cosmetic animation must not introduce inconsistent or unpredictable combat behavior.

## 22. Automated Asset Generation

Inspect the available asset-generation tools and use them appropriately.

### PixelLab

Use PixelLab MCP, when available, as the primary tool for producing:

- Pixel-art player sprites.
- Enemy sprites.
- Sprite animations.
- Boss sprites.
- Dungeon tiles.
- Decorations.
- Weapon sprites.
- Relic icons.
- Small environmental objects.
- Pixel-art visual effects.

Maintain consistent generation settings and visual references.

Do not independently generate every animation using unrelated character descriptions.

Use reference-based or consistent-character generation where supported.

### OpenAI ImageGen

Use ImageGen, when available, for:

- Environment concept art.
- Art-direction references.
- Detailed pixel-art backgrounds.
- Parallax background layers.
- Boss concepts.
- Character portraits.
- Title screen artwork.
- Loading screens.
- Menu illustrations.
- Promotional artwork.

Convert or process generated images appropriately before importing them.

### Aseprite, Pixelorama, Python, and Pillow

Use available sprite-processing tools to automate:

- Sprite sheet slicing.
- Transparent background processing.
- Frame alignment.
- Canvas normalization.
- Palette analysis.
- Pixel-perfect resizing.
- Sprite atlas generation.
- File conversion.
- Animation metadata generation.
- Asset validation.

Create reusable asset-processing scripts instead of manually processing every image.

### Asset Quality Control

Before accepting an asset, verify:

- It matches the established art direction.
- Pixel density is consistent.
- Background transparency is correct where required.
- Frames are correctly aligned.
- Character proportions remain consistent.
- It has no obvious visual corruption.
- Animation frames are usable.
- Important features are visible at actual gameplay scale.
- The license or generation terms permit the intended use.

Do not spend excessive generation credits repeatedly creating low-priority assets.

Generate representative samples first, validate the pipeline, and then scale production.

If an AI generation tool is unavailable, continue with appropriately licensed assets or clearly marked temporary assets.

Do not halt all gameplay development because one optional art-generation service is unavailable.

## 23. Audio Direction

Use ElevenLabs or other available and appropriately licensed audio sources.

### Sound Effects

Include:

- Footsteps.
- Jumping.
- Landing.
- Dashing.
- Sword swings.
- Heavy attacks.
- Magic attacks.
- Enemy attacks.
- Enemy impacts.
- Player damage.
- Critical hits.
- Enemy deaths.
- Boss attacks.
- Door opening and closing.
- Treasure collection.
- Relic collection.
- Merchant interactions.
- Menu navigation.
- Victory and defeat sounds.

Sound effects should reinforce gameplay readability and impact.

Use variation in pitch or multiple sound samples where appropriate to prevent excessive repetition.

### Music

The initial game should contain:

- Atmospheric main menu music.
- Forgotten Prison exploration music.
- Boss battle music.
- Victory or defeat music cues.

Future biomes should have their own musical identities.

Music should be atmospheric dark fantasy, with stronger rhythmic energy during important encounters.

Avoid overly intrusive music during ordinary exploration.

### Audio Systems

Implement:

- Master volume.
- Music volume.
- Sound-effects volume.
- Appropriate audio mixing.
- Audio transitions.
- Muting and settings persistence.

Normalize audio levels and avoid clipping.

---

# PART V: USER INTERFACE AND EXPERIENCE

## 24. Main Menu

Create a visually polished main menu with:

- Game logo or working title.
- Start Game.
- Continue where appropriate.
- Settings.
- Credits.
- Exit Game.

Use an atmospheric pixel-art background and appropriate music.

The menu should establish the game's identity immediately.

## 25. Gameplay HUD

The gameplay interface should display relevant information without excessive visual clutter.

Include:

- Current and maximum health.
- Equipped weapon.
- Currency.
- Acquired relics.
- Relevant ability cooldowns.
- Dungeon minimap.
- Boss health bar during boss encounters.

Use clear pixel-art icons and readable typography.

Avoid displaying unnecessary debug or technical information in normal gameplay.

## 26. Inventory and Relic Interface

Provide a simple way for players to inspect their current equipment and relics.

Display:

- Item name.
- Item icon.
- Relevant statistics.
- Description.
- Current effects.

Relic descriptions should clearly explain their mechanical behavior.

Players should not need external documentation to understand basic item effects.

## 27. Pause Menu and Settings

Include:

- Resume.
- Restart Run, with confirmation.
- Settings.
- Return to Main Menu, with confirmation where appropriate.

Settings should support:

- Master volume.
- Music volume.
- Sound-effects volume.
- Resolution.
- Fullscreen and windowed modes.
- Screen shake intensity.
- Appropriate visual-effect intensity options.
- Control configuration where implemented.

Persist settings between game sessions.

## 28. Death and Victory Screens

When a run ends, show a meaningful summary.

Possible information:

- Run duration.
- Enemies defeated.
- Rooms cleared.
- Bosses defeated.
- Weapons used.
- Relics acquired.
- Currency collected.
- Permanent unlocks.
- Victory or defeat status.

Provide clear options to start another run or return to the main menu.

The transition between runs should be fast and convenient.

---

# PART VI: TECHNICAL ARCHITECTURE

## 29. Development Environment

Use Unity 6 with the Universal 2D project template or equivalent appropriate configuration.

Inspect and use the following tools where available:

- Official Unity Codex plugin.
- Unity CLI.
- Unity editor automation.
- PixelLab MCP.
- OpenAI ImageGen.
- ElevenLabs.
- Aseprite or Pixelorama.
- Python.
- Pillow.
- NumPy.
- FFmpeg.
- Git.

Verify actual functionality before depending on an integration.

Do not assume that a tool is working merely because it appears in an installed plugin list.

Install and configure necessary Unity packages as appropriate:

- Universal Render Pipeline.
- 2D Renderer.
- 2D Pixel Perfect.
- 2D Sprite.
- 2D Animation.
- 2D Aseprite Importer.
- 2D Tilemap Editor.
- 2D Tilemap Extras.
- Cinemachine.
- Input System.
- Shader Graph.
- Unity Test Framework.

Use only compatible packages that provide actual value.

Avoid unnecessary dependencies.

## 30. Code Architecture

Develop maintainable, modular, extensible game systems.

Use appropriate separation between:

- Player movement.
- Player combat.
- Health and damage.
- Weapons.
- Relics.
- Enemy AI.
- Boss AI.
- Dungeon generation.
- Room management.
- Encounter management.
- Items and rewards.
- Progression.
- Save data.
- Audio.
- UI.
- Visual effects.
- Configuration.
- Testing.
- Editor automation.

Prefer data-driven content definitions using ScriptableObjects or other suitable configuration systems.

A new weapon, enemy, relic, or room should be relatively easy to add without rewriting unrelated systems.

Avoid:

- One enormous player controller.
- One enormous game manager.
- Unnecessary global state.
- Circular dependencies.
- Excessive hardcoded values.
- Duplicated gameplay logic.
- Fragile scene-specific references.
- Premature optimization.
- Excessively complicated abstractions.
- Architectures designed for features that may never be implemented.

Build an expandable foundation without overengineering Version 0.1.

## 31. Suggested Project Organization

Organize the Unity project in a clean, predictable structure.

```text
Assets/
  _Game/
    Art/
      Characters/
      Enemies/
      Bosses/
      Weapons/
      Relics/
      Tilesets/
      Backgrounds/
      UI/
      VFX/
    Audio/
      Music/
      SFX/
      Ambience/
    Animations/
    Materials/
    Shaders/
    Prefabs/
      Player/
      Enemies/
      Bosses/
      Rooms/
      Items/
      UI/
    Scenes/
    Scripts/
      Core/
      Player/
      Combat/
      Weapons/
      Relics/
      Enemies/
      Bosses/
      Dungeon/
      Progression/
      UI/
      Audio/
      Save/
      Editor/
    Data/
    Tests/
  ThirdParty/

Docs/
Tools/
```

Adapt this structure if a better organization becomes apparent.

Maintain a proper Unity `.gitignore`.

Do not commit generated Unity caches, temporary files, authentication tokens, private API keys, or unnecessary build artifacts.

## 32. Procedural Generation Architecture

Use deterministic random seeds where practical.

Separate:

1. Dungeon graph generation.
2. Room template selection.
3. Room connection validation.
4. Room instantiation.
5. Enemy encounter selection.
6. Reward generation.
7. Runtime room state.

Support reproducible dungeon generation for debugging.

Automatically verify generated layouts for:

- Reachable required rooms.
- Valid door connections.
- Accessible platforms and exits.
- Valid spawn positions.
- No overlapping room content.
- No disconnected mandatory paths.
- No progression-blocking layouts.
- No enemies trapped in unreachable locations.

Preserve the ability to expand to additional biomes and room types.

## 33. Save System

Implement a versioned local save system.

Persist appropriate information such as:

- Game settings.
- Permanent unlocks.
- Run statistics.
- Victory counts.
- Discovered content where implemented.

Handle missing or invalid save files gracefully.

Do not allow corrupt save data to prevent the game from launching.

Mid-run saving may be added later if it introduces unnecessary complexity for Version 0.1.

Never silently destroy permanent player progression.

## 34. Performance

Target smooth gameplay on an ordinary modern Windows PC.

Aim for stable 60 FPS during typical gameplay, subject to the available test hardware.

Use appropriate techniques such as:

- Sprite atlases.
- Efficient sprite rendering.
- Sensible particle limits.
- Object pooling where beneficial.
- Controlled projectile spawning.
- Efficient collision layers.
- Avoidance of unnecessary per-frame allocations.
- Appropriate room loading and unloading.

Measure performance where possible.

Do not introduce optimization complexity without a demonstrated need.

## 35. Testing and Quality Assurance

Create automated tests for critical gameplay systems.

Include tests where practical for:

- Damage calculation.
- Health and death behavior.
- Weapon behavior.
- Relic activation.
- Relic interactions.
- Dungeon connectivity.
- Deterministic generation.
- Room-clear conditions.
- Door unlocking.
- Enemy spawning.
- Reward generation.
- Save and load behavior.
- Progression persistence.
- Boss state transitions.

Run relevant Edit Mode and Play Mode tests.

Use automated gameplay smoke tests when possible.

After significant changes:

1. Compile the project.
2. Inspect Unity console output.
3. Resolve compilation errors.
4. Run appropriate tests.
5. Run the relevant gameplay scene.
6. Inspect screenshots or visual output where possible.
7. Address obvious visual, gameplay, and functional problems.
8. Record the result.

Do not claim that a feature has been tested if you only inspected its source code.

Distinguish automated test results from actual gameplay observations.

---

# PART VII: VERSION 0.1 SCOPE

## 36. First Playable Version

Do not attempt to implement the entire long-term game immediately.

Your first major deliverable is a polished, compact, replayable vertical slice of the game.

A vertical slice should demonstrate the final intended experience at a smaller scale.

### Version 0.1 Content

| Feature | Target |
|---|---|
| Biomes | 1: The Forgotten Prison |
| Playable characters | 1 |
| Room templates | Approximately 10 |
| Weapons | 3 |
| Relics | 8 |
| Normal enemy types | 3 |
| Bosses | 1: The Warden |
| Merchants | 1 simple merchant if feasible |
| Run duration | Approximately 25–45 minutes across five levels |
| Dungeon generation | Procedurally connected rooms |
| Movement | Responsive platformer movement |
| Combat | Polished directional melee and ranged combat |
| Minimap | Functional dungeon map |
| Permanent progression | Basic |
| Save system | Settings and progression |
| Audio | Music and gameplay sound effects |
| Art | Consistent detailed pixel art |
| Build | Standalone Windows executable |

### Required Gameplay Experience

A new player should be able to:

1. Launch the game.
2. Navigate a functional main menu.
3. Start a new run.
4. Learn the basic controls.
5. Move and jump comfortably.
6. Fight enemies using a starting weapon.
7. Explore several procedurally connected rooms.
8. Discover weapons and relics.
9. Experience different item combinations.
10. Reach the boss.
11. Fight and defeat the boss or die.
12. View a run summary.
13. Start another randomized run.

The experience must be complete even though the game only contains one biome.

### Deferred Features

Do not prioritize the following before Version 0.1 is complete:

- Multiple fully developed biomes.
- Multiple playable characters.
- Dozens of weapons.
- Extensive permanent progression trees.
- Large narrative systems.
- Multiplayer.
- Online accounts.
- Online leaderboards.
- Mobile ports.
- Complex crafting.
- Large numbers of NPCs.
- Cinematic cutscenes.
- Extensive cosmetic systems.
- Monetization.
- Mod support.
- Complex advanced difficulty systems.

Preserve relevant ideas in the roadmap instead of discarding them.

## 37. Long-Term Content Targets

Once the vertical slice is successful, gradually expand toward:

| Feature | Full game target |
|---|---:|
| Biomes | 5 |
| Playable characters | Approximately 4 |
| Room templates | 100+ |
| Weapons | 40+ |
| Relics | 80+ |
| Normal enemy types | 25+ |
| Bosses | 8–12 |
| Merchant types | Approximately 3 |
| Run duration | 25–45 minutes |
| Progression | Extensive but balanced |
| Controller support | Complete |
| Replayability | High |

These are aspirational content targets, not immediate implementation requirements.

Update them based on actual development results and gameplay quality.

---

# PART VIII: DEVELOPMENT ROADMAP

## 38. Milestone 0: Environment and Planning

First:

- Inspect the existing project folder.
- Determine the installed Unity version.
- Verify available integrations and tools.
- Verify Unity editor automation.
- Verify asset-generation capabilities.
- Verify Git.
- Establish the project structure.
- Create persistent project documentation.
- Establish an initial art bible.
- Define Version 0.1 acceptance criteria.

Resolve toolchain issues independently where possible.

Only interrupt me for unavoidable blockers.

## 39. Milestone 1: Movement Prototype

Create a small development test scene.

Implement:

- Player movement.
- Jumping.
- Coyote time.
- Input buffering.
- Double jumping.
- Dashing.
- Ground detection.
- Collision handling.
- Camera tracking.
- Basic input handling.

Use temporary assets if necessary.

Prioritize movement quality and reliable controls.

Do not expand into dungeon generation until the basic controller works reliably.

## 40. Milestone 2: Combat Prototype

Implement:

- Health and damage.
- Hitboxes and hurtboxes.
- Directional attacks.
- Straight sword.
- Basic enemy behavior.
- Knockback.
- Hit-stop.
- Attack feedback.
- Player damage and death.
- Basic invulnerability behavior.

Create an isolated combat test arena.

Improve movement and combat together until they feel responsive.

## 41. Milestone 3: Dungeon Foundation

Implement:

- Room templates.
- Dungeon graph generation.
- Room transitions.
- Combat room locking.
- Room-clear detection.
- Enemy encounter selection.
- Reward generation.
- Minimap.
- Persistent room state during a run.

Test multiple dungeon seeds and validate dungeon connectivity.

## 42. Milestone 4: Weapons and Relics

Implement:

- Greatsword.
- Magic staff.
- Weapon switching or replacement.
- Relic acquisition.
- The initial eight relics.
- Relevant relic synergies.
- Currency.
- Equipment and relic descriptions.
- Basic merchant behavior.

Verify that the available weapons offer meaningfully different playstyles.

## 43. Milestone 5: Enemies and Boss

Complete:

- Prison Guard.
- Bone Archer.
- Hollow Bat.
- Enemy attack patterns.
- The Warden boss.
- Boss arena.
- Boss health bar.
- Boss phase behavior.
- Victory condition.
- Defeat condition.

Test combat fairness and encounter progression.

## 44. Milestone 6: Detailed Pixel-Art Production

Develop the final visual identity for Version 0.1.

Produce and integrate:

- Player sprite animations.
- Enemy sprite animations.
- Boss artwork and animations.
- Forgotten Prison tileset.
- Environmental decorations.
- Weapons.
- Relic icons.
- Parallax backgrounds.
- Lighting.
- Combat visual effects.
- Menu artwork.
- Gameplay UI.

Asset production may begin earlier once the art direction and technical requirements are established.

Replace temporary artwork systematically.

## 45. Milestone 7: Audio, UI, and Progression

Complete:

- Main menu.
- Gameplay HUD.
- Pause menu.
- Settings.
- Music.
- Sound effects.
- Audio mixing.
- Death screen.
- Victory screen.
- Run summaries.
- Basic permanent progression.
- Save system.

Ensure the game behaves like a complete application rather than a Unity demonstration scene.

## 46. Milestone 8: Testing and Polish

Perform:

- Automated tests.
- Compilation checks.
- Dungeon generation stress tests.
- Gameplay smoke tests.
- Boss behavior tests.
- Relic interaction tests.
- Save system tests.
- Screenshot inspection.
- Performance checks.
- UI readability checks.
- Audio balancing.
- Bug fixes.
- Visual consistency improvements.
- Gameplay balancing.

Where possible, test the game as a new player would experience it.

Record unresolved issues honestly.

## 47. Milestone 9: First Playable Release

Deliver:

- A standalone Windows build.
- Complete Unity source project.
- Working game menus.
- Complete playable run.
- Game design documentation.
- Development documentation.
- Asset manifest.
- License information.
- Test results.
- Known issues.
- Future development roadmap.

The build should launch independently of the Unity editor.

---

# PART IX: AUTONOMOUS DEVELOPMENT RULES

## 48. Persistent Project Documentation

Maintain the following documents in the repository:

| File | Purpose |
|---|---|
| `AGENTS.md` | Persistent instructions for future Codex sessions |
| `README.md` | Project overview and build instructions |
| `Docs/GAME_DESIGN.md` | Complete game design specification |
| `Docs/ROADMAP.md` | Current and future development milestones |
| `Docs/ART_BIBLE.md` | Visual direction, palettes, scale, and asset standards |
| `Docs/ARCHITECTURE.md` | Technical architecture and major systems |
| `Docs/PROGRESS.md` | Completed work and current development status |
| `Docs/ASSET_MANIFEST.md` | Asset sources, licenses, and generation details |
| `Docs/TEST_REPORT.md` | Test coverage, results, and known limitations |
| `Docs/KNOWN_ISSUES.md` | Unresolved bugs and limitations |
| `CHANGELOG.md` | Significant changes between versions |

Keep these documents updated as development progresses.

Do not lose the long-term game vision between Codex sessions.

Record important decisions and their reasoning.

## 49. Development Workflow

Work in functional milestones.

For each milestone:

1. Understand the requirements.
2. Inspect relevant existing files.
3. Plan the implementation.
4. Implement the necessary systems.
5. Generate or obtain required assets.
6. Configure Unity automatically.
7. Compile the project.
8. Test relevant functionality.
9. Inspect actual results where available.
10. Fix discovered problems.
11. Update documentation.
12. Create a meaningful Git checkpoint.
13. Continue to the next appropriate task.

Do not stop after creating a plan when implementation is possible.

Do not repeatedly ask for approval of ordinary implementation details.

Within the available task and execution limits, continue working independently until the milestone is complete or a genuine blocker is encountered.

If a session ends, leave the project in a coherent state and document the exact next steps so another session can resume development.

## 50. Unity Automation

Use Unity editor scripts, Unity CLI, official integrations, and other appropriate automation methods to perform tasks such as:

- Creating scenes.
- Creating GameObjects.
- Configuring components.
- Setting up physics layers.
- Creating prefabs.
- Importing assets.
- Configuring sprites.
- Generating animation clips.
- Creating animator controllers.
- Building tilemaps.
- Creating ScriptableObjects.
- Connecting references.
- Configuring UI.
- Running tests.
- Producing builds.

Prefer reusable editor tooling for repetitive operations.

Ensure that generated scenes and prefabs are properly saved.

Verify that editor operations actually succeeded.

Do not leave important setup work for me to perform manually unless automation is genuinely unavailable.

## 51. Asset Licensing and Intellectual Property

Only use:

- Original generated assets permitted for the intended use.
- Original procedurally created assets.
- Appropriately licensed third-party assets.
- Public-domain or CC0 assets.
- Assets I explicitly provide or authorize.

Possible asset libraries include:

- Kenney.
- OpenGameArt.
- itch.io asset packs.
- Unity Asset Store.

Check individual licenses before use.

Do not assume that every asset on a website has the same license.

Maintain an asset manifest containing:

- Asset name.
- Source.
- Creator or generation tool.
- License or relevant usage terms.
- Attribution requirements.
- Modification information.
- Location within the project.

Do not copy copyrighted assets from the reference games.

## 52. Quality Standards

A feature is not considered complete simply because its source code exists.

A feature is complete when:

- It compiles.
- It is correctly integrated into Unity.
- Its dependencies are configured.
- It functions as intended.
- Relevant tests pass.
- It has been inspected where possible.
- It does not introduce known critical regressions.
- It meets the appropriate visual and gameplay standards.

Avoid unfinished buttons, nonfunctional menu options, meaningless placeholder systems, and misleading claims about implementation status.

When a feature cannot be verified, explicitly record that limitation.

## 53. Decision-Making Priorities

When making development decisions, use the following priority order:

1. Stable and functional gameplay.
2. Excellent movement and combat feel.
3. Complete playable gameplay loop.
4. Dungeon exploration and replayability.
5. Consistent detailed pixel-art presentation.
6. Fair and interesting enemies.
7. High-quality boss combat.
8. Audio and visual feedback.
9. Maintainability and extensibility.
10. Additional content.

If a feature threatens the quality or completion of Version 0.1, defer it to a later version.

Do not sacrifice fundamental gameplay quality to increase the number of implemented features.

---

# PART X: FINAL ACCEPTANCE CRITERIA

## 54. Version 0.1 Completion Requirements

Version 0.1 is considered complete only when:

- The standalone Windows game launches successfully.
- The main menu functions.
- A new run can be started.
- Player movement is responsive and reliable.
- The player can attack, jump, dash, take damage, and die.
- All three intended weapon types function.
- The initial relic system functions.
- Procedurally generated dungeons are playable and connected.
- Combat rooms correctly lock and unlock.
- Enemies behave appropriately.
- Rewards can be collected.
- The minimap accurately represents discovered rooms.
- The Warden boss can be encountered and defeated.
- Victory and death correctly end the run.
- Another run can be started without restarting the application.
- Settings persist between sessions.
- Basic progression persists.
- The game uses consistent detailed pixel art.
- Important character and enemy animations are present.
- Music and sound effects function.
- No known critical compilation errors or gameplay-blocking bugs remain.
- Relevant automated tests pass.
- The project contains complete documentation and asset-license records.

Any unmet requirement must be explicitly documented.

---

# INITIAL EXECUTION INSTRUCTION

Begin by inspecting the existing project and verifying your available tools.

Create or update `AGENTS.md` and the persistent game design, art direction, architecture, and roadmap documentation using this entire specification as the foundation.

Preserve all long-term design ideas, but strictly limit current implementation to Version 0.1.

Determine whether the Unity project already exists. If it does, work with the existing project and preserve relevant user files. If it does not, create an appropriate Universal 2D Unity project.

Establish the development environment, then begin implementing Milestone 1.

Do not merely respond with a proposed development plan. Perform the actual development work that is possible within the current environment.

Handle technical decisions, programming, Unity configuration, asset production, testing, debugging, and documentation independently.

If external services are unavailable, use reasonable alternatives and continue developing the game.

Do not incur additional charges without my explicit approval.

Your goal is to produce a small but genuinely polished, enjoyable, visually cohesive, and replayable first version of Ashbound, with an architecture capable of supporting the much larger game described in this specification.

Begin development now.
