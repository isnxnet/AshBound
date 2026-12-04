# Changelog

## Visual Benchmark

- Added a Cellblock reference scene with five volume profiles, sorting-layer light isolation, a masked HDR shrine, local water reflection, and adjustable atmosphere and combat samples.

## Milestone 11

- Anchored the Wandering Trader behind the foreground counter and refreshed the pose loop and purchase acknowledgment.
- Added Left Ctrl crouching, coordinated collision and hurtbox changes, intentional platform drops, and two low stone passages.
- Added telegraphed enemy arrivals and adjusted Warden reach and attack presentation.
- Added F6 developer tools for player and build testing, room and enemy previews, runtime hitboxes, and diagnostics.

## Milestone 10 — Visual refinement and application

- Added an animated title screen, New Game and Continue, pause navigation, and persistent display, graphics, audio, control, and accessibility settings.
- Added versioned offline profiles and suspended dungeon checkpoints with backup recovery and run-end invalidation.
- Corrected the trader’s counter layering and refined ambient motion, torch falloff, atmospheric depth, and material-specific impact effects.
- Deferred dedicated sound design, original music, and permanent progression from Version 0.1.

## Milestone 9.5 — Advanced rooms and vertical combat

- Added 17 combat layouts and six seeded mirrors to the five-level Forgotten Prison, including a prison tower, cross vault, pit, and mixed-level complex.
- Added jump-through iron, timber, and chain-supported walkways, with **S/Down + Space** to drop through the current deck.
- Added geometry-aware enemy positions, narrower heavy-enemy eligibility, vertical flight steering, and local guard navigation improvements.
- Added editor room preview, traversal validation, minimap footprints, and an offscreen hint for the last enemy in a larger room.

## Unreleased

### Milestone 9 · Art direction, detailed pixel art, and 2D lighting overhaul

- Verified Aseprite CLI (`1.3.18.6-dev`) batch/Lua processing and built the reusable `Tools/ashbound_art/` pipeline producing editable multi-layer `.aseprite` sources in `ArtSource/` alongside runtime RGBA PNGs, `_n.png` tangent-space normal maps, and `_e.png` HDR emission masks.
- Authored `Ashbound/URP/SpriteLitFlash` and `Ashbound/URP/SpriteEmissiveUnlit` shaders, configured `AshboundVolumeProfile.asset` (selective HDR Bloom, Vignette, Neutral Tonemapping), and enabled pixel-snapped HDR camera rendering across all scenes.
- Built a modular `32 × 32` Forgotten Prison `Tilemap` tileset (`ModularTerrainBuilder`), two-layer horizontal parallax (`parallax_far`, `parallax_mid`), deterministic clearance-aware room props (columns, cell grates, hanging chains, banners, rubble, flickering wall torches, braziers, pixel embers, dust motes), and per-level (1-1–1-5) and per-special-room 2D lighting (`RoomAtmosphereBuilder`, `AshboundAtmosphere`).
- Overhauled Sanctuary Hall, Merchant/Vault/Forge/Refuge/Descent stations, The Exile player sprites and animations (4-frame idle, heavy/cast poses), Straight Sword/Greatsword/Magic Staff/Dummy art, all six enemy archetypes (including grounded collapse death poses and clear Guard telegraph layering), all 18 Warden poses + boss ember aura, combat slashes/sparks/impacts, and unified dark-fantasy HUD panel framing (`AshboundUiChrome`).

### Gameplay balance and reference cleanup

- Reduced Blood Bloom from 20% to 10% and Blood Bloom+ from 32% to 18%. Both heal 1 HP per eligible activation.
- Reduced Straight Sword horizontal reach from 2.05 units plus a 0.15-unit finisher bonus to a 1.95-unit footprint on both swings. Vertical range and pogo retain their previous tuning.
- Replaced ordinary combat chest bonuses with one roll at 70% marks, 10% heal 1 HP, 5% relic, 10% weapon, and 5% heal 2 HP. The previous five-level bonus weights were 64 no bonus, 30 extra marks, 23 heal, 10 relic, and weapon entries adjusted by rarity. Cleared rooms also paid an authored base mark under that rule.
- Replaced the Vault’s previous relic, base marks, and possible weapon with an exclusive 50/50 relic or weapon roll. Its previous exhausted-relic fallback paid 10 additional marks. The new fallback is a weapon.
- Added 1 HP of configurable body contact to the Prison Guard, Iron Sentinel, and Hollow Bat. Reorganized the subject guides and added a documentation index.

### Earlier milestone changes

- Added five seeded Forgotten Prison levels with increasingly larger combat groups, persistent player builds, one-way descents, and the Warden on Level 1-5.
- Added the Wandering Trader, premium Lockbox Vault, Relic Forge and healing shrine, eight relic upgrades, and spending with prison marks.
- Added level introductions, special-room minimap icons, accumulated run statistics, and debug floor and economy controls.

- Added the Warden’s three-phase fight, six attacks, dedicated chamber, original art and audio, and a standalone developer arena.
- Added the Warden cache and descent seal, a boss health bar, and fight statistics on the victory screen.

- Restored Sanctuary Hall as the Editor's default gameplay entry and kept the working scene open when regenerating Enemy Lab.

- Added the Bone Archer, Iron Sentinel, Ash Bomber, Hollow Bat, and Cursed Acolyte alongside the Prison Guard.
- Added seeded room-specific enemy formations, pressure limits for major attacks, hostile projectiles, and telegraphed damage fields.
- Added an Editor enemy testing arena with roster, weapon, and relic controls.

- Added eight passive relics, seeded chest drops, a guaranteed Vault relic, a compact relic HUD, and inventory inspection.
- Added damage ownership and explicit effect permissions for burns, split projectiles, spectral strikes, dash lightning, shockwaves, critical frost, and guard-kill healing.
- Added a developer relic panel for the Sanctuary and dungeon with individual grants, deterministic procs, and presets.

- Buffered weapon swaps during attacks while preserving recovery, and blocked horizontal melee damage through solid terrain.
- Refined guard pursuit, combat-room pacing, camera look-ahead, and prison lantern lighting.
- Added an opening chest pose, clearer loot reveals, a quieter six-voice feedback mix, and pickup, equip, and landing sounds.

- Added a heavy sweeping Greatsword and a directional projectile Magic Staff alongside the existing Straight Sword.
- Added a Sanctuary practice dummy and a three-weapon rack with weapon art, damage, speed, and range previews.
- Added two weapon slots, switching with shared attack recovery, and seeded chest loot. Replacing an equipped weapon leaves it in the room for later collection.

- Added Sanctuary Hall as the launch scene with a character pedestal, weapon rack, and dungeon entrance.
- Added starting loadout selection and return-to-hall flow after death or completion.

- Added a seeded Forgotten Prison dungeon with ten room templates, optional treasure and refuge branches, occasional combat shortcuts, and horizontal and vertical transitions.
- Added encounter locks, persistent room and pickup state, an exploration minimap, and a complete run loop with seed replay.

- **Combat, movement & enemy AI polish pass**:
  - Diagnosed and fixed camera/render micro-stutter (removed double pixel-snapping in `CourseCamera`, switched URP `PixelPerfectCamera` to `PixelSnapping` with HDR/MSAA disabled, added smooth look-ahead and `ResetAt` transform sync).
  - Upgraded player art and animations (`AshboundPlayer.controller`, 8-frame athletic run with consistent ground contact, breathing idle, landing squash, directional attack poses, hurt, and death frames) and replaced the static floating idle sword.
  - Tuned sword combat for immediate activation (`0 ms` wind-up), `250 ms` input buffering across hit-stop, directional 4-frame crescent/dome slash effects, reliable mid-body pogo detection, horizontal attack recoil with brief momentum preservation, prioritized non-stacking hit-stop, directional camera impulse, URP 2D `SpriteHitFlash` shader, directional sparks/hit-cross VFX, and a 6-voice pooled audio system with 11 synthesized combat SFX cues.
  - Redesigned `PrisonGuard` AI with faster telegraphed attacks (`250–310 ms` anticipation, `110 ms` active lunge, `360 ms` recovery), line-of-sight ledge-lookdown fix, platform jumping and ledge drop-off, decelerating directional knockback, 3-hit poise anti-stunlock, animated guard poses and crimson slash arcs, and 3-guard peer separation with staggered telegraphs.
  - Expanded Play Mode test coverage to 22 tests and rebuilt `Builds/Combat/Ashbound.exe`.
- Added the guard gallery combat prototype with a directional straight sword, pogo, dash invulnerability, three Prison Guards, health, death, and encounter restart.
- Added original combat sprites, synthesized sound cues, hit feedback, arena tests, and a dedicated Windows build target.
- Preserved the full Ashbound design and documented the first playable roadmap, technical architecture, art standards, and asset provenance.
- Added the Forgotten Prison movement course, the reusable player prefab and movement settings, keyboard and gamepad bindings, and editor tooling to generate the scene and build it for Windows.
- Added Play Mode coverage for movement and the course.
