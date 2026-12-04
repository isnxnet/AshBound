using System;
using System.Linq;
using Ashbound.Player;
using Ashbound.Sanctuary;
using Ashbound.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashbound.Dungeon
{
    public sealed partial class DungeonRun
    {
        private string checkpointId;
        private bool checkpointDirty, practice, recorded;
        public string SaveBlockReason => !GameSession.Enabled || practice ? "Saving is available in a normal run." :
            Ended ? "This run has ended." : Transitioning || reloading ? "Wait for the room to finish loading." :
            StationOpen ? "Close the station panel first." :
            view == null || World == null ? "The dungeon is still loading." :
            Warden != null ? "Suspending is unavailable in the Warden’s chamber." :
            State.Locked ? "Finish the encounter before suspending." : null;

        public bool SaveCheckpoint(out string failure)
        {
            failure = SaveBlockReason;
            if (failure != null) return false;
            var loadout = StartingLoadout.Selected;
            var feet = motor.Position;
            var template = Current.Template;
            if (!RoomGeometry.Support(template, feet, 0.75f, out _) ||
                !RoomGeometry.Clear(template, RoomGeometry.Body(feet, new Vector2(.75f, 1.48f))))
                feet = template.startingPosition;
            var save = new SuspendedRun
            {
                id = checkpointId, seed = RunSeed, world = World.number, level = LevelIndex,
                levelSeed = Graph.Seed, layout = SuspendedRun.LayoutOf(Graph), room = Current.Id, feet = feet,
                character = loadout.Character?.id ?? GameSession.Catalog.characters[0].id,
                firstWeapon = Equipment.GetSlot(0)?.id, secondWeapon = Equipment.GetSlot(1)?.id,
                activeSlot = Equipment.ActiveSlot, maxHealth = player.maximum, health = player.Current,
                marks = Marks, elapsed = Elapsed, levels = LevelsCompleted, cleared = EncountersCleared,
                kills = EnemiesDefeated, earned = MarksEarned, spent = MarksSpent, collected = RelicsAcquired,
                upgraded = RelicsUpgraded, purchases = Purchases,
                relics = Relics.Items.Select(slot => new SuspendedRun.RelicSave
                {
                    id = slot.Definition.id, upgraded = slot.IsUpgraded, cooldown = Mathf.Max(0, slot.NextProc - Time.time)
                }).ToArray(),
                rooms = Graph.Rooms.Select(node => SaveRoom(StateFor(node))).ToArray()
            };
            if (!GameSession.WriteCheckpoint(save, out failure)) return false;
            checkpointDirty = false;
            return true;
        }

        private static SuspendedRun.RoomSave SaveRoom(RoomRuntimeState state) => new()
        {
            visited = state.Visited, cleared = state.Cleared, used = state.StationUsed, opened = state.RewardCollected,
            claimed = state.RelicClaimed, relic = state.GeneratedRelic?.id, droppedWeapon = state.DroppedWeapon?.id,
            chest = SuspendedRun.RewardSave.From(state.Bonus),
            stock = state.Stock.Select(item => new SuspendedRun.OfferSave
            {
                id = item.Id, price = item.Price, sold = item.Sold, reward = SuspendedRun.RewardSave.From(item.Reward)
            }).ToArray()
        };

        private void RestoreCheckpoint(SuspendedRun saved)
        {
            var catalog = GameSession.Catalog;
            var loadout = new StartingLoadout(catalog.Character(saved.character), catalog.Weapon(saved.firstWeapon));
            loadout.Select();
            loadout.Apply(player);
            RunSeed = saved.seed;
            checkpointId = saved.id;
            World = initialWorld;
            LevelIndex = saved.level;
            Marks = saved.marks;
            Elapsed = saved.elapsed;
            LevelsCompleted = saved.levels;
            EncountersCleared = saved.cleared;
            EnemiesDefeated = saved.kills;
            MarksEarned = saved.earned;
            MarksSpent = saved.spent;
            RelicsAcquired = saved.collected;
            RelicsUpgraded = saved.upgraded;
            Purchases = saved.purchases;
            Equipment.Restore(catalog.Weapon(saved.firstWeapon), catalog.Weapon(saved.secondWeapon), saved.activeSlot);
            Relics.BeginRun(saved.seed);
            foreach (var item in saved.relics)
            {
                var definition = catalog.Relic(item.id);
                Relics.Acquire(definition);
                if (item.upgraded) Relics.TryUpgrade(definition);
                Relics.Items[^1].NextProc = Time.time + item.cooldown;
            }
            player.RestoreHealth(saved.health, saved.maxHealth);
            var graph = World.Generate(saved.seed, saved.level);
            var states = saved.rooms.Select((snapshot, index) => new RoomRuntimeState
            {
                Visited = snapshot.visited, EncounterStarted = snapshot.cleared, StationUsed = snapshot.used,
                RewardCollected = snapshot.opened, RelicClaimed = snapshot.claimed,
                GeneratedRelic = catalog.Relic(snapshot.relic), DroppedWeapon = catalog.Weapon(snapshot.droppedWeapon),
                Bonus = snapshot.chest.Restore(catalog),
                Stock = snapshot.stock.Select(item => new MerchantOffer(item.id, item.reward.Restore(catalog), item.price)
                    { Sold = item.sold }).ToArray(),
                PlannedSpawns = snapshot.visited ? null : EncounterPlanner.Plan(graph.Rooms[index], graph.Seed, World.enemies)
            }).ToArray();
            floor = new DungeonLevelState(graph, states);
            var room = graph.Rooms[saved.room];
            Load(room, null);
            if (RoomGeometry.Support(room.Template, saved.feet, .75f, out _) &&
                RoomGeometry.Clear(room.Template, RoomGeometry.Body(saved.feet, new Vector2(.75f, 1.48f))))
                motor.ResetAt(saved.feet + Vector2.up * .025f);
            cameraRig.Snap();
            view.ApplyState(State);
            checkpointDirty = false;
        }

        private void ScheduleCheckpoint()
        {
            if (GameSession.Enabled && !practice) checkpointDirty = true;
        }

        private void ProcessCheckpoint()
        {
            if (!checkpointDirty || SaveBlockReason != null) return;
            checkpointDirty = false;
            if (!SaveCheckpoint(out string failure)) Debug.LogWarning($"Ashbound checkpoint: {failure}");
        }

        private void OnPlayerDied() => FinalizeCheckpoint(false);

        private void FinalizeCheckpoint(bool victory)
        {
            if (recorded || practice || !GameSession.Enabled || checkpointId == null) return;
            recorded = true;
            checkpointDirty = false;
            if (!GameSession.CloseCheckpoint(checkpointId, out string failure))
                Debug.LogWarning($"Ashbound could not close its checkpoint: {failure}");
            GameSession.RecordResult(victory, EnemiesDefeated, EncountersCleared, Elapsed);
        }

        public bool GoToTitle(bool abandon, out string failure)
        {
            failure = null;
            if (reloading || Transitioning) return false;
            if (!practice && !Ended && !abandon && !SaveCheckpoint(out failure)) return false;
            if (!Ended && abandon && GameSession.Enabled && !practice &&
                !GameSession.CloseCheckpoint(checkpointId, out failure)) return false;
            reloading = true;
            GamePause.Close();
            FreezePlayer();
            SceneManager.LoadSceneAsync("MainMenu");
            return true;
        }

        private void OnDestroy()
        {
            if (player != null) player.Died -= OnPlayerDied;
        }
    }
}
