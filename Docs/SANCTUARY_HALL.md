# Sanctuary Hall

**New Game** on the title screen opens Sanctuary Hall. The character pedestal and weapon rack sit to the left of the spawn point. The open floor supports movement and sword practice. The brass gate on the right begins a run. The hall has its own health and loadout HUD and remembers the selected starting equipment. [Menus, settings, and saves](APPLICATION.md)

In Unity, choose **Ashbound → Open Sanctuary Hall** to return to the main scene. On Editor initialization, the project's unmodified sample scene opens the Hall. Enemy configuration restores the scenes that were open before it generated the test arena.

Press **E** near a station or the gate. Gamepads use the north face button. In a selection panel, use the arrow keys or D-pad to browse available entries, Enter or the south face button to confirm, and Escape or the east face button to close. The panels also accept mouse clicks. The Exile and Straight Sword are selected on first launch.

## Run lifecycle

`SanctuaryHall` owns proximity, panels, and the gate. A generic `ProximityInteractable` supplies a range and a UnityEvent. The hall resolves the closest reachable station and consumes its interaction. During a panel or scene fade, it suspends movement and sword input and clears active attacks.

`StartingLoadout` carries only the selected character and weapon definitions across scene loads. Entry starts a new dungeon scene with a fresh player and a fresh seed. The existing `--seed` argument applies to the first dungeon entry when supplied. Death and completion offer **Return to Hall**, and quick restart and seed replay also remain available. Returning loads the hall spawn with full starting health. Dungeon marks, encounters, and rewards belong to that run. Selection lasts for the current application session.

## Add a character or starting weapon

Create a **Playable Character** asset under `Assets/_Game/Data`. Set its display name, description, portrait, starting health, movement settings, and default sword. Add it to **Characters** on the Sanctuary Hall flow object. The existing player and its animation rig apply that configuration on spawn.

Use a `WeaponDefinition` asset with its presentation and tuning and enable **Starting Available**. The weapon configuration tool includes eligible assets in the rack. The first character is the fallback. That character's preferred weapon becomes the initial selection when it is listed in Weapons. The first weapon is the fallback for a missing preference. The station panels add browsing when there are multiple options. [Weapon authoring](WEAPONS_AND_LOOT.md)

Add a future station under **Preparation stations** with a `ProximityInteractable` and wire its UnityEvent to the station's action. Keep interaction zones apart and use a point at the player's feet. The default radius is 1.45 units. The hall fade is 0.18 seconds per direction, and the dungeon uses its existing 0.12-second curtain.

**Ashbound → Regenerate Sanctuary Hall** rebuilds the scene from the current dungeon player setup and the standard station layout. It recreates the authored hall scene, so retain custom scene edits before regenerating. **Ashbound → Build Windows Sanctuary Prototype** includes Sanctuary Hall first and DungeonRun second.
