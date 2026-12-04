using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.UI
{
    internal sealed class MenuUi
    {
        internal static readonly Color Ivory = new(.91f, .86f, .77f);
        internal static readonly Color Muted = new(.65f, .63f, .65f);
        private static readonly Color Active = new(.20f, .16f, .18f);
        private static readonly Color Background = new(.047f, .048f, .073f, .985f);
        private static readonly Color Brass = AshboundUiChrome.BrassAccent;
        private static GUIStyle heading, body, detail, control, centered, wordmark, slider, thumb;

        public int Index { get; private set; }
        private Matrix4x4 previous;

        public void Begin()
        {
            Styles();
            previous = GUI.matrix;
            var (scale, offset) = ScreenLayout();
            GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1));
        }

        internal static bool ContainsScreenPoint(Rect control, Vector2 point)
        {
            var (scale, offset) = ScreenLayout();
            point.y = Screen.height - point.y;
            return control.Contains((point - offset) / scale);
        }

        private static (float scale, Vector2 offset) ScreenLayout()
        {
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            return (scale, new Vector2((Screen.width - 1280 * scale) * .5f, (Screen.height - 720 * scale) * .5f));
        }

        public void End() => GUI.matrix = previous;

        public bool Navigate(int count)
        {
            if (count < 1) return false;
            var keys = Keyboard.current;
            var pad = Gamepad.current;
            if (keys?.upArrowKey.wasPressedThisFrame == true || pad?.dpad.up.wasPressedThisFrame == true)
                Index = (Index + count - 1) % count;
            if (keys?.downArrowKey.wasPressedThisFrame == true || pad?.dpad.down.wasPressedThisFrame == true)
                Index = (Index + 1) % count;
            return keys?.enterKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true;
        }

        public void ResetFocus(int target = 0) => Index = target;
        public static bool BackPressed => Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
            GameBindings.Pressed(GameAction.Pause) ||
            Gamepad.current?.buttonEast.wasPressedThisFrame == true;

        public bool Choice(Rect rect, string label, int index, bool enabled = true)
        {
            bool hovered = enabled && rect.Contains(Event.current.mousePosition);
            bool selected = enabled && Index == index;
            if (hovered || selected) AshboundUiChrome.Fill(rect, Active);
            AshboundUiChrome.Fill(new Rect(rect.x, rect.yMax - 1, rect.width, 1), AshboundUiChrome.IronBorder);
            if (selected) AshboundUiChrome.Fill(new Rect(rect.x, rect.y + 5, 2, rect.height - 10), Brass);
            Color color = GUI.contentColor;
            GUI.contentColor = enabled ? Ivory : Muted * .68f;
            var target = new Rect(rect.x + 15, rect.y, rect.width - 25, rect.height);
            bool clicked = GUI.Button(target, label, control);
            GUI.contentColor = color;
            if (!enabled) return false;
            if (clicked) Index = index;
            return clicked;
        }

        public static bool Action(Rect rect, string label, bool enabled = true)
        {
            Styles();
            var original = GUI.enabled;
            GUI.enabled = original && enabled;
            AshboundUiChrome.Fill(rect, rect.Contains(Event.current.mousePosition) && enabled ? Active : AshboundUiChrome.PanelFill);
            AshboundUiChrome.Fill(new Rect(rect.x, rect.yMax - 1, rect.width, 1), AshboundUiChrome.BrassDim);
            bool clicked = GUI.Button(rect, label, centered);
            GUI.enabled = original;
            return clicked;
        }

        public static float Slider(Rect rect, float value, float min, float max) =>
            GUI.HorizontalSlider(rect, value, min, max, slider, thumb);

        public static void Panel(Rect bounds)
        {
            AshboundUiChrome.Fill(bounds, Background);
            AshboundUiChrome.Fill(new Rect(bounds.x, bounds.y, bounds.width, 2), AshboundUiChrome.BrassDim);
        }

        public static void Heading(Rect bounds, string text) => GUI.Label(bounds, text, heading);
        public static void Body(Rect bounds, string text) => GUI.Label(bounds, text, body);
        public static void Detail(Rect bounds, string text) => GUI.Label(bounds, text, detail);
        public static void Wordmark(Rect bounds, string text) => GUI.Label(bounds, text, wordmark);

        private static void Styles()
        {
            if (heading != null) return;
            heading = Label(30, Brass, FontStyle.Bold);
            body = Label(18, Ivory, FontStyle.Normal);
            body.wordWrap = true;
            detail = Label(15, Muted, FontStyle.Normal);
            detail.wordWrap = true;
            control = Label(21, Color.white, FontStyle.Normal);
            control.alignment = TextAnchor.MiddleLeft;
            centered = new GUIStyle(control) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
            wordmark = Label(74, new Color(.94f, .81f, .58f), FontStyle.Bold);
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Cambria" }, 74);
            if (font != null) wordmark.font = font;
            slider = new GUIStyle(GUI.skin.horizontalSlider);
            thumb = new GUIStyle(GUI.skin.horizontalSliderThumb);
        }

        private static GUIStyle Label(int size, Color ink, FontStyle weight)
        {
            var style = new GUIStyle(GUI.skin.label)
                { fontSize = size, fontStyle = weight, clipping = TextClipping.Clip, alignment = TextAnchor.UpperLeft };
            style.normal.textColor = ink;
            style.hover.textColor = ink;
            style.active.textColor = Brass;
            return style;
        }
    }
}
