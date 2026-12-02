using System;
using Ashbound.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.Dungeon
{
    internal sealed class DungeonStationHud
    {
        private int selected;
        private bool wasOpen;
        private GUIStyle heading, body, detail, accent, button;
        private static readonly Color Panel = new(0.075f, 0.062f, 0.09f, 0.98f);
        private static readonly Color Brass = new(0.91f, 0.70f, 0.43f);

        internal void Update(DungeonRun run)
        {
            if (!run.StationOpen) { wasOpen = false; return; }
            if (!wasOpen) { wasOpen = true; selected = 0; }
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            if (keyboard?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
            {
                run.CloseStation();
                return;
            }
            int count = Count(run);
            if (count == 0) return;
            int input = 0;
            if (keyboard?.upArrowKey.wasPressedThisFrame == true || pad?.dpad.up.wasPressedThisFrame == true) input--;
            if (keyboard?.downArrowKey.wasPressedThisFrame == true || pad?.dpad.down.wasPressedThisFrame == true) input++;
            selected = (selected + input + count) % count;
            if (keyboard?.enterKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
                Confirm(run, selected);
        }

        internal void Draw(DungeonRun run, float width, float height)
        {
            if (!run.StationOpen) return;
            Initialize();
            bool trader = run.Current.Kind == RoomKind.Merchant;
            int count = Count(run);
            selected = Mathf.Clamp(selected, 0, Mathf.Max(0, count - 1));
            float panelHeight = Mathf.Max(252, 161 + count * 51);
            var panel = new Rect(width * 0.5f - 333f, (height - panelHeight) * 0.5f, 666f, panelHeight);
            Fill(new Rect(0, 0, width, height), new Color(0.03f, 0.02f, 0.05f, 0.50f));
            Fill(panel, Panel);
            Fill(new Rect(panel.x, panel.y, panel.width, 2f), Brass);
            GUI.Label(new Rect(panel.x + 22, panel.y + 12, 415, 30),
                trader ? "The Wandering Trader" : "The Relic Forge", heading);
            if (run.World.coin != null) SpritePreview.Draw(run.World.coin, new Rect(panel.x + 490, panel.y + 18, 19, 19));
            GUI.Label(new Rect(panel.x + 515, panel.y + 13, 120, 28), $"{run.Marks} marks", accent);

            if (count == 0)
                GUI.Label(new Rect(panel.x + 24, panel.y + 66, 611, 62),
                    "Bind a relic and return to the forge to strengthen it.", body);
            for (int i = 0; i < count; i++)
            {
                float y = panel.y + 54 + i * 51f;
                var row = new Rect(panel.x + 19, y, 628, 46);
                Fill(row, i == selected ? new Color(0.24f, 0.18f, 0.22f) : new Color(0.12f, 0.10f, 0.14f));
                if (GUI.Button(new Rect(row.x, row.y, 490, row.height), GUIContent.none, GUIStyle.none)) selected = i;
                if (trader)
                {
                    var item = run.State.Stock[i];
                    DrawRow(item.Icon ?? run.World.coin, item.Title, item.Description, item.Price,
                        run.PurchaseBlockReason(item), "Buy");
                }
                else
                {
                    var slot = run.Relics.Items[i];
                    var relic = slot.Definition;
                    string blocked = slot.IsUpgraded ? "Upgraded" : relic.upgradedEffect == null ? "Unavailable" :
                        run.Marks < relic.upgradePrice ? "Insufficient marks" : null;
                    DrawRow(relic.icon, slot.Title, slot.IsUpgraded ? slot.Description : relic.upgradeDescription,
                        relic.upgradePrice, blocked, "Upgrade");
                }
                if (!run.StationOpen) break;

                void DrawRow(Sprite icon, string title, string description, int price, string blocked, string action)
                {
                    SpritePreview.Draw(icon, new Rect(row.x + 7, y + 6, 33, 33));
                    GUI.Label(new Rect(row.x + 51, y + 3, 370, 20), title, body);
                    GUI.Label(new Rect(row.x + 51, y + 23, 370, 20), description, detail);
                    GUI.Label(new Rect(row.xMax - 203, y + 7, 57, 32), price.ToString(), accent);
                    bool enabled = GUI.enabled;
                    GUI.enabled = enabled && blocked == null;
                    if (GUI.Button(new Rect(row.xMax - 142, y + 7, 132, 32), blocked ?? action, button))
                        Confirm(run, i);
                    GUI.enabled = enabled;
                }
            }

            if (count > 0 && run.StationOpen)
            {
                string description;
                if (trader) description = run.State.Stock[selected].Description;
                else
                {
                    var slot = run.Relics.Items[selected];
                    description = slot.IsUpgraded ? slot.Description :
                        $"Current · {slot.Definition.shortDescription}\nUpgrade · {slot.Definition.upgradeDescription}";
                }
                GUI.Label(new Rect(panel.x + 22, panel.yMax - 107, 614, 66), description, body);
            }
            if (GUI.Button(new Rect(panel.xMax - 146, panel.yMax - 39, 126, 29), "Close  ·  Esc", button)) run.CloseStation();
            GUI.Label(new Rect(panel.x + 22, panel.yMax - 37, 420, 24), "↑ / ↓  Select    ·    Enter  Confirm", detail);
        }

        private static int Count(DungeonRun run) => run.Current.Kind == RoomKind.Merchant ? run.State.Stock.Length : run.Relics.Items.Count;

        private static void Confirm(DungeonRun run, int index)
        {
            if (run.Current.Kind == RoomKind.Merchant) run.TryBuy(index);
            else if (index < run.Relics.Items.Count) run.TryForge(run.Relics.Items[index].Definition);
        }

        private void Initialize()
        {
            if (heading != null) return;
            heading = Style(24, Brass, FontStyle.Bold);
            body = Style(15, new Color(0.94f, 0.87f, 0.80f), FontStyle.Normal);
            detail = Style(12, new Color(0.73f, 0.66f, 0.72f), FontStyle.Normal);
            accent = Style(16, Brass, FontStyle.Bold);
            button = new GUIStyle(GUI.skin.button) { fontSize = 13 };
        }

        private static GUIStyle Style(int size, Color color, FontStyle weight)
        {
            var style = new GUIStyle(GUI.skin.label)
                { fontSize = size, fontStyle = weight, alignment = TextAnchor.MiddleLeft, wordWrap = true };
            style.normal.textColor = color;
            return style;
        }

        private static void Fill(Rect area, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
