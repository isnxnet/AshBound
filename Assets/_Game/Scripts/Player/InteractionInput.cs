using UnityEngine.InputSystem;

namespace Ashbound.Player
{
    public static class InteractionInput
    {
        public static bool Pressed => Keyboard.current?.eKey.wasPressedThisFrame == true ||
            Gamepad.current?.buttonNorth.wasPressedThisFrame == true;
    }
}
