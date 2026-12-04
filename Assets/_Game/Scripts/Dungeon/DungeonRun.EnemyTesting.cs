#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Enemies;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public sealed partial class DungeonRun
    {
        private readonly List<CombatHealth> testEnemies = new();
        internal IReadOnlyList<CombatHealth> TestEnemies => testEnemies;
        internal enum Placement { Nearby, Cursor, Marker, Random }

        internal EnemyMarker[] TestMarkers(EnemyDefinition enemy) =>
            Current.Template.reinforcementMarkers.Where(marker =>
                enemy.Flying == (marker.role == SpawnRole.Air) &&
                RoomGeometry.Clear(Current.Template, RoomGeometry.Body(marker.position, enemy.bodySize)) &&
                EncounterPlanner.Fits(Current, enemy, marker.position)).ToArray();

        internal int SpawnTestEnemies(EnemyDefinition enemy, Placement placement, Vector2 point,
            int quantity, int markerIndex, bool delay)
        {
            if (view == null || Transitioning || Ended || Warden != null ||
                enemy == null || testEnemies.Count(item => item != null) >= 24) return 0;
            testEnemies.RemoveAll(item => item == null);
            var candidates = TestMarkers(enemy).Select(marker => marker.position).ToList();
            if (placement == Placement.Marker)
            {
                if (markerIndex >= candidates.Count) return 0;
                point = candidates[markerIndex];
            }
            else if (placement == Placement.Nearby)
                point = motor.Position + new Vector2(motor.Facing * 2.8f, enemy.Flying ? 2.4f : 0f);

            var template = Current.Template;
            if (placement != Placement.Marker)
            {
                if (enemy.Flying)
                {
                    candidates.Add(point);
                    for (float y = 1.6f; y < template.size.y - enemy.bodySize.y; y += 1.75f)
                        for (float x = template.Interior.xMin + 1.5f; x < template.Interior.xMax - 1.5f; x += 1.75f)
                            candidates.Add(new Vector2(x, y));
                }
                else
                {
                    candidates.AddRange(RoomGeometry.StandingSamples(template, enemy.bodySize + Vector2.right * .35f, 1.1f)
                        .Where(p => p.y < .13f || RoomGeometry.Support(template, p, enemy.bodySize.x + .28f, out var surface) &&
                            (!template.upperRoute.Contains(surface) || Current.Neighbors.ContainsKey(DoorSide.Up) ||
                             template.upperRoute.Length > 2))
                        .Select(p => p + Vector2.up * .045f));
                }
            }

            var random = new System.Random(unchecked(RunSeed ^ Time.frameCount));
            var positions = new List<Vector2>();
            int limit = Mathf.Clamp(quantity, 1, Mathf.Min(8, 24 - testEnemies.Count));
            foreach (var at in placement == Placement.Random ? candidates.OrderBy(_ => random.Next()) :
                candidates.OrderBy(p => (p - point).sqrMagnitude))
            {
                if (positions.Count >= limit) break;
                if (!RoomGeometry.Clear(template, RoomGeometry.Body(at, enemy.bodySize)) ||
                    !EncounterPlanner.Fits(Current, enemy, at) ||
                    Vector2.Distance(at, motor.Position) < 1.15f ||
                    (placement == Placement.Cursor && Vector2.Distance(at, point) > 3f) ||
                    positions.Any(p => Vector2.Distance(p, at) < enemy.bodySize.x + .42f) ||
                    testEnemies.Any(item => item.Alive && Vector2.Distance(item.transform.position, at) < enemy.bodySize.x + .42f))
                    continue;
                positions.Add(at);
            }
            if (positions.Count == 0) return 0;

            BeginPractice();
            var group = new GameObject("Test enemies").transform;
            group.SetParent(view.transform, false);
            group.gameObject.SetActive(false);
            var pressure = new EncounterPressure();
            var batch = positions.Select(at => RoomEncounter.Spawn(enemy.prefab, at, group, player, effects, pressure,
                template.Interior, random, view.WalkwayColliders)).ToArray();
            testEnemies.AddRange(batch);
            StartCoroutine(PresentTestEnemies(view, group, batch, delay ? SpawnWarning : 0f));
            return batch.Length;
        }

        private static IEnumerator PresentTestEnemies(DungeonRoomView room, Transform group, CombatHealth[] batch, float delay)
        {
            if (group == null) yield break;
            yield return EnemyArrival.Materialize(room, group, batch, delay);
        }

        internal void RemoveTestEnemies(bool defeat)
        {
            foreach (var item in testEnemies)
            {
                if (item == null) continue;
                if (defeat && item.gameObject.activeInHierarchy && item.Alive) item.DeveloperDamage(item.Current);
                else
                {
                    item.gameObject.SetActive(false);
                    Destroy(item.gameObject);
                }
            }
            testEnemies.Clear();
            if (!defeat && view != null)
            {
                foreach (Transform child in view.transform)
                    if (child.name == "Test enemies")
                    {
                        child.gameObject.SetActive(false);
                        Destroy(child.gameObject);
                    }
            }
        }
    }
}
#endif
