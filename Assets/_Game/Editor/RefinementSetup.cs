using Ashbound.Combat;
using Ashbound.Dungeon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashbound.Editor
{
    public static class RefinementSetup
    {
        private const string Art = "Assets/_Game/Art/Dungeon/";
        private const string Audio = "Assets/_Game/Audio/Dungeon/";

        public static void Apply()
        {
            AssetDatabase.Refresh();
            DungeonSetup.ImportSprites();

            var room = AssetDatabase.LoadAssetAtPath<DungeonRoomView>("Assets/_Game/Prefabs/DungeonRoom.prefab");
            room.openChest = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "chest_open.png");
            room.lanternGlow = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "lantern_glow.png");
            EditorUtility.SetDirty(room);

            var heavy = AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/_Game/Data/Greatsword.asset");
            heavy.staggerScale = 1.4f;
            EditorUtility.SetDirty(heavy);

            foreach (string path in new[] { DungeonSetup.ScenePath, SanctuarySetup.ScenePath })
            {
                var scene = EditorSceneManager.OpenScene(path);
                ConfigureFeedback(Object.FindAnyObjectByType<CombatFeedback>());
                var run = Object.FindAnyObjectByType<DungeonRun>();
                if (run != null) ConfigureRun(run);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new System.InvalidOperationException("Could not save " + path);
            }

            AssetDatabase.SaveAssets();
        }

        internal static void ConfigureFeedback(CombatFeedback feedback)
        {
            feedback.weaponEquip = Clip("weapon_equip");
            feedback.lootPickup = Clip("loot_pickup");
            feedback.landing = Clip("landing");
        }

        internal static void ConfigureRun(DungeonRun run)
        {
            run.cacheOpen = Clip("cache_open");
        }

        private static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + name + ".wav");
    }
}
