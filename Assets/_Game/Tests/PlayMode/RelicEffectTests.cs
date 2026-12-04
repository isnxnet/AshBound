using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Player;
using Ashbound.Relics;
using Ashbound.Sanctuary;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Ashbound.Tests
{
    public sealed class RelicEffectTests
    {
        private SanctuaryHall hall;
        private RelicInventory inventory;
        private RelicCatalog catalog;

        private IEnumerator OpenHall()
        {
            yield return SceneManager.LoadSceneAsync(SanctuaryHall.SceneName);
            yield return Until(() => (hall = Object.FindAnyObjectByType<SanctuaryHall>()) != null && hall.Ready && hall.Motor.enabled);
            inventory = hall.player.GetComponent<RelicInventory>();
            catalog = hall.player.GetComponent<RelicDebug>().catalog;
        }

        [UnityTest]
        public IEnumerator EmberPreservesStrongBurnThroughRefreshAndFrostRequiresACritical()
        {
            yield return OpenHall();
            Grant("ember-heart");
            Grant("frozen-clock");
            var target = hall.dummy.GetComponent<CombatHealth>();
            hall.dummy.enabled = false;
            target.immunityAfterHit = 0;
            var weak = Object.Instantiate(hall.Loadout.Weapon);
            weak.criticalChance = 0;
            weak.damage = 2;
            var heavy = Object.Instantiate(hall.weapons.Single(weapon => weapon.style == WeaponStyle.HeavyMelee));
            heavy.criticalChance = 1;
            var hits = new List<DamageReceipt>();
            inventory.Owner.DamageDealt += hits.Add;

            Assert.That(target.Receive(Hit(heavy, DamageKind.Melee)), Is.True);
            var status = target.GetComponent<EnemyStatus>();
            Assert.That(hits[0].Strike.Critical, Is.True);
            Assert.That(hits[0].Strike.Damage, Is.EqualTo(6));
            Assert.That(status.MovementScale, Is.EqualTo(0.64f).Within(0.001f));
            yield return new WaitForSeconds(0.7f);
            Assert.That(target.Receive(Hit(weak, DamageKind.Melee)), Is.True);
            Assert.That(hits.Last().Strike.Critical, Is.False);
            yield return new WaitForSeconds(1.15f);
            Assert.That(status.MovementScale, Is.EqualTo(1f));
            Assert.That(status.Burning, Is.True);
            yield return Until(() => !status.Burning);
            var ticks = hits.Where(hit => hit.Strike.Kind == DamageKind.Burn).ToArray();
            Assert.That(ticks.Sum(hit => hit.Strike.Damage), Is.EqualTo(2));
            Assert.That(ticks.All(hit => !hit.Strike.Critical && hit.Strike.Source == inventory.Owner && hit.Strike.Weapon == heavy), Is.True);
            Object.Destroy(weak);
            Object.Destroy(heavy);
        }

        [UnityTest]
        public IEnumerator FullSynergyStaffSplitsOnceAcrossASwapAndFragmentsIgniteNewTargets()
        {
            yield return OpenHall();
            hall.InspectWeapons();
            while (hall.weapons[hall.Option].style != WeaponStyle.Projectile) hall.Browse(1);
            hall.ConfirmOption();
            yield return Until(() => hall.Motor.enabled);
            foreach (var item in catalog.entries) Assert.That(inventory.Acquire(item), Is.True);
            inventory.ForceProcs = true;
            Assert.That(inventory.Owner.maximum, Is.EqualTo(6));
            var target = hall.dummy.GetComponent<CombatHealth>();
            hall.dummy.enabled = false;
            var upper = ExtraTarget((Vector2)target.transform.position + new Vector2(2.2f, 1.35f));
            var combat = hall.player.GetComponent<PlayerSword>();
            var staff = combat.weapon;
            var equipment = hall.player.GetComponent<PlayerEquipment>();
            Assert.That(equipment.TryCollect(hall.weapons.Single(weapon => weapon.style == WeaponStyle.FastMelee), out _), Is.True);
            var hits = new List<DamageReceipt>();
            inventory.Owner.DamageDealt += hits.Add;
            int splits = 0;
            inventory.Activated += slot => { if (slot.Definition.id == "fractured-mirror") splits++; };
            hall.Motor.ResetAt(new Vector2(-2.7f, 0.055f));
            combat.QueueAttack(0);
            yield return Until(() => Object.FindObjectsByType<WeaponProjectile>().Any(bolt => bolt.Kind == DamageKind.Projectile));
            yield return Until(() => !combat.IsSwinging);
            Assert.That(equipment.Switch(1), Is.True);
            yield return Until(() => hits.Any(hit => hit.Strike.Kind == DamageKind.Projectile));
            Assert.That(Object.FindObjectsByType<WeaponProjectile>().Count(bolt => bolt.Kind == DamageKind.Split), Is.EqualTo(2));
            yield return Until(() => hits.Any(hit => hit.Strike.Kind == DamageKind.Split));
            Assert.That(hits.First(hit => hit.Strike.Kind == DamageKind.Projectile).Strike.Critical, Is.True);
            var fragment = hits.Single(hit => hit.Strike.Kind == DamageKind.Split);
            Assert.That(fragment.Target, Is.SameAs(upper));
            Assert.That(fragment.Strike.Damage, Is.EqualTo(1));
            Assert.That(fragment.Strike.Source, Is.SameAs(hall.player));
            Assert.That(fragment.Strike.Weapon, Is.SameAs(staff));
            Assert.That(upper.GetComponent<EnemyStatus>().Burning, Is.True);
            Assert.That(splits, Is.EqualTo(1));
            yield return Until(() => hits.Any(hit => hit.Strike.Kind == DamageKind.Phantom) &&
                hits.Any(hit => hit.Target == upper && hit.Strike.Kind == DamageKind.Burn));
            Assert.That(hits.Any(hit => hit.Target == target && hit.Strike.Kind == DamageKind.Split), Is.False);
            Assert.That(hits.Any(hit => hit.Strike.Kind == DamageKind.Shockwave), Is.False);
            Assert.That(Object.FindObjectsByType<WeaponProjectile>(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator GreatswordGetsOnePhantomRollAcrossMultipleTargets()
        {
            yield return OpenHall();
            Grant("phantom-blade");
            Grant("ember-heart");
            inventory.ForceProcs = true;
            var target = hall.dummy.GetComponent<CombatHealth>();
            hall.dummy.enabled = false;
            var second = ExtraTarget((Vector2)target.transform.position + Vector2.right * 2.6f);
            var heavy = hall.weapons.Single(weapon => weapon.style == WeaponStyle.HeavyMelee);
            var attack = new AttackToken();
            var records = new List<DamageReceipt>();
            inventory.Owner.DamageDealt += records.Add;
            foreach (var victim in new[] { target, second })
                Assert.That(victim.Receive(Hit(heavy, DamageKind.Melee, attack)), Is.True);
            yield return Until(() => records.Any(result => result.Strike.Kind == DamageKind.Phantom));
            yield return new WaitForSeconds(0.30f);
            var phantom = records.Single(result => result.Strike.Kind == DamageKind.Phantom);
            Assert.That(phantom.Target, Is.SameAs(target));
            Assert.That(phantom.Strike.Damage, Is.EqualTo(2));
            Assert.That(second.GetComponent<EnemyStatus>().Burning, Is.True);
            Assert.That(target.GetComponent<EnemyStatus>().Burning, Is.True);
        }

        [UnityTest]
        public IEnumerator GravityPogoAndThunderstepIgniteNearbyTargetsWithoutRepeating()
        {
            yield return OpenHall();
            Grant("gravity-stone");
            Grant("thunderstep");
            Grant("ember-heart");
            var target = hall.dummy.GetComponent<CombatHealth>();
            hall.dummy.enabled = false;
            var second = ExtraTarget((Vector2)target.transform.position + Vector2.right * 1.55f);
            var hits = new List<DamageReceipt>();
            inventory.Owner.DamageDealt += hits.Add;
            var combat = hall.player.GetComponent<PlayerSword>();
            hall.player.GetComponent<PlayerControls>().enabled = false;
            var sword = hall.weapons.Single(weapon => weapon.style == WeaponStyle.FastMelee);
            hall.player.GetComponent<PlayerEquipment>().Initialize(sword);

            hall.Motor.ResetAt((Vector2)target.transform.position + Vector2.up * 1.55f);
            yield return new WaitForFixedUpdate();
            combat.QueueAttack(-1);
            yield return Until(() => hits.Any(hit => hit.Strike.Kind == DamageKind.Shockwave));
            Assert.That(hall.Motor.Velocity.y, Is.GreaterThan(5f));
            var shockwave = hits.Single(hit => hit.Strike.Kind == DamageKind.Shockwave);
            Assert.That(shockwave.Target, Is.SameAs(second));
            Assert.That(shockwave.Strike.Damage, Is.EqualTo(1));
            Assert.That(second.GetComponent<EnemyStatus>().Burning, Is.True);

            hall.Motor.ResetAt((Vector2)target.transform.position - Vector2.right * 1.25f);
            yield return new WaitForFixedUpdate();
            for (int i = 0; i < 4; i++)
            {
                hall.Motor.SetInput(1f, false, false, true);
                yield return new WaitForFixedUpdate();
            }
            Assert.That(hits.Count(hit => hit.Target == target && hit.Strike.Kind == DamageKind.Lightning), Is.EqualTo(1));
            Assert.That(hits.Where(hit => hit.Strike.Kind == DamageKind.Lightning).All(hit => hit.Strike.Source == hall.player), Is.True);
        }

        [UnityTest]
        public IEnumerator BloodBloomHealsForBurnAndProjectileKillsButNotDummies()
        {
            yield return OpenHall();
            Grant("iron-soul");
            Grant("ember-heart");
            Grant("blood-bloom");
            inventory.ForceProcs = true;
            var dummy = hall.dummy.GetComponent<CombatHealth>();
            Assert.That(inventory.Owner.Receive(new Strike(dummy, 1, Vector2.zero)), Is.True);
            Assert.That(dummy.Receive(Hit(hall.Loadout.Weapon, DamageKind.Melee, damage: 25)), Is.True);
            Assert.That(inventory.Owner.Current, Is.EqualTo(5));
            hall.Motor.ResetAt(hall.stations.Find("Dungeon gate").position);
            Assert.That(hall.TryInteract(), Is.True);

            DungeonRun run = null;
            yield return Until(() => (run = Object.FindAnyObjectByType<DungeonRun>()) != null && run.View != null && !run.Transitioning);
            Assert.That(run.Relics.Items, Is.Empty);
            Assert.That(run.player.maximum, Is.EqualTo(5));
            int seed = Enumerable.Range(0, 300).First(candidate => run.Preview(candidate).Rooms[1].Template.guards.Length >= 2);
            run.Restart(seed);
            yield return Until(() => (run = Object.FindAnyObjectByType<DungeonRun>()) != null && run.View != null &&
                run.RunSeed == seed && !run.Transitioning);
            var entrance = run.View.Doors.First(door => door.Available);
            run.player.GetComponent<PlayerMotor>().ResetAt(entrance.Socket.position);
            Assert.That(run.Interact(), Is.True);
            yield return Until(() => !run.Transitioning && run.State.PendingSpawns == 0);

            inventory = run.Relics;
            Grant("iron-soul");
            Grant("ember-heart");
            Grant("blood-bloom");
            inventory.ForceProcs = true;
            var guards = run.View.GuardRoot.GetComponentsInChildren<CombatHealth>();
            Assert.That(inventory.Owner.Receive(new Strike(guards[0], 3, Vector2.zero)), Is.True);
            inventory.Owner.Protect(30f);
            guards[0].InitializeStartingHealth(2);
            var records = new List<DamageReceipt>();
            inventory.Owner.DamageDealt += records.Add;
            Assert.That(guards[0].Receive(Hit(run.EquippedWeapon, DamageKind.Melee, damage: 1)), Is.True);
            yield return Until(() => !guards[0].Alive);
            Assert.That(records.Any(item => item.Killed && item.Strike.Kind == DamageKind.Burn), Is.True);
            Assert.That(inventory.Owner.Current, Is.EqualTo(4));
            var staff = Object.Instantiate(run.EquippedWeapon);
            Assert.That(guards[1].Receive(Hit(staff, DamageKind.Projectile, damage: guards[1].maximum)), Is.True);
            Assert.That(inventory.Owner.Current, Is.EqualTo(5));
            Assert.That(guards[1].Receive(Hit(staff, DamageKind.Projectile)), Is.False);
            Assert.That(inventory.Owner.Current, Is.EqualTo(5));
            Object.Destroy(staff);
        }

        [UnityTest]
        public IEnumerator UpgradedStaffRelicsSplitOnceAndImproveBurnAndFrost()
        {
            yield return OpenHall();
            string[] ids = { "ember-heart", "fractured-mirror", "frozen-clock" };
            foreach (var id in ids)
            {
                Grant(id);
                var item = catalog.entries.Single(relic => relic.id == id);
                Assert.That(inventory.TryUpgrade(item), Is.True);
                Assert.That(inventory.TryUpgrade(item), Is.False);
            }
            inventory.ForceProcs = true;
            var target = hall.dummy.GetComponent<CombatHealth>();
            hall.dummy.enabled = false;
            target.InitializeStartingHealth(30);
            var staff = hall.weapons.Single(weapon => weapon.style == WeaponStyle.Projectile);
            var hits = new List<DamageReceipt>();
            inventory.Owner.DamageDealt += hits.Add;
            var impact = target.GetComponent<Collider2D>().bounds.center;
            var strike = new Strike(inventory.Owner, staff.damage, Vector2.zero, Vector2.right, 0f, impact,
                weapon: staff, kind: DamageKind.Projectile, attack: new AttackToken());
            Assert.That(target.Receive(strike), Is.True);
            Assert.That(Object.FindObjectsByType<WeaponProjectile>().Count(bolt => bolt.Kind == DamageKind.Split), Is.EqualTo(3));
            var status = target.GetComponent<EnemyStatus>();
            Assert.That(status.Burning && status.MovementScale < 1f, Is.True);
            yield return new WaitForSeconds(1.9f);
            Assert.That(status.MovementScale, Is.LessThan(1f));
            yield return Until(() => !status.Burning);
            Assert.That(hits.Where(hit => hit.Strike.Kind == DamageKind.Burn).Sum(hit => hit.Strike.Damage), Is.EqualTo(2));
            Assert.That(hits.Any(hit => hit.Strike.Kind == DamageKind.Split && hit.Target == target), Is.False);
            Assert.That(inventory.Items.Count, Is.EqualTo(3));
        }

        private void Grant(string id) => Assert.That(inventory.Acquire(catalog.entries.Single(item => item.id == id)), Is.True);

        private CombatHealth ExtraTarget(Vector2 position)
        {
            var instance = Object.Instantiate(hall.dummy.gameObject, position, Quaternion.identity);
            instance.GetComponent<TrainingDummy>().enabled = false;
            return instance.GetComponent<CombatHealth>();
        }

        private Strike Hit(WeaponDefinition weapon, DamageKind kind, AttackToken attack = null, int damage = -1) =>
            new(inventory.Owner, damage < 0 ? weapon.damage : damage, Vector2.zero, Vector2.right, 0f,
                (Vector2)inventory.Owner.transform.position + Vector2.up, weapon: weapon, kind: kind, attack: attack ?? new AttackToken());

        private static IEnumerator Until(Func<bool> condition)
        {
            float until = Time.realtimeSinceStartup + 6f;
            while (!condition() && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(condition(), Is.True, "Expected relic condition did not occur before timeout.");
        }
    }
}
