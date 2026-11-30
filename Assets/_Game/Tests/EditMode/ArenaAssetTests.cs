using Ashbound.Combat;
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
            Assert.That(EditorBuildSettings.scenes[0].enabled, Is.True);
            Assert.That(EditorBuildSettings.scenes[0].path, Is.EqualTo("Assets/_Game/Scenes/CombatArena.unity"));
            var sword = AssetDatabase.LoadAssetAtPath<SwordDefinition>("Assets/_Game/Data/StraightSword.asset");
            Assert.That(sword.damage, Is.Positive);
            Assert.That(sword.active, Is.GreaterThanOrEqualTo(Time.fixedDeltaTime));
            Assert.That(sword.pogoSpeed, Is.Positive);
        }
    }
}
