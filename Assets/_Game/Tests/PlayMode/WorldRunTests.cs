using System.Collections;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Enemies;
using Ashbound.Player;
using Ashbound.Sanctuary;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Ashbound.Tests
{
    public sealed class WorldRunTests
    {
        private DungeonRun run;

        [UnitySetUp]
        public IEnumerator Open()
        {
            yield return SceneManager.LoadSceneAsync(SanctuaryHall.SceneName);
            SanctuaryHall hall = null;
            yield return LevelRunFlow.Until(() => (hall = Object.FindAnyObjectByType<SanctuaryHall>()) != null && hall.Ready && hall.Motor.enabled);
            hall.Motor.ResetAt(hall.stations.Find("Dungeon gate").position);
            Assert.That(hall.TryInteract(), Is.True);
            yield return Bind();
        }

        [UnityTest]
        public IEnumerator FiveLevelsPreserveTheBuildAndOnlyTheWardenCanEndTheRun()
        {
            var player = run.player;
            var inventory = run.Relics;
            var equipment = run.Equipment;
            var second = run.World.merchandise.First(weapon => weapon != run.EquippedWeapon);
            Assert.That(equipment.TryCollect(second, out var dropped), Is.True);
            Assert.That(dropped, Is.Null);
            Assert.That(equipment.Switch(1), Is.True);
            var iron = run.relicCatalog.entries.Single(relic => relic.id == "iron-soul");
            Assert.That(inventory.Acquire(iron), Is.True);
            Assert.That(inventory.TryUpgrade(iron), Is.True);
            Assert.That(player.maximum, Is.EqualTo(7));
            int seed = run.RunSeed;
            var ordinary = run.World.enemies.First().prefab;
            var source = Object.Instantiate(ordinary, new Vector2(50, 28), Quaternion.identity);
            try { Assert.That(player.Receive(new Strike(source, 2, Vector2.zero)), Is.True); }
            finally { Object.Destroy(source.gameObject); }
            player.Protect(600f);
            yield return LevelRunFlow.Until(() => Time.timeScale > 0f);

            for (int level = 0; level < 4; level++)
            {
                Assert.That(run.LevelCode, Is.EqualTo($"1-{level + 1}"));
                Assert.That(run.Warden, Is.Null);
                yield return LevelRunFlow.Reach(run, run.Graph.Destination);
                int before = run.Marks;
                int killed = run.EnemiesDefeated;
                var stale = run.Graph.Start;
                yield return LevelRunFlow.Descend(run);
                Assert.That(run.player, Is.SameAs(player));
                Assert.That(run.Relics, Is.SameAs(inventory));
                Assert.That(run.Equipment, Is.SameAs(equipment));
                Assert.That(run.EquippedWeapon, Is.SameAs(second));
                Assert.That(run.Equipment.ActiveSlot, Is.EqualTo(1));
                Assert.That(run.Equipment.GetSlot(0), Is.Not.Null);
                Assert.That(run.Relics.Items.Single().IsUpgraded, Is.True);
                Assert.That(player.Current, Is.EqualTo(5));
                Assert.That(player.maximum, Is.EqualTo(7));
                Assert.That(run.RunSeed, Is.EqualTo(seed));
                Assert.That(run.Marks, Is.EqualTo(before));
                Assert.That(run.EnemiesDefeated, Is.EqualTo(killed));
                Assert.That(run.LevelsCompleted, Is.EqualTo(level + 1));
                Assert.Throws<System.ArgumentException>(() => run.StateFor(stale));
            }
            Assert.That(run.LevelCode, Is.EqualTo("1-5"));
            yield return LevelRunFlow.Reach(run, run.Graph.Destination);
            yield return WardenRunFlow.ClaimVictory(run);
            Assert.That(run.LevelIndex, Is.EqualTo(4));
            Assert.That(run.LevelsCompleted, Is.EqualTo(5));
            Assert.That(run.BossDefeated && run.Completed, Is.True);
            Assert.That(run.ReturnToHall(), Is.True);
            SanctuaryHall hall = null;
            yield return LevelRunFlow.Until(() => (hall = Object.FindAnyObjectByType<SanctuaryHall>()) != null && hall.Ready && hall.Motor.enabled);
            hall.Motor.ResetAt(hall.stations.Find("Dungeon gate").position);
            Assert.That(hall.TryInteract(), Is.True);
            yield return Bind();
            Assert.That(run.LevelCode, Is.EqualTo("1-1"));
            Assert.That(run.Relics.Items, Is.Empty);
            Assert.That(run.Equipment.Full, Is.False);
            Assert.That(run.Marks, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ShopStockAndPurchasedEquipmentSurviveBacktracking()
        {
            yield return StartWith(RoomKind.Merchant);
            var shop = run.Graph.Rooms.Single(room => room.Kind == RoomKind.Merchant);
            yield return LevelRunFlow.Reach(run, shop);
            LevelRunFlow.Place(run, shop.Template.reward);
            Assert.That(run.Interact(), Is.True);
            var stock = run.State.Stock;
            Assert.That(stock.Length, Is.InRange(3, 4));
            Assert.That(stock.Select(offer => offer.Id).Distinct().Count(), Is.EqualTo(stock.Length));
            int weaponIndex = System.Array.FindIndex(stock, item => item.Reward.Kind == LootKind.Weapon);
            Assert.That(weaponIndex, Is.GreaterThanOrEqualTo(0));
            var bought = stock[weaponIndex];
            run.DebugSetMarks(0);
            Assert.That(run.TryBuy(weaponIndex), Is.False);
            Assert.That(bought.Sold, Is.False);
            run.DebugSetMarks(100);
            int balance = run.Marks;
            Assert.That(run.TryBuy(weaponIndex), Is.True);
            Assert.That(run.TryBuy(weaponIndex), Is.False);
            Assert.That(run.Marks, Is.EqualTo(balance - bought.Price));
            Assert.That(run.MarksSpent, Is.EqualTo(bought.Price));
            Assert.That(run.State.DroppedWeapon, Is.SameAs(bought.Reward.Weapon));
            Assert.That(run.TryBuy(0), Is.False, "Full health must not consume a tonic.");
            run.CloseStation();
            var neighbor = shop.Neighbors.Values.Single();
            yield return LevelRunFlow.Reach(run, neighbor);
            yield return LevelRunFlow.Reach(run, shop);
            Assert.That(run.State.Stock, Is.SameAs(stock));
            Assert.That(stock[weaponIndex].Sold, Is.True);
            LevelRunFlow.Place(run, run.View.PickupPosition);
            Assert.That(run.Interact(), Is.True);
            Assert.That(run.Equipment.GetSlot(1), Is.SameAs(bought.Reward.Weapon));
            Assert.That(run.State.DroppedWeapon, Is.Null);
            Assert.That(run.View.GetComponentsInChildren<Hurtbox>(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ForgeAndShrineEachAllowOneSuccessfulUse()
        {
            int seed = Enumerable.Range(0, 250).First(value =>
            {
                var rooms = run.Preview(value, 1).Rooms;
                return rooms.Any(room => room.Kind == RoomKind.Forge) && rooms.Any(room => room.Kind == RoomKind.Rest);
            });
            Assert.That(run.DebugStartAt(seed, 1), Is.True);
            yield return LevelRunFlow.Until(() => run == null);
            yield return Bind();
            var shrine = run.Graph.Rooms.Single(room => room.Kind == RoomKind.Rest);
            var forge = run.Graph.Rooms.Single(room => room.Kind == RoomKind.Forge);
            var iron = run.relicCatalog.entries.Single(relic => relic.id == "iron-soul");
            yield return LevelRunFlow.Reach(run, forge);
            LevelRunFlow.Place(run, forge.Template.reward);
            Assert.That(run.Interact(), Is.True);
            Assert.That(run.TryForge(iron), Is.False);
            Assert.That(run.State.StationUsed, Is.False);
            Assert.That(run.Relics.Acquire(iron), Is.True);
            run.DebugSetMarks(0);
            Assert.That(run.TryForge(iron), Is.False);
            Assert.That(run.State.StationUsed, Is.False);
            run.DebugSetMarks(100);
            Assert.That(run.TryForge(iron), Is.True);
            Assert.That(run.TryForge(iron), Is.False);
            Assert.That(run.Marks, Is.EqualTo(100 - iron.upgradePrice));
            Assert.That(run.player.maximum, Is.EqualTo(7));
            Assert.That(run.Relics.Items.Single().IsUpgraded, Is.True);

            yield return LevelRunFlow.Reach(run, shrine);
            LevelRunFlow.Place(run, shrine.Template.reward);
            Assert.That(run.Interact(), Is.False);
            Assert.That(run.State.StationUsed, Is.False);
            var enemy = Object.Instantiate(run.World.enemies.First().prefab, new Vector2(50, 28), Quaternion.identity);
            try { Assert.That(run.player.Receive(new Strike(enemy, 3, Vector2.zero)), Is.True); }
            finally { Object.Destroy(enemy.gameObject); }
            LevelRunFlow.Place(run, shrine.Template.reward);
            yield return LevelRunFlow.Until(() => Time.timeScale > 0f);
            Assert.That(run.Interact(), Is.True);
            Assert.That(run.player.Current, Is.EqualTo(6));
            Assert.That(run.Interact(), Is.False);
            yield return LevelRunFlow.Reach(run, forge);
            Assert.That(run.State.StationUsed, Is.True);
            yield return LevelRunFlow.Reach(run, shrine);
            Assert.That(run.State.StationUsed, Is.True);
        }

        [UnityTest]
        public IEnumerator DeathOnEveryLevelEndsTheRunWithoutDescending()
        {
            for (int level = 0; level < 5; level++)
            {
                Assert.That(run.DebugStartAt(81, level), Is.True);
                yield return LevelRunFlow.Until(() => run == null);
                yield return Bind();
                Assert.That(run.LevelIndex, Is.EqualTo(level));
                var first = run.Current.Neighbors.Values.Single();
                var gate = run.View.Doors.Single(door => door.Destination == first);
                LevelRunFlow.Place(run, gate.Socket.position);
                Assert.That(run.Interact(), Is.True);
                yield return LevelRunFlow.Until(() => run.Current == first && !run.Transitioning && run.State.PendingSpawns == 0);
                var actor = run.View.GuardRoot.GetComponentsInChildren<CombatHealth>().First();
                Assert.That(run.player.Receive(new Strike(actor, 100, Vector2.zero)), Is.True);
                Assert.That(run.Ended && !run.Completed, Is.True);
                Assert.That(run.LevelIndex, Is.EqualTo(level));
                Assert.That(run.Interact(), Is.False);
            }
        }

        private IEnumerator Bind()
        {
            yield return LevelRunFlow.Until(() => (run = Object.FindAnyObjectByType<DungeonRun>()) != null &&
                run.View != null && !run.Transitioning);
        }

        private IEnumerator StartWith(RoomKind kind)
        {
            int seed = Enumerable.Range(0, 50).First(value => run.Preview(value).Rooms.Any(room => room.Kind == kind));
            run.Restart(seed);
            yield return LevelRunFlow.Until(() => run == null);
            yield return Bind();
        }
    }
}
