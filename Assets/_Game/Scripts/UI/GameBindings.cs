using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Ashbound.UI
{
    public enum GameAction
    {
        Left, Right, Jump, Dash, Attack, AimUp, AimDown, Interact, Swap, Slot1, Slot2, Map, Pause, Relics, Crouch
    }

    [Serializable]
    public sealed class BindingEdit
    {
        public GameAction action;
        public string path;
    }

    public static class GameBindings
    {
        private readonly struct DefaultBinding
        {
            public readonly string Path;
            public readonly string Label;
            public DefaultBinding(string path, string label) { Path = path; Label = label; }
        }

        private static readonly DefaultBinding[] defaults =
        {
            new("<Keyboard>/a", "Move left"), new("<Keyboard>/d", "Move right"),
            new("<Keyboard>/space", "Jump"), new("<Keyboard>/leftShift", "Dash"),
            new("<Mouse>/leftButton", "Attack"), new("<Keyboard>/w", "Aim up"),
            new("<Keyboard>/s", "Aim down"), new("<Keyboard>/e", "Interact"),
            new("<Keyboard>/q", "Switch weapon"), new("<Keyboard>/digit1", "Weapon slot 1"),
            new("<Keyboard>/digit2", "Weapon slot 2"), new("<Keyboard>/tab", "Map"),
            new("<Keyboard>/escape", "Pause / back"), new("<Keyboard>/i", "Inspect relics"),
            new("<Keyboard>/leftCtrl", "Crouch / drop through platform")
        };

        public static int Revision { get; private set; }
        private static BindingEdit[] edits = Array.Empty<BindingEdit>();
        private static readonly ButtonControl[] keyboardMouse = new ButtonControl[defaults.Length];
        private static Keyboard lastKeyboard;
        private static Mouse lastMouse;
        public static string Label(GameAction action) => defaults[(int)action].Label;

        public static string PathFor(GameAction action, IEnumerable<BindingEdit> pending = null) =>
            (pending ?? edits).FirstOrDefault(item => item.action == action)?.path ?? defaults[(int)action].Path;

        public static string Hint(GameAction action, IEnumerable<BindingEdit> pending = null) =>
            InputControlPath.ToHumanReadableString(PathFor(action, pending), InputControlPath.HumanReadableStringOptions.OmitDevice);

        public static bool HasOverride(GameAction action) => PathFor(action) != defaults[(int)action].Path;

        public static bool Pressed(GameAction action) => Control(action)?.wasPressedThisFrame == true;
        public static bool Held(GameAction action) => Control(action)?.isPressed == true;

        public static void Apply(BindingEdit[] values)
        {
            edits = values;
            Revision++;
            RefreshControls();
        }

        public static BindingEdit[] Validate(BindingEdit[] values)
        {
            if (values == null) return Array.Empty<BindingEdit>();
            var result = new List<BindingEdit>();
            foreach (var value in values)
            {
                if (value == null || !Enum.IsDefined(typeof(GameAction), value.action) || !Supported(value.path) ||
                    result.Exists(item => item.action == value.action)) continue;
                result.Add(value);
            }
            // Older saves could assign Left Ctrl before the crouch action existed.
            if (!result.Exists(item => item.action == GameAction.Crouch))
            {
                var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (GameAction action in Enum.GetValues(typeof(GameAction)))
                    if (action != GameAction.Crouch) used.Add(PathFor(action, result));
                if (used.Contains(defaults[(int)GameAction.Crouch].Path))
                {
                    string free = new[] { "<Keyboard>/rightCtrl", "<Keyboard>/c", "<Keyboard>/v", "<Keyboard>/x" }
                        .FirstOrDefault(path => !used.Contains(path));
                    if (free != null) result.Add(new BindingEdit { action = GameAction.Crouch, path = free });
                }
            }
            if (Enum.GetValues(typeof(GameAction)).Cast<GameAction>().Select(action => PathFor(action, result))
                .Distinct(StringComparer.OrdinalIgnoreCase).Count() != defaults.Length)
                return Array.Empty<BindingEdit>();
            return result.ToArray();
        }

        private static bool Supported(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || path.Length > 64) return false;
            if (path.StartsWith("<Keyboard>/", StringComparison.Ordinal))
            {
                string key = path[11..];
                if (GameSession.DeveloperToolsAvailable && key.Equals("f6", StringComparison.OrdinalIgnoreCase)) return false;
                if (Keyboard.current != null) return Keyboard.current.TryGetChildControl(key) is KeyControl;
                return key.All(char.IsLetterOrDigit);
            }
            return path is "<Mouse>/leftButton" or "<Mouse>/rightButton" or "<Mouse>/middleButton" or
                "<Mouse>/forwardButton" or "<Mouse>/backButton";
        }

        private static void RefreshControls()
        {
            lastKeyboard = Keyboard.current;
            lastMouse = Mouse.current;
            for (int i = 0; i < keyboardMouse.Length; i++)
            {
                string path = PathFor((GameAction)i);
                int slash = path.IndexOf('/');
                var device = path.StartsWith("<Mouse>", StringComparison.Ordinal) ? (InputDevice)lastMouse : lastKeyboard;
                keyboardMouse[i] = device?.TryGetChildControl(path[(slash + 1)..]) as ButtonControl;
            }
        }

        private static ButtonControl Control(GameAction action)
        {
            if (lastKeyboard != Keyboard.current || lastMouse != Mouse.current) RefreshControls();
            return keyboardMouse[(int)action];
        }
    }
}
