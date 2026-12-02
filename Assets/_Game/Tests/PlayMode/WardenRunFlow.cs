using System.Collections;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Enemies;
using Ashbound.Player;
using NUnit.Framework;
using UnityEngine;

namespace Ashbound.Tests
{
    internal static class WardenRunFlow
    {
        internal static IEnumerator ClaimVictory(DungeonRun run)
        {
            var boss = run.Warden;
            var motor = run.player.GetComponent<PlayerMotor>();
            Assert.That(boss, Is.Not.Null);
            Assert.That(boss.State, Is.EqualTo(WardenState.Positioning));
            Assert.That(motor.enabled && run.player.GetComponent<PlayerControls>().enabled, Is.True);
            var gate = run.View.Doors.Single(door => door.Destination != null);
            motor.ResetAt(gate.Socket.position);
            Assert.That(gate.Locked && !run.Interact(), Is.True);
            motor.ResetAt(run.Current.Template.completionSeal);
            Assert.That(run.Interact(), Is.False);
            motor.ResetAt(run.Current.Template.reward);
            Assert.That(run.Interact(), Is.False);

            Assert.That(boss.ForceMove(WardenMove.Collapse), Is.True);
            Assert.That(boss.HostileEffects.GetComponentsInChildren<EnemyHazard>(), Has.Length.EqualTo(3));
            var owned = run.Relics.Items.Select(slot => slot.Definition.id).ToHashSet();
            Assert.That(boss.Health.Receive(new Strike(run.player, boss.Health.maximum, Vector2.zero)), Is.True);
            Assert.That(boss.State, Is.EqualTo(WardenState.Defeated));
            Assert.That(boss.HostileEffects.GetComponentsInChildren<EnemyHazard>(), Is.Empty);
            Assert.That(run.State.Cleared && !run.Completed, Is.True);
            Assert.That(run.Interact(), Is.False);
            float timeout = Time.realtimeSinceStartup + 4f;
            yield return new WaitUntil(() => run.State.BossRewardReady || Time.realtimeSinceStartup > timeout);
            Assert.That(run.State.BossRewardReady, Is.True);
            int marks = run.Marks;
            motor.ResetAt(run.Current.Template.reward);
            Assert.That(run.Interact(), Is.True);
            bool eligible = run.relicCatalog.entries.Any(item => !owned.Contains(item.id));
            Assert.That(run.Marks - marks, Is.EqualTo(run.Current.Template.marks + (eligible ? 0 : 4)));
            Assert.That(run.State.AvailableRelic != null, Is.EqualTo(eligible));
            int received = run.Marks;
            Assert.That(run.Interact(), Is.False);
            Assert.That(run.Marks, Is.EqualTo(received));

            if (run.State.AvailableRelic != null)
            {
                motor.ResetAt(run.Current.Template.completionSeal);
                Assert.That(run.Interact(), Is.False);
                Assert.That(owned.Contains(run.State.AvailableRelic.id), Is.False);
                motor.ResetAt(run.View.RelicPosition);
                Assert.That(run.Interact(), Is.True);
                Assert.That(run.State.AvailableRelic, Is.Null);
            }
            motor.ResetAt(gate.Socket.position);
            Assert.That(gate.Locked && !run.Interact(), Is.True);
            motor.ResetAt(run.Current.Template.completionSeal);
            Assert.That(run.Interact(), Is.True);
            Assert.That(run.Completed && run.Ended, Is.True);
            Assert.That(run.Relics.Items, Is.Empty);
        }
    }
}
