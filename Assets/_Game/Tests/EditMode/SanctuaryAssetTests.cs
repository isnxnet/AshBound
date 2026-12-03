using System.Linq;
using Ashbound.Combat;
using Ashbound.Sanctuary;
using NUnit.Framework;
using UnityEditor;

namespace Ashbound.Tests
{
    public sealed class SanctuaryAssetTests
    {
        [Test]
        public void SanctuaryIsFirstAndItsDefaultLoadoutUsesExistingTuning()
        {
            var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).ToArray();
            Assert.That(scenes[0].path, Is.EqualTo("Assets/_Game/Scenes/MainMenu.unity"));
            Assert.That(scenes[1].path, Is.EqualTo("Assets/_Game/Scenes/SanctuaryHall.unity"));
            Assert.That(scenes.Any(scene => scene.path == "Assets/_Game/Scenes/DungeonRun.unity"), Is.True);
            Assert.That(scenes.Any(scene => scene.path == "Assets/_Game/Scenes/EnemyLab.unity"), Is.False);
            var character = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/_Game/Data/Exile.asset");
            var sword = AssetDatabase.LoadAssetAtPath<SwordDefinition>("Assets/_Game/Data/StraightSword.asset");
            Assert.That(new StartingLoadout(character, sword).Valid, Is.True);
            Assert.That(character.startingWeapon, Is.SameAs(sword));
            Assert.That(character.portrait, Is.Not.Null);
            Assert.That(sword.icon, Is.Not.Null);
        }
    }
}
