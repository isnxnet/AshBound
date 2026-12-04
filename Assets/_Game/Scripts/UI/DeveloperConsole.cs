#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
using System;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Enemies;
using Ashbound.Player;
using Ashbound.Relics;
using Ashbound.Sanctuary;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ashbound.UI
{
    [DefaultExecutionOrder(400)]
    internal sealed class DeveloperConsole : MonoBehaviour
    {
        private static readonly Rect Launcher = new(1062, 663, 191, 33);
        internal static bool PointingAtLauncher { get; private set; }
        private enum Tab { Player, Gear, Rooms, Enemies, Hitboxes, Diagnostics }
        private static readonly string[] Tabs = { "Player", "Gear", "Rooms", "Enemies", "Hitboxes", "Diagnostics" };
        private readonly MenuUi ui = new();
        private DungeonRun run;
        private SanctuaryHall hall;
        private CombatHealth player;
        private PlayerMotor motor;
        private PlayerEquipment equipment;
        private RelicInventory relics;
        private RuntimeHitboxes hitboxes;
        private Tab tab;
        private bool open, pause = true, placing, confirmRoom, hallPractice, modifiedClock;
        private Vector2 scroll;
        private int hotkeyFrame = -10;
        private bool guiHotkeyHeld;
        private string notice, hp = "5", cap = "5", amount = "1", marks = "25", filter = "", seed = "8241",
            quantity = "1", bossHealth = "30";
        private float flySpeed = 8f, frameSeconds, selectedSpeed = 1f;
        private int roomIndex, variant, entrance, level, weaponIndex, relicIndex, enemyIndex, markerIndex,
            placement, attack, inspected, depth = 2;
        private bool empty, lockGates = true, delayed = true;
        internal static bool FreezeEnemies { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            FreezeEnemies = PointingAtLauncher = false;
            SceneManager.sceneLoaded -= Attach;
            SceneManager.sceneLoaded += Attach;
        }

        private static void Attach(Scene scene, LoadSceneMode mode)
        {
            var activeRun = FindAnyObjectByType<DungeonRun>();
            var activeHall = FindAnyObjectByType<SanctuaryHall>();
            var health = activeRun != null ? activeRun.player : activeHall != null ? activeHall.player : null;
            if (health == null || FindAnyObjectByType<DeveloperConsole>() != null) return;
            var console = new GameObject("Ashbound developer console").AddComponent<DeveloperConsole>();
            console.run = activeRun;
            console.hall = activeHall;
            console.player = health;
            console.motor = health.GetComponent<PlayerMotor>();
            console.equipment = health.GetComponent<PlayerEquipment>();
            console.relics = health.GetComponent<RelicInventory>();
            console.hitboxes = console.gameObject.AddComponent<RuntimeHitboxes>();
        }

        private WorldDefinition World => run != null ? run.World : GameSession.Catalog?.world;
        private bool CanOpen => !GamePause.Active &&
            (run != null && run.Graph != null && !run.Transitioning && !run.StationOpen &&
             run.GetComponent<DungeonHud>()?.RelicPanelOpen != true ||
             hall != null && hall.Ready && !hall.Entering && hall.Panel == SanctuaryHall.StationPanel.None);
        private string Session => run != null && run.Practice || hallPractice ? "Practice session" : "Live session";

        private void OnDestroy()
        {
            GamePause.Developer(false, false);
            if (modifiedClock) GamePause.SetRunningScale(1f);
            FreezeEnemies = PointingAtLauncher = false;
        }

        private void Update()
        {
            frameSeconds = Mathf.Lerp(frameSeconds, Time.unscaledDeltaTime, .08f);
            PointingAtLauncher = !open && !placing && CanOpen && Mouse.current != null &&
                MenuUi.ContainsScreenPoint(Launcher, Mouse.current.position.ReadValue());
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.f6Key.wasPressedThisFrame)
            {
                ToggleHotkey();
                return;
            }
            if (placing)
            {
                if (keys.escapeKey.wasPressedThisFrame || Mouse.current?.rightButton.wasPressedThisFrame == true)
                    StopPlacement();
                else if (Mouse.current?.leftButton.wasPressedThisFrame == true && Camera.main != null)
                {
                    Spawn(Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()));
                    StopPlacement();
                }
                return;
            }
            if (open && keys.escapeKey.wasPressedThisFrame) { SetOpen(false); return; }
            if (!open && motor.Flying && !GamePause.BlockGameplay && Time.timeScale > 0f)
            {
                Vector2 movement = new((keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0),
                    (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
                motor.Fly(Vector2.ClampMagnitude(movement, 1f) * flySpeed * Time.deltaTime *
                    (keys.leftShiftKey.isPressed ? 2f : 1f));
            }
        }

        private void ToggleHotkey()
        {
            if (hotkeyFrame == Time.frameCount) return;
            hotkeyFrame = Time.frameCount;
            if (placing) StopPlacement();
            else if (open) SetOpen(false);
            else if (CanOpen) SetOpen(true);
        }

        private void SetOpen(bool value)
        {
            open = value;
            confirmRoom = false;
            GamePause.Developer(value, pause);
            motor.ClearInput();
        }

        private void StopPlacement()
        {
            placing = false;
            SetOpen(true);
        }

        private void Change(Action action)
        {
            if (run != null) run.BeginPractice();
            else hallPractice = true;
            action();
        }

        private void OnGUI()
        {
            // Some standalone window configurations deliver the function key to IMGUI.
            if (Event.current.keyCode == KeyCode.F6)
            {
                if (Event.current.type == EventType.KeyUp) guiHotkeyHeld = false;
                if (Event.current.type == EventType.KeyDown)
                {
                    if (!guiHotkeyHeld && Time.frameCount - hotkeyFrame > 1) ToggleHotkey();
                    guiHotkeyHeld = true;
                    Event.current.Use();
                }
            }
            if (!open && !placing && !CanOpen) return;
            GUI.depth = -100;
            ui.Begin();
            if (!open && !placing)
            {
                if (MenuUi.Action(Launcher, "Developer tools  F6")) SetOpen(true);
                ui.End();
                return;
            }
            if (placing)
            {
                var prompt = new Rect(350, 632, 580, 48);
                MenuUi.Panel(prompt);
                MenuUi.Body(new Rect(366, 644, 550, 27), "Select a spawn position · Right-click or F6 to cancel");
                ui.End();
                return;
            }

            var bounds = new Rect(31, 43, 720, 626);
            MenuUi.Panel(bounds);
            MenuUi.Heading(new Rect(50, 55, 495, 40), "Developer tools");
            if (MenuUi.Action(new Rect(624, 58, 106, 30), "Close  F6")) SetOpen(false);
            MenuUi.Detail(new Rect(51, 98, 476, 25), Session);
            bool paused = GUI.Toggle(new Rect(552, 98, 174, 23), pause, "Pause while open");
            if (paused != pause) { pause = paused; GamePause.Developer(true, pause); }

            for (int i = 0; i < Tabs.Length; i++)
                if (MenuUi.Action(new Rect(50 + i * 113, 129, 108, 33), Tabs[i], tab != (Tab)i))
                {
                    tab = (Tab)i;
                    scroll = Vector2.zero;
                    confirmRoom = false;
                    notice = null;
                }

            GUILayout.BeginArea(new Rect(50, 177, 682, 449));
            scroll = GUILayout.BeginScrollView(scroll);
            switch (tab)
            {
                case Tab.Player: DrawPlayer(); break;
                case Tab.Gear: DrawGear(); break;
                case Tab.Rooms: DrawRooms(); break;
                case Tab.Enemies: DrawEnemies(); break;
                case Tab.Hitboxes: hitboxes.Controls(); break;
                case Tab.Diagnostics: DrawDiagnostics(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            MenuUi.Detail(new Rect(51, 633, 675, 36), notice);
            ui.End();
        }

        private void DrawPlayer()
        {
            bool immune = GUILayout.Toggle(player.DeveloperImmune, "Invincibility");
            if (immune != player.DeveloperImmune) Change(() => player.DeveloperImmune = immune);
            bool fly = GUILayout.Toggle(motor.Flying, "Fly / noclip   WASD · Shift boosts");
            if (fly != motor.Flying) Change(() =>
            {
                if (!motor.SetFlight(fly)) notice = "Move into open space before restoring collision.";
                else notice = null;
            });
            flySpeed = Slider($"Flight speed  {flySpeed:F1}", flySpeed, 2f, 24f);
            Heading($"Health  {player.Current} / {player.maximum}");
            GUILayout.BeginHorizontal();
            hp = Field("Current", hp);
            if (Button("Set health", player.Alive)) Change(() => player.RestoreHealth(Number(hp, 1, player.maximum), player.maximum));
            cap = Field("Base maximum", cap);
            if (Button("Set max", player.Alive)) Change(() => player.RestoreHealth(player.Current,
                Number(cap, 1, 999) + (relics?.MaxHealthBonus ?? 0)));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            amount = Field("Amount", amount);
            if (Button("Damage", player.Alive)) Change(() => player.DeveloperDamage(Number(amount, 1, 999)));
            if (Button("Heal", player.Alive)) Change(() => player.Heal(Number(amount, 1, 999)));
            if (Button("Full health", player.Alive)) Change(() => player.Heal(player.maximum));
            if (Button("Trigger death", player.Alive && run != null)) Change(() => player.DeveloperDamage(player.Current));
            GUILayout.EndHorizontal();
            if (run != null)
            {
                Heading($"Marks  {run.Marks}");
                GUILayout.BeginHorizontal();
                marks = Field("Amount", marks);
                if (Button("Set")) Change(() => run.SetTestMarks(Number(marks, 0, 999999)));
                if (Button("Add")) Change(() => run.SetTestMarks(run.Marks + Number(marks, 0, 999999)));
                if (Button("Remove")) Change(() => run.SetTestMarks(run.Marks - Number(marks, 0, 999999)));
                if (Button("Zero")) Change(() => run.SetTestMarks(0));
                GUILayout.EndHorizontal();
                if (Button("Return to room entrance", player.Alive && !run.Transitioning && !motor.Flying))
                    Change(() => motor.ResetAt(run.Current.Template.startingPosition));
            }
            Heading("Time");
            float speed = Slider($"Gameplay speed  {selectedSpeed:F2}×", selectedSpeed, .15f, 2f);
            if (!Mathf.Approximately(speed, selectedSpeed)) Change(() =>
            {
                selectedSpeed = speed;
                modifiedClock = true;
                GamePause.SetRunningScale(speed);
            });
            if (Button("Reset debug state")) ResetTools();
        }

        private void DrawGear()
        {
            var catalog = GameSession.Catalog;
            var defaultWeapon = catalog?.starters.FirstOrDefault() ?? hall?.weapons.FirstOrDefault() ?? equipment.GetSlot(0);
            var weapons = (catalog?.starters ?? hall?.weapons ?? Array.Empty<WeaponDefinition>())
                .Concat(World?.merchandise ?? Array.Empty<WeaponDefinition>()).Append(defaultWeapon)
                .Where(item => item != null).Distinct().ToArray();
            var available = (catalog?.relics ?? run?.relicCatalog)?.entries;
            if (weapons.Length != 0)
            {
                Heading($"Weapon slots   {equipment.GetSlot(0)?.DisplayName ?? "Empty"} / {equipment.GetSlot(1)?.DisplayName ?? "Empty"}");
                weaponIndex = Pick(weapons.Select(item => item.DisplayName).ToArray(), weaponIndex);
                var weapon = weapons[weaponIndex];
                GUILayout.Label(weapon.description);
                GUILayout.BeginHorizontal();
                if (Button("Primary")) Change(() => equipment.DeveloperEquip(0, weapon, defaultWeapon));
                if (Button("Secondary")) Change(() => equipment.DeveloperEquip(1, weapon, defaultWeapon));
                if (Button("Switch", equipment.Full)) Change(() => equipment.Switch(1 - equipment.ActiveSlot));
                if (Button("Drop pickup", run != null)) Change(() =>
                    notice = run.DropTestWeapon(weapon) ? "Pickup created at the room supply position." : "Collect the existing pickup first.");
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (Button("Restore starting weapon")) Change(() => equipment.DeveloperEquip(0, defaultWeapon, defaultWeapon));
                if (Button("Remove secondary", equipment.Full)) Change(() => equipment.DeveloperEquip(1, null, defaultWeapon));
                GUILayout.EndHorizontal();
            }
            if (available == null || available.Length == 0 || relics == null) return;

            Heading($"Relics  {relics.Items.Count}");
            relicIndex = Pick(available.Select(item => item.title).ToArray(), relicIndex);
            var relic = available[relicIndex];
            var owned = relics.Items.FirstOrDefault(slot => slot.Definition == relic);
            if (relic.icon != null) GUILayout.Label(relic.icon.texture, GUILayout.Width(32), GUILayout.Height(32));
            GUILayout.Label($"{owned?.Title ?? "Unowned"}  ·  {owned?.Description ?? relic.shortDescription}");
            GUILayout.BeginHorizontal();
            if (Button("Grant", owned == null)) Change(() => Grant(relic));
            if (Button("Remove", owned != null)) Change(() => relics.Remove(relic));
            if (Button("Upgrade", relics.CanUpgrade(relic))) Change(() => relics.TryUpgrade(relic));
            if (Button("Downgrade", owned?.IsUpgraded == true)) Change(() => relics.Downgrade(relic));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (Button("All relics")) Change(() => { foreach (var item in available) Grant(item); });
            if (Button("All upgrades")) Change(() =>
            {
                foreach (var item in available) { Grant(item); relics.TryUpgrade(item); }
            });
            if (Button("No relics")) Change(relics.Clear);
            if (Button("Default build")) Change(() =>
            {
                relics.Clear();
                equipment.Initialize(defaultWeapon);
                player.Heal(player.maximum);
            });
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (Button("Fire")) Preset("ember-heart");
            if (Button("Projectile")) Preset("fractured-mirror");
            if (Button("Movement")) Preset("thunderstep", "gravity-stone");
            GUILayout.EndHorizontal();

            void Preset(params string[] ids) => Change(() =>
            {
                relics.Clear();
                foreach (var entry in available.Where(item => ids.Contains(item.id))) Grant(entry);
            });
            void Grant(RelicDefinition item)
            {
                if (hall != null) relics.ActivateLab();
                relics.Acquire(item);
            }
        }

        private void DrawRooms()
        {
            if (run == null)
            {
                GUILayout.Label("Open a practice dungeon from the Hall to load individual rooms.");
                if (Button("Open practice dungeon", hall != null)) DungeonRun.OpenPracticeFromHall();
                return;
            }
            if (World == null) return;
            string query = Field("Search", filter);
            if (query != filter) { filter = query; roomIndex = entrance = variant = 0; }
            var rooms = World.rooms.Where(room => room.primary == null &&
                $"{room.title} {room.kind} {room.shape}".IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
            if (rooms.Length == 0) { GUILayout.Label("No matching rooms."); return; }
            int picked = Pick(rooms.Select(room => room.title).ToArray(), roomIndex);
            if (picked != roomIndex) { roomIndex = picked; entrance = variant = 0; }
            var template = rooms[picked];
            if (template.variants.Length > 0)
            {
                variant = Pick(new[] { "Original layout" }.Concat(template.variants.Select(item => item.title)).ToArray(), variant);
                if (variant > 0) template = template.variants[variant - 1];
            }
            level = Pick(World.levels.Select((item, i) => $"{World.Code(i)}  {item.title}").ToArray(), level);
            entrance = Pick(template.sockets.Select(socket => $"Entrance  {socket.side}").ToArray(), entrance);
            GUILayout.Label($"{template.kind} · {template.shape} · {template.size.x:g} × {template.size.y:g} · " +
                $"From level {template.firstLevel} · Capacity {(template.kind == RoomKind.Combat ? EncounterPlanner.Capacity(template) : 0)}");
            Schematic(template);
            GUILayout.BeginHorizontal();
            seed = Field("Run seed", seed);
            depth = Mathf.RoundToInt(Slider($"Encounter depth  {depth}", depth, 1f, 8f));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            empty = GUILayout.Toggle(empty, "Empty room");
            lockGates = GUILayout.Toggle(lockGates, "Lock combat gates");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            bool ready = !run.Transitioning;
            if (Button(confirmRoom ? "Confirm practice load" : "Load selected / reset", ready)) Load(template, empty);
            if (Button("New seed", ready)) { seed = Guid.NewGuid().GetHashCode().ToString(); Load(template, empty); }
            if (Button("Random room", ready))
            {
                roomIndex = UnityEngine.Random.Range(0, rooms.Length);
                entrance = variant = 0;
                Load(rooms[roomIndex], empty);
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (Button("Clear encounter", ready && run.State.Phase == EncounterPhase.ActiveCombat && run.Warden == null))
                Change(run.FinishTestEncounter);
            if (Button("Return to title", ready)) run.GoToTitle(false, out notice);
            GUILayout.EndHorizontal();
        }

        private void Load(RoomTemplate template, bool withoutEnemies)
        {
            if (!run.Practice && !confirmRoom)
            {
                confirmRoom = true;
                notice = "Confirm to leave this run. Its latest safe checkpoint stays available via Continue.";
                return;
            }
            if (run.TestRoom(template, Number(seed, int.MinValue, int.MaxValue), level,
                template.sockets[Mathf.Clamp(entrance, 0, template.sockets.Length - 1)].side,
                withoutEnemies, lockGates, depth, out notice))
                SetOpen(false);
        }

        private void DrawEnemies()
        {
            if (run == null || World == null) { GUILayout.Label("Enter a dungeon to test enemies."); return; }
            var roster = World.enemies;
            enemyIndex = Pick(roster.Select(item => item.title).Append("The Warden").ToArray(), enemyIndex);
            bool freeze = GUILayout.Toggle(FreezeEnemies, "Freeze enemy AI");
            if (freeze != FreezeEnemies) Change(() => FreezeEnemies = freeze);
            if (enemyIndex == roster.Length) { DrawWarden(); return; }

            var enemy = roster[enemyIndex];
            if (enemy.idle != null) GUILayout.Label(enemy.idle.texture, GUILayout.Width(40), GUILayout.Height(40));
            GUILayout.Label($"{enemy.health} HP · {enemy.weapon} · {(enemy.Flying ? "Flying" : "Grounded")} · Budget {enemy.difficulty}");
            GUILayout.Label(string.Join(" · ", enemy.attacks.Select(move => $"{move.kind} {move.damage} dmg / {move.range:g} range")));
            placement = Pick(new[] { "Near player", "At cursor", "At room marker", "Random valid position" }, placement);
            if (placement == (int)DungeonRun.Placement.Marker)
            {
                var choices = run.TestMarkers(enemy);
                if (choices.Length > 0) markerIndex = Pick(choices.Select(marker => $"{marker.role}  {marker.position}").ToArray(), markerIndex);
                else GUILayout.Label("No compatible markers in this room.");
            }
            GUILayout.BeginHorizontal();
            quantity = Field("Quantity  1–8", quantity);
            delayed = GUILayout.Toggle(delayed, "Use spawn warning");
            if (Button("Spawn", player.Alive && !run.Transitioning && run.Warden == null))
            {
                if (placement == (int)DungeonRun.Placement.Cursor)
                {
                    open = false;
                    placing = true;
                    GamePause.Developer(true, false);
                }
                else Spawn(motor.Position);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (Button("Defeat test enemies")) Change(() => run.RemoveTestEnemies(true));
            if (Button("Remove test enemies")) Change(() => run.RemoveTestEnemies(false));
            GUILayout.EndHorizontal();
            var spawned = run.TestEnemies.Where(item => item != null).ToArray();
            if (spawned.Length == 0) return;
            inspected = Pick(spawned.Select((item, i) => $"{i + 1}  {item.name.Replace("(Clone)", "")}").ToArray(), inspected);
            var target = spawned[inspected];
            string ai = target.TryGetComponent<EnemyActor>(out var actor) ?
                $"{actor.State}  ·  {actor.CurrentAttack?.kind.ToString() ?? "No committed attack"}" :
                target.GetComponent<PrisonGuard>()?.Phase.ToString() ?? "";
            GUILayout.Label(target.gameObject.activeInHierarchy
                ? $"{ai} · {target.Current}/{target.maximum} HP · {target.transform.position:F2}"
                : $"Pending arrival · {target.transform.position:F2}");
            if (Button("Restore enemy health", target.Alive)) Change(() => target.Heal(target.maximum));
        }

        private void Spawn(Vector2 point)
        {
            if (World == null || run == null || enemyIndex >= World.enemies.Length) return;
            int spawned = run.SpawnTestEnemies(World.enemies[enemyIndex], (DungeonRun.Placement)placement, point,
                Number(quantity, 1, 8), markerIndex, delayed);
            notice = spawned == 0 ? "Unable to place this enemy near the selected position." : $"Queued {spawned} test enemies.";
        }

        private void DrawWarden()
        {
            var arena = World.rooms.FirstOrDefault(room => room.warden != null);
            if (arena == null) return;
            if (Button(confirmRoom ? "Confirm arena load" : "Load or restart Warden arena", !run.Transitioning))
            {
                level = World.levels.Length - 1;
                entrance = 0;
                Load(arena, false);
            }
            var boss = run.Warden;
            if (boss == null) return;
            GUILayout.Label($"Phase {boss.Phase} · {boss.State} · {boss.Health.Current}/{boss.Health.maximum} HP");
            bool manual = GUILayout.Toggle(boss.Manual, "Manual attacks");
            if (manual != boss.Manual) Change(() => boss.Manual = manual);
            GUILayout.BeginHorizontal();
            for (int slot = 1; slot <= 3; slot++)
                if (Button($"Phase {slot}")) Change(() => boss.ForcePhase(slot));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            bossHealth = Field("Health", bossHealth);
            if (Button("Set boss health", boss.Health.Alive))
                Change(() => boss.SetTestHealth(Number(bossHealth, 1, boss.Health.maximum)));
            GUILayout.EndHorizontal();
            var attacks = boss.definition.attacks;
            attack = Pick(attacks.Select(item => item.move.ToString()).ToArray(), attack);
            if (Button("Force attack")) Change(() => boss.ForceMove(attacks[attack].move));
        }

        private void DrawDiagnostics()
        {
            GUILayout.Label($"{1f / Mathf.Max(.001f, frameSeconds):F1} FPS  ·  {frameSeconds * 1000f:F2} ms");
            GUILayout.Label($"Player  {motor.Position:F2}  ·  {motor.GetComponent<MovementVisual>().CurrentState}");
            GUILayout.Label($"Time scale  {Time.timeScale:F2}  ·  {Session}");
            if (run != null && run.Graph != null)
            {
                GUILayout.Label($"{run.LevelCode} · Run seed {run.RunSeed} · Level seed {run.Graph.Seed}");
                GUILayout.Label($"Room {run.Current.Id}  {run.Current.Template.title}  ·  {run.State.Phase}");
                GUILayout.Label($"Active enemies {Mathf.Max(0, run.State.EnemiesRemaining - run.State.PendingSpawns)}" +
                    $"  ·  Pending {run.State.PendingSpawns}  ·  Test enemies {run.TestEnemies.Count(item => item != null && item.Alive)}");
                int projectiles = FindObjectsByType<EnemyProjectile>().Length + FindObjectsByType<WeaponProjectile>().Length;
                GUILayout.Label($"Projectiles {projectiles}  ·  Hazards {FindObjectsByType<EnemyHazard>().Length}");
            }
            if (Button("Reset debug state")) ResetTools();
        }

        private void ResetTools()
        {
            if (!motor.SetFlight(false, true))
            {
                notice = "Move into open space before resetting flight.";
                return;
            }
            player.DeveloperImmune = false;
            FreezeEnemies = false;
            hitboxes.Hide();
            if (modifiedClock) GamePause.SetRunningScale(1f);
            modifiedClock = false;
            selectedSpeed = 1f;
            if (run != null && run.Practice) run.RemoveTestEnemies(false);
            if (run?.Warden != null && run.Practice) run.Warden.Manual = false;
            notice = run != null && run.Practice ? "Debug toggles reset. This run remains a practice session." : "Debug toggles reset.";
        }

        private static bool Button(string label, bool enabled = true)
        {
            var bounds = GUILayoutUtility.GetRect(new GUIContent(label), GUI.skin.button, GUILayout.Height(28));
            return MenuUi.Action(bounds, label, enabled);
        }

        private static string Field(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.ExpandWidth(false));
            value = GUILayout.TextField(value, 56);
            GUILayout.EndHorizontal();
            return value;
        }

        private static void Heading(string text)
        {
            GUILayout.Space(9);
            GUILayout.Label(text, GUI.skin.box, GUILayout.ExpandWidth(true));
        }

        private static int Pick(string[] options, int index)
        {
            if (options.Length == 0) return 0;
            index = Mathf.Clamp(index, 0, options.Length - 1);
            GUILayout.BeginHorizontal();
            if (Button("‹")) index = (index + options.Length - 1) % options.Length;
            GUILayout.Label($"{options[index]}   ({index + 1}/{options.Length})", GUILayout.ExpandWidth(true));
            if (Button("›")) index = (index + 1) % options.Length;
            GUILayout.EndHorizontal();
            return index;
        }

        private static float Slider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.ExpandWidth(false));
            value = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndHorizontal();
            return value;
        }

        private static int Number(string text, int min, int max) =>
            Mathf.Clamp(int.TryParse(text, out int value) ? value : 0, min, max);

        private static void Schematic(RoomTemplate template)
        {
            var rect = GUILayoutUtility.GetRect(428, 100, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;
            float scale = Mathf.Min(rect.width / template.size.x, rect.height / template.size.y);
            var frame = new Rect(rect.x, rect.y, template.size.x * scale, template.size.y * scale);
            AshboundUiChrome.Fill(frame, AshboundUiChrome.PanelFill);
            foreach (var piece in template.masonry.Concat(template.platforms).Concat(template.upperRoute))
            {
                Rect slab = piece.Bounds;
                var p = Pixel(slab.position);
                AshboundUiChrome.Fill(new Rect(p.x, p.y - slab.height * scale, slab.width * scale, Mathf.Max(2, slab.height * scale)),
                    piece.OneWay ? new Color(.24f, .62f, .59f) : MenuUi.Muted);
            }
            foreach (var marker in template.reinforcementMarkers) Dot(marker.position, new Color(.92f, .52f, .32f));
            foreach (var socket in template.sockets) Dot(socket.arrival, new Color(.54f, .86f, .64f));
            void Dot(Vector2 point, Color color)
            {
                Vector2 p = Pixel(point);
                AshboundUiChrome.Fill(new Rect(p.x - 2, p.y - 4, 4, 4), color);
            }
            Vector2 Pixel(Vector2 p) => new(frame.x + (p.x + template.size.x * .5f) * scale, frame.yMax - p.y * scale);
        }
    }
}
#endif
