using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public sealed partial class DungeonRun
    {
        private void SetFloor(WorldDefinition world, int index, DungeonGraph graph, bool validate = true, DungeonNode emptyRoom = null)
        {
            if (validate) DungeonValidation.Validate(graph);
            var owned = Relics.Items.Select(slot => slot.Definition.id);
            var rewards = RunRewards.Prepare(graph, Equipment.GetSlot(0), relicCatalog, world, owned, Equipment.GetSlot(1), emptyRoom);
            World = world;
            LevelIndex = index;
            floor = new DungeonLevelState(graph, rewards);
        }

        private bool ExitInReach() => World != null && Current.Kind == RoomKind.Exit &&
            LevelIndex + 1 < World.levels.Length && InStationRange();

        private bool Descend(WorldDefinition world, int index)
        {
            DungeonGraph next;
            try { next = world.Generate(RunSeed, index); }
            catch (InvalidOperationException failure)
            {
                Debug.LogException(failure);
                Announce("The descent could not open");
                return false;
            }
            StartCoroutine(AdvanceLevel(world, index, next));
            return true;
        }

        private IEnumerator AdvanceLevel(WorldDefinition world, int index, DungeonGraph graph)
        {
            Transitioning = true;
            FreezePlayer();
            Warden?.Stop();
            effects.Play(world.descend, 1f, 0.65f);
            yield return Curtain(1f);
            view.gameObject.SetActive(false);
            Destroy(view.gameObject);
            Warden = null;
            BossDefeated = false;
            AcquiredRelic = null;
            LevelsCompleted++;
            SetFloor(world, index, graph);
            Load(graph.Start, null);
            ShowLevelTitle();
            yield return Curtain(0f);
            RestorePlayer();
            Transitioning = false;
        }

        private void ShowLevelTitle()
        {
            if (World == null) return;
            LevelTitleUntil = Time.unscaledTime + 1.55f;
        }

        public bool DebugStartAt(int runSeed, int index)
        {
            if (!Debug.isDebugBuild || initialWorld == null || index < 0 || index >= initialWorld.levels.Length ||
                Transitioning || reloading) return false;
            nextDebugLevel = index;
            nextPractice = true;
            Restart(runSeed);
            return true;
        }

        public bool DebugWarp(int roomId)
        {
            if (!Debug.isDebugBuild || Ended || Transitioning || StationOpen || reloading ||
                State.Locked || Warden != null || roomId < 0 || roomId >= Graph.Rooms.Count ||
                Current.Id == roomId) return false;
            practice = true;
            var room = Graph.Rooms[roomId];
            StartCoroutine(Travel(room, room.Neighbors.Keys.First()));
            return true;
        }
    }
}
