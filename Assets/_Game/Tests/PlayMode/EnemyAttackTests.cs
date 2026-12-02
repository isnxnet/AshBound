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
    public sealed class EnemyAttackTests
    {
        private EnemyLab lab;
        private PlayerMotor movement;

        private IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Game/Scenes/EnemyLab.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return Until(() => (lab = Object.FindAnyObjectByType<EnemyLab>()) != null);
            lab.RestorePlayer();
            lab.player.GetComponent<PlayerControls>().enabled = false;
            movement = lab.player.GetComponent<PlayerMotor>();
        }

        [UnityTest]
        public IEnumerator ArrowCommitsAtWindupAndStopsAtTerrainWithAllRelicsEquipped()
        {
            yield return Load();
            lab.player.GetComponent<RelicDebug>().ApplyPreset(7);
            var archer = lab.Spawn(EnemyKind.Archer, new Vector2(-0.75f, 0.055f)).GetComponent<EnemyActor>();
            yield return Until(() => archer.State == EnemyActor.Phase.Telegraph);
            Vector2 locked = archer.CommittedPoint;
            int hp = lab.player.Current;
            var wall = new GameObject("Arrow occlusion test");
            wall.layer = LayerMask.NameToLayer("AshboundTerrain");
            wall.transform.position = new Vector3(-5.3f, 1.4f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(0.20f, 2.8f);
            movement.ResetAt(new Vector2(-7.9f, 0.055f));
            Physics2D.SyncTransforms();
            Assert.That(archer.CommittedPoint, Is.EqualTo(locked));
            yield return Until(() => Object.FindAnyObjectByType<EnemyProjectile>() != null);
            yield return Until(() => Object.FindAnyObjectByType<EnemyProjectile>() == null);
            Assert.That(lab.player.Current, Is.EqualTo(hp));
            Object.Destroy(wall);
            movement.ResetAt(new Vector2(-7.3f, 0.055f));
            yield return Until(() => lab.player.Current < hp);
            Assert.That(lab.player.Current, Is.EqualTo(hp - 1));
            Assert.That(lab.player.GetComponent<EnemyStatus>(), Is.Null);
            Assert.That(Object.FindObjectsByType<WeaponProjectile>(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator SentinelSweepsAndSendsGroundWavesBelowAnAirbornePlayer()
        {
            yield return Load();
            var sentinel = lab.Spawn(EnemyKind.Sentinel, new Vector2(-4.72f, 0.055f)).GetComponent<EnemyActor>();
            int hp = lab.player.Current;
            yield return Until(() => sentinel.State == EnemyActor.Phase.Telegraph && sentinel.CurrentAttack.kind == EnemyAttackKind.Sweep);
            Assert.That(lab.player.Current, Is.EqualTo(hp));
            yield return Until(() => lab.player.Current == hp - 2);
            yield return Until(() => sentinel.State == EnemyActor.Phase.Recover || sentinel.State == EnemyActor.Phase.Position);

            movement.ResetAt((Vector2)sentinel.transform.position - Vector2.right * 3.2f);
            yield return Until(() => sentinel.State == EnemyActor.Phase.Telegraph && sentinel.CurrentAttack.kind == EnemyAttackKind.Shockwave);
            int beforeJump = lab.player.Current;
            movement.ResetAt((Vector2)sentinel.transform.position + new Vector2(-2.75f, 1.55f));
            movement.enabled = false;
            var body = lab.player.GetComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.linearVelocity = Vector2.zero;
            yield return Until(() => Object.FindObjectsByType<EnemyHazard>()
                .Count(field => field.Attack.kind == EnemyAttackKind.Shockwave) == 2);
            yield return Until(() => Object.FindObjectsByType<EnemyHazard>()
                .All(field => field.Attack.kind != EnemyAttackKind.Shockwave));
            Assert.That(lab.player.Current, Is.EqualTo(beforeJump));
        }

        [UnityTest]
        public IEnumerator BombHasAnArcAndFuseThenAControlledLingeringHazard()
        {
            yield return Load();
            var bomber = lab.Spawn(EnemyKind.Bomber, new Vector2(-0.75f, 0.055f)).GetComponent<EnemyActor>();
            yield return Until(() => bomber.State == EnemyActor.Phase.Telegraph);
            yield return Until(() => Object.FindAnyObjectByType<EnemyProjectile>() != null);
            var missile = Object.FindAnyObjectByType<EnemyProjectile>();
            float launchedAt = missile.transform.position.y;
            yield return Until(() => missile != null && missile.transform.position.y > launchedAt + 0.20f);
            yield return Until(() => Object.FindAnyObjectByType<EnemyHazard>() != null);
            var hazard = Object.FindAnyObjectByType<EnemyHazard>();
            Assert.That(hazard.Warning, Is.True);
            int hp = lab.player.Current;
            float begins = Time.time;
            movement.ResetAt((Vector2)hazard.transform.position + Vector2.up * 0.08f);
            yield return new WaitForSeconds(0.22f);
            Assert.That(lab.player.Current, Is.EqualTo(hp));
            yield return Until(() => lab.player.Current < hp);
            Assert.That(Time.time - begins, Is.GreaterThan(0.50f));
            Assert.That(lab.player.Current, Is.EqualTo(hp - 1));
            yield return new WaitForSeconds(0.24f);
            Assert.That(hazard, Is.Not.Null);
            Assert.That(hazard.Warning, Is.False);
            Assert.That(lab.player.Current, Is.EqualTo(hp - 1));
            lab.Clear();
            yield return Until(() => Object.FindObjectsByType<EnemyHazard>().Length == 0);
        }

        [UnityTest]
        public IEnumerator AcolyteRuneStaysFixedAndCanBeEscapedDuringItsWarning()
        {
            yield return Load();
            lab.player.Protect(30f);
            var acolyte = lab.Spawn(EnemyKind.Acolyte, new Vector2(-0.75f, 0.055f)).GetComponent<EnemyActor>();
            yield return Until(() => Object.FindObjectsByType<EnemyProjectile>().Any(shot => shot.Attack.kind == EnemyAttackKind.Bolt));
            yield return Until(() => Object.FindObjectsByType<EnemyHazard>().Any(field => field.Attack.kind == EnemyAttackKind.Rune));
            var rune = Object.FindObjectsByType<EnemyHazard>().Single(field => field.Attack.kind == EnemyAttackKind.Rune);
            Vector2 center = rune.transform.position;
            Assert.That(rune.Warning, Is.True);
            lab.player.InitializeStartingHealth(5);
            movement.ResetAt(center + Vector2.left * 2.3f);
            yield return Until(() => rune != null && !rune.Warning);
            Assert.That((Vector2)rune.transform.position, Is.EqualTo(center));
            yield return Until(() => rune == null);
            Assert.That(lab.player.Current, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator BatCommitsToADiveAndCanBeHitByAnUpwardSwordAttack()
        {
            yield return Load();
            var bat = lab.Spawn(EnemyKind.Bat, new Vector2(-6.10f, 2.25f)).GetComponent<EnemyActor>();
            var hp = bat.GetComponent<CombatHealth>();
            lab.player.Protect(10f);
            yield return Until(() => bat.State == EnemyActor.Phase.Telegraph);
            Vector2 marked = bat.CommittedPoint;
            movement.ResetAt(new Vector2(-9.2f, 0.055f));
            Assert.That(bat.CommittedPoint, Is.EqualTo(marked));
            yield return Until(() => bat.State == EnemyActor.Phase.Recover);
            Assert.That(bat.transform.position.y, Is.GreaterThanOrEqualTo(0f));

            var combat = lab.player.GetComponent<PlayerSword>();
            var blade = lab.weapons.Single(weapon => weapon.style == WeaponStyle.FastMelee);
            lab.player.GetComponent<PlayerEquipment>().Initialize(blade);
            Vector2 target = bat.transform.position;
            movement.ResetAt(new Vector2(target.x, Mathf.Max(0.055f, target.y - 1.4f)));
            combat.QueueAttack(1);
            yield return Until(() => hp.Current == 1);
            Assert.That(bat.State, Is.EqualTo(EnemyActor.Phase.Stagger));
        }

        [UnityTest]
        public IEnumerator EveryEnemyCanBeDamagedByEachStartingWeapon()
        {
            yield return Load();
            lab.player.Protect(60f);
            var combat = lab.player.GetComponent<PlayerSword>();
            var equipment = lab.player.GetComponent<PlayerEquipment>();
            foreach (var weapon in lab.weapons)
            {
                equipment.Initialize(weapon);
                foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
                {
                    lab.Clear();
                    yield return Until(() => combat.RecoveryRemaining <= 0f);
                    bool aerial = kind == EnemyKind.Bat;
                    float distance = weapon.style == WeaponStyle.Projectile ? 3.1f : 1.45f;
                    movement.ResetAt(aerial ? new Vector2(-0.6f, 0.055f) : new Vector2(-0.6f - distance, 0.055f));
                    movement.SetInput(1f, false, false, false);
                    yield return new WaitForFixedUpdate();
                    movement.SetInput(0f, false, false, false);
                    var enemy = lab.Spawn(kind, new Vector2(-0.6f, aerial ? 1.75f : 0.055f));
                    int hp = enemy.Current;
                    combat.QueueAttack(aerial ? 1 : 0);
                    float until = Time.realtimeSinceStartup + 1.8f;
                    while (enemy.Current == hp && Time.realtimeSinceStartup < until) yield return null;
                    Assert.That(enemy.Current, Is.LessThan(hp), $"{weapon.DisplayName} never hit {kind}.");
                }
            }
        }

        private static IEnumerator Until(Func<bool> condition)
        {
            float until = Time.realtimeSinceStartup + 8f;
            while (!condition() && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(condition(), Is.True, "Timed out waiting for enemy gameplay.");
        }
    }
}
#endif
