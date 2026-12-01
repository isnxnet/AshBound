using UnityEngine;

namespace Ashbound.Sanctuary
{
    public sealed class SanctuaryHud : MonoBehaviour
    {
        public SanctuaryHall hall;

        private GUIStyle heading, body, hint, description, centered, button;
        private static readonly Color Brass = new(0.94f, 0.73f, 0.44f);
        private static readonly Color Parchment = new(0.94f, 0.89f, 0.81f);
        private static readonly Color Muted = new(0.74f, 0.70f, 0.69f);
        private static readonly Color Surface = new(0.078f, 0.065f, 0.084f, 0.98f);

        private void OnGUI()
        {
            if (!hall.Ready && hall.Motor == null) return;
            PrepareStyles();
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            DrawHeader();
            if (hall.Panel != SanctuaryHall.StationPanel.None)
                DrawSelection(width, height);
            else if (!hall.Entering)
            {
                Fill(new Rect(24, height - 55, 515, 34), Surface);
                GUI.Label(new Rect(38, height - 55, 490, 34),
                    "A/D Move   ·   Space Jump   ·   Shift Dash   ·   LMB Slash   ·   W/S Aim", hint);
                string prompt = hall.Notice;
                var target = hall.Nearby();
                if (target != null) prompt = $"E  ·  {target.prompt}";
                if (!string.IsNullOrEmpty(prompt))
                {
                    var bounds = new Rect(width * 0.5f - 184, height - 108, 368, 39);
                    Fill(bounds, Surface);
                    Fill(new Rect(bounds.x, bounds.y, 2, bounds.height), Brass);
                    GUI.Label(bounds, prompt, centered);
                }
            }

            if (hall.Fade > 0f)
                Fill(new Rect(0, 0, width, height), new Color(0.04f, 0.032f, 0.051f, hall.Fade));
            GUI.matrix = previous;
        }

        private void DrawHeader()
        {
            Fill(new Rect(24, 20, 302, 111), Surface);
            Fill(new Rect(24, 20, 2, 111), Brass);
            GUI.Label(new Rect(41, 23, 265, 36), "Sanctuary Hall", heading);
            GUI.Label(new Rect(41, 61, 265, 25), $"{hall.Loadout.Character.displayName}   ·   {hall.Loadout.Weapon.DisplayName}", body);
            GUI.Label(new Rect(41, 91, 102, 22), $"Health  {hall.player.Current} / {hall.player.maximum}", hint);
            for (int i = 0; i < Mathf.Min(hall.player.maximum, 10); i++)
                Fill(new Rect(153 + i * 13, 98, 10, 7), i < hall.player.Current
                    ? new Color(0.76f, 0.33f, 0.34f) : new Color(0.25f, 0.17f, 0.23f));
        }

        private void DrawSelection(float width, float height)
        {
            bool isCharacter = hall.Panel == SanctuaryHall.StationPanel.Character;
            var character = isCharacter ? hall.characters[hall.Option] : null;
            var weapon = isCharacter ? null : hall.weapons[hall.Option];
            int count = isCharacter ? hall.characters.Length : hall.weapons.Length;
            bool selected = isCharacter ? character == hall.Loadout.Character : weapon == hall.Loadout.Weapon;

            var card = new Rect(width * 0.5f - 262, height * 0.5f - 145, 524, 290);
            Fill(new Rect(0, 0, width, height), new Color(0.032f, 0.025f, 0.045f, 0.54f));
            Fill(card, Surface);
            Fill(new Rect(card.x, card.y, card.width, 2), Brass);
            GUI.Label(new Rect(card.x + 24, card.y + 14, 360, 27), isCharacter ? "Choose character" : "Choose starting weapon", hint);
            if (selected)
                GUI.Label(new Rect(card.x + 394, card.y + 14, 114, 27), isCharacter ? "SELECTED" : "EQUIPPED", hint);
            var preview = new Rect(card.x + 24, card.y + 58, 134, 144);
            Fill(preview, new Color(0.125f, 0.101f, 0.126f));
            DrawSprite(character != null ? character.portrait : weapon.icon,
                new Rect(preview.x + 16, preview.y + 13, preview.width - 32, preview.height - 26));

            float textX = card.x + 179;
            string itemName = isCharacter ? character.displayName : weapon.DisplayName;
            string details = isCharacter ? character.description : weapon.description;
            string stats = isCharacter
                ? $"Health  {character.startingHealth}    Run speed  {character.movement.runSpeed:0.#}"
                : $"Damage  {weapon.damage}    Reach  {weapon.reach:0.##}";
            GUI.Label(new Rect(textX, card.y + 57, 325, 38), itemName, heading);
            GUI.Label(new Rect(textX, card.y + 106, 309, 75), details, description);
            GUI.Label(new Rect(textX, card.y + 179, 312, 26), stats, hint);

            if (count > 1)
            {
                if (GUI.Button(new Rect(card.x + 24, card.y + 230, 38, 34), "‹", button)) hall.Browse(-1);
                if (GUI.Button(new Rect(card.x + 69, card.y + 230, 38, 34), "›", button)) hall.Browse(1);
            }
            if (GUI.Button(new Rect(textX, card.y + 230, 172, 34), isCharacter ? "Confirm character" : "Equip weapon", button))
                hall.ConfirmOption();
            if (GUI.Button(new Rect(textX + 184, card.y + 230, 129, 34), "Close  ·  Esc", button))
                hall.ClosePanel();
        }

        private static void DrawSprite(Sprite sprite, Rect available)
        {
            if (sprite == null) return;
            Rect source = sprite.textureRect;
            float factor = Mathf.Min(available.width / source.width, available.height / source.height);
            var target = new Rect(available.center.x - source.width * factor * 0.5f,
                available.center.y - source.height * factor * 0.5f, source.width * factor, source.height * factor);
            var uv = new Rect(source.x / sprite.texture.width, source.y / sprite.texture.height,
                source.width / sprite.texture.width, source.height / sprite.texture.height);
            GUI.DrawTextureWithTexCoords(target, sprite.texture, uv);
        }

        private void PrepareStyles()
        {
            if (heading != null) return;
            heading = Style(23, Brass, FontStyle.Bold);
            body = Style(16, Parchment);
            hint = Style(14, Muted);
            description = Style(16, Parchment);
            description.wordWrap = true;
            description.alignment = TextAnchor.UpperLeft;
            centered = Style(16, Brass, FontStyle.Bold);
            centered.alignment = TextAnchor.MiddleCenter;
            button = new GUIStyle(GUI.skin.button) { fontSize = 15 };
            button.normal.textColor = Parchment;
        }

        private static GUIStyle Style(int size, Color color, FontStyle font = FontStyle.Normal)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = font };
            style.normal.textColor = color;
            return style;
        }

        private static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
