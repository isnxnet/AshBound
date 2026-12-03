using System;
using Ashbound.Combat;
using Ashbound.Enemies;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public static class RoomEncounter
    {
        public static int Budget(int fight) => fight <= 2 ? 4 : fight == 3 ? 6 : 8;

        public static EncounterDefinition Select(DungeonNode node, int seed)
        {
            if (node.Kind != RoomKind.Combat || node.EncounterDepth == 1) return null;
            int budget = Budget(node.EncounterDepth);
            int options = 0;
            foreach (var item in node.Template.encounters)
                if (Eligible(item)) options++;

            var random = new System.Random(unchecked(seed * 104729 ^ node.Id * 12289 ^ 0x735B));
            int index = random.Next(options * 2 + 1) - 1;
            if (index < 0) return null;
            index /= 2;
            foreach (var item in node.Template.encounters)
                if (Eligible(item) && index-- == 0) return item;
            return null;

            bool Eligible(EncounterDefinition item) => item != null && item.firstFight <= node.EncounterDepth && item.Cost <= budget;
        }

        public static void Prepare(DungeonRoomView view, RoomRuntimeState state, PrisonGuard prefab,
            CombatHealth target, CombatFeedback effects, int seed, Action cleared, Action<int> defeated = null)
        {
            if (view.Node.Kind != RoomKind.Combat || state.EncounterStarted) return;

            state.EncounterStarted = true;
            if (state.PlannedSpawns == null) state.Encounter = Select(view.Node, seed);
            var variation = new System.Random(unchecked(seed * 397 ^ view.Node.Id));
            var pressure = new EncounterPressure();
            var template = view.Node.Template;
            Rect room = new(-template.size.x * 0.5f, 0f, template.size.x, template.size.y);
            var spawns = state.PlannedSpawns ?? state.Encounter?.spawns;
            if (spawns != null)
            {
                foreach (var spawn in spawns)
                {
                    var enemy = Spawn(spawn.enemy.prefab, spawn.position, view.GuardRoot, target, effects, pressure, room,
                        variation, view.WalkwayColliders);
                    Register(enemy, spawn.enemy.Heavy ? 3 : 1);
                }
            }
            else
            {
                int count = Mathf.Min(template.guards.Length, Budget(view.Node.EncounterDepth) / 2);
                for (int i = 0; i < count; i++)
                    Register(Spawn(prefab.GetComponent<CombatHealth>(), template.guards[i], view.GuardRoot,
                        target, effects, pressure, room, variation), 1);
            }

            void Register(CombatHealth enemy, int marks)
            {
                state.EnemiesRemaining++;
                view.LivingEnemies.Add(enemy);
                enemy.Died += () =>
                {
                    state.EnemiesRemaining--;
                    view.LivingEnemies.Remove(enemy);
                    defeated?.Invoke(marks);
                    if (state.Cleared) cleared();
                };
            }
        }

        public static CombatHealth Spawn(CombatHealth prefab, Vector2 location, Transform root, CombatHealth target,
            CombatFeedback effects, EncounterPressure pressure, Rect room, System.Random variation,
            System.Collections.Generic.IReadOnlyList<BoxCollider2D> walkways = null)
        {
            var enemy = UnityEngine.Object.Instantiate(prefab, location, Quaternion.identity, root);
            pressure.Register(enemy);
            if (enemy.TryGetComponent<PrisonGuard>(out var guard))
            {
                guard.target = target;
                guard.effects = effects;
                guard.ConfigureRoom(room);
                guard.ConfigureVariation(1f + (float)(variation.NextDouble() - 0.5) * 0.12f,
                    (float)(variation.NextDouble() - 0.5) * 0.045f, 0, variation.Next(2) == 0 ? -1 : 1);
            }
            else if (enemy.TryGetComponent<EnemyActor>(out var actor))
                actor.Configure(target, effects, pressure, room, (float)variation.NextDouble() * 0.28f, walkways);
            return enemy;
        }
    }
}
