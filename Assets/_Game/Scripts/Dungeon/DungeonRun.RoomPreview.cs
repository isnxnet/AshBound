#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public sealed partial class DungeonRun
    {
        public bool PreviewRoom(RoomTemplate template, int seed, int level, DoorSide arrival, bool showSurfaces)
        {
            if (!Application.isPlaying || World == null || Transitioning || Ended || StationOpen ||
                template == null || !template.Supports(arrival) || level < 0 || level >= World.levels.Length) return false;

            var graph = World.Generate(seed, level);
            var room = graph.Rooms.FirstOrDefault(node => node.Kind == template.kind &&
                node.Neighbors.Keys.All(template.Supports));
            if (room == null) return false;
            room.Template = template;
            BeginPractice();
            StartCoroutine(ReplacePreview(graph, room, seed, level, arrival, false, true, false, showSurfaces));
            return true;
        }

        internal bool Practice => practice;
        internal float SpawnWarning => enemySpawnWarning;

        internal void BeginPractice()
        {
            if (practice) return;
            if (SaveBlockReason == null) SaveCheckpoint(out _);
            practice = true;
            checkpointDirty = false;
        }

        internal static void OpenPracticeFromHall()
        {
            nextPractice = true;
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("DungeonRun");
        }

        internal bool TestRoom(RoomTemplate template, int seed, int level, DoorSide arrival,
            bool empty, bool lockGates, int depth, out string failure)
        {
            failure = null;
            if (view == null || Transitioning || reloading || StationOpen || World == null ||
                template == null || !template.Supports(arrival) || level < 0 || level >= World.levels.Length)
            {
                failure = "Wait for gameplay to resume and select a supported entrance.";
                return false;
            }

            var profile = World.levels[level];
            int levelSeed = DungeonSeed.Mix(seed, World.number, level + 1);
            var selected = new DungeonNode(0, Vector2Int.zero, template.kind)
            {
                Template = template, Level = profile, EncounterDepth = depth,
                CosmeticSeed = DungeonSeed.Mix(levelSeed, 0, 341), OnMainRoute = true
            };
            var nodes = new List<DungeonNode> { selected };
            foreach (var socket in template.sockets)
            {
                var opposite = DoorSides.Opposite(socket.side);
                var safe = World.rooms.FirstOrDefault(room => room.kind == RoomKind.Start && room.Supports(opposite));
                if (safe == null) continue;
                var neighbor = new DungeonNode(nodes.Count, DoorSides.Offset(socket.side), RoomKind.Start)
                {
                    Template = safe, Level = profile, CosmeticSeed = DungeonSeed.Mix(levelSeed, nodes.Count, 341)
                };
                neighbor.Connect(selected);
                nodes.Add(neighbor);
            }
            if (!empty && template.kind == RoomKind.Combat)
            {
                try { EncounterPlanner.Plan(selected, levelSeed, World.enemies); }
                catch (InvalidOperationException ex)
                {
                    failure = ex.Message;
                    return false;
                }
            }

            BeginPractice();
            StartCoroutine(ReplacePreview(new DungeonGraph(levelSeed, nodes, isRoomTest: true), selected, seed, level, arrival,
                empty, lockGates, true, false));
            return true;
        }

        private IEnumerator ReplacePreview(DungeonGraph preview, DungeonNode selected, int seed, int level,
            DoorSide arrival, bool empty, bool lockGates, bool standalone, bool showSurfaces)
        {
            Warden?.Stop();
            yield return Travel(selected, arrival, () =>
            {
                Warden = null;
                BossDefeated = Completed = false;
                if (!player.Alive) player.InitializeStartingHealth(player.maximum);
                if (!Relics.ActiveRun) Relics.BeginRun(seed);
                RunSeed = seed;
                SetFloor(World, level, preview, !standalone, empty ? selected : null);
                var state = StateFor(selected);
                state.PreviewEmpty = empty;
                state.DoorsUnlocked = !lockGates && selected.Template.warden == null;
            });
#if UNITY_EDITOR
            view.DebugSurfaces = showSurfaces;
#endif
        }

        internal void SetTestMarks(int value) => Marks = Mathf.Clamp(value, 0, 999999);

        internal bool DropTestWeapon(Combat.WeaponDefinition weapon)
        {
            if (view == null || Transitioning || State.DroppedWeapon != null) return false;
            State.DroppedWeapon = weapon;
            view.ApplyState(State);
            return true;
        }

        internal void FinishTestEncounter()
        {
            if (view == null || Transitioning || State.PendingSpawns > 0 || Warden != null) return;
            foreach (var enemy in view.LivingEnemies.ToArray())
                if (enemy != null && enemy.Alive) enemy.DeveloperDamage(enemy.Current);
        }
    }
}
#endif
