using System;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ashbound.Tests
{
    public sealed class WardenAssetTests
    {
        [Test]
        public void AuthoredWardenUsesAllSixMovesAndDeveloperSceneDoesNotShip()
        {
            const string room = "Assets/_Game/Data/Rooms/10 Seal.asset";
            const string lab = "Assets/_Game/Scenes/WardenLab.unity";
            var template = AssetDatabase.LoadAssetAtPath<RoomTemplate>(room);
            DungeonValidation.ValidateTemplate(template);
            var data = template.warden;
            Assert.That(data.prefab.definition, Is.SameAs(data));
            Assert.That(data.prefab.GetComponent<CombatHealth>().maximum, Is.EqualTo(150));
            Assert.That(data.prefab.GetComponent<Collider2D>().isTrigger, Is.True);
            Assert.That(data.secondPhase, Is.GreaterThan(data.thirdPhase));
            Assert.That(data.attacks.Select(move => move.move), Is.EquivalentTo(Enum.GetValues(typeof(WardenMove))));
            foreach (var move in data.attacks)
            {
                Assert.That(move.field.warningSprite, Is.Not.Null, move.title);
                Assert.That(move.field.impactSprite, Is.Not.Null, move.title);
                Assert.That(move.field.hazard, Is.Not.Null, move.title);
                Assert.That(move.field.preparationPose, Is.Not.EqualTo(move.field.executionPose), move.title);
                Assert.That(move.field.damage, Is.InRange(1, 2));
            }
            var settings = EditorBuildSettings.scenes.Where(scene => scene.enabled).ToArray();
            Assert.That(settings[0].path, Does.EndWith("/SanctuaryHall.unity"));
            Assert.That(settings.Select(scene => scene.path), Does.Not.Contain(lab));
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(lab), Is.Not.Null);
        }
    }
}
