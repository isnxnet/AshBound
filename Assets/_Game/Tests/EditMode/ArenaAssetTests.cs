using Ashbound.Combat;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ashbound.Tests
{
    public sealed class ArenaAssetTests
    {
        [Test]
        public void CombatBuildEntryAndSwordDefinitionAreAvailable()
        {
            Assert.That(EditorBuildSettings.scenes.Any(scene => scene.enabled &&
                scene.path == "Assets/_Game/Scenes/CombatArena.unity"), Is.True);
            var sword = AssetDatabase.LoadAssetAtPath<SwordDefinition>("Assets/_Game/Data/StraightSword.asset");
            Assert.That(sword.damage, Is.Positive);
            Assert.That(sword.active, Is.GreaterThanOrEqualTo(Time.fixedDeltaTime));
            Assert.That(sword.pogoSpeed, Is.Positive);
        }
    }
}
