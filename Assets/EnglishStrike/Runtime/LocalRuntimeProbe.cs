using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace EnglishStrike
{
    // Enabled only by an explicit --es-local-smoke argument in a local player.
    public sealed class LocalRuntimeProbe : MonoBehaviour
    {
        [Serializable] sealed class Report
        {
            public string unityVersion, device, gpu, scene, note;
            public int width, height, frameSamples, errors;
            public int activeSentries, activeDrones, visibleDetailedRobotRenderers;
            public int onScreenTouchControls;
            public float meanFrameMs, p95FrameMs, p99FrameMs, movedMetres;
            public float streetWalkMetres, streetWalkEndZ;
            public long shots;
            public bool screenshotSaved, aimScreenshotSaved, pauseScreenshotSaved, pauseAndResumeWorked;
            public bool armsRendered, recoilChecked, reloadChecked, followUpShot;
            public float magazineTravel;
            public int visibleAnswerMarkers;
            public bool listeningReady, textFallback, wrongHitRegistered, targetKnockedDown, trainingComplete, towerEntered, towerSavePosition;
            public int correctRobotHits, enteredStreetRooms;
            public Vector3 towerPosition;
            public int routePatrolsReached, routeEnemiesDefeated;
            public bool patrolDamagedPlayer, routeProgressSaved, reachedPatrolWithoutTraining;
            public int vocabularyPatrolsVisible, vocabularyPatrolsHeard, vocabularyReplays;
            public bool walkedToRiver, bridgeVisible;
            public bool boardedBridge, switchedWeapons, rotarySpinAndFire, separateAmmo, bridgeStateSaved;
            public int bridgeDefeated;
            public bool legacyBeaconRemoved, underBridgeReachable, underBridgeLookout, underBridgeReturn;
            public Vector3 underBridgePosition;
            public int grade3Lessons, grade3AudioItems, grade3AddedDefeated;
            public bool grade3LegacySaveRecovered, grade3BookAndDialogue, grade3RestartPreservedLearning;
        }
        int errors;
        readonly List<float> frames = new List<float>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if (Application.isEditor || Array.IndexOf(Environment.GetCommandLineArgs(), "--es-local-smoke") < 0) return;
            var go = new GameObject("LocalRuntimeProbe");
            go.AddComponent<LocalRuntimeProbe>();
            DontDestroyOnLoad(go);
        }
        void OnEnable() { Application.logMessageReceived += Log; }
        void OnDisable() { Application.logMessageReceived -= Log; }
        void Log(string message, string stack, LogType type)
        { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors++; }
        IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            bool wuhanTest = Array.IndexOf(args, "--es-wuhan-check") >= 0;
            bool routeTest = Array.IndexOf(args, "--es-route-check") >= 0;
            bool vocabularyTest = Array.IndexOf(args, "--es-vocabulary-check") >= 0;
            bool riverTest = Array.IndexOf(args, "--es-river-check") >= 0;
            bool bridgeTest = Array.IndexOf(args, "--es-bridge-check") >= 0;
            bool underBridgeTest = Array.IndexOf(args, "--es-under-bridge-check") >= 0;
            bool grade3Test = Array.IndexOf(args, "--es-grade3-check") >= 0;
            int index = Array.IndexOf(args, "--es-report");
            string folder = index >= 0 && index + 1 < args.Length ? args[index + 1] : Path.Combine(Application.persistentDataPath, "LocalProbe");
            Directory.CreateDirectory(folder);
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return new WaitForSecondsRealtime(3);
            var input = FindFirstObjectByType<InputRouter>();
            var motor = FindFirstObjectByType<FpsMotor>();
            var weapon = FindFirstObjectByType<Weapon>();
            var initialGame = GameSession.Current;
            bool oldSaveRecovered = grade3Test && initialGame && initialGame.Data.grade3RouteStarted &&
                initialGame.Data.experience == 125 && initialGame.Data.english.Exists(word => word.id == "migration-proof" && word.correct == 3) &&
                initialGame.Data.defeated.FindAll(id => id.StartsWith("wuhan-patrol-", StringComparison.Ordinal)).Count == 8 &&
                initialGame.RouteEnemiesRemaining == 14 && motor.transform.position.z < -15 &&
                FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Count(enemy => enemy.routeCombatant && enemy.isActiveAndEnabled) == 14;
            // Keep this explicit diagnostic repeatable without altering normal boot/save behavior.
            if (motor) motor.Teleport(new Vector3(0, .1f, -16), wuhanTest || routeTest ? 151 : 0);
            yield return null;
            Vector3 start = motor ? motor.transform.position : Vector3.zero;
            long initialShots = weapon ? weapon.LastShotId : 0;
            float began = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - began < 12)
            {
                float elapsed = Time.realtimeSinceStartup - began;
                if (input)
                {
                    input.SetMove(elapsed < .7f ? Vector2.up : Vector2.zero);
                    input.SetButton("Fire", elapsed > 1 && elapsed < 1.8f);
                }
                if (elapsed > 2) frames.Add(Time.unscaledDeltaTime * 1000);
                yield return null;
            }
            if (input) input.ClearTouch();
            float moved = motor ? Vector3.Distance(start, motor.transform.position) : 0;
            long shots = weapon ? weapon.LastShotId - initialShots : 0;
            if (wuhanTest && motor)
            {
                motor.Teleport(new Vector3(0, .1f, -12.75f), 0);
                yield return new WaitForSecondsRealtime(.20f);
            }
            string screenshot = Path.Combine(folder, "runtime.png");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(screenshot);
            float deadline = Time.realtimeSinceStartup + 5;
            while (!File.Exists(screenshot) && Time.realtimeSinceStartup < deadline) yield return null;
            var session = GameSession.Current;
            if (session && Array.IndexOf(args, "--es-visual-capture") >= 0)
                yield return WuhanStreetCapture.Take(session, folder);
            bool checkHud = Array.IndexOf(args, "--es-hud-check") >= 0;
            int answerMarkers = 0;
            if (checkHud && session)
                foreach (var label in session.hud.GetComponentsInChildren<UnityEngine.UI.Text>())
                    if (label.enabled && label.name == "DesktopAnswerMarker") answerMarkers++;
            bool captureAim = Array.IndexOf(args, "--es-fab-ads") >= 0;
            string aimScreenshot = Path.Combine(folder, "runtime-aim.png");
            if (captureAim && input)
            {
                input.SetButton("Aim", true);
                yield return new WaitForSecondsRealtime(.65f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(aimScreenshot);
                deadline = Time.realtimeSinceStartup + 5;
                while (!File.Exists(aimScreenshot) && Time.realtimeSinceStartup < deadline) yield return null;
                input.ClearTouch();
            }
            string pauseScreenshot = Path.Combine(folder, "pause.png");
            bool pauseWorked = false;
            if (checkHud && session && !session.Paused)
            {
                session.TogglePause("local-hud-probe");
                bool paused = session.Paused && session.hud.transform.Find("SafeArea/PauseMenu").gameObject.activeInHierarchy;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(pauseScreenshot);
                deadline = Time.realtimeSinceStartup + 5;
                while (!File.Exists(pauseScreenshot) && Time.realtimeSinceStartup < deadline) yield return null;
                session.Continue();
                pauseWorked = paused && !session.Paused && !session.hud.transform.Find("SafeArea/PauseMenu").gameObject.activeInHierarchy;
            }
            frames.Sort();
            float sum = 0; foreach (float frame in frames) sum += frame;
            int sentries = 0, drones = 0, visibleRobotRenderers = 0;
            foreach (var enemy in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
            {
                if (enemy.kind == EnemyBrain.Kind.Drone) { drones++; continue; }
                sentries++;
                if (!enemy.visual) continue;
                var detailed = enemy.visual.Find("ES_Maul_PBR_Experimental");
                if (detailed)
                    foreach (var renderer in detailed.GetComponentsInChildren<Renderer>())
                        if (renderer.enabled && renderer.isVisible) visibleRobotRenderers++;
            }
            var report = new Report {
                unityVersion = Application.unityVersion, device = SystemInfo.deviceModel,
                gpu = SystemInfo.graphicsDeviceName, scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
                width = Screen.width, height = Screen.height, frameSamples = frames.Count, errors = errors,
                activeSentries = sentries, activeDrones = drones, visibleDetailedRobotRenderers = visibleRobotRenderers,
                onScreenTouchControls = FindObjectsByType<TouchControl>(FindObjectsSortMode.None).Length,
                meanFrameMs = frames.Count > 0 ? sum / frames.Count : 0,
                p95FrameMs = Percentile(.95f), p99FrameMs = Percentile(.99f),
                movedMetres = moved, shots = shots, screenshotSaved = File.Exists(screenshot),
                aimScreenshotSaved = captureAim && File.Exists(aimScreenshot),
                pauseScreenshotSaved = checkHud && File.Exists(pauseScreenshot),
                pauseAndResumeWorked = pauseWorked, visibleAnswerMarkers = answerMarkers,
                note = "12-second scripted local Windows smoke run. Frame intervals are sampled on this PC. Static robot candidates have no skeletal animation."
            };
            if (wuhanTest && session)
                yield return CheckListening(report, session, folder);
            bool rifletest = Array.IndexOf(args, "--es-rifle-check") >= 0;
            if (rifletest && weapon && input)
            {
                var rifle = weapon.GetComponent<FirstPersonRiflePresentation>();
                if (rifle)
                    yield return CheckFirstPerson(report, input, weapon, rifle, folder);
            }
            bool streetTest = Array.IndexOf(args, "--es-street-walk") >= 0;
            if (streetTest && motor && input)
            {
                motor.Teleport(new Vector3(2.5f, .1f, -32.5f), 0);
                float streetStart = motor.transform.position.z;
                float walkDeadline = Time.realtimeSinceStartup + 25;
                while (Time.realtimeSinceStartup < walkDeadline && motor.transform.position.z < 64.5f)
                {
                    input.SetMove(Vector2.up);
                    yield return null;
                }
                input.ClearTouch();
                report.streetWalkEndZ = motor.transform.position.z;
                report.streetWalkMetres = report.streetWalkEndZ - streetStart;
            }
            if (routeTest && session)
                yield return CheckRoute(report, session, folder, vocabularyTest, grade3Test ? 6 : bridgeTest ? 2 : 0);
            if (wuhanTest && session)
                yield return CheckExploration(report, session, folder);
            if (riverTest && session)
                yield return CheckRiver(report, session, folder);
            if (bridgeTest && session)
                yield return CheckBridge(report, session, folder);
            if (grade3Test && session)
            {
                report.grade3LegacySaveRecovered = oldSaveRecovered;
                yield return CheckGrade3Patrol(report, session, folder, 6, new Vector3(-33, .17f, 87.5f), -90);
                yield return CheckGrade3Patrol(report, session, folder, 7, new Vector3(-50.15f, .17f, 104.2f), 0);
                string riverKey = session.RouteSaveId("wuhan-patrol-6-");
                string underBridgeKey = session.RouteSaveId("wuhan-patrol-7-");
                report.grade3AddedDefeated = session.Data.defeated.Count(id => id != null &&
                    (id.StartsWith(riverKey, StringComparison.Ordinal) || id.StartsWith(underBridgeKey, StringComparison.Ordinal)));
            }
            if (underBridgeTest && session)
                yield return CheckUnderBridge(report, session, folder);
            if (grade3Test && session)
                yield return CheckGrade3BookAndRestart(report, session, folder);
            report.errors = errors;
            File.WriteAllText(Path.Combine(folder, "runtime-report.json"), JsonUtility.ToJson(report, true));
            Debug.Log("ES_LOCAL_RUNTIME: moved=" + moved + " shots=" + shots + " errors=" + errors);
            bool passed = errors == 0 && moved > .2f && shots > 0 && report.screenshotSaved;
            if (captureAim) passed &= report.aimScreenshotSaved;
            if (checkHud) passed &= report.pauseScreenshotSaved && report.pauseAndResumeWorked && report.visibleAnswerMarkers > 0 && report.onScreenTouchControls == 0;
            if (rifletest) passed &= report.armsRendered && report.recoilChecked && report.reloadChecked && report.followUpShot;
            if (streetTest) passed &= report.streetWalkMetres >= 95 && report.onScreenTouchControls == 0;
            if (wuhanTest) passed &= report.listeningReady && report.textFallback && report.wrongHitRegistered &&
                report.targetKnockedDown && report.correctRobotHits == 5 && report.trainingComplete &&
                report.enteredStreetRooms == 4 && report.towerEntered && report.towerSavePosition;
            if (routeTest) passed &= report.routePatrolsReached == 4 && report.routeEnemiesDefeated == 8 &&
                report.patrolDamagedPlayer && report.routeProgressSaved && (wuhanTest || report.reachedPatrolWithoutTraining);
            if (vocabularyTest) passed &= report.vocabularyPatrolsVisible == 4 &&
                report.vocabularyPatrolsHeard == 4 && report.vocabularyReplays == 4;
            if (riverTest) passed &= report.walkedToRiver && report.bridgeVisible;
            if (bridgeTest) passed &= report.boardedBridge && report.switchedWeapons &&
                report.rotarySpinAndFire && report.separateAmmo && report.bridgeDefeated == 2 && report.bridgeStateSaved;
            if (underBridgeTest) passed &= report.legacyBeaconRemoved && report.underBridgeReachable &&
                report.underBridgeLookout && report.underBridgeReturn;
            if (grade3Test) passed &= report.grade3LegacySaveRecovered && report.grade3AddedDefeated == 4 &&
                report.grade3Lessons == 7 && report.grade3AudioItems == 49 && report.grade3BookAndDialogue &&
                report.grade3RestartPreservedLearning;
            Application.Quit(passed ? 0 : 2);
        }

        static IEnumerator CheckRiver(Report report, GameSession game, string folder)
        {
            var motor = game.player;
            motor.Teleport(new Vector3(-21, .17f, 90), -90);
            yield return null;
            yield return WalkTo(motor, game.input, new Vector3(-47.25f, .17f, 90), 12f);
            yield return new WaitForSecondsRealtime(.18f);
            report.walkedToRiver = motor.transform.position.x < -46.2f && motor.Grounded;
            Debug.Log("ES_RIVER_WALK: " + motor.transform.position + ", grounded: " + motor.Grounded);
            var camera = motor.viewCamera.transform;
            motor.enabled = false;
            var position = camera.localPosition;
            var rotation = camera.localRotation;
            camera.LookAt(new Vector3(-119, 6f, 136));
            yield return new WaitForEndOfFrame();
            var bridge = GameObject.Find("武汉长江大桥");
            report.bridgeVisible = bridge && bridge.GetComponent<Renderer>().isVisible && GameObject.Find("长江");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "river-overlook.png"));
            yield return null;
            game.weapon.model.gameObject.SetActive(false);
            var arms = game.weapon.model.parent.Find("FirstPersonArms");
            if (arms) arms.gameObject.SetActive(false);
            camera.position = new Vector3(28, 31, 28);
            camera.LookAt(new Vector3(-52, 20, 105));
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "wuhan-river-and-tower.png"));
            yield return null;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--es-reference-views") >= 0)
            {
                camera.position = new Vector3(0, 15, 42);
                camera.LookAt(new Vector3(0, 25.4f, 84));
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "tower-reference-view.png"));
                yield return null;
                camera.position = new Vector3(-36, 4.1f, 76);
                camera.LookAt(new Vector3(-90, 10.5f, 124));
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "bridge-reference-view.png"));
                yield return null;
            }
            camera.SetLocalPositionAndRotation(position, rotation);
            motor.enabled = true;
            game.weapon.model.gameObject.SetActive(true);
            if (arms) arms.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(.25f);
        }

        static IEnumerator CheckRoute(Report report, GameSession game, string folder, bool checkVocabulary, int laterEnemies)
        {
            var motor = game.player;
            var input = game.input;
            var health = motor.GetComponent<Health>();
            var enemies = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None);
            motor.Teleport(new Vector3(2f, .1f, -15.5f), 0);
            float[] approach = { 5, 27, 52, 79 };
            for (int index = 0; index < approach.Length; index++)
            {
                float limit = Time.realtimeSinceStartup + 9f;
                while (motor.transform.position.z < approach[index] && Time.realtimeSinceStartup < limit && !health.Dead)
                {
                    Vector3 p = motor.transform.position;
                    input.SetMove(new Vector2(Mathf.Clamp((2f - p.x) * .5f, -.6f, .6f), 1).normalized);
                    yield return null;
                }
                input.ClearTouch();
                if (motor.transform.position.z < approach[index] - .2f || health.Dead) yield break;
                var current = Array.FindAll(enemies, enemy => enemy.routeCombatant &&
                    enemy.stableId.StartsWith($"wuhan-patrol-{index + 1}-", StringComparison.Ordinal));
                if (current.Length != 2) yield break;
                report.routePatrolsReached++;
                if (checkVocabulary && game.routeVocabulary)
                {
                    var vocabulary = game.routeVocabulary;
                    var until = Time.realtimeSinceStartup + 1.1f;
                    while ((!vocabulary.HasPlayedPatrol(index + 1) || vocabulary.VisibleMarkers == 0) && Time.realtimeSinceStartup < until)
                        yield return null;
                    if (vocabulary.VisibleMarkers > 0 && !string.IsNullOrEmpty(vocabulary.CurrentWord)) report.vocabularyPatrolsVisible++;
                    if (vocabulary.HasPlayedPatrol(index + 1)) report.vocabularyPatrolsHeard++;
                    vocabulary.Replay();
                    if (vocabulary.PlayingCurrentWord) report.vocabularyReplays++;
                    Debug.Log($"ES_VOCABULARY_CHECK: patrol={index + 1} word={vocabulary.CurrentWord} markers={vocabulary.VisibleMarkers} audio={vocabulary.CurrentClipName}");
                }
                if (index == 0)
                {
                    report.reachedPatrolWithoutTraining = game.Data.listening.completedQuestions.Count == 0;
                    float before = health.Current;
                    limit = Time.realtimeSinceStartup + 5f;
                    while (Time.realtimeSinceStartup < limit && health.Current >= before)
                        yield return null;
                    report.patrolDamagedPlayer = health.Current < before;
                }
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"patrol-{index + 1}.png"));
                foreach (var enemy in current)
                {
                    var enemyHealth = enemy.GetComponent<Health>();
                    var camera = motor.viewCamera.transform;
                    float limitShot = Time.realtimeSinceStartup + 4.5f;
                    motor.enabled = false;
                    input.SetButton("Aim", true);
                    input.SetButton("Fire", true);
                    try
                    {
                        Collider torso = null;
                        float largest = 0;
                        foreach (var collider in enemy.GetComponentsInChildren<Collider>())
                        {
                            var size = collider.bounds.size;
                            float volume = size.x * size.y * size.z;
                            if (collider.enabled && volume > largest) { torso = collider; largest = volume; }
                        }
                        if (!torso) yield break;
                        while (!enemyHealth.Dead && !health.Dead && Time.realtimeSinceStartup < limitShot)
                        {
                            camera.rotation = Quaternion.LookRotation(torso.bounds.center - camera.position);
                            yield return null;
                        }
                    }
                    finally { input.ClearTouch(); motor.enabled = true; }
                    if (enemyHealth.Dead) report.routeEnemiesDefeated++;
                    Debug.Log($"ES_ROUTE_CHECK: {enemy.stableId} health={enemyHealth.Current} player={health.Current}");
                }
            }
            var args = Environment.GetCommandLineArgs();
            int save = Array.IndexOf(args, "--es-test-save");
            if (save >= 0 && save + 1 < args.Length)
            {
                var restored = new SaveRepository(args[save + 1]).Load();
                report.routeProgressSaved = game.RouteEnemiesRemaining == laterEnemies &&
                    restored.defeated.FindAll(id => id?.StartsWith(game.RouteSaveId("wuhan-patrol-"), StringComparison.Ordinal) == true).Count == 8;
            }
            if (!checkVocabulary) yield break;
            yield return new WaitForSecondsRealtime(.32f);
            motor.Teleport(new Vector3(12, .12f, 39), -15);
            yield return null;
            motor.enabled = false;
            var shotCamera = motor.viewCamera.transform;
            Vector3 beforePhoto = shotCamera.localPosition;
            game.weapon.model.gameObject.SetActive(false);
            var arms = game.weapon.model.parent.Find("FirstPersonArms");
            if (arms) arms.gameObject.SetActive(false);
            shotCamera.position = new Vector3(34, 22f, 44f);
            shotCamera.LookAt(new Vector3(0, 25, 84));
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "tower-render.png"));
            yield return null;
            shotCamera.localPosition = beforePhoto;
            game.weapon.model.gameObject.SetActive(true);
            if (arms) arms.gameObject.SetActive(true);
            motor.enabled = true;
            motor.Teleport(new Vector3(0, .1f, 54.5f), 0);
            yield return new WaitForSecondsRealtime(.3f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "tower-plaque.png"));
            yield return new WaitForSecondsRealtime(.24f);
        }

        static IEnumerator CheckBridge(Report report, GameSession game, string folder)
        {
            var bridge = GameObject.Find("武汉长江大桥").transform;
            var player = game.player;
            var input = game.input;
            var weapon = game.weapon;
            float yaw = bridge.eulerAngles.y;
            player.Teleport(new Vector3(-21, .16f, 94), 0);
            Vector3 foot = bridge.TransformPoint(new Vector3(0, .16f, -40.6f));
            yield return WalkTo(player, input, new Vector3(-21, .16f, 100.44f));
            yield return WalkTo(player, input, new Vector3(foot.x, .16f, 100.44f));
            yield return WalkTo(player, input, foot);
            if (Vector2.Distance(new Vector2(foot.x, foot.z), new Vector2(player.transform.position.x, player.transform.position.z)) > .65f)
            {
                Debug.Log("ES_BRIDGE_FOOT_BLOCKED: " + player.transform.position);
                yield break;
            }
            player.transform.rotation = Quaternion.Euler(0, yaw, 0);
            float deadline = Time.realtimeSinceStartup + 13f;
            while (bridge.InverseTransformPoint(player.transform.position).z < 8f && Time.realtimeSinceStartup < deadline)
            {
                input.SetMove(Vector2.up);
                yield return null;
            }
            input.ClearTouch();
            yield return new WaitForSecondsRealtime(.20f);
            Vector3 deck = bridge.InverseTransformPoint(player.transform.position);
            report.boardedBridge = player.Grounded && deck.y > 12.5f && deck.z > 6;
            Debug.Log("ES_BRIDGE_BOARD: " + deck);
            if (!report.boardedBridge) yield break;
            int rifleAmmo = weapon.Ammo.Magazine;
            weapon.Equip(true);
            report.switchedWeapons = weapon.IsRotary && weapon.Ammo.Capacity == 60;
            var presentation = weapon.GetComponent<RotaryPresentation>();
            if (!report.switchedWeapons || !presentation) yield break;
            int rotaryRounds = weapon.Ammo.Magazine;
            int roundsAfterCombat = rotaryRounds;
            long initialShot = weapon.LastShotId;
            var enemies = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None);
            foreach (var enemy in enemies)
            {
                if (!enemy.routeCombatant || !enemy.stableId.StartsWith("wuhan-patrol-5-", StringComparison.Ordinal)) continue;
                Collider hitbox = null;
                foreach (var piece in enemy.GetComponentsInChildren<Collider>())
                    if (piece.enabled && (!hitbox || piece.bounds.size.sqrMagnitude > hitbox.bounds.size.sqrMagnitude)) hitbox = piece;
                if (!hitbox) continue;
                var health = enemy.GetComponent<Health>();
                player.enabled = false;
                deadline = Time.realtimeSinceStartup + 5;
                try
                {
                    input.SetButton("Aim", true);
                    input.SetButton("Fire", true);
                    while (!health.Dead && Time.realtimeSinceStartup < deadline)
                    {
                        var cam = player.viewCamera.transform;
                        cam.LookAt(hitbox.bounds.center);
                        if (!report.rotarySpinAndFire && presentation.Spin > .8f && weapon.LastShotId > initialShot)
                        {
                            report.rotarySpinAndFire = true;
                            yield return new WaitForEndOfFrame();
                            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "bridge-gatling.png"));
                        }
                        yield return null;
                    }
                }
                finally { input.ClearTouch(); player.enabled = true; }
                if (health.Dead) report.bridgeDefeated++;
            }
            roundsAfterCombat = weapon.Ammo.Magazine;
            weapon.Equip(false);
            bool retainedRifle = !weapon.IsRotary && weapon.Ammo.Magazine == rifleAmmo;
            weapon.Equip(true);
            report.separateAmmo = retainedRifle && weapon.Ammo.Magazine == roundsAfterCombat && roundsAfterCombat < rotaryRounds;
            game.Save();
            var args = Environment.GetCommandLineArgs();
            int save = Array.IndexOf(args, "--es-test-save");
            if (save >= 0 && save + 1 < args.Length)
            {
                var restored = new SaveRepository(args[save + 1]).Load();
                report.bridgeStateSaved = restored.y > 12.5f && restored.equippedWeapon == "ROTARY" &&
                    restored.magazine == rifleAmmo && restored.rotaryMagazine == roundsAfterCombat &&
                    restored.defeated.FindAll(id => id?.StartsWith(game.RouteSaveId("wuhan-patrol-5-"), StringComparison.Ordinal) == true).Count == 2;
            }
            yield return new WaitForSecondsRealtime(.25f);
        }

        static IEnumerator CheckGrade3Patrol(Report report, GameSession game, string folder, int patrol, Vector3 start, float yaw)
        {
            var player = game.player;
            player.Teleport(start, yaw);
            game.weapon.Equip(false);
            yield return new WaitForSecondsRealtime(.9f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"grade3-patrol-{patrol}.png"));
            foreach (var enemy in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
            {
                if (!enemy.routeCombatant || !enemy.stableId.StartsWith($"wuhan-patrol-{patrol}-", StringComparison.Ordinal)) continue;
                var health = enemy.GetComponent<Health>();
                var torso = enemy.GetComponentsInChildren<Collider>().Where(piece => piece.enabled)
                    .OrderByDescending(piece => piece.bounds.size.sqrMagnitude).FirstOrDefault();
                if (!torso) continue;
                player.enabled = false;
                try
                {
                    game.input.SetButton("Aim", true);
                    game.input.SetButton("Fire", true);
                    float deadline = Time.realtimeSinceStartup + 5f;
                    while (!health.Dead && Time.realtimeSinceStartup < deadline)
                    {
                        player.viewCamera.transform.LookAt(torso.bounds.center);
                        yield return null;
                    }
                }
                finally { player.enabled = true; game.input.ClearTouch(); }
                Debug.Log($"ES_GRADE3_PATROL: {enemy.stableId} health={health.Current}");
            }
            player.viewCamera.transform.localRotation = Quaternion.identity;
        }

        static IEnumerator CheckGrade3BookAndRestart(Report report, GameSession game, string folder)
        {
            report.grade3Lessons = game.Grade3.lessons.Length;
            foreach (var lesson in game.Grade3.lessons)
                for (int i = 0; i < lesson.ItemCount; i++)
                {
                    var phrase = lesson.Item(i);
                    var audio = Grade3Deck.LoadAudio(phrase);
                    if (audio && audio.length > .25f && !string.IsNullOrWhiteSpace(phrase.english) &&
                        !string.IsNullOrWhiteSpace(phrase.chinese)) report.grade3AudioItems++;
                }
            game.hud.ShowGrade3Book();
            if (game.hud.Grade3BookVisible)
            {
                bool played = game.hud.PlayGrade3Item(game.Grade3.lessons[0].ItemCount - 1);
                yield return new WaitForSecondsRealtime(.6f);
                report.grade3BookAndDialogue = played && game.Paused && game.routeVocabulary.CurrentClipName == "g3_1_dialogue";
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "grade3-book.png"));
                yield return new WaitForSecondsRealtime(.2f);
            }
            if (game.RouteEnemiesRemaining != 0) yield break;
            game.RestartGrade3Route();
            yield return new WaitForSecondsRealtime(.6f);
            var restarted = GameSession.Current;
            report.grade3RestartPreservedLearning = restarted && restarted != game && restarted.RouteEnemiesRemaining == 14 &&
                restarted.Data.experience == 125 && restarted.Data.english.Exists(word => word.id == "migration-proof" && word.correct == 3) &&
                !restarted.Data.defeated.Exists(id => id.StartsWith("grade3/wuhan-patrol-", StringComparison.Ordinal));
        }

        static IEnumerator CheckUnderBridge(Report report, GameSession game, string folder)
        {
            var player = game.player;
            var input = game.input;
            var approach = new Vector3(-6.75f, .17f, 63.36f);
            var besidePlanter = new Vector3(-9.32f, .17f, 63.36f);
            var plaza = new Vector3(-9.32f, .17f, 67.13f);
            var corner = new Vector3(-50.15f, .16f, 67.13f);
            var beneath = new Vector3(-50.15f, .16f, 115.6f);
            var lookout = new Vector3(-50.15f, .16f, 119.55f);
            report.legacyBeaconRemoved = game.extraction && !game.extraction.gameObject.activeInHierarchy;

            game.weapon.Equip(false);
            player.Teleport(approach, -10);
            yield return new WaitForSecondsRealtime(.25f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "plaza-footpath.png"));
            yield return WalkTo(player, input, besidePlanter);
            yield return WalkTo(player, input, plaza);
            if (!Near(plaza))
            {
                Debug.Log("ES_UNDER_BRIDGE_PLAZA_BLOCKED: " + player.transform.position);
                yield break;
            }
            yield return WalkTo(player, input, corner, 17f);
            Debug.Log("ES_UNDER_BRIDGE_CORNER: " + player.transform.position);
            if (!Near(corner)) yield break;

            player.transform.rotation = Quaternion.identity;
            yield return WalkTo(player, input, beneath, 18f);
            yield return new WaitForSecondsRealtime(.25f);
            report.underBridgePosition = player.transform.position;
            bool hasDeck = Physics.Raycast(report.underBridgePosition + Vector3.up * .35f, Vector3.up,
                out var hit, 18f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            report.underBridgeReachable = Near(beneath) && player.Grounded && report.underBridgePosition.y < .45f &&
                hasDeck && hit.collider.name == "Upper asphalt road";
            Debug.Log("ES_UNDER_BRIDGE: " + report.underBridgePosition + ", overhead: " +
                (hasDeck ? hit.collider.name : "none"));
            if (!Near(beneath)) yield break;

            player.enabled = false;
            player.viewCamera.transform.LookAt(new Vector3(-77, 4.5f, 123f));
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "river-under-bridge.png"));
            player.enabled = true;
            yield return WalkTo(player, input, lookout);
            report.underBridgeLookout = Near(lookout) && player.Grounded;
            yield return WalkTo(player, input, corner, 18f);
            if (!Near(corner)) yield break;
            yield return WalkTo(player, input, plaza, 17f);
            if (!Near(plaza)) yield break;
            yield return WalkTo(player, input, besidePlanter);
            yield return WalkTo(player, input, approach);
            report.underBridgeReturn = Near(approach);
            Debug.Log("ES_UNDER_BRIDGE_RETURN: " + player.transform.position);

            bool Near(Vector3 target)
            {
                Vector3 delta = target - player.transform.position;
                return new Vector2(delta.x, delta.z).sqrMagnitude < .16f;
            }
        }

        static IEnumerator WalkTo(FpsMotor player, InputRouter input, Vector3 end, float timeout = 5f)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < deadline)
            {
                Vector3 offset = player.transform.InverseTransformDirection(end - player.transform.position);
                Vector2 step = new Vector2(offset.x, offset.z);
                if (step.magnitude < .18f) break;
                input.SetMove(Vector2.ClampMagnitude(step * 2, 1));
                yield return null;
            }
            input.ClearTouch();
        }

        static IEnumerator CheckListening(Report report, GameSession game, string folder)
        {
            var director = game.listening;
            var model = director.Model;
            if (model == null) yield break;
            report.listeningReady = model.State == ListeningCombatModel.Phase.AwaitShot;
            game.voice.SetVolume(0);
            director.Replay();
            yield return null;
            report.textFallback = director.ShowingTextPrompt && model.State == ListeningCombatModel.Phase.AwaitShot;
            string question = model.CurrentRound?.questionId;
            var wrong = FindTarget(director, false);
            if (!wrong) yield break;
            int xp = game.Data.experience;
            int previousWrong = game.Data.english.Find(value => value.id == question)?.incorrect ?? 0;
            yield return ShootRobot(game, wrong);
            var progress = game.Data.english.Find(value => value.id == question);
            report.wrongHitRegistered = progress != null && progress.incorrect == previousWrong + 1 && game.Data.experience == xp;

            for (int round = 0; round < model.RoundCount; round++)
            {
                var deadline = Time.realtimeSinceStartup + 4f;
                while (model.State != ListeningCombatModel.Phase.AwaitShot && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (model.State != ListeningCombatModel.Phase.AwaitShot) break;
                var correct = FindTarget(director, true);
                if (!correct) break;
                var brain = correct.GetComponent<EnemyBrain>();
                var standing = brain.visual.localRotation;
                int before = game.Data.experience;
                yield return ShootRobot(game, correct);
                if (game.Data.experience != before + ListeningCombatModel.CorrectXp) break;
                report.correctRobotHits++;
                if (round == 0)
                {
                    yield return new WaitForSecondsRealtime(.23f);
                    report.targetKnockedDown = Quaternion.Angle(brain.visual.localRotation, standing) > 15 &&
                        !Array.Exists(correct.GetComponentsInChildren<Collider>(), item => item.enabled);
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "robot-knockout.png"));
                }
            }
            float finishAt = Time.realtimeSinceStartup + 5;
            while (!game.Won && Time.realtimeSinceStartup < finishAt) yield return null;
            report.trainingComplete = game.Won && !game.Paused;
            game.voice.SetVolume(game.Data.settings.voiceVolume);
        }

        static EnglishTarget FindTarget(ListeningCombatDirector director, bool correct)
        {
            if (director.Model.CurrentRound == null) return null;
            string answer = director.Model.CurrentRound.correctAnswerId;
            foreach (var target in director.Targets)
                if ((target.AnswerId == answer) == correct) return target;
            return null;
        }

        static IEnumerator ShootRobot(GameSession game, EnglishTarget target)
        {
            var motor = game.player;
            var input = game.input;
            motor.Teleport(new Vector3(0, .1f, -16), 0);
            input.SetButton("Aim", true);
            yield return null;
            motor.enabled = false;
            var camera = motor.viewCamera.transform;
            var hitboxes = target.GetComponentsInChildren<Collider>();
            try
            {
                Collider torso = null;
                float largest = 0;
                foreach (var collider in hitboxes)
                {
                    Vector3 size = collider.bounds.size;
                    float volume = size.x * size.y * size.z;
                    if (collider.enabled && volume > largest) { torso = collider; largest = volume; }
                }
                if (!torso) yield break;
                long before = game.weapon.LastShotId;
                float deadline = Time.realtimeSinceStartup + .8f;
                while (game.weapon.LastShotId == before && Time.realtimeSinceStartup < deadline)
                {
                    camera.rotation = Quaternion.LookRotation(torso.bounds.center - camera.position);
                    input.SetButton("Fire", true);
                    yield return null;
                }
            }
            finally
            {
                input.ClearTouch();
                motor.enabled = true;
            }
        }

        static IEnumerator CheckExploration(Report report, GameSession game, string folder)
        {
            var motor = game.player;
            var input = game.input;
            for (int side = -1; side <= 1; side += 2)
            for (int row = 0; row < 2; row++)
            {
                float z = (row == 0 ? -18.8f : 22f) + (side == 1 ? 2 : 0);
                motor.Teleport(new Vector3(side * 13.5f, .19f, z), side * 90);
                yield return null;
                float until = Time.realtimeSinceStartup + 3.1f;
                bool captured = false;
                while (motor.transform.position.x * side < 20.34f && Time.realtimeSinceStartup < until)
                {
                    input.SetMove(Vector2.up);
                    if (row == 0 && !captured && motor.transform.position.x * side >= 17.47f)
                    {
                        yield return new WaitForEndOfFrame();
                        ScreenCapture.CaptureScreenshot(Path.Combine(folder, side < 0 ? "tea-house.png" : "bookshop.png"));
                        captured = true;
                    }
                    yield return null;
                }
                input.ClearTouch();
                if (motor.transform.position.x * side >= 20.29f && motor.Grounded) report.enteredStreetRooms++;
                if (row == 0 && !captured)
                {
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, side < 0 ? "tea-house.png" : "bookshop.png"));
                }
                Debug.Log($"ES_WUHAN_ROOM: side={side} row={row} position={motor.transform.position}");
            }
            motor.Teleport(new Vector3(0, .1f, 55.6f), 0);
            yield return new WaitForSecondsRealtime(.28f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "tower-approach.png"));
            float limit = Time.realtimeSinceStartup + 12f;
            while (motor.transform.position.z < 84 && Time.realtimeSinceStartup < limit)
            {
                input.SetMove(Vector2.up);
                yield return null;
            }
            input.ClearTouch();
            yield return new WaitForSecondsRealtime(.25f);
            report.towerPosition = motor.transform.position;
            report.towerEntered = motor.Grounded && report.towerPosition.z >= 83.9f && report.towerPosition.y > 3.25f;
            game.Save();
            var args = Environment.GetCommandLineArgs();
            int testSave = Array.IndexOf(args, "--es-test-save");
            if (testSave >= 0 && testSave + 1 < args.Length)
            {
                var restored = new SaveRepository(args[testSave + 1]).Load();
                report.towerSavePosition = game.SaveError == null &&
                    Mathf.Abs(restored.z - report.towerPosition.z) < .15f && restored.y > 3.25f;
            }
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "tower-interior.png"));
            yield return new WaitForSecondsRealtime(.24f);
        }

        static IEnumerator CheckFirstPerson(Report report, InputRouter input, Weapon weapon,
            FirstPersonRiflePresentation rifle, string folder)
        {
            report.armsRendered = rifle.ArmsVisible;
            var firstShot = weapon.LastShotId;
            input.SetButton("Fire", true);
            float deadline = Time.realtimeSinceStartup + 1;
            while (weapon.LastShotId == firstShot && Time.realtimeSinceStartup < deadline) yield return null;
            input.SetButton("Fire", false);
            yield return new WaitForEndOfFrame();
            report.recoilChecked = weapon.LastShotId > firstShot && rifle.RecoilAmount > .2f;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "firing.png"));
            yield return new WaitForSecondsRealtime(.22f);

            int before = weapon.Ammo.Magazine;
            int reserve = weapon.Ammo.Reserve;
            input.SetButton("Reload", true);
            deadline = Time.realtimeSinceStartup + 4;
            while (!weapon.Ammo.Reloading && Time.realtimeSinceStartup < deadline) yield return null;
            bool sentFirstFrame = false, sentSecondFrame = false;
            float nextCapture = 0;
            int frameNumber = 0;
            string frameFolder = Path.Combine(folder, "reload-frames");
            Directory.CreateDirectory(frameFolder);
            while (weapon.Ammo.Reloading && Time.realtimeSinceStartup < deadline)
            {
                yield return new WaitForEndOfFrame();
                report.magazineTravel = Mathf.Max(report.magazineTravel, rifle.MagazineTravel);
                float progress = weapon.ReloadProgress;
                if (progress >= nextCapture && frameNumber < 25)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(frameFolder, $"frame-{frameNumber++:00}.png"));
                    nextCapture = progress + .04f;
                }
                if (!sentFirstFrame && progress >= .39f)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "reload-out.png"));
                    sentFirstFrame = true;
                }
                if (!sentSecondFrame && progress >= .64f)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "reload-in.png"));
                    sentSecondFrame = true;
                }
                yield return null;
            }
            int loaded = weapon.Ammo.Magazine - before;
            report.reloadChecked = report.magazineTravel > .15f && loaded > 0 && reserve - weapon.Ammo.Reserve == loaded
                && !weapon.Ammo.Reloading && sentFirstFrame && sentSecondFrame;
            firstShot = weapon.LastShotId;
            input.SetButton("Fire", true);
            deadline = Time.realtimeSinceStartup + 1;
            while (weapon.LastShotId == firstShot && Time.realtimeSinceStartup < deadline) yield return null;
            input.ClearTouch();
            report.followUpShot = weapon.LastShotId > firstShot;
        }
        float Percentile(float p) => frames.Count == 0 ? 0 : frames[Mathf.Clamp(Mathf.CeilToInt(frames.Count * p) - 1, 0, frames.Count - 1)];
    }
}
