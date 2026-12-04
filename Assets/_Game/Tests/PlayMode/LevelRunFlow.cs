using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Player;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ashbound.Tests
{
    internal static class LevelRunFlow
    {
        internal static IEnumerator Descend(DungeonRun run)
        {
            var old = run.View;
            var graph = run.Graph;
            int index = run.LevelIndex;
            Assert.That(run.Current.Kind, Is.EqualTo(RoomKind.Exit));
            Assert.That(run.Warden, Is.Null);
            Assert.That(run.Completed, Is.False);
            Place(run, run.Current.Template.reward);
            Assert.That(run.InteractionPrompt(), Does.Contain(run.World.Code(index + 1)));
            Assert.That(run.Interact(), Is.True);
            Assert.That(run.Interact(), Is.False);
            yield return Until(() => run.LevelIndex == index + 1 && !run.Transitioning);
            Assert.That(old == null, Is.True);
            Assert.That(run.Current, Is.SameAs(run.Graph.Start));
            Assert.That(run.Graph, Is.Not.SameAs(graph));
            Assert.That(run.Graph.Rooms.Count(run.Discovered), Is.EqualTo(2));
            Assert.That(run.player.GetComponent<PlayerControls>().enabled, Is.True);
            Assert.That(Object.FindObjectsByType<Camera>(), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsByType<DungeonRoomView>(), Has.Length.EqualTo(1));
        }

        internal static IEnumerator Reach(DungeonRun run, DungeonNode destination)
        {
            var from = new Dictionary<DungeonNode, DungeonNode> { [run.Current] = null };
            var frontier = new Queue<DungeonNode>();
            frontier.Enqueue(run.Current);
            while (frontier.TryDequeue(out var room))
                foreach (var next in room.Neighbors.Values)
                    if (from.TryAdd(next, room)) frontier.Enqueue(next);
            var path = new Stack<DungeonNode>();
            for (var room = destination; from[room] != null; room = from[room]) path.Push(room);
            run.fadeSeconds = 0.03f;
            foreach (var next in path)
            {
                var door = run.View.Doors.Single(item => item.Destination == next);
                Place(run, door.Socket.position);
                Assert.That(run.Interact(), Is.True, $"Gate from {run.Current.Template.title} to {next.Template.title}.");
                yield return Until(() => run.Current == next && !run.Transitioning && run.State.PendingSpawns == 0);
                foreach (var opponent in run.View.GuardRoot.GetComponentsInChildren<CombatHealth>())
                    if (opponent.Alive) Assert.That(opponent.Receive(new Strike(run.player, 100, Vector2.zero)), Is.True);
            }
        }

        internal static void Place(DungeonRun run, Vector2 point) => run.player.GetComponent<PlayerMotor>().ResetAt(point);

        internal static IEnumerator Until(Func<bool> condition)
        {
            float limit = Time.realtimeSinceStartup + 8f;
            while (!condition() && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(condition(), Is.True);
        }
    }
}
