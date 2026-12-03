using UnityEngine.InputSystem;

namespace Ashbound.Player
{
    public static class InteractionInput
    {
        public static bool Pressed => !UI.GamePause.BlockGameplay &&
            (UI.GameBindings.Pressed(UI.GameAction.Interact) || Gamepad.current?.buttonNorth.wasPressedThisFrame == true);
    }
}
