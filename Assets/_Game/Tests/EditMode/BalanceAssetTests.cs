using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Enemies;
using Ashbound.Relics;
using NUnit.Framework;
using UnityEditor;

namespace Ashbound.Tests
{
    public sealed class BalanceAssetTests
    {
        private static WorldDefinition World =>
            AssetDatabase.LoadAssetAtPath<WorldDefinition>("Assets/_Game/Data/Progression/ForgottenPrison.asset");

        [Test]
        public void BloodBloomSwordAndContactPrefabsUseTheRequestedBalance()
        {
            var bloom = AssetDatabase.LoadAssetAtPath<RelicDefinition>("Assets/_Game/Data/Relics/blood-bloom.asset");
            Assert.That(((BloodBloomEffect)bloom.effect).chance, Is.EqualTo(0.10f));
            Assert.That(((BloodBloomEffect)bloom.upgradedEffect).chance, Is.EqualTo(0.18f));
            Assert.That(((BloodBloomEffect)bloom.effect).healing, Is.EqualTo(1));
            Assert.That(((BloodBloomEffect)bloom.upgradedEffect).healing, Is.EqualTo(1));
            var sword = World.merchandise.Single(weapon => weapon.style == WeaponStyle.FastMelee);
            Assert.That(sword.reach, Is.EqualTo(1.95f));
            Assert.That(sword.finisherReachBonus, Is.Zero);
            Assert.That(sword.upReach, Is.EqualTo(1.95f));
            Assert.That(sword.downReach, Is.EqualTo(1.95f));
            foreach (var enemy in World.enemies)
            {
                var contact = enemy.prefab.GetComponent<EnemyContactDamage>();
                if (enemy.kind is EnemyKind.Guard or EnemyKind.Sentinel or EnemyKind.Bat)
                    Assert.That(contact.damage, Is.EqualTo(1), enemy.title);
                else Assert.That(contact, Is.Null, enemy.title);
            }
        }

        [Test]
        public void SeededChestCategoriesAreExclusiveWithStableFallbacks()
        {
            var world = World;
            var sword = world.merchandise[0];
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>("Assets/_Game/Data/Relics/blood-bloom.asset");
            int[] counts = new int[5];
            int vaultRelics = 0, duplicateVaultWeapons = 0;
            const int samples = 50000;
            for (int seed = 0; seed < samples; seed++)
            {
                var ordinary = world.combatLoot.RollSingle(seed, 2, 1, sword, null, relic);
                int index = ordinary.Kind switch
                {
                    LootKind.Marks => 0, LootKind.Healing when ordinary.Units == 1 => 1,
                    LootKind.Relic => 2, LootKind.Weapon => 3, LootKind.Healing when ordinary.Units == 2 => 4, _ => -1
                };
                Assert.That(index, Is.GreaterThanOrEqualTo(0));
                counts[index]++;
                if (ordinary.Kind == LootKind.Marks) Assert.That(ordinary.Units, Is.EqualTo(4));
                if (ordinary.Kind == LootKind.Weapon) Assert.That(ordinary.Weapon, Is.Not.SameAs(sword));
                if (ordinary.Kind == LootKind.Relic)
                    Assert.That(world.combatLoot.RollSingle(seed, 2, 1, sword, null, null).Kind, Is.EqualTo(LootKind.Marks));

                var vault = world.treasureLoot.RollSingle(seed, 4, 0, null, null, relic);
                Assert.That((vault.Weapon != null) ^ (vault.Relic != null), Is.True);
                if (vault.Relic != null)
                {
                    vaultRelics++;
                    Assert.That(world.treasureLoot.RollSingle(seed, 4, 0, null, null, null).Kind, Is.EqualTo(LootKind.Weapon));
                }
                if (vault.Weapon == sword) duplicateVaultWeapons++;
            }
            int[] expected = { 70, 10, 5, 10, 5 };
            for (int i = 0; i < expected.Length; i++)
                Assert.That(100f * counts[i] / samples, Is.EqualTo(expected[i]).Within(0.65f));
            Assert.That(100f * vaultRelics / samples, Is.EqualTo(50f).Within(0.65f));
            Assert.That(duplicateVaultWeapons, Is.Positive);
            TestContext.Out.WriteLine($"Ordinary counts {string.Join(", ", counts)}. Vault relics {vaultRelics}, starting-weapon vault drops {duplicateVaultWeapons}.");
        }
    }
}
