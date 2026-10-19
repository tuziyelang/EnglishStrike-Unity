using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EnglishStrike.Tests
{
    // These tests temporarily isolate the game's save files and restore their original bytes.
    [PrebuildSetup("EnglishStrike.Tests.CombatSceneBuildSetup, EnglishStrike.EditTests")]
    public sealed class CombatIntegrationTests
    {
        byte[] original, backup;
        string path;
        string originalLayout;
        bool hadLayout;
        [UnitySetUp] public IEnumerator Setup()
        {
            Debug.Log("ES_TEST_STAGE: setup begin");
            Time.timeScale = 1;
            hadLayout = PlayerPrefs.HasKey(ButtonLayoutManager.PreferenceKey);
            originalLayout = hadLayout ? PlayerPrefs.GetString(ButtonLayoutManager.PreferenceKey) : null;
            PlayerPrefs.DeleteKey(ButtonLayoutManager.PreferenceKey);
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
            if (hadLayout) PlayerPrefs.SetString(ButtonLayoutManager.PreferenceKey, originalLayout);
            else PlayerPrefs.DeleteKey(ButtonLayoutManager.PreferenceKey);
            PlayerPrefs.Save();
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

        [UnityTest] public IEnumerator HudRaycastsRouteTouchesToControlsAndOnlyPauseButtonPauses()
        {
            var session = GameSession.Current;
            Canvas.ForceUpdateCanvases();
            foreach (var control in session.hud.GetComponentsInChildren<TouchControl>())
            {
                var rect = (RectTransform)control.transform;
                var e = new PointerEventData(EventSystem.current)
                {
                    pointerId = 42,
                    button = PointerEventData.InputButton.Left,
                    position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
                };
                var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(e, hits);
                Assert.That(hits.Count, Is.GreaterThan(0), control.name);
                Assert.That(hits[0].gameObject.GetComponentInParent<TouchControl>(), Is.SameAs(control), control.name);
                ExecuteEvents.Execute(hits[0].gameObject, e, ExecuteEvents.pointerDownHandler);
                yield return null; yield return null;
                ExecuteEvents.Execute(hits[0].gameObject, e, ExecuteEvents.pointerUpHandler);
                Assert.That(session.Paused, Is.False, control.name);
            }
            var pause = session.hud.transform.Find("SafeArea/PauseBtn").GetComponent<Button>();
            pause.onClick.Invoke();
            Assert.That(session.Paused, Is.True);
            Assert.That(session.input.Blocked, Is.True);
            pause.onClick.Invoke();
            Assert.That(session.Paused, Is.False);
        }

        [UnityTest] public IEnumerator FloatingJoystickCentersAtPointerAndRestoresHome()
        {
            var session = GameSession.Current;
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)session.hud.transform.Find("SafeArea/MoveBase");
            var control = rect.GetComponent<TouchControl>();
            var home = rect.anchoredPosition;
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) + new Vector2(12, 8);
            var e = new PointerEventData(EventSystem.current) { pointerId = 43, position = point };
            control.OnPointerDown(e);
            Canvas.ForceUpdateCanvases();
            Assert.That(Vector2.Distance(RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)), point), Is.LessThan(1));
            yield return null; yield return null;
            Assert.That(session.input.Move.sqrMagnitude, Is.LessThan(.001f));
            e.position += new Vector2(80, 0); control.OnDrag(e);
            yield return null; yield return null;
            Assert.That(session.input.Move.x, Is.GreaterThan(0));
            control.OnPointerUp(e);
            yield return null; yield return null;
            Assert.That(rect.anchoredPosition, Is.EqualTo(home));
            Assert.That(session.input.Move, Is.EqualTo(Vector2.zero));
        }

        [UnityTest] public IEnumerator LayoutEditingBlocksFireSavesAcrossReloadAndCanCancel()
        {
            var session = GameSession.Current; session.TogglePause();
            var editor = session.hud.GetComponent<ButtonLayoutEditor>();
            editor.BeginEditing(); Assert.That(editor.IsEditing, Is.True);
            int rounds = session.weapon.Ammo.Magazine;
            var fire = session.hud.transform.Find("SafeArea/Fire").GetComponent<TouchControl>();
            fire.OnPointerDown(new PointerEventData(EventSystem.current) { pointerId = 42 });
            yield return null; yield return null;
            Assert.That(session.input.Fire, Is.False);
            Assert.That(session.weapon.Ammo.Magazine, Is.EqualTo(rounds));
            var safe = (RectTransform)session.hud.transform.Find("SafeArea");
            var target = safe.rect.min + Vector2.Scale(safe.rect.size, new Vector2(.65f, .4f));
            editor.MoveButton("Fire", RectTransformUtility.WorldToScreenPoint(null, safe.TransformPoint(target)), null);
            editor.SaveEditing();
            Assert.That(session.Paused, Is.True);
            Assert.That(ButtonLayoutManager.Load().buttons.Find(b => b.id == "Fire").x, Is.EqualTo(.65f).Within(.001f));
            yield return LoadCombatScene(); yield return null;
            session = GameSession.Current;
            var fireRect = (RectTransform)session.hud.transform.Find("SafeArea/Fire");
            Assert.That((fireRect.anchorMin.x + fireRect.anchorMax.x) / 2, Is.EqualTo(.65f).Within(.001f));
            session.TogglePause(); editor = session.hud.GetComponent<ButtonLayoutEditor>(); editor.BeginEditing();
            editor.ResetPreview(); editor.CancelEditing();
            Assert.That((fireRect.anchorMin.x + fireRect.anchorMax.x) / 2, Is.EqualTo(.65f).Within(.001f));
            editor.BeginEditing();
            session.Continue();
            Assert.That(editor.IsEditing, Is.False);
            Assert.That(session.Paused, Is.False);
            Assert.That(session.input.Blocked, Is.False);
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
