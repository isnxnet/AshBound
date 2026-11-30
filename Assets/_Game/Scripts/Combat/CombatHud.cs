using UnityEngine;

namespace Ashbound.Combat
{
    public sealed class CombatHud : MonoBehaviour
    {
        public CombatRoom room;
        private GUIStyle title, label, small, center;

        private static GUIStyle Style(int size, Color color, bool bold = false)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal };
            style.normal.textColor = color;
            return style;
        }

        private void OnGUI()
        {
            if (title == null)
            {
                title = Style(20, new Color(1, 0.80f, 0.55f), true);
                label = Style(16, Color.white);
                small = Style(14, new Color(0.84f, 0.82f, 0.88f));
                center = Style(36, Color.white, true);
                center.alignment = TextAnchor.MiddleCenter;
            }
            var old = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float w = Screen.width / scale, h = Screen.height / scale;
            Panel(new Rect(20, 20, 257, 95));
            GUI.Label(new Rect(34, 25, 230, 30), "Straight Sword", title);
            GUI.Label(new Rect(34, 56, 220, 25), $"Health   {room.player.Current} / {room.player.maximum}", label);
            GUI.Label(new Rect(34, 81, 220, 25), $"Guards remaining   {room.Remaining}", small);
            Panel(new Rect(20, h - 58, 780, 38));
            GUI.Label(new Rect(34, h - 51, 760, 30), "A/D   Move     Space   Jump     Shift   Dash     LMB   Slash     W/S + LMB   Aim     R   Restart", small);
            if (!room.player.Alive || room.Cleared)
            {
                var box = new Rect(w / 2 - 170, h / 2 - 82, 340, 164);
                Panel(box);
                GUI.Label(new Rect(box.x, box.y + 15, box.width, 60), room.player.Alive ? "Room Cleared" : "You Died", center);
                if (GUI.Button(new Rect(w / 2 - 73, h / 2 + 12, 146, 40), "Restart")) room.Restart();
            }
            GUI.matrix = old;
        }
        private static void Panel(Rect rect)
        {
            GUI.color = new Color(0.06f, 0.07f, 0.11f, 0.94f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
