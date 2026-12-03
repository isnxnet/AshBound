# Ashbound development

The user is the creative director. Own implementation, editor setup, asset preparation, QA, documentation, and local builds. Ask before spending money, taking irreversible action, changing the creative direction substantially, or proceeding through an unavoidable permission or authentication blocker.

- Read [the master specification](Docs/GAME_DESIGN.md), [roadmap](Docs/ROADMAP.md), and [progress log](Docs/PROGRESS.md) before choosing work.
- Use Unity 6 with the project's URP 2D Renderer. Preserve existing assets and GUIDs. Use editor tools to generate scenes, prefabs, and serialized references.
- Limit implementation to Version 0.1. Prioritize responsive movement, readable combat, a complete run, and a connected, replayable dungeon in that order. Use original designs and licensed assets with documented provenance.
- Keep input, movement, combat, health, enemy behavior, dungeon generation, room state, UI, audio, and persistence independently testable. Expose gameplay tuning in data assets. Add packages when they serve a current requirement.
- Compile in Unity, check the console, run relevant tests, and inspect the scene or build before claiming a feature works. Record automated results separately from playtest observations and document unmet release criteria.
- Maintain the docs below and make a meaningful local Git checkpoint after verified work. Commit Unity metadata with its assets. Keep caches, build output, credentials, personal settings, and raw toolchain logs out of Git.

| Document | Use |
| --- | --- |
| [README](README.md) | Open, play, test, and build |
| [Documentation index](Docs/README.md) | Find the current reference for each system |
| [Player movement and combat](Docs/PLAYER_COMBAT.md) | Controls, movement tuning, damage, and combat timing |
| [Game design](Docs/GAME_DESIGN.md) | Full creative specification and acceptance criteria |
| [Roadmap](Docs/ROADMAP.md) | Milestone sequence and current scope |
| [Art bible](Docs/ART_BIBLE.md) | Visual standards and asset review |
| [Architecture](Docs/ARCHITECTURE.md) | Runtime ownership and technical decisions |
| [Dungeon rooms](Docs/DUNGEON_ROOMS.md) | Author, validate, and tune Forgotten Prison room templates |
| [Sanctuary Hall](Docs/SANCTUARY_HALL.md) | Hub stations, starting loadouts, and scene transitions |
| [Weapons and loot](Docs/WEAPONS_AND_LOOT.md) | Weapon, projectile, equipment, and chest authoring |
| [Relics](Docs/RELICS.md) | Passive effect authoring, loot, and synergy permissions |
| [Enemies](Docs/ENEMIES.md) | Enemy combat, encounter authoring, and the test arena |
| [The Warden](Docs/WARDEN.md) | Boss attacks, phase tuning, rewards, and developer arena |
| [World progression](Docs/WORLD_PROGRESSION.md) | Level profiles, special rooms, currency, upgrades, and testing |
| [Progress](Docs/PROGRESS.md) | Verified work and handoff |
| [Asset manifest](Docs/ASSET_MANIFEST.md) | Origin, permitted use, and attribution |
| [Test report](Docs/TEST_REPORT.md) | Coverage and evidence |
| [Known issues](Docs/KNOWN_ISSUES.md) | Bugs, limitations, and unmet release requirements |
| [Changelog](CHANGELOG.md) | Significant project changes |
