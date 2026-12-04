using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.Player
{
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class PlayerControls : MonoBehaviour
    {
        [SerializeField] private InputActionAsset bindings;
        [SerializeField] private MovementCourse course;
        private PlayerMotor motor;
        private InputActionAsset actions;
        private InputAction move;
        private InputAction jump;
        private InputAction dash;
        private InputAction reset;

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            actions = Instantiate(bindings);
            move = actions.FindAction("Movement/Move", true);
            jump = actions.FindAction("Movement/Jump", true);
            dash = actions.FindAction("Movement/Dash", true);
            reset = actions.FindAction("Movement/Reset", true);
        }

        private void OnEnable() => actions.Enable();

        private void OnDisable()
        {
            actions.Disable();
            motor.ClearInput();
        }

        private void OnDestroy() => Destroy(actions);

        private void Update()
        {
            if (UI.GamePause.BlockGameplay) { motor.ClearInput(); return; }
            if (course != null && reset.WasPressedThisFrame())
                course.Restart();

            var keys = Keyboard.current;
            var pad = Gamepad.current;
            bool down = UI.GameBindings.Held(UI.GameAction.AimDown) ||
                (!UI.GameBindings.HasOverride(UI.GameAction.AimDown) && keys?.downArrowKey.isPressed == true) ||
                pad?.dpad.down.isPressed == true || pad?.leftStick.ReadValue().y < -0.55f;
            bool overrideMove = UI.GameBindings.HasOverride(UI.GameAction.Left) || UI.GameBindings.HasOverride(UI.GameAction.Right);
            float horizontal = move.ReadValue<float>();
            if (overrideMove)
            {
                horizontal = (UI.GameBindings.Held(UI.GameAction.Right) ? 1f : 0f) - (UI.GameBindings.Held(UI.GameAction.Left) ? 1f : 0f);
                if (horizontal == 0f && pad != null) horizontal = pad.leftStick.x.ReadValue() + pad.dpad.x.ReadValue();
            }
            var jumpButton = pad?.buttonSouth;
            bool jumpOverride = UI.GameBindings.HasOverride(UI.GameAction.Jump);
            bool dashOverride = UI.GameBindings.HasOverride(UI.GameAction.Dash);
            motor.SetInput(horizontal,
                jumpOverride ? UI.GameBindings.Held(UI.GameAction.Jump) || jumpButton?.isPressed == true : jump.IsPressed(),
                jumpOverride ? UI.GameBindings.Pressed(UI.GameAction.Jump) || jumpButton?.wasPressedThisFrame == true : jump.WasPressedThisFrame(),
                dashOverride ? UI.GameBindings.Pressed(UI.GameAction.Dash) || pad?.rightShoulder.wasPressedThisFrame == true : dash.WasPressedThisFrame(), down);
            motor.SetCrouchInput(UI.GameBindings.Held(UI.GameAction.Crouch), UI.GameBindings.Pressed(UI.GameAction.Crouch));
        }
    }
}
