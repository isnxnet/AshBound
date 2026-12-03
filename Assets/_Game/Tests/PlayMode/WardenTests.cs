#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Enemies;
using Ashbound.Player;
using Ashbound.Relics;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Ashbound.Tests
{
    public sealed class WardenTests
    {
        private WardenLab lab;
        private PlayerMotor motor;

        [UnitySetUp]
        public IEnumerator OpenLab()
        {
            const string path = "Assets/_Game/Scenes/WardenLab.unity";
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            yield return Until(() => (lab = Object.FindAnyObjectByType<WardenLab>()) != null && lab.Boss != null);
            motor = lab.player.GetComponent<PlayerMotor>();
        }

        [UnityTest]
        public IEnumerator SixMovesTelegraphBeforeTheirMatchingSingleHits()
        {
            foreach (WardenMove move in Enum.GetValues(typeof(WardenMove)))
            {
                var boss = ResetAt(move == WardenMove.Hammer ? 3f : 5f);
                lab.player.GetComponent<PlayerSword>().enabled = false;
                int start = lab.player.Current;
                Assert.That(boss.ForceMove(move), Is.True);
                var attack = boss.CurrentAttack;
                yield return new WaitForSeconds(attack.field.anticipation * 0.5f);
                Assert.That(lab.player.Current, Is.EqualTo(start), attack.title + " damaged during preparation.");
                yield return Until(() => lab.player.Current < start, attack.title);
                Assert.That(lab.player.Current, Is.EqualTo(start - attack.field.damage), attack.title);
                yield return Until(() => boss.State == WardenState.Positioning, attack.title + " did not finish.");
                Assert.That(lab.player.Current, Is.EqualTo(start - attack.field.damage), attack.title + " hit twice.");
                Assert.That(boss.Health.Current, Is.EqualTo(boss.Health.maximum));
            }
        }

        [UnityTest]
        public IEnumerator LeapAndCollapseStayFixedAndLeaveReachableSafeSpace()
        {
            var boss = ResetAt(5f);
            Assert.That(boss.ForceMove(WardenMove.Leap), Is.True);
            var landing = Fields(boss).Single();
            Vector2 mark = landing.transform.position;
            motor.ResetAt(new Vector2(-6f, 0.055f));
            yield return Until(() => boss.State == WardenState.Executing && boss.transform.position.y > 1.5f);
            Assert.That(landing.Warning, Is.True);
            Assert.That((Vector2)landing.transform.position, Is.EqualTo(mark));
            yield return Until(() => landing != null && !landing.Warning);
            Assert.That(boss.transform.position.x, Is.EqualTo(mark.x).Within(0.35f));
            Assert.That(boss.transform.position.y, Is.LessThan(0.55f));
            Assert.That(lab.player.Current, Is.EqualTo(lab.player.maximum));

            boss = ResetAt(-17.8f);
            Assert.That(boss.ForceMove(WardenMove.Collapse), Is.True);
            var fields = Fields(boss).OrderBy(field => field.transform.position.x).ToArray();
            Assert.That(fields, Has.Length.EqualTo(3));
            float safeX = (fields[0].transform.position.x + fields[1].transform.position.x) * 0.5f;
            float[] positions = fields.Select(field => field.transform.position.x).ToArray();
            foreach (var pair in fields.Zip(fields.Skip(1), (left, right) => right.transform.position.x - left.transform.position.x))
                Assert.That(pair - fields[0].Area.x, Is.GreaterThan(3f));
            motor.SetInput(1f, false, false, false);
            yield return Until(() => motor.Position.x > safeX - 0.3f);
            motor.SetInput(0f, false, false, false);
            yield return Until(() => fields.All(field => field != null && !field.Warning));
            Assert.That(fields.Select(field => field.transform.position.x), Is.EqualTo(positions));
            Assert.That(lab.player.Current, Is.EqualTo(lab.player.maximum));
        }

        [UnityTest]
        public IEnumerator JumpAvoidsLowChainAndDamageImmunityApplies()
        {
            var boss = ResetAt(4.1f);
            Assert.That(boss.ForceMove(WardenMove.Chain), Is.True);
            var field = Fields(boss).Single();
            yield return new WaitForSeconds(0.20f);
            motor.SetInput(0f, true, true, false);
            yield return Until(() => field != null && !field.Warning);
            motor.SetInput(0f, false, false, false);
            Assert.That(motor.Position.y, Is.GreaterThan(field.Area.y));
            Assert.That(lab.player.Current, Is.EqualTo(lab.player.maximum));
            yield return Until(() => boss.State == WardenState.Positioning);

            boss = ResetAt(3f);
            lab.player.Protect(1f);
            Assert.That(boss.ForceMove(WardenMove.Hammer), Is.True);
            yield return Until(() => boss.State == WardenState.Recovery);
            Assert.That(lab.player.Current, Is.EqualTo(lab.player.maximum));
        }

        [UnityTest]
        public IEnumerator ChargeCommitsTowardTheWallAndRuptureSendsTwoOpposedWaves()
        {
            var boss = ResetAt(16f);
            boss.transform.position = new Vector2(11f, 0.055f);
            Assert.That(boss.ForceMove(WardenMove.Charge), Is.True);
            motor.ResetAt(new Vector2(-5f, 0.055f));
            yield return Until(() => boss.State == WardenState.Recovery);
            float wallStop = lab.chamber.size.x * 0.5f - boss.definition.edgeMargin;
            Assert.That(boss.transform.position.x, Is.EqualTo(wallStop).Within(0.15f));
            Assert.That(lab.player.Current, Is.EqualTo(lab.player.maximum));

            boss = ResetAt(5f);
            Assert.That(boss.ForceMove(WardenMove.Rupture), Is.True);
            motor.ResetAt(new Vector2(13f, 0.055f));
            yield return Until(() => Fields(boss).Count(field => !field.Warning) == 2);
            yield return new WaitForSeconds(0.22f);
            var waves = Fields(boss);
            Assert.That(waves.Min(wave => wave.transform.position.x), Is.LessThan(-2f));
            Assert.That(waves.Max(wave => wave.transform.position.x), Is.GreaterThan(2f));
            yield return Until(() => Fields(boss).Length == 0);
            Assert.That(lab.player.Current, Is.EqualTo(lab.player.maximum));
        }

        [UnityTest]
        public IEnumerator PhasesNeverHealAndPlayerDeathCancelsPendingHazards()
        {
            var boss = ResetAt(3f);
            int maximum = boss.Health.maximum;
            Assert.That(boss.ForceMove(WardenMove.Hammer), Is.True);
            Assert.That(boss.Health.Receive(new Strike(lab.player, 55, Vector2.zero)), Is.True);
            Assert.That(boss.Phase, Is.EqualTo(2));
            Assert.That(boss.Health.Current, Is.EqualTo(maximum - 55));
            Assert.That(Fields(boss), Is.Empty);
            yield return Until(() => boss.State == WardenState.Positioning);
            Assert.That(boss.Health.Receive(new Strike(lab.player, 58, Vector2.zero)), Is.True);
            Assert.That(boss.Phase, Is.EqualTo(3));
            Assert.That(boss.Health.Current, Is.EqualTo(maximum - 113));
            Assert.That(boss.ForceMove(WardenMove.Collapse), Is.True);
            Assert.That(Fields(boss), Has.Length.EqualTo(3));
            int defeats = 0;
            boss.Defeated += () => defeats++;
            Assert.That(lab.player.Receive(new Strike(boss.Health, 100, Vector2.zero)), Is.True);
            Assert.That(boss.State, Is.EqualTo(WardenState.Stopped));
            Assert.That(Fields(boss), Is.Empty);
            Assert.That(boss.Health.Receive(new Strike(lab.player, 100, Vector2.zero)), Is.False);
            Assert.That(defeats, Is.Zero);
            Assert.That(boss.RewardReady, Is.False);

            boss = ResetAt(3f);
            Assert.That(boss.Health.Receive(new Strike(lab.player, 116, Vector2.zero)), Is.True);
            Assert.That(boss.Phase, Is.EqualTo(3));
            Assert.That(boss.Health.Current, Is.EqualTo(maximum - 116));
        }

        [UnityTest]
        public IEnumerator RelicProcsUseTheWardenAndMirrorDoesNotRehitItsSource()
        {
            var boss = ResetAt(-4f);
            var relics = lab.player.GetComponent<RelicInventory>();
            var catalog = lab.player.GetComponent<RelicDebug>().catalog;
            var items = catalog.entries.Where(item => new[] { "Ember Heart", "Fractured Mirror", "Frozen Clock", "Blood Bloom", "Iron Soul" }.Contains(item.title));
            foreach (var item in items.Where(item => item.title != "Blood Bloom")) Assert.That(relics.Acquire(item), Is.True, item.title);
            var bloom = Object.Instantiate(items.Single(item => item.title == "Blood Bloom"));
            bloom.effect = new BloodBloomEffect { chance = 1f };
            Assert.That(relics.Acquire(bloom), Is.True);
            Assert.That(relics.Items.Count, Is.EqualTo(5));
            lab.player.InitializeStartingHealth(5 + relics.MaxHealthBonus);
            Assert.That(lab.player.maximum, Is.GreaterThan(5));
            Assert.That(lab.player.Receive(new Strike(boss.Health, 2, Vector2.zero)), Is.True);
            int wounded = lab.player.Current;
            motor.ResetAt(new Vector2(-4f, 0.055f));
            var staff = Object.Instantiate(lab.weapons.Single(item => item.style == WeaponStyle.Projectile));
            staff.criticalChance = 1f;
            lab.player.GetComponent<PlayerEquipment>().Initialize(staff);
            var sword = lab.player.GetComponent<PlayerSword>();
            int burns = 0, splits = 0;
            boss.Health.Damaged += strike =>
            {
                if (strike.Kind == DamageKind.Burn) burns++;
                if (strike.Kind == DamageKind.Split) splits++;
            };
            for (int i = 0; i < 6 && (boss.Status == null || boss.Status.MovementScale >= 1f); i++)
            {
                sword.QueueAttack(0);
                yield return new WaitForSeconds(0.65f);
            }
            Assert.That(boss.Status, Is.Not.Null);
            Assert.That(boss.Status.MovementScale, Is.LessThan(1f));
            yield return Until(() => burns > 0);
            Assert.That(splits, Is.Zero);
            Assert.That(boss.State, Is.EqualTo(WardenState.Positioning));
            Assert.That(lab.player.Current, Is.EqualTo(wounded));
            var lethal = new Strike(lab.player, 200, Vector2.zero, Vector2.right, 0f, boss.transform.position,
                weapon: staff, kind: DamageKind.Burn);
            Assert.That(boss.Health.Receive(lethal), Is.True);
            Assert.That(lab.player.Current, Is.EqualTo(wounded + 1));
            Assert.That(boss.Health.Receive(lethal), Is.False);
            Assert.That(lab.player.Current, Is.EqualTo(wounded + 1));
            Object.Destroy(bloom);
            Object.Destroy(staff);
        }

        [UnityTest]
        public IEnumerator EveryStartingWeaponCanDefeatTheFullHealthWarden()
        {
            Time.timeScale = 2f;
            try
            {
                foreach (var weapon in lab.weapons)
                {
                    var boss = ResetAt(-4f);
                    boss.Manual = false;
                    lab.player.Protect(300f);
                    lab.player.GetComponent<PlayerEquipment>().Initialize(weapon);
                    var sword = lab.player.GetComponent<PlayerSword>();
                    int dealt = 0, lethal = 0, turns = 0;
                    lab.player.DamageDealt += Count;
                    while (boss.Health.Alive && turns++ < 160)
                    {
                        yield return Until(() => !sword.IsSwinging && sword.RecoveryRemaining <= 0f);
                        Vector2 target = boss.transform.position;
                        if (target.y > 0.3f) { yield return new WaitForFixedUpdate(); continue; }
                        float distance = weapon.style == WeaponStyle.Projectile ? 4f : 1.55f;
                        float direction = target.x > -12f ? 1f : -1f;
                        motor.ResetAt(new Vector2(target.x - distance * direction, 0.055f));
                        motor.SetInput(direction, false, false, false);
                        yield return new WaitForFixedUpdate();
                        motor.SetInput(0f, false, false, false);
                        sword.QueueAttack(0);
                        yield return new WaitForSeconds(0.38f);
                    }
                    lab.player.DamageDealt -= Count;
                    Assert.That(boss.State, Is.EqualTo(WardenState.Defeated), weapon.DisplayName + " remaining health " + boss.Health.Current);
                    Assert.That(dealt, Is.GreaterThan(0));
                    Assert.That(lethal, Is.EqualTo(1));
                    Assert.That(boss.Phase, Is.EqualTo(3));
                    TestContext.Progress.WriteLine($"{weapon.DisplayName} defeated the full-health Warden with {dealt} hits in {boss.FightDuration:0.0}s simulated.");
                    void Count(DamageReceipt receipt)
                    {
                        if (receipt.Target != boss.Health || receipt.Strike.Weapon != weapon) return;
                        dealt++;
                        if (receipt.Killed) lethal++;
                    }
                }
            }
            finally { Time.timeScale = 1f; }
        }

        private WardenBoss ResetAt(float x)
        {
            lab.Retry();
            lab.Boss.Manual = true;
            lab.player.GetComponent<PlayerControls>().enabled = false;
            motor.ResetAt(new Vector2(x, 0.055f));
            return lab.Boss;
        }

        private static EnemyHazard[] Fields(WardenBoss boss) => boss.HostileEffects.GetComponentsInChildren<EnemyHazard>();

        private static IEnumerator Until(Func<bool> condition, string message = "")
        {
            float limit = Time.realtimeSinceStartup + 5f;
            while (!condition() && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(condition(), Is.True, message);
        }
    }
}
#endif
