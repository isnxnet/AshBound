using System;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Enemies;
using Ashbound.Relics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashbound.Editor
{
    public static class BalanceSetup
    {
        [MenuItem("Ashbound/Apply Gameplay Balance")]
        public static void Apply()
        {
            var previous = EditorSceneManager.GetSceneManagerSetup();
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(ProgressionSetup.WorldPath);
                ProgressionSetup.ConfigureChestLoot(world);

                var sword = world.merchandise.Single(weapon => weapon.style == WeaponStyle.FastMelee);
                sword.reach = 1.95f;
                sword.finisherReachBonus = 0;
                EditorUtility.SetDirty(sword);

                var relic = AssetDatabase.LoadAssetAtPath<RelicCatalog>(RelicSetup.CatalogPath).entries
                    .Single(item => item.id == "blood-bloom");
                relic.effect = new BloodBloomEffect { chance = 0.10f, healing = 1 };
                relic.upgradedEffect = new BloodBloomEffect { chance = 0.18f, healing = 1 };
                relic.shortDescription = "Eligible kills have a 10% chance to restore 1 health.";
                relic.description = "Eligible player-owned kills have a 10% chance to restore 1 health while injured.";
                relic.upgradeDescription = "An eligible kill has an 18% chance to restore 1 health while injured.";
                EditorUtility.SetDirty(relic);

                foreach (var enemy in world.enemies.Where(enemy => enemy.kind is EnemyKind.Guard or EnemyKind.Sentinel or EnemyKind.Bat))
                {
                    string path = AssetDatabase.GetAssetPath(enemy.prefab);
                    var contents = PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        if (!contents.TryGetComponent<EnemyContactDamage>(out _)) contents.AddComponent<EnemyContactDamage>();
                        PrefabUtility.SaveAsPrefabAsset(contents, path);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(contents); }
                }

                var arena = EditorSceneManager.OpenScene(CombatArenaSetup.ScenePath);
                foreach (var guard in UnityEngine.Object.FindObjectsByType<PrisonGuard>())
                    if (!guard.TryGetComponent<EnemyContactDamage>(out _)) guard.gameObject.AddComponent<EnemyContactDamage>();
                EditorSceneManager.MarkSceneDirty(arena);
                if (!EditorSceneManager.SaveScene(arena)) throw new InvalidOperationException("Could not save contact damage in Combat Arena.");
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
            }
        }
    }
}
