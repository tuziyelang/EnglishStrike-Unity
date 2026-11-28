using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EnglishStrike
{
    [DefaultExecutionOrder(-100)]
    public sealed class GameSession : MonoBehaviour
    {
        public static GameSession Current { get; private set; }
        public FpsMotor player;
        public Weapon weapon;
        public InputRouter input;
        public GameHud hud;
        public Transform extraction;
        public int enemyCount = 6;
        [SerializeField] Vector2 walkableStreetZ = new Vector2(-23, 23);
        [SerializeField] Vector2 walkableStreetX = new Vector2(-17, 17);
        [SerializeField] Vector2 walkableStreetY = new Vector2(-.2f, 3);
        [SerializeField] bool desktopTextFallback, exploreAfterTraining;
        [SerializeField] int routeEnemyCount;
        [SerializeField] bool grade3Route;
        public bool HasRouteCombat => routeEnemyCount > 0;
        public bool HasGrade3Route => grade3Route;
        public Grade3Deck Grade3 { get; private set; }
        string RouteSavePrefix => grade3Route ? "grade3/wuhan-patrol-" : "wuhan-patrol-";
        public string RouteSaveId(string id) => grade3Route ? "grade3/" + id : id;
        public int RouteEnemiesRemaining { get; private set; }
        public bool AllowListeningTextFallback => desktopTextFallback && !Application.isMobilePlatform;
        public SaveData Data { get; private set; }
        public bool Paused { get; private set; }
        public bool Won => listening && listening.Complete;
        public string SaveError { get; private set; }
        public EnglishDialogue dialogue;
        public VoicePlayer voice;
        public ListeningCombatDirector listening;
        public RouteVocabulary routeVocabulary;
        SaveRepository repository;
        UniversalRenderPipelineAsset runtimePipeline;
        RenderPipelineAsset originalPipeline;
        StreetLightingProfile streetLighting;
        float saveAt;
        bool changingScene;
        // A user-requested new run reloads the same scene. Skip the title exactly
        // once so tapping START NEW RUN reaches gameplay on mobile.
        static bool skipCoverOnNextScene;
        public static bool ShouldShowCoverOnBoot(bool mobile, bool complete, bool bypass)
            => mobile && !complete && !bypass;
        void Awake()
        {
            Current = this;
            Time.timeScale = 1;
            var args = Environment.GetCommandLineArgs();
            int testSave = Array.IndexOf(args, "--es-test-save");
            string saveFolder = testSave >= 0 && testSave + 1 < args.Length && Array.IndexOf(args, "--es-local-smoke") >= 0
                ? args[testSave + 1] : Application.persistentDataPath;
            repository = new SaveRepository(saveFolder);
            Data = repository.Load();
            if (grade3Route) Grade3 = Grade3Deck.Load();
            RouteEnemiesRemaining = routeEnemyCount;
            foreach (var id in Data.defeated)
                if (id?.StartsWith(RouteSavePrefix, StringComparison.Ordinal) == true) RouteEnemiesRemaining--;
            RouteEnemiesRemaining = Mathf.Max(0, RouteEnemiesRemaining);
            SaveError = repository.LastError;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            originalPipeline = GraphicsSettings.defaultRenderPipeline;
            streetLighting = player && player.viewCamera ? player.viewCamera.GetComponent<StreetLightingProfile>() : null;
            var pipelineSource = streetLighting && streetLighting.pipeline ? streetLighting.pipeline : originalPipeline;
            if (pipelineSource is UniversalRenderPipelineAsset urp)
            { runtimePipeline = Instantiate(urp); GraphicsSettings.defaultRenderPipeline = runtimePipeline; QualitySettings.renderPipeline = runtimePipeline; }
            dialogue = gameObject.AddComponent<EnglishDialogue>();
            voice = gameObject.AddComponent<VoicePlayer>(); voice.dialogue = dialogue;
            listening = gameObject.AddComponent<ListeningCombatDirector>();
        }
        void Start()
        {
            var position = new Vector3(Data.x, Data.y, Data.z);
            // First entry from an old combat save starts beside the listening robots.
            // Historical XP, defeated IDs and English records remain in the save.
            bool firstListeningEntry = string.IsNullOrEmpty(Data.listening.deckId);
            if (firstListeningEntry) position = new Vector3(0, .1f, -16);
            bool firstGrade3Entry = grade3Route && !Data.grade3RouteStarted;
            if (firstGrade3Entry)
            {
                position = new Vector3(0, .1f, -16);
                Data.grade3RouteStarted = true;
            }
            // Protect against an old/corrupt position outside this prototype's arena.
            if (position.x < walkableStreetX.x || position.x > walkableStreetX.y ||
                position.z < walkableStreetZ.x || position.z > walkableStreetZ.y ||
                position.y < walkableStreetY.x || position.y > walkableStreetY.y)
                position = new Vector3(0, .1f, -16);
            player.Teleport(position, firstListeningEntry || firstGrade3Entry ? 0 : Data.yaw);
            player.GetComponent<Health>().Restore(firstGrade3Entry ? 100 : Data.health);
            weapon.RestoreLoadout(Data);
            player.GetComponent<Health>().Died += OnPlayerDied;
            ApplySettings();
            listening.Initialize(this);
            if (HasRouteCombat)
            {
                routeVocabulary = gameObject.AddComponent<RouteVocabulary>();
                routeVocabulary.Initialize(this);
            }
            Debug.Log("ES_START: completedSave=" + Won + " frame=" + Time.frameCount);
            bool bypass = skipCoverOnNextScene;
            skipCoverOnNextScene = false;
            if (Won && !exploreAfterTraining) { SetPause(true, "completed-save"); hud.ShowMenu("LISTENING TRAINING COMPLETE"); }
            else if (ShouldShowCoverOnBoot(Application.isMobilePlatform, Won, bypass))
            {
                SetPause(true, "mobile-title");
                hud.ShowCover();
            }
            else Continue();
            saveAt = Time.unscaledTime + 15;
        }
        void Update()
        {
            if (input.PausePressed && (!Won || exploreAfterTraining) && !player.GetComponent<Health>().Dead) TogglePause("desktop-input");
            if (!Paused && RouteEnemiesRemaining > 0 && weapon.Ammo.Magazine + weapon.Ammo.Reserve == 0)
            {
                weapon.Ammo.AddReserve(24);
                weapon.StartReload();
            }
            if (Time.unscaledTime >= saveAt)
            {
                if (!player.GetComponent<Health>().Dead) Save();
                saveAt = Time.unscaledTime + 15;
            }
        }
        public void Defeated(string id, bool routeCombatant)
        {
            if (routeCombatant)
            {
                string key = RouteSaveId(id);
                if (Data.defeated.Contains(key)) return;
                Data.defeated.Add(key);
                RouteEnemiesRemaining = Mathf.Max(0, RouteEnemiesRemaining - 1);
                weapon.Ammo.AddReserve(12);
                Save();
                return;
            }
            if (listening) return; // Combat deaths never award English correctness or kill XP.
            if (Data.defeated.Contains(id)) return;
            Data.defeated.Add(id); Data.experience += 25;
            // Prototype resupply keeps the six-enemy test from becoming unwinnable.
            weapon.Ammo.AddReserve(24);
            Save();
        }
        public void Save()
        {
            if (repository == null || changingScene) return;
            var health = player.GetComponent<Health>();
            if (!health.Dead)
            {
                if (player.Grounded)
                { var p = player.transform.position; Data.x = p.x; Data.y = p.y; Data.z = p.z; }
                Data.yaw = player.transform.eulerAngles.y;
                Data.health = health.Current;
            }
            weapon.SaveLoadout(Data);
            if (!repository.Write(Data)) { SaveError = repository.LastError; Debug.LogError("Save failed: " + SaveError); }
            else SaveError = null;
        }
        void OnPlayerDied()
        {
            weapon.CancelReload();
            Data.health = 100; Data.x = 0; Data.y = .1f; Data.z = -16; Data.yaw = 0;
            if (weapon.Ammo.Magazine + weapon.Ammo.Reserve < 24) weapon.Ammo.AddReserve(72);
            Save(); SetPause(true, "player-death"); hud.ShowMenu("SUIT OFFLINE / RETRY CHECKPOINT");
        }
        public void Respawn()
        {
            player.GetComponent<Health>().Restore(100);
            player.Teleport(new Vector3(0, .1f, -16), 0);
            input.ClearTouch();
            Save();
            SetPause(false); hud.HideMenu();
        }
        public void Continue()
        {
            if (Won && !exploreAfterTraining) { NewRun(); return; }
            if (player.GetComponent<Health>().Dead) { Respawn(); return; }
            SetPause(false); hud.HideMenu();
            listening.Resume();
        }
        public void FinishListening()
        {
            if (!Won) return;
            hud.HideRadio();
            if (exploreAfterTraining) return;
            SetPause(true, "listening-complete"); hud.ShowMenu("LISTENING TRAINING COMPLETE");
        }
        public void TogglePause(string reason = "pause-button")
        {
            if (Paused) Continue();
            else { Save(); SetPause(true, reason); hud.ShowMenu("MISSION PAUSED"); }
        }
        public void SetPause(bool value, string reason = "gameplay")
        {
            if (Paused != value)
                Debug.Log("ES_PAUSE: paused=" + value + " reason=" + reason + " frame=" + Time.frameCount);
            Paused = value; Time.timeScale = value ? 0 : 1;
            input.Block(value);
            if (voice) voice.SetPaused(value);
            if (routeVocabulary) routeVocabulary.SetPaused(value);
            foreach (var control in FindObjectsByType<TouchControl>(FindObjectsSortMode.None)) control.ResetControl();
            if (!Application.isMobilePlatform)
            { Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = value; }
        }
        public void NewRun()
        {
            // Explicit new training attempt resets this run, retaining learning history.
            var fresh = new SaveData { settings = Data.settings, english = Data.english, experience = Data.experience };
            fresh.listening.bestStreak = Data.listening.bestStreak;
            ReloadWith(fresh);
        }
        public void RestartGrade3Route()
        {
            if (!grade3Route || changingScene) return;
            var replay = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(Data));
            replay.defeated.RemoveAll(id => id?.StartsWith(RouteSavePrefix, StringComparison.Ordinal) == true);
            replay.x = 0; replay.y = .1f; replay.z = -16; replay.yaw = 0; replay.health = 100;
            ReloadWith(replay);
        }
        void ReloadWith(SaveData save)
        {
            if (changingScene) return;
            if (!repository.Write(save)) { SaveError = repository.LastError; return; }
            skipCoverOnNextScene = true;
            changingScene = true;
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        public void ApplySettings()
        {
            Data.Validate();
            var settings = Data.settings;
            if (voice) voice.SetVolume(settings.voiceVolume);
            if (routeVocabulary) routeVocabulary.SetVolume(settings.voiceVolume);
            Application.targetFrameRate = settings.targetFps;
            QualitySettings.vSyncCount = 0;
            if (runtimePipeline)
            {
                runtimePipeline.renderScale = settings.quality == 0 ? .7f : settings.quality == 1 ? .85f : 1;
                runtimePipeline.shadowDistance = settings.quality == 0 ? 0 : settings.quality == 1 ? 22 : 38;
                runtimePipeline.mainLightShadowmapResolution = settings.quality == 2 ? 2048 : 1024;
                runtimePipeline.msaaSampleCount = settings.quality == 0 ? 1 : 2;
                if (streetLighting) streetLighting.Apply(runtimePipeline, settings.quality);
            }
        }
        void OnApplicationPause(bool paused)
        {
            Debug.Log("ES_APPLICATION_PAUSE: " + paused + " frame=" + Time.frameCount);
            if (paused && Data != null && weapon && weapon.Ammo != null)
            { Save(); SetPause(true, "application-background"); if (hud) hud.ShowMenu("MISSION PAUSED"); }
        }
        // Android window/keyboard focus can change while the activity remains foreground.
        // Actual backgrounding is handled by OnApplicationPause on every platform.
        public static bool ShouldPauseForFocusChange(bool mobile, bool focus) => !mobile && !focus;
        void OnApplicationFocus(bool focus)
        {
            Debug.Log("ES_FOCUS: focused=" + focus + " mobile=" + Application.isMobilePlatform + " frame=" + Time.frameCount);
            if (ShouldPauseForFocusChange(Application.isMobilePlatform, focus) && Data != null && weapon && weapon.Ammo != null)
            { Save(); SetPause(true, "desktop-focus-loss"); if (hud) hud.ShowMenu("MISSION PAUSED"); }
        }
        void OnApplicationQuit() => Save();
        void OnDestroy()
        {
            if (player) player.GetComponent<Health>().Died -= OnPlayerDied;
            if (Current == this) Current = null;
            Time.timeScale = 1;
            GraphicsSettings.defaultRenderPipeline = originalPipeline;
            QualitySettings.renderPipeline = null;
            if (runtimePipeline) Destroy(runtimePipeline);
        }
    }
}
