using System;
using System.Linq;
using Ashbound.Relics;
using Ashbound.Enemies;
using Ashbound.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.Dungeon
{
    public sealed class DungeonHud : MonoBehaviour
    {
        public DungeonRun run;
        private GUIStyle title, text, muted, glyph, center, button, input, pickupDescription;
        private readonly WardenHud wardenHud = new();
        private bool expanded;
        private bool debug;
        private bool inspectRelics;
        private string seedText = "";
        private static readonly Color Paper = new(0.93f, 0.88f, 0.78f);
        private static readonly Color Brass = new(0.91f, 0.68f, 0.38f);
        private static readonly Color Dim = new(0.65f, 0.63f, 0.71f);
        private static readonly Color Panel = new(0.06f, 0.065f, 0.095f, 0.96f);

        private void Update()
        {
            if (Keyboard.current?.tabKey.wasPressedThisFrame == true) expanded = !expanded;
            if (Keyboard.current?.iKey.wasPressedThisFrame == true || Gamepad.current?.rightStickButton.wasPressedThisFrame == true)
                inspectRelics = !inspectRelics;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) inspectRelics = false;
            if (Debug.isDebugBuild && Keyboard.current?.f2Key.wasPressedThisFrame == true)
            {
                debug = !debug;
                if (debug && run.Graph != null) seedText = run.Graph.Seed.ToString();
            }
        }

        private void OnGUI()
        {
            if (run.Graph == null) return;
            InitializeStyles();
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            Fill(new Rect(22, 20, 355, 96), Panel);
            Fill(new Rect(22, 20, 2, 96), Brass);
            GUI.Label(new Rect(36, 26, 325, 29), run.Current.Template.title, title);
            GUI.Label(new Rect(36, 56, 208, 24), $"Health  {run.player.Current} / {run.player.maximum}     Marks  {run.Marks}", text);
            for (int i = 0; i < run.player.maximum; i++)
                Fill(new Rect(38 + i * 22, 90, 17, 7), i < run.player.Current ? new Color(0.79f, 0.32f, 0.33f) : new Color(0.24f, 0.19f, 0.25f));
            string status = run.Warden != null ? "" : run.State.Locked ? $"Enemies  {run.State.EnemiesRemaining}" :
                run.Current.Kind == RoomKind.Start ? "Find the Warden" : "";
            GUI.Label(new Rect(214, 84, 153, 24), status, muted);
            for (int slot = 0; slot < 2; slot++)
                DrawWeaponSlot(new Rect(22 + slot * 180, 122, 175, 37), slot);

            DrawMap(new Rect(width - (expanded ? 385 : 249), 20, expanded ? 363 : 227, expanded ? 302 : 181));
            if (!run.Ended) wardenHud.Draw(run.Warden, width, height);

            if (!run.Ended) DrawRelicStrip();
            Fill(new Rect(22, height - 56, 838, 36), Panel);
            GUI.Label(new Rect(36, height - 53, 810, 30),
                "A/D Move   ·   Space Jump   ·   Shift Dash   ·   LMB Attack   ·   Q Swap   ·   E Interact   ·   Tab Map   ·   I Relics", text);
            var nearbyRelic = run.NearbyRelic;
            bool showAcquired = !inspectRelics && run.AcquiredRelic != null && !run.Ended && Time.unscaledTime < run.AcquiredRelicUntil;
            if (run.Notice != null && !run.Ended && run.NearbyWeapon == null && nearbyRelic == null && !showAcquired)
            {
                var notice = new Rect(width / 2 - 195, 20, 390, 38);
                Fill(notice, Panel);
                GUI.Label(notice, run.Notice, center);
            }
            string message = run.InteractionPrompt();
            var pickup = run.NearbyWeapon;
            if (nearbyRelic != null)
                DrawRelicCard(new Rect(width / 2 - 235, 20, 470, 122), nearbyRelic, message, true);
            else if (pickup != null)
            {
                var bounds = new Rect(width / 2 - 235, 20, 470, 122);
                Fill(bounds, Panel);
                SpritePreview.Draw(pickup.icon, new Rect(bounds.x + 12, bounds.y + 9, 55, 44));
                GUI.Label(new Rect(bounds.x + 80, bounds.y + 5, 360, 24), pickup.DisplayName, title);
                GUI.Label(new Rect(bounds.x + 80, bounds.y + 30, 355, 23),
                    $"{pickup.rarity}  ·  {pickup.Category}  ·  {pickup.damage} damage  ·  {pickup.EffectiveRange:0.##} range", text);
                GUI.Label(new Rect(bounds.x + 12, bounds.y + 56, 446, 37), pickup.description, pickupDescription);
                GUI.Label(new Rect(bounds.x + 12, bounds.y + 95, 446, 23), message, center);
            }
            else if (showAcquired)
                DrawRelicCard(new Rect(width / 2 - 235, 20, 470, 91), run.AcquiredRelic, "Relic bound", false);
            else if (message != null)
            {
                Fill(new Rect(width / 2 - 225, height - 110, 450, 37), Panel);
                GUI.Label(new Rect(width / 2 - 225, height - 110, 450, 37), message, center);
            }

            if (debug && !run.Ended)
            {
                Fill(new Rect(22, 218, 355, 122), Panel);
                GUI.Label(new Rect(36, 220, 320, 27), $"Seed {run.Graph.Seed}   ·   Room {run.Current.Id}", text);
                GUI.Label(new Rect(36, 245, 320, 26), $"Visited {run.Graph.Rooms.Count(room => run.StateFor(room).Visited)} / {run.Graph.Rooms.Count}", muted);
                DrawSeedInput(36, 277);
            }

            if (inspectRelics && !run.Ended && !run.Transitioning) DrawRelicInventory(width);
            if (run.Ended)
            {
                Fill(new Rect(0, 0, width, height), new Color(0.04f, 0.037f, 0.062f, 0.70f));
                var box = new Rect(width / 2 - 231, height / 2 - 134, 462, 268);
                Fill(box, Panel);
                Fill(new Rect(box.x, box.y, box.width, 2), Brass);
                GUI.Label(new Rect(box.x + 28, box.y + 24, 410, 44),
                    run.Completed ? "Victory  ·  The Warden defeated" : "You died", title);
                string duration = TimeSpan.FromSeconds(run.Elapsed).ToString(@"mm\:ss");
                GUI.Label(new Rect(box.x + 28, box.y + 77, 410, 28),
                    $"{run.EncountersCleared} encounters   ·   {run.Marks} marks   ·   {duration}", text);
                string details = run.Completed ? $"Warden {TimeSpan.FromSeconds(run.Warden.FightDuration):mm\\:ss}   ·   Relics {run.RelicsAtVictory}   ·   Seed {run.Graph.Seed}" :
                    $"Seed {run.Graph.Seed}";
                GUI.Label(new Rect(box.x + 28, box.y + 109, 410, 24), details, muted);
                if (GUI.Button(new Rect(box.x + 28, box.y + 149, 147, 37), "Return to Hall", button)) run.ReturnToHall();
                if (GUI.Button(new Rect(box.x + 184, box.y + 149, 121, 37), "Quick restart", button)) run.Restart();
                if (GUI.Button(new Rect(box.x + 313, box.y + 149, 117, 37), "Replay seed", button)) run.Restart(run.Graph.Seed);
                DrawSeedInput(box.x + 28, box.y + 205);
            }

            if (run.Fade > 0f)
                Fill(new Rect(0, 0, width, height), new Color(0.04f, 0.035f, 0.057f, run.Fade));
            GUI.matrix = previous;
        }

        private void DrawRelicStrip()
        {
            var items = run.Relics.Items;
            if (items.Count == 0) return;
            Fill(new Rect(22, 165, 8 + Mathf.Min(items.Count, 8) * 43, 44 + ((items.Count - 1) / 8) * 43), Panel);
            for (int i = 0; i < items.Count; i++)
            {
                var slot = items[i];
                var bounds = new Rect(27 + (i % 8) * 43, 169 + (i / 8) * 43, 38, 35);
                float flash = 1f - Mathf.Clamp01((Time.unscaledTime - slot.LastActivation) / 0.35f);
                Color accent = slot.Definition.Accent;
                if (flash > 0f)
                    Fill(bounds, new Color(accent.r, accent.g, accent.b, flash * 0.24f));
                SpritePreview.Draw(slot.Definition.icon, new Rect(bounds.x + 5, bounds.y + 1, 28, 28));
                Fill(new Rect(bounds.x + 10, bounds.y + 31, 18, 2), accent);
            }
        }

        private void DrawRelicCard(Rect bounds, RelicDefinition item, string action, bool preview, bool detailed = false)
        {
            Fill(bounds, Panel);
            Fill(new Rect(bounds.x, bounds.y, 2, bounds.height), item.Accent);
            SpritePreview.Draw(item.icon, new Rect(bounds.x + 13, bounds.y + 11, 45, 45));
            GUI.Label(new Rect(bounds.x + 69, bounds.y + 8, bounds.width - 82, 24), item.title, title);
            GUI.Label(new Rect(bounds.x + 69, bounds.y + 34, bounds.width - 82, 20),
                preview || detailed ? $"{item.rarity}  ·  {item.category}" : $"{action}  ·  {item.rarity}", muted);
            GUI.Label(new Rect(bounds.x + 13, bounds.y + 59, bounds.width - 26, preview || detailed ? 37 : 29),
                preview || detailed ? item.description : item.shortDescription, pickupDescription);
            if (preview)
                GUI.Label(new Rect(bounds.x + 13, bounds.y + 96, bounds.width - 26, 23), action, center);
        }

        private void DrawRelicInventory(float width)
        {
            var entries = run.Relics.Items;
            int columns = entries.Count > 1 ? 2 : 1;
            int rows = Mathf.Max(1, (entries.Count + columns - 1) / columns);
            float panelWidth = 437 + (columns - 1) * 405;
            var panel = new Rect((width - panelWidth) * 0.5f, 151, panelWidth, 62 + rows * 99);
            Fill(panel, Panel);
            Fill(new Rect(panel.x, panel.y, panel.width, 2), Brass);
            GUI.Label(new Rect(panel.x + 18, panel.y + 11, 380, 33), "Bound relics", title);
            GUI.Label(new Rect(panel.xMax - 128, panel.y + 16, 110, 26), "I / Esc  ·  Close", muted);
            if (entries.Count == 0) GUI.Label(new Rect(panel.x + 18, panel.y + 57, 650, 27), "No relics bound this run.", text);
            for (int i = 0; i < entries.Count; i++)
            {
                var bounds = new Rect(panel.x + 18 + (i % columns) * 405, panel.y + 54 + (i / columns) * 99, 401, 96);
                DrawRelicCard(bounds, entries[i].Definition, null, false, true);
            }
        }

        private void DrawWeaponSlot(Rect area, int slot)
        {
            Fill(area, Panel);
            bool active = run.Equipment.ActiveSlot == slot;
            if (active)
            {
                float flash = 1f - Mathf.Clamp01((Time.unscaledTime - run.Equipment.LastSwitchTime) / 0.22f);
                Fill(area, new Color(Brass.r, Brass.g, Brass.b, flash * 0.21f));
                Fill(new Rect(area.x, area.y, 3, area.height), Brass);
            }
            var weapon = run.Equipment.GetSlot(slot);
            GUI.Label(new Rect(area.x + 10, area.y, 20, area.height), (slot + 1).ToString(), active ? text : muted);
            if (weapon != null)
                SpritePreview.Draw(weapon.icon, new Rect(area.x + 30, area.y + 7, 34, 23));
            GUI.Label(new Rect(area.x + 70, area.y, 103, area.height), weapon != null ? weapon.DisplayName : "Empty", active ? text : muted);
        }

        private void DrawSeedInput(float x, float y)
        {
            GUI.Label(new Rect(x, y, 105, 30), "Specific seed", muted);
            seedText = GUI.TextField(new Rect(x + 104, y, 110, 30), seedText, 11, input);
            bool enabled = GUI.enabled;
            bool validSeed = int.TryParse(seedText, out int seed);
            GUI.enabled = enabled && validSeed;
            if (GUI.Button(new Rect(x + 224, y, 100, 30), "Play seed", button))
                run.Restart(seed);
            GUI.enabled = enabled;
        }

        private void DrawMap(Rect area)
        {
            var rooms = run.Graph.Rooms.Where(room => debug || run.Discovered(room)).ToArray();
            Fill(area, Panel);
            GUI.Label(new Rect(area.x + 13, area.y + 5, area.width - 22, 25),
                debug ? "Floor plan   ·   Debug" : "Forgotten Prison", muted);
            int minX = rooms.Min(room => room.Cell.x), maxX = rooms.Max(room => room.Cell.x);
            int minY = rooms.Min(room => room.Cell.y), maxY = rooms.Max(room => room.Cell.y);
            float spacing = Mathf.Min(expanded ? 39 : 27, Mathf.Min((area.width - 30) / (maxX - minX + 1),
                (area.height - 51) / (maxY - minY + 1)));
            float size = Mathf.Min(spacing * 0.75f, 28);
            Vector2 Point(DungeonNode room) => new(area.center.x + (room.Cell.x - (minX + maxX) * 0.5f) * spacing,
                area.center.y + 10 - (room.Cell.y - (minY + maxY) * 0.5f) * spacing);

            foreach (var room in rooms)
                foreach (var other in room.Neighbors.Values)
                {
                    if (room.Id >= other.Id || (!debug && (!run.Discovered(other) ||
                        (!run.StateFor(room).Visited && !run.StateFor(other).Visited)))) continue;
                    Vector2 a = Point(room), b = Point(other);
                    Fill(new Rect(Mathf.Min(a.x, b.x) - 1, Mathf.Min(a.y, b.y) - 1,
                        Mathf.Abs(b.x - a.x) + 2, Mathf.Abs(b.y - a.y) + 2), new Color(0.52f, 0.45f, 0.48f));
                }
            foreach (var room in rooms)
            {
                Vector2 p = Point(room);
                var state = run.StateFor(room);
                bool known = state.Visited || room.Kind != RoomKind.Combat || debug;
                var bounds = new Rect(p.x - size / 2, p.y - size / 2, size, size);
                Color color = room.Kind switch
                {
                    RoomKind.Treasure => new Color(0.43f, 0.32f, 0.18f),
                    RoomKind.Rest => new Color(0.19f, 0.40f, 0.36f),
                    RoomKind.Final => new Color(0.42f, 0.25f, 0.45f),
                    _ => state.Cleared ? new Color(0.22f, 0.40f, 0.35f) :
                        state.Visited ? new Color(0.36f, 0.24f, 0.29f) : new Color(0.22f, 0.20f, 0.28f)
                };
                if (room == run.Current) Fill(new Rect(bounds.x - 2, bounds.y - 2, size + 4, size + 4), Brass);
                Fill(bounds, color);
                string mark = known ? room.Kind switch
                {
                    RoomKind.Start => "S", RoomKind.Treasure => "◆", RoomKind.Rest => "+",
                    RoomKind.Final => state.Cleared ? "✓" : "W", _ => state.Cleared ? "·" : "!"
                } : "?";
                GUI.Label(bounds, mark, glyph);
            }
        }

        private void InitializeStyles()
        {
            if (title != null) return;
            title = Label(23, Brass, FontStyle.Bold);
            text = Label(15, Paper);
            muted = Label(14, Dim);
            pickupDescription = new GUIStyle(muted) { wordWrap = true, alignment = TextAnchor.UpperLeft };
            glyph = Label(12, Paper, FontStyle.Bold, TextAnchor.MiddleCenter);
            center = Label(16, Paper, FontStyle.Bold, TextAnchor.MiddleCenter);
            button = new GUIStyle(GUI.skin.button) { fontSize = 15 };
            input = new GUIStyle(GUI.skin.textField) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
        }

        private static GUIStyle Label(int pixels, Color ink, FontStyle weight = FontStyle.Normal,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = pixels, fontStyle = weight, alignment = alignment };
            style.normal.textColor = ink;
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
