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
        public SaveData Data { get; private set; }
        public bool Paused { get; private set; }
        public bool Won => Data.extracted;
        public string SaveError { get; private set; }
        public EnglishDialogue dialogue;
        public VoicePlayer voice;
        public MissionDirector director;
        bool helloDone, nameDone;
        string currentPhraseId = "hello";
        SaveRepository repository;
        UniversalRenderPipelineAsset runtimePipeline;
        RenderPipelineAsset originalPipeline;
        float saveAt;
        bool changingScene;
        void Awake()
        {
            Current = this;
            Time.timeScale = 1;
            repository = new SaveRepository(Application.persistentDataPath);
            Data = repository.Load();
            SaveError = repository.LastError;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            originalPipeline = GraphicsSettings.defaultRenderPipeline;
            if (originalPipeline is UniversalRenderPipelineAsset urp)
            { runtimePipeline = Instantiate(urp); GraphicsSettings.defaultRenderPipeline = runtimePipeline; QualitySettings.renderPipeline = runtimePipeline; }
            dialogue = gameObject.AddComponent<EnglishDialogue>();
            voice = gameObject.AddComponent<VoicePlayer>(); voice.dialogue = dialogue;
            director = gameObject.AddComponent<MissionDirector>();
            director.ObjectiveCompleted += OnObjectiveCompleted;
        }
        void Start()
        {
            var position = new Vector3(Data.x, Data.y, Data.z);
            // Protect against an old/corrupt position outside this prototype's arena.
            if (Mathf.Abs(position.x) > 17 || Mathf.Abs(position.z) > 23 || position.y < -.2f || position.y > 3)
                position = new Vector3(0, .1f, -16);
            player.Teleport(position, Data.yaw);
            player.GetComponent<Health>().Restore(Data.health);
            weapon.Restore(Data.magazine, Data.reserve);
            player.GetComponent<Health>().Died += OnPlayerDied;
            ApplySettings();
            Debug.Log("ES_START: completedSave=" + Won + " frame=" + Time.frameCount);
            if (Won) { SetPause(true, "completed-save"); hud.ShowMenu("COMBAT LAB COMPLETE"); }
            else Continue();
            saveAt = Time.unscaledTime + 15;
        }
        void Update()
        {
            if (input.PausePressed && !Won && !player.GetComponent<Health>().Dead) TogglePause("desktop-input");
            if (!Paused && !Won && Data.defeated.Count >= enemyCount &&
                Vector3.Distance(player.transform.position, extraction.position) < 2.4f)
            {
                Data.extracted = true; Data.experience += 100;
                Save(); SetPause(true, "extracted"); hud.ShowMenu("COMBAT LAB COMPLETE / +100 XP");
            }
            if (Time.unscaledTime >= saveAt)
            {
                if (!player.GetComponent<Health>().Dead) Save();
                saveAt = Time.unscaledTime + 15;
            }
        }
        public void Defeated(string id, Vector3 position)
        {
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
            Data.magazine = weapon.Ammo.Magazine; Data.reserve = weapon.Ammo.Reserve;
            if (!repository.Write(Data)) { SaveError = repository.LastError; Debug.LogError("Save failed: " + SaveError); }
            else SaveError = null;
        }
        void OnPlayerDied()
        {
            weapon.Restore(weapon.Ammo.Magazine, weapon.Ammo.Reserve);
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
            if (Won) { NewRun(); return; }
            if (player.GetComponent<Health>().Dead) { Respawn(); return; }
            SetPause(false); hud.HideMenu();
            MaybeStartHelloIntro();
            if (helloDone) MaybeStartNameIntro();
        }
        void MaybeStartHelloIntro()
        {
            if (helloDone || director.HasObjective) return;
            if (dialogue == null || !dialogue.Loaded) return;
            // Time-based greeting from the textbook: Good morning / Good afternoon.
            string phraseId = System.DateTime.Now.Hour < 12 ? "morning" : "afternoon";
            var phrase = dialogue.GetPhrase(phraseId) ?? dialogue.GetPhrase("hello");
            if (phrase == null) return;
            // Skip if already recorded in a previous session.
            foreach (var w in Data.english)
                if (w != null && w.id == phrase.id && w.correct > 0) { helloDone = true; return; }
            currentPhraseId = phrase.id;
            director.SetObjective("Respond to Toby's greeting / 回应托比的问候");
            voice.PlayPhrase(phrase.id);
            hud.ShowRadio("TOBY", phrase.english, phrase.chinese,
                onRespond: () => director.CompleteObjective(),
                onReplay: () => { voice.PlayPhrase(phrase.id); });
        }
        void MaybeStartNameIntro()
        {
            // Second intro: Toby asks "What's your name?" (Unit 1).
            if (nameDone || director.HasObjective) return;
            if (dialogue == null || !dialogue.Loaded) return;
            var phrase = dialogue.GetPhrase("name_question");
            if (phrase == null) return;
            foreach (var w in Data.english)
                if (w != null && w.id == "name_question" && w.correct > 0) { nameDone = true; return; }
            currentPhraseId = phrase.id;
            director.SetObjective("Tell Toby your name / 告诉托比你的名字");
            voice.PlayPhrase(phrase.id);
            hud.ShowRadio("TOBY", phrase.english, phrase.chinese,
                onRespond: () => director.CompleteObjective(),
                onReplay: () => { voice.PlayPhrase(phrase.id); });
        }
        void OnObjectiveCompleted(string objective)
        {
            hud.HideRadio();
            // Record English progress (WordProgress already exists in SaveData).
            var progress = new WordProgress { id = currentPhraseId, correct = 1 };
            Data.english.RemoveAll(w => w != null && w.id == currentPhraseId);
            Data.english.Add(progress);
            Save();
            Debug.Log("[GameSession] English objective completed: " + currentPhraseId);
            if (currentPhraseId == "name_question") nameDone = true;
            else helloDone = true;
            // Chain to the next intro.
            if (helloDone && !nameDone) MaybeStartNameIntro();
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
            foreach (var control in FindObjectsByType<TouchControl>(FindObjectsSortMode.None)) control.ResetControl();
            if (!Application.isMobilePlatform)
            { Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = value; }
        }
        public void NewRun()
        {
            var fresh = new SaveData { settings = Data.settings };
            if (!repository.Write(fresh)) { SaveError = repository.LastError; return; }
            changingScene = true;
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        public void ApplySettings()
        {
            Data.Validate();
            var settings = Data.settings;
            Application.targetFrameRate = settings.targetFps;
            QualitySettings.vSyncCount = 0;
            if (runtimePipeline)
            {
                runtimePipeline.renderScale = settings.quality == 0 ? .7f : settings.quality == 1 ? .85f : 1;
                runtimePipeline.shadowDistance = settings.quality == 0 ? 0 : settings.quality == 1 ? 22 : 38;
                runtimePipeline.mainLightShadowmapResolution = settings.quality == 2 ? 2048 : 1024;
                runtimePipeline.msaaSampleCount = settings.quality == 0 ? 1 : 2;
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
            if (director) director.ObjectiveCompleted -= OnObjectiveCompleted;
            if (Current == this) Current = null;
            Time.timeScale = 1;
            GraphicsSettings.defaultRenderPipeline = originalPipeline;
            QualitySettings.renderPipeline = null;
            if (runtimePipeline) Destroy(runtimePipeline);
        }
    }
}
