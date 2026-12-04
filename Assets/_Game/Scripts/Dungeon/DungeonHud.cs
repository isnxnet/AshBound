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
        private GUIStyle title, roomTitle, text, muted, glyph, center, button, input, pickupDescription;
        private readonly GUIContent roomTitleContent = new();
        private readonly WardenHud wardenHud = new();
        private readonly DungeonStationHud stations = new();
        private bool expanded;
        private string controlsHint;
        private int bindingsRevision = -1;
        private int lastHealth = -1, healthBefore;
        private float healthChangedAt;
        private bool debug;
        private bool inspectRelics;
        public bool RelicPanelOpen => inspectRelics;
        private string seedText = "";
        private int debugLevel;
        private static readonly Color Paper = new(0.93f, 0.88f, 0.78f);
        private static readonly Color Brass = new(0.91f, 0.68f, 0.38f);
        private static readonly Color Dim = new(0.65f, 0.63f, 0.71f);
        private static readonly Color Panel = new(0.06f, 0.065f, 0.095f, 0.96f);

        private void Update()
        {
            if (run.Graph == null || GamePause.BlockGameplay) return;
            if (lastHealth != run.player.Current)
            {
                healthBefore = lastHealth < 0 ? run.player.Current : lastHealth;
                lastHealth = run.player.Current;
                healthChangedAt = GamePause.CosmeticTime;
            }
            if (run.StationOpen) { stations.Update(run); return; }
            stations.Update(run);
            if (GameBindings.Pressed(GameAction.Map)) expanded = !expanded;
            if (GameBindings.Pressed(GameAction.Relics) || Gamepad.current?.rightStickButton.wasPressedThisFrame == true)
                inspectRelics = !inspectRelics;
            if (GameBindings.Pressed(GameAction.Pause)) inspectRelics = false;
            if (Debug.isDebugBuild && Keyboard.current?.f2Key.wasPressedThisFrame == true)
            {
                debug = !debug;
                if (debug && run.Graph != null) seedText = run.RunSeed.ToString();
            }
        }

        private void OnGUI()
        {
            if (run.Graph == null) return;
            InitializeStyles();
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f) * GameSession.Settings.uiScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            AshboundUiChrome.DrawFramedPanel(new Rect(22, 20, 355, 96), true, false);
            DrawRoomTitle(run.Current.Template.title);
            GUI.Label(new Rect(36, 56, 105, 24), $"Health  {run.player.Current} / {run.player.maximum}", text);
            if (run.World?.coin != null) SpritePreview.Draw(run.World.coin, new Rect(151, 60, 16, 16));
            GUI.Label(new Rect(170, 56, 192, 24), $"{run.Marks} marks  ·  {run.LevelCode}", text);
            float pulse = Mathf.Clamp01(1f - (GamePause.CosmeticTime - healthChangedAt) / .52f);
            for (int i = 0; i < run.player.maximum; i++)
            {
                bool filled = i < run.player.Current;
                Color ink = filled ? new Color(.84f, .36f, .37f) : new Color(.24f, .19f, .25f);
                if (filled != (i < healthBefore))
                    ink = Color.Lerp(ink, filled ? new Color(.93f, .83f, .57f) : new Color(.71f, .20f, .23f),
                        pulse * (GameSession.Settings.reducedFlash ? .35f : 1f));
                Fill(new Rect(38 + i * 22, 90, 17, 7), ink);
            }
            string status = run.Warden != null ? "" : run.State.Locked ? $"Enemies  {run.State.EnemiesRemaining}" :
                run.Current.Kind == RoomKind.Start && run.Graph.Destination is { } destination
                    ? destination.Kind == RoomKind.Exit ? "Find the descent" : "Find the Warden" : "";
            GUI.Label(new Rect(214, 84, 153, 24), status, muted);
            DrawFinalEnemyHint(width, height);
            for (int slot = 0; slot < 2; slot++)
                DrawWeaponSlot(new Rect(22 + slot * 180, 122, 175, 37), slot);

            DrawMap(new Rect(width - (expanded ? 385 : 249), 20, expanded ? 363 : 227, expanded ? 302 : 181));
            if (!run.Ended) wardenHud.Draw(run.Warden, width, height);
            if (!run.Ended && !run.StationOpen && run.World != null && Time.unscaledTime < run.LevelTitleUntil)
            {
                var introduction = new Rect(width * 0.5f - 255, height * 0.29f, 510, 65);
                Fill(introduction, Panel);
                Fill(new Rect(introduction.x, introduction.y, introduction.width, 2), Brass);
                GUI.Label(new Rect(introduction.x, introduction.y + 5, introduction.width, 54),
                    $"{run.LevelCode}    ·    {run.Graph.Level.title}", center);
            }

            if (!run.Ended) DrawRelicStrip();
            Fill(new Rect(22, height - 56, 973, 36), Panel);
            if (bindingsRevision != GameBindings.Revision)
            {
                bindingsRevision = GameBindings.Revision;
                controlsHint = $"{GameBindings.Hint(GameAction.Left)}/{GameBindings.Hint(GameAction.Right)} Move   ·   " +
                    $"{GameBindings.Hint(GameAction.Jump)} Jump   ·   {GameBindings.Hint(GameAction.Crouch)} Crouch / Drop   ·   " +
                    $"{GameBindings.Hint(GameAction.Dash)} Dash   ·   {GameBindings.Hint(GameAction.Attack)} Attack   ·   " +
                    $"{GameBindings.Hint(GameAction.Interact)} Interact   ·   {GameBindings.Hint(GameAction.Map)} Map   ·   {GameBindings.Hint(GameAction.Relics)} Relics";
            }
            GUI.Label(new Rect(36, height - 53, 946, 30), controlsHint, text);
            var nearbyRelic = run.NearbyRelic;
            bool showAcquired = !run.StationOpen && !inspectRelics && run.AcquiredRelic != null && !run.Ended && Time.unscaledTime < run.AcquiredRelicUntil;
            if (run.Notice != null && !run.Ended && run.NearbyWeapon == null && nearbyRelic == null && !showAcquired)
            {
                var notice = new Rect(width / 2 - 195, 20, 390, 38);
                Fill(notice, Panel);
                GUI.Label(notice, run.Notice, center);
            }
            string message = run.InteractionPrompt();
            if (message?.StartsWith("E  ·") == true) message = GameBindings.Hint(GameAction.Interact) + message[1..];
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

            if (debug && !run.Ended && !run.StationOpen) DrawDebug();

            if (inspectRelics && !run.Ended && !run.Transitioning && !run.StationOpen) DrawRelicInventory(width);
            if (!run.Ended) stations.Draw(run, width, height);
            if (run.Ended)
            {
                Fill(new Rect(0, 0, width, height), new Color(0.04f, 0.037f, 0.062f, 0.70f));
                var box = new Rect(width / 2 - 254, height / 2 - 159, 508, 318);
                AshboundUiChrome.DrawFramedPanel(box, false, true);
                GUI.Label(new Rect(box.x + 28, box.y + 24, 410, 44),
                    run.Completed ? "Victory  ·  The Warden defeated" : "You died", title);
                string duration = TimeSpan.FromSeconds(run.Elapsed).ToString(@"mm\:ss");
                GUI.Label(new Rect(box.x + 28, box.y + 77, 410, 28),
                    $"{run.LevelCode} reached   ·   {run.LevelsCompleted} levels completed   ·   {duration}", text);
                GUI.Label(new Rect(box.x + 28, box.y + 104, 446, 24),
                    $"{run.EncountersCleared} rooms cleared   ·   {run.EnemiesDefeated} enemies defeated", muted);
                GUI.Label(new Rect(box.x + 28, box.y + 128, 446, 24),
                    $"{run.RelicsAcquired} relics acquired   ·   {run.RelicsUpgraded} upgraded   ·   {run.Purchases} purchases", muted);
                GUI.Label(new Rect(box.x + 28, box.y + 152, 446, 24),
                    $"{run.MarksEarned} marks earned   ·   {run.MarksSpent} spent   ·   {run.Marks} left", muted);
                string details = run.Completed ? $"Warden {TimeSpan.FromSeconds(run.Warden.FightDuration):mm\\:ss}   ·   Relics {run.RelicsAtVictory}   ·   Seed {run.RunSeed}" :
                    $"Seed {run.RunSeed}";
                GUI.Label(new Rect(box.x + 28, box.y + 177, 410, 24), details, muted);
                if (GUI.Button(new Rect(box.x + 28, box.y + 213, 147, 37), "Return to Hall", button)) run.ReturnToHall();
                if (GUI.Button(new Rect(box.x + 184, box.y + 213, 121, 37), GameSession.Enabled ? "Main Menu" : "Quick restart", button))
                {
                    if (GameSession.Enabled) run.GoToTitle(false, out _);
                    else run.Restart();
                }
                if (GUI.Button(new Rect(box.x + 313, box.y + 213, 117, 37), "Replay seed", button)) run.Restart(run.RunSeed);
                DrawSeedInput(box.x + 28, box.y + 268);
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
                Fill(new Rect(bounds.x + 10, bounds.y + 31, 18, slot.IsUpgraded ? 4 : 2), accent);
                if (slot.IsUpgraded) GUI.Label(new Rect(bounds.x + 25, bounds.y - 1, 14, 15), "+", glyph);
            }
        }

        private void DrawRelicCard(Rect bounds, RelicDefinition item, string action, bool preview, bool detailed = false, RelicSlot slot = null)
        {
            Fill(bounds, Panel);
            Fill(new Rect(bounds.x, bounds.y, 2, bounds.height), item.Accent);
            SpritePreview.Draw(item.icon, new Rect(bounds.x + 13, bounds.y + 11, 45, 45));
            GUI.Label(new Rect(bounds.x + 69, bounds.y + 8, bounds.width - 82, 24), slot?.Title ?? item.title, title);
            GUI.Label(new Rect(bounds.x + 69, bounds.y + 34, bounds.width - 82, 20),
                preview || detailed ? $"{item.rarity}  ·  {item.category}" : $"{action}  ·  {item.rarity}", muted);
            GUI.Label(new Rect(bounds.x + 13, bounds.y + 59, bounds.width - 26, preview || detailed ? 37 : 29),
                slot != null ? slot.Description : preview || detailed ? item.description : item.shortDescription, pickupDescription);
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
                DrawRelicCard(bounds, entries[i].Definition, null, false, true, entries[i]);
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
                debug ? "Floor plan   ·   Debug" : $"{run.World?.title ?? "Forgotten Prison"}  {run.LevelCode}", muted);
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
                    RoomKind.Merchant => new Color(0.46f, 0.33f, 0.25f),
                    RoomKind.Forge => new Color(0.38f, 0.28f, 0.49f),
                    RoomKind.Exit => new Color(0.24f, 0.35f, 0.45f),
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
                Sprite icon = room.Kind switch
                {
                    RoomKind.Start => run.World?.entranceIcon,
                    RoomKind.Combat => run.World?.combatIcon,
                    RoomKind.Exit => run.World?.exitIcon,
                    RoomKind.Final => run.World?.bossIcon,
                    _ => room.Template.entranceIcon
                };
                bool used = state.StationUsed || (room.Kind == RoomKind.Treasure && state.RewardCollected && state.AvailableRelic == null && state.DroppedWeapon == null) ||
                    (room.Kind == RoomKind.Merchant && state.Stock.Length > 0 && state.Stock.All(offer => offer.Sold));
                if (known && room.Template.advanced)
                    DrawFootprint(bounds, room.Template, state.Cleared ? Dim : Paper);
                else if (icon != null && known && !state.Cleared && !used)
                    SpritePreview.Draw(icon, new Rect(bounds.x + 2, bounds.y + 2, size - 4, size - 4));
                else GUI.Label(bounds, used ? "·" : mark, glyph);
                if (debug && GUI.Button(bounds, GUIContent.none, GUIStyle.none)) run.DebugWarp(room.Id);
            }
        }

        private void DrawRoomTitle(string label)
        {
            var bounds = new Rect(36, 26, 325, 29);
            if (roomTitleContent.text != label)
            {
                roomTitleContent.text = label;
                roomTitle.fontSize = title.fontSize;
                float width = roomTitle.CalcSize(roomTitleContent).x;
                if (width > bounds.width)
                    roomTitle.fontSize = Mathf.Max(12, Mathf.FloorToInt(roomTitle.fontSize * (bounds.width - 4f) / width));
            }
            GUI.Label(bounds, roomTitleContent, roomTitle);
        }

        private void DrawFinalEnemyHint(float width, float height)
        {
            if (run.Ended || run.Transitioning || !run.Current.Template.advanced || run.View.LivingEnemies.Count != 1) return;
            var enemy = run.View.LivingEnemies[0];
            if (enemy == null) return;
            var viewport = run.cameraRig.GetComponent<Camera>().WorldToViewportPoint(enemy.transform.position + Vector3.up * 0.7f);
            if (viewport.x > 0.03f && viewport.x < 0.97f && viewport.y > 0.04f && viewport.y < 0.96f) return;
            Vector2 delta = (Vector2)viewport - Vector2.one * 0.5f;
            string direction = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? delta.x > 0f ? "→" : "←" : delta.y > 0f ? "↑" : "↓";
            var hint = new Rect(width * 0.5f - 78f, height - 153f, 156f, 27f);
            Fill(hint, Panel);
            GUI.Label(hint, $"{direction}   Last enemy", center);
        }

        private static void DrawFootprint(Rect bounds, RoomTemplate room, Color tint)
        {
            const int columns = 7;
            const int rows = 6;
            float scale = (bounds.width - 4f) / Mathf.Max(room.size.x, room.size.y);
            Vector2 steps = new(room.size.x * scale / columns, room.size.y * scale / rows);
            Vector2 corner = bounds.center - new Vector2(steps.x * columns, steps.y * rows) * 0.5f;
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
            {
                Vector2 point = new(room.size.x * ((x + 0.5f) / columns - 0.5f), room.size.y * (1f - (y + 0.5f) / rows));
                bool filled = false;
                foreach (var mass in room.masonry) filled |= mass.Bounds.Contains(point);
                if (!filled) Fill(new Rect(corner.x + x * steps.x, corner.y + y * steps.y, steps.x + 0.12f, steps.y + 0.12f), tint);
            }
        }

        private void DrawDebug()
        {
            Fill(new Rect(22, 244, 365, 178), Panel);
            GUI.Label(new Rect(36, 247, 335, 25), $"Run {run.RunSeed}  ·  Level seed {run.Graph.Seed}", text);
            int special = run.Graph.Rooms.Count(room => room.Kind.Special());
            GUI.Label(new Rect(36, 270, 335, 24), $"{run.LevelCode}  ·  Room {run.Current.Id}  ·  {special} special rooms", muted);
            DrawSeedInput(36, 295);
            if (run.World != null)
            {
                for (int i = 0; i < run.World.levels.Length; i++)
                {
                    if (!GUI.Button(new Rect(36 + i * 60, 333, 55, 26), run.World.Code(i), button)) continue;
                    debugLevel = i;
                    if (int.TryParse(seedText, out int selectedSeed)) run.DebugStartAt(selectedSeed, debugLevel);
                }
            }
            if (GUI.Button(new Rect(36, 366, 88, 27), "+25 marks", button)) run.DebugSetMarks(run.Marks + 25);
            if (GUI.Button(new Rect(130, 366, 61, 27), "Clear", button)) run.DebugSetMarks(0);
            if (GUI.Button(new Rect(197, 366, 157, 27), "Reset forge / shrine", button)) run.DebugResetStation();
            if (GUI.Button(new Rect(36, 396, 315, 21), "Log diagnostics   ·   Click map room to warp", button))
                Debug.Log(LevelDiagnostics.Describe(run));
        }

        private void InitializeStyles()
        {
            if (title != null) return;
            title = Label(23, Brass, FontStyle.Bold);
            roomTitle = new GUIStyle(title) { wordWrap = false };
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
