using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EnglishStrike.Tests
{
    // These tests temporarily isolate the game's save files and restore their original bytes.
    [PrebuildSetup("EnglishStrike.Tests.CombatSceneBuildSetup, EnglishStrike.EditTests")]
    public sealed class CombatIntegrationTests
    {
        byte[] original, backup;
        string path;
        [UnitySetUp] public IEnumerator Setup()
        {
            path = Path.Combine(Application.persistentDataPath, "english-strike-v1.json");
            original = File.Exists(path) ? File.ReadAllBytes(path) : null;
            backup = File.Exists(path + ".bak") ? File.ReadAllBytes(path + ".bak") : null;
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
            yield return SceneManager.LoadSceneAsync("CombatLab");
            yield return null;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            var session = GameSession.Current;
            if (session) Object.Destroy(session.gameObject);
            yield return null;
            if (original != null) File.WriteAllBytes(path, original); else if (File.Exists(path)) File.Delete(path);
            if (backup != null) File.WriteAllBytes(path + ".bak", backup); else if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
        }
        [UnityTest] public IEnumerator SceneStartsPausedWithSixMobileEnemies()
        {
            var session = GameSession.Current; Assert.That(session, Is.Not.Null); Assert.That(session.Paused, Is.True);
            var enemies = Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None); Assert.That(enemies.Length, Is.EqualTo(6));
            session.Continue(); yield return new WaitForSeconds(1.5f);
            bool moved = false;
            foreach (var enemy in enemies) if (enemy.CurrentState != EnemyBrain.State.Dead && enemy.GetComponent<UnityEngine.AI.NavMeshAgent>().velocity.sqrMagnitude > .01f) moved = true;
            Assert.That(moved, Is.True, "At least one enemy must patrol or chase");
            Assert.That(session.weapon.Ammo.Magazine, Is.EqualTo(24));
        }
        [UnityTest] public IEnumerator HeldFireConsumesRoundsAndReloadCompletes()
        {
            var session = GameSession.Current; session.Continue(); session.input.SetButton("Fire", true);
            yield return new WaitForSeconds(.38f); session.input.SetButton("Fire", false);
            Assert.That(session.weapon.Ammo.Magazine, Is.LessThan(24));
            int total = session.weapon.Ammo.Magazine + session.weapon.Ammo.Reserve;
            session.weapon.StartReload(); yield return new WaitForSeconds(1.9f);
            Assert.That(session.weapon.Ammo.Magazine, Is.EqualTo(24));
            Assert.That(session.weapon.Ammo.Magazine + session.weapon.Ammo.Reserve, Is.EqualTo(total));
        }
        [UnityTest] public IEnumerator DeathRewardIsAwardedOnceAndExtractionPersists()
        {
            var session = GameSession.Current; session.Continue();
            foreach (var enemy in Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
            { enemy.GetComponent<Health>().Hit(1000); enemy.GetComponent<Health>().Hit(1000); }
            Assert.That(session.Data.defeated.Count, Is.EqualTo(6)); Assert.That(session.Data.experience, Is.EqualTo(150));
            session.player.Teleport(session.extraction.position + Vector3.up * .1f, 0);
            yield return null; yield return null;
            Assert.That(session.Won, Is.True); Assert.That(session.Data.experience, Is.EqualTo(250));
            yield return SceneManager.LoadSceneAsync("CombatLab"); yield return null;
            Assert.That(GameSession.Current.Won, Is.True); Assert.That(GameSession.Current.Data.experience, Is.EqualTo(250));
            Assert.That(Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Length, Is.Zero);
        }
    }
}
