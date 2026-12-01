using System;
using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public static class RoomEncounter
    {
        public static void Prepare(DungeonRoomView view, RoomRuntimeState state, PrisonGuard prefab,
            CombatHealth target, CombatFeedback effects, int seed, Action cleared)
        {
            if (view.Node.Kind != RoomKind.Combat || state.EncounterStarted)
                return;

            state.EncounterStarted = true;
            var points = view.Node.Template.guards;
            state.EnemiesRemaining = points.Length;
            var variation = new System.Random(unchecked(seed * 397 ^ view.Node.Id));
            foreach (var point in points)
            {
                var guard = UnityEngine.Object.Instantiate(prefab, point, Quaternion.identity, view.GuardRoot);
                guard.target = target;
                guard.effects = effects;
                guard.ConfigureVariation(1f + (float)(variation.NextDouble() - 0.5) * 0.12f,
                    (float)(variation.NextDouble() - 0.5) * 0.045f, 0, variation.Next(2) == 0 ? -1 : 1);
                guard.GetComponent<CombatHealth>().Died += OnEnemyDied;
            }
            void OnEnemyDied()
            {
                state.EnemiesRemaining--;
                if (state.Cleared) cleared();
            }
        }
    }
}
