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
            if (course != null && reset.WasPressedThisFrame())
                course.Restart();

            var keys = Keyboard.current;
            var pad = Gamepad.current;
            bool down = keys?.sKey.isPressed == true || keys?.downArrowKey.isPressed == true ||
                pad?.dpad.down.isPressed == true || pad?.leftStick.ReadValue().y < -0.55f;
            motor.SetInput(move.ReadValue<float>(), jump.IsPressed(),
                jump.WasPressedThisFrame(), dash.WasPressedThisFrame(), down);
        }
    }
}
