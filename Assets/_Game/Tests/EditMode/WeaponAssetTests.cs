using System.Collections.Generic;
using Ashbound.Combat;
using Ashbound.Dungeon;
using NUnit.Framework;
using UnityEditor;

namespace Ashbound.Tests
{
    public sealed class WeaponAssetTests
    {
        [Test]
        public void WeaponDefinitionsKeepTheOriginalBalanceAndSupplyDistinctAssets()
        {
            var sword = AssetDatabase.LoadAssetAtPath<SwordDefinition>("Assets/_Game/Data/StraightSword.asset");
            var heavy = AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/_Game/Data/Greatsword.asset");
            var staff = AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/_Game/Data/MagicStaff.asset");
            Assert.That(sword.damage, Is.EqualTo(2));
            Assert.That(sword.windup, Is.Zero);
            Assert.That(sword.allowPogo, Is.True);
            Assert.That(sword.Cycle, Is.EqualTo(0.23f).Within(0.001f));
            Assert.That(heavy.damage, Is.EqualTo(4));
            Assert.That(heavy.reach, Is.GreaterThan(sword.reach));
            Assert.That(heavy.knockback, Is.GreaterThan(sword.knockback));
            Assert.That(staff.style, Is.EqualTo(WeaponStyle.Projectile));
            Assert.That(staff.projectile, Is.Not.Null);
            Assert.That(staff.allowPogo, Is.False);
            Assert.That(new HashSet<string> { sword.id, heavy.id, staff.id }.Count, Is.EqualTo(3));
        }

        [Test]
        public void WeightedLootIsRepeatableAndSkipsTheStartingWeapon()
        {
            var table = AssetDatabase.LoadAssetAtPath<LootTable>("Assets/_Game/Data/CombatChestLoot.asset");
            var sword = AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/_Game/Data/StraightSword.asset");
            int weapons = 0, healing = 0, marks = 0;
            for (int i = 0; i < 1000; i++)
            {
                var roll = table.Roll(-i, 2, sword);
                var replay = table.Roll(-i, 2, sword);
                Assert.That(roll.Kind, Is.EqualTo(replay.Kind));
                Assert.That(roll.Weapon, Is.SameAs(replay.Weapon));
                if (roll.Kind == LootKind.Weapon)
                {
                    weapons++;
                    Assert.That(roll.Weapon, Is.Not.SameAs(sword));
                }
                else if (roll.Kind == LootKind.Healing) healing++;
                else if (roll.Kind == LootKind.Marks) marks++;
            }
            Assert.That(weapons, Is.InRange(240, 360));
            Assert.That(healing, Is.GreaterThan(marks));
        }
    }
}
