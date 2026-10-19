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
            Debug.Log("ES_TEST_STAGE: setup begin");
            Time.timeScale = 1;
            path = Path.Combine(Application.persistentDataPath, "english-strike-v1.json");
            original = File.Exists(path) ? File.ReadAllBytes(path) : null;
            backup = File.Exists(path + ".bak") ? File.ReadAllBytes(path + ".bak") : null;
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
            yield return LoadCombatScene();
            yield return null;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            Debug.Log("ES_TEST_STAGE: cleanup begin");
            Time.timeScale = 1;
            var session = GameSession.Current;
            if (session) Object.Destroy(session.gameObject);
            yield return null;
            if (original != null) File.WriteAllBytes(path, original); else if (File.Exists(path)) File.Delete(path);
            if (backup != null) File.WriteAllBytes(path + ".bak", backup); else if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
        }
        [UnityTest] public IEnumerator SceneStartsPlayingWithSixMobileEnemies()
        {
            Debug.Log("ES_TEST_STAGE: patrol test");
            var session = GameSession.Current; Assert.That(session, Is.Not.Null); Assert.That(session.Paused, Is.False);
            Assert.That(session.hud.transform.Find("SafeArea/PauseMenu").gameObject.activeSelf, Is.False);
            var enemies = Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None); Assert.That(enemies.Length, Is.EqualTo(6));
            session.Continue(); yield return AdvanceGameplay(1.5f);
            bool moved = false;
            foreach (var enemy in enemies) if (enemy.CurrentState != EnemyBrain.State.Dead && enemy.GetComponent<UnityEngine.AI.NavMeshAgent>().velocity.sqrMagnitude > .01f) moved = true;
            Assert.That(moved, Is.True, "At least one enemy must patrol or chase");
            Assert.That(session.weapon.Ammo.Magazine, Is.EqualTo(24));
        }
        [UnityTest] public IEnumerator HeldFireConsumesRoundsAndReloadCompletes()
        {
            Debug.Log("ES_TEST_STAGE: fire test");
            var session = GameSession.Current; session.Continue(); session.input.SetButton("Fire", true);
            yield return AdvanceGameplay(.38f); session.input.SetButton("Fire", false);
            Assert.That(session.weapon.Ammo.Magazine, Is.LessThan(24));
            int total = session.weapon.Ammo.Magazine + session.weapon.Ammo.Reserve;
            session.weapon.StartReload(); yield return AdvanceGameplay(1.9f);
            Assert.That(session.weapon.Ammo.Magazine, Is.EqualTo(24));
            Assert.That(session.weapon.Ammo.Magazine + session.weapon.Ammo.Reserve, Is.EqualTo(total));
        }
        [UnityTest] public IEnumerator DeathRewardIsAwardedOnceAndExtractionPersists()
        {
            Debug.Log("ES_TEST_STAGE: extraction test");
            var session = GameSession.Current; session.Continue();
            foreach (var enemy in Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
            { enemy.GetComponent<Health>().Hit(1000); enemy.GetComponent<Health>().Hit(1000); }
            Assert.That(session.Data.defeated.Count, Is.EqualTo(6)); Assert.That(session.Data.experience, Is.EqualTo(150));
            session.player.Teleport(session.extraction.position + Vector3.up * .1f, 0);
            yield return null; yield return null;
            Assert.That(session.Won, Is.True); Assert.That(session.Data.experience, Is.EqualTo(250));
            yield return LoadCombatScene(); yield return null;
            Assert.That(GameSession.Current.Won, Is.True); Assert.That(GameSession.Current.Data.experience, Is.EqualTo(250));
            Assert.That(Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Length, Is.Zero);
        }
        [UnityTest] public IEnumerator GreetingProgressResumesNameObjectiveAfterSceneReload()
        {
            var session = GameSession.Current;
            session.Continue();
            Assert.That(session.director.HasObjective, Is.True);
            Assert.That(session.director.CurrentObjective, Does.Contain("greeting"));
            session.director.CompleteObjective();
            Assert.That(session.Data.english.Count, Is.EqualTo(1));
            Assert.That(session.Data.english[0].correct, Is.EqualTo(1));
            Assert.That(session.director.CurrentObjective, Does.Contain("name"));

            // Completing the greeting saves it; interrupt before answering the name prompt.
            yield return LoadCombatScene(); yield return null;
            session = GameSession.Current;
            session.Continue();
            Assert.That(session.director.CurrentObjective, Does.Contain("name"),
                "A saved greeting must not prevent the unfinished name objective from resuming");
            session.director.CompleteObjective();
            Assert.That(session.Data.english.FindAll(w => w.id == "name_question").Count, Is.EqualTo(1));
            Assert.That(session.director.HasObjective, Is.False);

            yield return LoadCombatScene(); yield return null;
            session = GameSession.Current;
            session.Continue();
            Assert.That(session.director.HasObjective, Is.False,
                "Completed English objectives must not restart after loading");
            Assert.That(session.Data.english.Count, Is.EqualTo(2));
        }

        [UnityTest] public IEnumerator GameplayTouchInputsDoNotPauseButBackgroundingDoes()
        {
            var session = GameSession.Current;
            foreach (string id in new[] { "Fire", "Aim", "Jump", "Crouch", "Reload", "Sprint" })
            {
                session.input.SetButton(id, true);
                yield return null; yield return null;
                session.input.SetButton(id, false);
                Assert.That(session.Paused, Is.False, id);
                Assert.That(session.hud.transform.Find("SafeArea/PauseMenu").gameObject.activeSelf, Is.False, id);
            }
            session.input.SetMove(Vector2.right); session.input.AddLook(Vector2.right);
            yield return null; yield return null;
            Assert.That(session.Paused, Is.False);
            session.input.ClearTouch();
            session.SendMessage("OnApplicationPause", true);
            Assert.That(session.Paused, Is.True);
            Assert.That(session.input.Blocked, Is.True);
            session.SendMessage("OnApplicationPause", false);
            Assert.That(session.Paused, Is.True, "Returning from background requires explicit Continue");
            session.Continue();
            Assert.That(session.Paused, Is.False);
            yield return null;
        }

        static IEnumerator LoadCombatScene()
        {
            Debug.Log("ES_TEST_STAGE: scene load begin");
            var operation = SceneManager.LoadSceneAsync("CombatLab");
            Assert.That(operation, Is.Not.Null, "CombatLab load did not start");
            float deadline = Time.realtimeSinceStartup + 30;
            while (!operation.isDone)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline),
                    "CombatLab load exceeded 30 real seconds");
                yield return null;
            }
            Debug.Log("ES_TEST_STAGE: scene load complete");
        }

        // Preserve simulated-time assertions, but never wait forever on a paused game.
        static IEnumerator AdvanceGameplay(float seconds)
        {
            float target = Time.time + seconds;
            float deadline = Time.realtimeSinceStartup + 15;
            while (Time.time < target)
            {
                Assert.That(Time.timeScale, Is.GreaterThan(0),
                    "Gameplay paused during test (check focus/pause callbacks)");
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline),
                    "Gameplay did not advance within 15 real seconds");
                yield return null;
            }
        }
    }
}
