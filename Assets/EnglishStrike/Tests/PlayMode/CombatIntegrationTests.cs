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
        [UnityTest] public IEnumerator SceneStartsPlayingWithThreeLabeledMobileRobots()
        {
            Debug.Log("ES_TEST_STAGE: patrol test");
            var session = GameSession.Current; Assert.That(session, Is.Not.Null); Assert.That(session.Paused, Is.False);
            Assert.That(session.hud.transform.Find("SafeArea/PauseMenu").gameObject.activeSelf, Is.False);
            var enemies = Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None); Assert.That(enemies.Length, Is.EqualTo(3));
            Assert.That(Object.FindObjectsByType<EnglishTarget>(FindObjectsSortMode.None).Length, Is.EqualTo(3));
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
        [UnityTest] public IEnumerator DirectDamageCannotKillOptionsOrAwardCombatXp()
        {
            Debug.Log("ES_TEST_STAGE: extraction test");
            var session = GameSession.Current; session.Continue();
            foreach (var enemy in Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
            { enemy.GetComponent<Health>().Hit(1000); enemy.GetComponent<Health>().Hit(1000); }
            Assert.That(session.Data.defeated.Count, Is.Zero); Assert.That(session.Data.experience, Is.Zero);
            foreach (var target in session.listening.Targets)
                Assert.That(target.GetComponent<Health>().Dead, Is.False);
            session.player.Teleport(session.extraction.position + Vector3.up * .1f, 0);
            yield return null; yield return null;
            Assert.That(session.Won, Is.False); Assert.That(session.Data.experience, Is.Zero);
            yield return LoadCombatScene(); yield return null;
            Assert.That(GameSession.Current.Won, Is.False); Assert.That(GameSession.Current.Data.experience, Is.Zero);
            Assert.That(Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Length, Is.EqualTo(3));
        }
        [UnityTest] public IEnumerator ReplayAndHintButtonsCannotGrantCorrectness()
        {
            var session = GameSession.Current;
            session.Continue();
            var radio = session.hud.transform.Find("SafeArea/Radio");
            Assert.That(radio.GetComponentsInChildren<Button>().Length, Is.EqualTo(2));
            foreach (var button in radio.GetComponentsInChildren<Button>()) button.onClick.Invoke();
            Assert.That(session.Data.english.Count, Is.Zero);
            Assert.That(session.Data.experience, Is.Zero);
            yield return LoadCombatScene(); yield return null;
            session = GameSession.Current;
            Assert.That(session.listening.Model.RoundIndex, Is.Zero);
            Assert.That(session.Data.english.Count, Is.Zero);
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

        [UnityTest] public IEnumerator RealWeaponHitCorrectsWrongAnswerThenAwardsCorrectOnce()
        {
            yield return AwaitAnswer();
            var session = GameSession.Current;
            var wrong = Option("hello");
            Vector3 before = wrong.transform.position;
            yield return AdvanceGameplay(.5f);
            Assert.That(Vector3.Distance(before, wrong.transform.position), Is.GreaterThan(.05f));
            float health = wrong.GetComponent<Health>().Current;
            yield return AimAndShoot(wrong);
            Assert.That(session.Data.experience, Is.Zero);
            Assert.That(wrong.gameObject.activeSelf, Is.True);
            Assert.That(wrong.GetComponent<Health>().Current, Is.EqualTo(health));
            var progress = session.Data.english.Find(w => w.id == "listen-morning");
            Assert.That(progress.incorrect, Is.EqualTo(1)); Assert.That(progress.correct, Is.Zero);
            Assert.That(progress.lastWrongAnswer, Is.EqualTo("Hello!"));
            long previousShot = session.weapon.LastShotId;
            yield return AwaitAnswer();
            Assert.That(wrong.ReceiveShot(previousShot), Is.EqualTo(ListeningCombatModel.HitResult.Ignored));
            Assert.That(progress.incorrect, Is.EqualTo(1));
            yield return AimAndShoot(Option("morning"));
            Assert.That(session.Data.experience, Is.EqualTo(25)); Assert.That(progress.correct, Is.EqualTo(1));
            var restored = new SaveRepository(Application.persistentDataPath).Load();
            Assert.That(restored.experience, Is.EqualTo(25));
            Assert.That(restored.english.Find(w => w.id == "listen-morning").incorrect, Is.EqualTo(1));
        }

        [UnityTest] public IEnumerator FivePhysicalAnswersCompleteAndReloadWithoutDuplicateRewards()
        {
            EnglishTarget previousCorrect = null;
            for (int i = 0; i < 5; i++)
            {
                yield return AwaitAnswer();
                var session = GameSession.Current;
                Assert.That(session.listening.Model.RoundIndex, Is.EqualTo(i));
                Assert.That(session.voice.CurrentClip.name, Is.EqualTo(session.listening.Model.CurrentRound.voicePhraseId));
                var correct = Option(session.listening.Model.CurrentRound.correctAnswerId);
                Assert.That(correct, Is.Not.SameAs(previousCorrect), "Correct answers must not remain in one lane");
                previousCorrect = correct;
                yield return AimAndShoot(correct);
                Assert.That(session.Data.experience, Is.EqualTo((i + 1) * 25));
                float deadline = Time.realtimeSinceStartup + 15;
                while (!session.Won && session.listening.Model.RoundIndex == i)
                { Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline)); yield return null; }
            }
            Assert.That(GameSession.Current.Paused, Is.True);
            Assert.That(GameSession.Current.Data.listening.streak, Is.EqualTo(5));
            yield return LoadCombatScene(); yield return null;
            Assert.That(GameSession.Current.Won, Is.True);
            Assert.That(GameSession.Current.Data.experience, Is.EqualTo(125));
            Assert.That(GameSession.Current.Data.english.TrueForAll(w => w.correct == 1), Is.True);
        }

        [UnityTest] public IEnumerator WallAndMissDoNotSubmitAnswers()
        {
            yield return AwaitAnswer();
            var session = GameSession.Current; session.player.enabled = false;
            var cam = session.player.viewCamera.transform;
            cam.rotation = Quaternion.LookRotation(new Vector3(0, -1, .2f));
            session.weapon.SendMessage("Fire");
            cam.rotation = Quaternion.LookRotation(Vector3.up);
            session.weapon.SendMessage("Fire");
            Assert.That(session.Data.english, Is.Empty); Assert.That(session.Data.experience, Is.Zero);
            Assert.That(session.weapon.Ammo.Magazine, Is.EqualTo(22));
        }

        [UnityTest] public IEnumerator PauseStopsPromptAndBlocksWeaponUntilExplicitContinue()
        {
            var session = GameSession.Current;
            session.TogglePause();
            Assert.That(session.voice.IsPlaying, Is.False);
            int ammo = session.weapon.Ammo.Magazine;
            session.weapon.SendMessage("Fire");
            Assert.That(session.weapon.Ammo.Magazine, Is.EqualTo(ammo));
            Assert.That(session.listening.Targets[0].ReceiveShot(1), Is.EqualTo(ListeningCombatModel.HitResult.Ignored));
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(session.Data.english, Is.Empty);
            session.Continue(); yield return AwaitAnswer();
            Assert.That(session.Paused, Is.False);
        }

        [UnityTest] public IEnumerator MutedVoiceBlocksCompletionUntilAudioIsRestoredAndReplayed()
        {
            var session = GameSession.Current;
            session.voice.SetVolume(0); session.listening.Replay(); yield return null;
            Assert.That(session.listening.Model.State, Is.EqualTo(ListeningCombatModel.Phase.AudioUnavailable));
            foreach (var target in session.listening.Targets)
                Assert.That(target.ReceiveShot(90), Is.EqualTo(ListeningCombatModel.HitResult.Ignored));
            Assert.That(session.Data.english, Is.Empty); Assert.That(session.Data.experience, Is.Zero);
            session.voice.SetVolume(.85f); session.listening.Replay(); yield return AwaitAnswer();
            Assert.That(session.listening.Model.State, Is.EqualTo(ListeningCombatModel.Phase.AwaitShot));
        }

        [UnityTest] public IEnumerator ThreePointerMoveLookAndFireCoexistAndRespectPointerOwnership()
        {
            var session = GameSession.Current;
            var move = session.hud.transform.Find("SafeArea/MoveBase").GetComponent<TouchControl>();
            var look = session.hud.transform.Find("SafeArea/LookZone").GetComponent<TouchControl>();
            var fire = session.hud.transform.Find("SafeArea/Fire").GetComponent<TouchControl>();
            var rect = (RectTransform)move.transform;
            var m = new PointerEventData(EventSystem.current) { pointerId = 1, position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) };
            var l = new PointerEventData(EventSystem.current) { pointerId = 2, delta = new Vector2(15, 3) };
            var f = new PointerEventData(EventSystem.current) { pointerId = 3 };
            Quaternion rotation = session.player.viewCamera.transform.rotation;
            move.OnPointerDown(m); m.position += new Vector2(60, 0); move.OnDrag(m);
            look.OnPointerDown(l); fire.OnPointerDown(f);
            for (int i = 0; i < 10; i++) { look.OnDrag(l); yield return null; }
            Assert.That(session.input.Move.x, Is.GreaterThan(0));
            Assert.That(Quaternion.Angle(rotation, session.player.viewCamera.transform.rotation), Is.GreaterThan(.01f));
            Assert.That(session.weapon.Ammo.Magazine, Is.LessThan(24)); Assert.That(session.Paused, Is.False);
            move.OnPointerUp(new PointerEventData(EventSystem.current) { pointerId = 999 });
            fire.OnPointerUp(f); look.OnPointerUp(l); yield return null; yield return null;
            Assert.That(session.input.Move.x, Is.GreaterThan(0));
            move.OnPointerUp(m); yield return null; yield return null;
            Assert.That(session.input.Move, Is.EqualTo(Vector2.zero)); Assert.That(session.input.Fire, Is.False);
        }

        [UnityTest] public IEnumerator GeneratedHudTracksHealthAmmoReloadAndUnscaledFeedback()
        {
            var session = GameSession.Current;
            var hud = session.hud;
            Assert.That(hud.GetComponent<Canvas>().renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            Assert.That(hud.Combat, Is.Not.Null); Assert.That(hud.ListeningCard, Is.Not.Null);
            Assert.That(hud.Touch, Is.Not.Null);
            var health = session.player.GetComponent<Health>();
            health.Hit(10);
            Assert.That(hud.transform.Find("SafeArea/DamageFlash").GetComponent<Image>().enabled, Is.True);
            yield return null; yield return null;
            Assert.That(hud.transform.Find("SafeArea/HudBar/Health").GetComponent<Text>().text, Does.Contain("90"));
            Assert.That(hud.transform.Find("SafeArea/HudBar/HealthTrack/HealthFill").GetComponent<Image>().fillAmount, Is.EqualTo(.9f).Within(.001f));
            session.weapon.SendMessage("Fire");
            yield return null; yield return null;
            Assert.That(hud.transform.Find("SafeArea/AmmoPanel/Ammo").GetComponent<Text>().text, Does.StartWith("23 /"));
            session.weapon.StartReload();
            yield return null; yield return null;
            Assert.That(hud.transform.Find("SafeArea/AmmoPanel/ReloadStatus").GetComponent<Text>().text, Does.StartWith("RELOADING"));
            session.TogglePause(); hud.HitMarker(true);
            Assert.That(hud.transform.Find("SafeArea/HitMarker").GetComponent<Image>().enabled, Is.True);
            yield return new WaitForSecondsRealtime(.35f);
            Assert.That(hud.transform.Find("SafeArea/HitMarker").GetComponent<Image>().enabled, Is.False);
            Assert.That(hud.transform.Find("SafeArea/DamageFlash").GetComponent<Image>().enabled, Is.False);
            foreach (string path in new[] { "HudBar", "AmmoPanel", "Crosshair", "HitMarker", "DamageFlash", "Radio" })
                Assert.That(hud.transform.Find("SafeArea/" + path).GetComponent<Image>().raycastTarget, Is.False, path);
        }

        [UnityTest] public IEnumerator AnswerFeedbackIsDecorativeAndDoesNotAlterLearningState()
        {
            var session = GameSession.Current;
            var hud = session.hud;
            var view = hud.transform.Find("SafeArea/AnswerFeedback");
            Assert.That(view, Is.Not.Null);
            var group = view.GetComponent<CanvasGroup>();
            Assert.That(group, Is.Not.Null);
            Assert.That(group.blocksRaycasts, Is.False);
            Assert.That(group.interactable, Is.False);
            Assert.That(view.GetComponent<Image>().raycastTarget, Is.False);
            int xpBefore = session.Data.experience;
            int completedBefore = session.Data.listening.completedQuestions.Count;

            hud.ShowAnswerFeedback(true, "Good morning!");
            Assert.That(group.alpha, Is.EqualTo(1));
            Assert.That(view.Find("FeedbackTitle").GetComponent<Text>().text, Does.Contain("CORRECT"));
            hud.ShowAnswerFeedback(false, "Listen again");
            Assert.That(view.Find("FeedbackTitle").GetComponent<Text>().text, Is.EqualTo("TRY AGAIN"));
            Assert.That(session.Data.experience, Is.EqualTo(xpBefore));
            Assert.That(session.Data.listening.completedQuestions.Count, Is.EqualTo(completedBefore));
            yield return new WaitForSecondsRealtime(2.15f);
            Assert.That(group.alpha, Is.LessThan(.03f), "Feedback must disappear on unscaled time, even while paused.");
        }

        [UnityTest] public IEnumerator FrontEndShowsCoverHomeAndMissionWithoutMutatingRun()
        {
            var session = GameSession.Current;
            int xp = session.Data.experience;
            int completed = session.Data.listening.completedQuestions.Count;
            session.TogglePause();
            Assert.That(session.Paused, Is.True);
            session.hud.ShowCover();
            var flow = session.hud.FrontEnd;
            var panel = session.hud.transform.Find("SafeArea/FrontEndScreens");
            Assert.That(flow.Visible, Is.True);
            Assert.That(flow.CurrentScreen, Is.EqualTo("Cover"));
            Assert.That(panel.GetComponent<Image>().raycastTarget, Is.True);
            Assert.That(session.hud.transform.Find("SafeArea/PauseMenu").gameObject.activeSelf, Is.False);
            panel.Find("Cover/Enter").GetComponent<Button>().onClick.Invoke();
            Assert.That(flow.CurrentScreen, Is.EqualTo("Home"));
            Assert.That(panel.Find("Home/PlayerStats/PlayerProgress").GetComponent<Text>().text,
                Does.Contain("TOTAL XP"));
            panel.Find("Home/Brief").GetComponent<Button>().onClick.Invoke();
            Assert.That(flow.CurrentScreen, Is.EqualTo("MissionBrief"));
            Assert.That(panel.Find("MissionBrief/MissionCard/BriefInfo").GetComponent<Text>().text,
                Does.Contain("CORRECT SHOT"));
            Assert.That(session.Data.experience, Is.EqualTo(xp));
            Assert.That(session.Data.listening.completedQuestions.Count, Is.EqualTo(completed));
            panel.Find("MissionBrief/Resume").GetComponent<Button>().onClick.Invoke();
            Assert.That(session.Paused, Is.False);
            Assert.That(flow.Visible, Is.False);
            yield return null;
        }

        [UnityTest] public IEnumerator FrontEndResultsDefeatAndSettingsUseExistingMenuState()
        {
            var session = GameSession.Current;
            session.TogglePause();
            var panel = session.hud.transform.Find("SafeArea/FrontEndScreens");
            session.hud.ShowMenu("LISTENING TRAINING COMPLETE");
            Assert.That(session.hud.FrontEnd.CurrentScreen, Is.EqualTo("TrainingResults"));
            Assert.That(panel.Find("TrainingResults/ResultCard/ResultStats").GetComponent<Text>().text,
                Does.Contain("CORRECT ANSWERS"));
            session.hud.ShowMenu("SUIT OFFLINE / RETRY CHECKPOINT");
            Assert.That(session.hud.FrontEnd.CurrentScreen, Is.EqualTo("Defeat"));
            session.hud.FrontEnd.ShowHome();
            panel.Find("Home/Settings").GetComponent<Button>().onClick.Invoke();
            Assert.That(session.hud.FrontEnd.Visible, Is.False);
            Assert.That(session.hud.transform.Find("SafeArea/PauseMenu").gameObject.activeSelf, Is.True);
            Assert.That(session.Paused, Is.True);
            session.Continue();
            yield return null;
        }

        [UnityTest] public IEnumerator FourPointersMoveLookFireAimWithoutStealingEachOther()
        {
            var hud = GameSession.Current.hud; var input = GameSession.Current.input;
            var move = hud.transform.Find("SafeArea/MoveBase").GetComponent<TouchControl>();
            var look = hud.transform.Find("SafeArea/LookZone").GetComponent<TouchControl>();
            var fire = hud.transform.Find("SafeArea/Fire").GetComponent<TouchControl>();
            var aim = hud.transform.Find("SafeArea/ADS").GetComponent<TouchControl>();
            var rect = (RectTransform)move.transform;
            var m = new PointerEventData(EventSystem.current) { pointerId = 101, position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) };
            var l = new PointerEventData(EventSystem.current) { pointerId = 102, delta = new Vector2(10, 2) };
            var f = new PointerEventData(EventSystem.current) { pointerId = 103 };
            var a = new PointerEventData(EventSystem.current) { pointerId = 104 };
            move.OnPointerDown(m); m.position += new Vector2(80, 0); move.OnDrag(m);
            look.OnPointerDown(l); fire.OnPointerDown(f); aim.OnPointerDown(a); look.OnDrag(l);
            Assert.That(hud.Touch.ActivePointerCount, Is.EqualTo(4));
            aim.OnPointerUp(f); // A different finger cannot release ADS.
            fire.OnPointerUp(a);
            yield return null; yield return null;
            Assert.That(input.Move.x, Is.GreaterThan(0)); Assert.That(input.Fire && input.Aim, Is.True);
            fire.OnPointerUp(f); look.OnPointerDown(f); // Only now can this finger become a look pointer.
            Assert.That(hud.Touch.ActivePointerCount, Is.EqualTo(3), "Look already has an owner");
            yield return null; yield return null;
            Assert.That(input.Fire, Is.False); Assert.That(input.Aim, Is.True);
            move.OnPointerUp(m); look.OnPointerUp(l); aim.OnPointerUp(a);
            Assert.That(hud.Touch.ActivePointerCount, Is.Zero);
        }

        [UnityTest] public IEnumerator PauseInvalidatesPointersAndStaleEventsCannotResumeShooting()
        {
            var session = GameSession.Current;
            var fire = session.hud.transform.Find("SafeArea/Fire").GetComponent<TouchControl>();
            var look = session.hud.transform.Find("SafeArea/LookZone").GetComponent<TouchControl>();
            var f = new PointerEventData(EventSystem.current) { pointerId = 111 };
            var l = new PointerEventData(EventSystem.current) { pointerId = 112, delta = new Vector2(90, 20) };
            fire.OnPointerDown(f); look.OnPointerDown(l); look.OnDrag(l);
            yield return null; yield return null;
            Assert.That(session.input.Fire, Is.True);
            session.TogglePause();
            Assert.That(session.input.Fire, Is.False, "Clear published inputs immediately, without waiting for Update");
            Assert.That(session.input.Look, Is.EqualTo(Vector2.zero));
            Assert.That(session.hud.Touch.ActivePointerCount, Is.Zero);
            session.input.SetButton("Fire", true); session.input.AddLook(Vector2.one * 500);
            int ammo = session.weapon.Ammo.Magazine;
            session.Continue();
            look.OnDrag(l); fire.OnPointerUp(f);
            yield return null; yield return null;
            Assert.That(session.input.Fire, Is.False); Assert.That(session.input.Look, Is.EqualTo(Vector2.zero));
            Assert.That(session.weapon.Ammo.Magazine, Is.EqualTo(ammo));
            fire.OnPointerDown(f); Assert.That(session.hud.Touch.ActivePointerCount, Is.EqualTo(1));
            fire.OnPointerUp(f);
        }

        [UnityTest] public IEnumerator DuplicatePointerCannotAlsoPressFireAndCancelReleasesOwner()
        {
            var hud = GameSession.Current.hud;
            var aim = hud.transform.Find("SafeArea/ADS").GetComponent<TouchControl>();
            var fire = hud.transform.Find("SafeArea/Fire").GetComponent<TouchControl>();
            var mouse = new PointerEventData(EventSystem.current) { pointerId = -1 };
            aim.OnPointerDown(mouse); fire.OnPointerDown(mouse);
            yield return null; yield return null;
            Assert.That(GameSession.Current.input.Aim, Is.True);
            Assert.That(GameSession.Current.input.Fire, Is.False);
            Assert.That(hud.Touch.ActivePointerCount, Is.EqualTo(1));
            aim.OnCancel(new BaseEventData(EventSystem.current));
            yield return null; yield return null;
            Assert.That(GameSession.Current.input.Aim, Is.False); Assert.That(hud.Touch.ActivePointerCount, Is.Zero);
            fire.OnPointerDown(mouse); fire.gameObject.SetActive(false);
            yield return null; yield return null;
            Assert.That(GameSession.Current.input.Fire, Is.False);
            fire.gameObject.SetActive(true); fire.OnPointerDown(mouse);
            GameSession.Current.input.SendMessage("OnApplicationFocus", false);
            Assert.That(hud.Touch.ActivePointerCount, Is.Zero); Assert.That(GameSession.Current.input.Fire, Is.False);
            fire.OnPointerDown(mouse); hud.Touch.enabled = false;
            Assert.That(hud.Touch.ActivePointerCount, Is.Zero); Assert.That(GameSession.Current.input.Fire, Is.False);
            hud.Touch.enabled = true;
        }

        [UnityTest] public IEnumerator JoystickUsesCanvasCoordinatesAcrossDifferentScales()
        {
            var hud = GameSession.Current.hud;
            var canvas = hud.GetComponent<Canvas>(); var scaler = hud.GetComponent<CanvasScaler>();
            var move = hud.transform.Find("SafeArea/MoveBase").GetComponent<TouchControl>();
            var rect = (RectTransform)move.transform;
            float originalScale = canvas.scaleFactor; bool wasFloating = move.floating;
            scaler.enabled = false; move.floating = false;
            try
            {
                foreach (float scale in new[] { .5f, 1f, 2f })
                {
                    canvas.scaleFactor = scale; Canvas.ForceUpdateCanvases();
                    float radius = Mathf.Min(rect.rect.width, rect.rect.height) * .36f;
                    var local = rect.rect.center + Vector2.right * radius * .5f;
                    var pointer = new PointerEventData(EventSystem.current) { pointerId = 121, position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(local)) };
                    move.OnPointerDown(pointer);
                    Assert.That(hud.Touch.MoveInput.x, Is.EqualTo(.5f).Within(.005f), "Canvas scale " + scale);
                    Assert.That(Mathf.Abs(hud.Touch.MoveInput.y), Is.LessThan(.005f));
                    move.OnPointerUp(pointer);
                }
            }
            finally { canvas.scaleFactor = originalScale; scaler.enabled = true; move.floating = wasFloating; }
            yield return null;
        }

        [UnityTest] public IEnumerator ListeningCardRefreshReusesButtonsAndOnlyInvokesLatestCallbacks()
        {
            var hud = GameSession.Current.hud;
            int replayCount = 0, hintCount = 0;
            for (int i = 0; i < 10; i++) hud.ShowListeningRadio("Listen and shoot", "", () => replayCount++, () => hintCount++, false);
            var card = hud.transform.Find("SafeArea/Radio");
            var replay = card.Find("ReplayBtn").GetComponent<Button>();
            var hints = card.Find("HintBtn").GetComponent<Button>();
            Assert.That(card.GetComponentsInChildren<Button>().Length, Is.EqualTo(2));
            replay.onClick.Invoke(); hints.onClick.Invoke();
            Assert.That(replayCount, Is.EqualTo(1)); Assert.That(hintCount, Is.EqualTo(1));
            hud.ShowListeningRadio("Updated prompt", "", () => replayCount += 10, () => hintCount += 10, false);
            replay.onClick.Invoke(); hints.onClick.Invoke();
            Assert.That(replayCount, Is.EqualTo(11)); Assert.That(hintCount, Is.EqualTo(11));
            Assert.That(GameSession.Current.Data.experience, Is.Zero); Assert.That(GameSession.Current.Data.english, Is.Empty);
            yield return null;
        }

        [UnityTest] public IEnumerator ModelSocketsAreEmptyAndAttachingVisualPreservesAnchorsAndPhysics()
        {
            var session = GameSession.Current;
            var weaponSocket = session.weapon.GetComponent<UI.WeaponMountPoint>();
            Assert.That(weaponSocket, Is.Not.Null); Assert.That(weaponSocket.weaponMount.childCount, Is.Zero);
            Assert.That(weaponSocket.muzzlePoint, Is.SameAs(session.weapon.muzzle));
            var anchor = new GameObject("FutureAnchor"); anchor.transform.SetParent(weaponSocket.weaponMount, false);
            var visual = new GameObject("ImportedVisualTest");
            Assert.That(weaponSocket.AttachModel(visual), Is.True);
            Assert.That(weaponSocket.AttachModel(visual), Is.True, "Attaching the same visual must be idempotent");
            var replacement = new GameObject("ImportedVisualReplacement");
            Assert.That(weaponSocket.AttachModel(replacement), Is.True);
            Assert.That(weaponSocket.AttachModel(session.weapon.gameObject), Is.False, "Reject a hierarchy cycle");
            yield return null;
            Assert.That(anchor, Is.Not.Null); Assert.That(anchor.transform.parent, Is.EqualTo(weaponSocket.weaponMount));
            Assert.That(weaponSocket.muzzlePoint, Is.SameAs(session.weapon.muzzle));
            foreach (var enemy in session.listening.Targets)
            {
                var socket = enemy.GetComponent<UI.EnemyMountPoint>();
                Assert.That(socket, Is.Not.Null); Assert.That(socket.modelMount.childCount, Is.Zero);
                int hitboxes = enemy.GetComponentsInChildren<Collider>().Length;
                Assert.That(socket.AttachModel(new GameObject("RobotVisualTest")), Is.True);
                Assert.That(enemy.GetComponentsInChildren<Collider>().Length, Is.EqualTo(hitboxes));
                Assert.That(enemy.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled, Is.True);
            }
        }

        static EnglishTarget Option(string id)
        {
            foreach (var target in GameSession.Current.listening.Targets) if (target.AnswerId == id) return target;
            Assert.Fail("Missing answer target: " + id); return null;
        }
        static IEnumerator AwaitAnswer()
        {
            float deadline = Time.realtimeSinceStartup + 15;
            while (GameSession.Current.listening.Model.State != ListeningCombatModel.Phase.AwaitShot)
            {
                Assert.That(GameSession.Current.listening.InitializationError, Is.Null);
                Assert.That(GameSession.Current.listening.Model.State, Is.Not.EqualTo(ListeningCombatModel.Phase.AudioUnavailable),
                    "A real imported voice clip must start and finish before this test can shoot");
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Voice prompt did not finish");
                yield return null;
            }
        }
        static IEnumerator AimAndShoot(EnglishTarget target)
        {
            var session = GameSession.Current;
            session.input.SetButton("Aim", true); yield return null; yield return null;
            session.player.enabled = false;
            Collider largest = null; float volume = 0;
            foreach (var collider in target.GetComponentsInChildren<Collider>())
            {
                var size = collider.bounds.size; float candidate = size.x * size.y * size.z;
                if (candidate > volume) { volume = candidate; largest = collider; }
            }
            Assert.That(largest, Is.Not.Null);
            var cam = session.player.viewCamera.transform;
            cam.rotation = Quaternion.LookRotation(largest.bounds.center - cam.position);
            Physics.SyncTransforms();
            Assert.That(Physics.Raycast(cam.position, cam.forward, out var hit, 100, (1 << 0) | (1 << 10)), Is.True);
            Assert.That(hit.collider.GetComponentInParent<EnglishTarget>(), Is.SameAs(target));
            long shot = session.weapon.LastShotId;
            session.weapon.SendMessage("Fire");
            Assert.That(session.weapon.LastShotId, Is.EqualTo(shot + 1));
            session.input.SetButton("Aim", false);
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
