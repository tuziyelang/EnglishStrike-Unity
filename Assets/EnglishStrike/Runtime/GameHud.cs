using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using EnglishStrike.UI;

namespace EnglishStrike
{
    /// <summary>
    /// Redesigned mobile FPS HUD: circular floating joystick, icon buttons,
    /// safe-area health/mission bar, listening card and live weapon readout.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        public GameSession session;
        [SerializeField] bool preferDesktopLayout;
        [SerializeField] string weaponDisplayName = "XR24 / TRAINING";
        bool desktopLayout;
        RectTransform safe, menu;
        Text menuTitle, error;
        RectTransform radio;
        Font font;
        CombatHud combat;
        ListeningCardUI listeningCard;
        TouchControls touch;
        Health playerHealth;
        Texture2D markerTex;
        Sprite markerSprite;
        CanvasGroup answerGroup;
        Image answerSurface;
        Text answerTitle, answerDetail;
        float answerUntil;
        public CombatHud Combat => combat;
        public ListeningCardUI ListeningCard => listeningCard;
        public TouchControls Touch => touch;
        readonly Color cyan = TacticalPalette.Cyan, ink = TacticalPalette.Night;
        Rect lastSafe;
        int lastW, lastH;
        Texture2D circleTex;
        Sprite circleSprite;
        ButtonLayoutEditor layoutEditor;
        FrontEndScreens frontEnd;
        public FrontEndScreens FrontEnd => frontEnd;

        void Awake()
        {
            desktopLayout = preferDesktopLayout && !Application.isMobilePlatform;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            circleTex = MakeCircleTexture(128);
            circleSprite = Sprite.Create(circleTex, new Rect(0, 0, circleTex.width, circleTex.height), new Vector2(.5f, .5f));
            var canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            if (!EventSystem.current)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem));
                events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            safe = Rect("SafeArea", transform, Vector2.zero, Vector2.one);
            if (!desktopLayout) AddLookZone();
            BuildCombatHud();
            BuildRadioPanel();
            BuildAnswerFeedback();
            if (desktopLayout) StyleDesktopLayout();
            else BuildTouchButtons();
            BuildPauseMenu();
            frontEnd = gameObject.AddComponent<FrontEndScreens>();
            frontEnd.Initialize(safe, this, session, font);
            if (!desktopLayout)
            {
                layoutEditor = gameObject.AddComponent<ButtonLayoutEditor>();
                layoutEditor.Initialize(safe, menu, session, font);
            }
            RefreshSafeArea();
            menu.gameObject.SetActive(false);
        }

        void AddLookZone()
        {
            touch = gameObject.AddComponent<TouchControls>();
            touch.Initialize(session.input);
            var look = Panel("LookZone", safe, new Vector2(.38f, 0), Vector2.one, new Color(0, 0, 0, 0));
            Control(look, TouchControl.Mode.Look);
        }

        void BuildTouchButtons()
        {
            var joyBase = CirclePanel("MoveBase", safe, new Vector2(.03f, .06f), new Vector2(.17f, .30f), new Color(.059f, .072f, .084f, .42f));
            var knob = CirclePanel("Knob", joyBase, new Vector2(.35f, .35f), new Vector2(.65f, .65f), new Color(.86f, .89f, .9f, .55f));
            knob.GetComponent<Image>().raycastTarget = false;
            var joystick = Control(joyBase, TouchControl.Mode.Joystick);
            joystick.knob = knob;
            joystick.floating = true; // floating: base appears where thumb lands

            // Right thumb cluster: circular icon buttons
            IconButton("Fire", "Fire", .865f, .30f, .115f, "Fire");
            IconButton("ADS", "Aim", .745f, .22f, .075f, "Aim");
            IconButton("JUMP", "Jump", .885f, .55f, .070f, "Jump");
            IconButton("CROUCH", "Crouch", .755f, .08f, .070f, "Crouch");
            IconButton("RELOAD", "Reload", .865f, .13f, .070f, "Reload");
            IconButton("SPRINT", "Run", .195f, .34f, .065f, "Sprint");

            // Pause: small icon top-right
            var pauseBtn = CirclePanel("PauseBtn", safe, new Vector2(.935f, .925f), new Vector2(.985f, .995f), TacticalPalette.Panel);
            var pb = pauseBtn.gameObject.AddComponent<Button>(); pb.targetGraphic = pauseBtn.GetComponent<Image>();
            TacticalPalette.StyleButton(pb, TacticalPalette.Panel);
            pb.onClick.AddListener(() => session.TogglePause());
            Label("PauseIcon", pauseBtn, Vector2.zero, Vector2.one, 26, TextAnchor.MiddleCenter).text = "II";

        }

        void StyleDesktopLayout()
        {
            var backing = new Color(.018f, .024f, .03f, .7f);
            var hud = (RectTransform)safe.Find("HudBar");
            Place(hud, Vector2.zero, new Vector2(35, 34), new Vector2(283, 92));
            Place((RectTransform)hud.Find("HudLeftChip"), Vector2.zero, Vector2.zero, new Vector2(248, 58));
            hud.Find("HudLeftChip").GetComponent<Image>().color = backing;
            hud.Find("HudMissionChip").gameObject.SetActive(false);
            hud.Find("Objective").gameObject.SetActive(false);
            Place((RectTransform)hud.Find("Health"), Vector2.zero, new Vector2(15, 22), new Vector2(152, 50));
            Place((RectTransform)hud.Find("Score"), Vector2.zero, new Vector2(160, 22), new Vector2(232, 50));
            Place((RectTransform)hud.Find("HealthTrack"), Vector2.zero, new Vector2(15, 13), new Vector2(232, 16));

            var ammo = (RectTransform)safe.Find("AmmoPanel");
            Place(ammo, Vector2.right, new Vector2(-213, 35), new Vector2(-35, 130));
            ammo.GetComponent<Image>().color = backing;
            ammo.Find("AmmoAccent").gameObject.SetActive(false);
            ammo.Find("WeaponName").GetComponent<Text>().fontSize = 15;
            ammo.Find("Ammo").GetComponent<Text>().fontSize = 28;
            ammo.Find("ReloadStatus").GetComponent<Text>().fontSize = 15;

            Place(radio, Vector2.up, new Vector2(35, -146), new Vector2(450, -34));
            radio.GetComponent<Image>().color = backing;
            radio.Find("RadioSignal").GetComponent<Image>().color = new Color(.7f, .78f, .8f, .6f);
            radio.Find("RadioSpeaker").GetComponent<Text>().fontSize = 16;
            radio.Find("Progress").GetComponent<Text>().fontSize = 15;
            var question = radio.Find("RadioEn").GetComponent<Text>();
            question.resizeTextMinSize = 15;
            question.resizeTextMaxSize = 21;
            radio.Find("RadioZh").GetComponent<Text>().fontSize = 15;
            foreach (var name in new[] { "HintBtn", "ReplayBtn" })
            {
                radio.Find(name).GetComponent<Image>().color = new Color(.18f, .24f, .27f, .76f);
                radio.Find(name + "/Label").GetComponent<Text>().fontSize = 14;
            }
            var replay = (RectTransform)radio.Find("ReplayBtn");
            replay.anchorMin = new Vector2(.79f, .05f);
            replay.Find("Label").GetComponent<Text>().text = "T REPLAY";
            var hint = (RectTransform)radio.Find("HintBtn");
            hint.anchorMin = new Vector2(.61f, .05f);
            hint.anchorMax = new Vector2(.775f, .34f);
            Place((RectTransform)safe.Find("Crosshair"), new Vector2(.5f, .5f), Vector2.one * -2, Vector2.one * 2);
            listeningCard.UseKeyboardLabels();
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 min, Vector2 max)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.offsetMin = min;
            rect.offsetMax = max;
        }

        Texture2D MakeCircleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
            var pixels = new Color[size * size];
            float r = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - r + .5f, dy = y - r + .5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((r - d) / 2f); // soft edge
                    pixels[y * size + x] = new Color(1, 1, 1, a);
                }
            tex.SetPixels(pixels); tex.Apply();
            return tex;
        }

        RectTransform CirclePanel(string name, Transform parent, Vector2 min, Vector2 max, Color color)
        {
            var rect = Rect(name, parent, min, max);
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = circleSprite;
            img.preserveAspect = true;
            img.color = color;
            return rect;
        }

        void IconButton(string name, string icon, float cx, float cy, float size, string buttonId)
        {
            float half = size / 2f;
            var rect = CirclePanel(name, safe,
                new Vector2(cx - half, cy - half), new Vector2(cx + half, cy + half),
                buttonId == "Fire" ? new Color(.19f, .26f, .29f, .78f) : new Color(.064f, .085f, .1f, .64f));
            var caption = Label(name + "Icon", rect, Vector2.zero, Vector2.one, 20, TextAnchor.MiddleCenter);
            caption.text = icon; caption.fontStyle = FontStyle.Bold;
            caption.color = TacticalPalette.Text;
            var control = Control(rect, TouchControl.Mode.Button); control.buttonId = buttonId;
        }

        void BuildPauseMenu()
        {
            menu = Panel("PauseMenu", safe, Vector2.zero, Vector2.one, ink);
            menuTitle = Label("Title", menu, new Vector2(.09f, .81f), new Vector2(.91f, .9f), 38, TextAnchor.MiddleLeft);
            Label("Subtitle", menu, new Vector2(.09f, .70f), new Vector2(.87f, .81f), 22, TextAnchor.MiddleLeft).text =
                "Listen to Toby, move, aim and shoot the robot with the matching English answer.\nWrong answer? Listen to the correction and try the same question again.";
            Button("CONTINUE / RETRY", menu, .09f, .56f, .39f, .66f, () => session.Continue());
            Button("NEW TRAINING RUN", menu, .43f, .56f, .76f, .66f, () => session.NewRun());
            Button("HOME", menu, .79f, .56f, .95f, .66f, ShowCover);
            Slider("LOOK SENSITIVITY", .04f, .35f, .13f, .46f, value => session.Data.settings.sensitivity = value);
            Slider("EFFECTS VOLUME", 0, 1, .75f, .38f, value => session.Data.settings.effectsVolume = value);
            Slider("VOICE VOLUME", 0, 1, .85f, .30f, value => session.Data.settings.voiceVolume = value);
            // Per-button size/opacity are edited together in the controls editor.
            Label("Quality", menu, new Vector2(.09f, .21f), new Vector2(.29f, .28f), 22, TextAnchor.MiddleLeft).text = "QUALITY";
            for (int i = 0; i < 3; i++)
            {
                int quality = i;
                Button(new[] { "LOW", "MEDIUM", "HIGH" }[i], menu, .3f + i * .14f, .22f, .42f + i * .14f, .28f,
                    () => { session.Data.settings.quality = quality; session.ApplySettings(); session.Save(); });
            }
            Button("30 FPS", menu, .73f, .22f, .82f, .28f, () => SetFps(30));
            Button("60 FPS", menu, .84f, .22f, .93f, .28f, () => SetFps(60));
            Label("Desktop", menu, new Vector2(.09f, .11f), new Vector2(.93f, .2f), 20, TextAnchor.MiddleLeft).text =
                desktopLayout ? "WASD move  ·  Mouse aim  ·  Left click fire  ·  R reload  ·  T replay  ·  H hint\nSpace jump  ·  Ctrl crouch  ·  Shift sprint  ·  Esc pause" :
                "Left stick moves. Drag the right side to aim. Hold the action buttons with your right thumb.";
            error = Label("SaveError", menu, new Vector2(.09f, .03f), new Vector2(.93f, .1f), 20, TextAnchor.MiddleLeft);
            error.color = new Color(1, .6f, .25f);
        }

        void Start()
        {
            playerHealth = session.player.GetComponent<Health>();
            playerHealth.Damaged += OnPlayerDamaged;
            foreach (var slider in menu.GetComponentsInChildren<Slider>(true))
            {
                if (slider.name == "LOOK SENSITIVITY") slider.SetValueWithoutNotify(session.Data.settings.sensitivity);
                else if (slider.name == "EFFECTS VOLUME") slider.SetValueWithoutNotify(session.Data.settings.effectsVolume);
                else if (slider.name == "VOICE VOLUME") slider.SetValueWithoutNotify(session.Data.settings.voiceVolume);
            }
        }
        void SetFps(int fps) { session.Data.settings.targetFps = fps; session.ApplySettings(); session.Save(); }
        void Update()
        {
            RefreshSafeArea();
            if (desktopLayout && !session.Paused && Keyboard.current is Keyboard keyboard)
            {
                if (keyboard.tKey.wasPressedThisFrame) listeningCard.Replay();
                if (keyboard.hKey.wasPressedThisFrame) listeningCard.ToggleHints();
            }
            if (answerGroup && answerGroup.alpha > 0)
                answerGroup.alpha = Mathf.Clamp01((answerUntil - Time.unscaledTime) / .35f);
            if (session.Data == null || session.weapon.Ammo == null) return;
            combat.SetHealth(Mathf.CeilToInt(playerHealth.Current), Mathf.CeilToInt(playerHealth.maximum));
            combat.SetScore(session.Data.experience);
            var rounds = session.weapon.Ammo;
            combat.SetAmmo(rounds.Magazine, rounds.Reserve);
            combat.SetReload(rounds.Reloading, session.weapon.ReloadProgress);
            var model = session.listening ? session.listening.Model : null;
            string stage = model != null && model.State == ListeningCombatModel.Phase.VoicePrompt ? "LISTEN " :
                model != null && model.State == ListeningCombatModel.Phase.AudioUnavailable ? "VOICE NOT READY " :
                model != null && model.State == ListeningCombatModel.Phase.CorrectFeedback ? "CORRECT " : "SHOOT ";
            combat.SetMission(model == null ? "LISTENING NOT READY" : session.Won ? "TRAINING COMPLETE" :
                stage + (model.RoundIndex + 1) + "/" + model.RoundCount + "  STREAK " + session.Data.listening.streak);
            // Highlight any physical target, without revealing which answer is correct.
            bool onTarget = !session.Paused && Physics.Raycast(session.player.viewCamera.transform.position,
                session.player.viewCamera.transform.forward, out var targetHit, session.weapon.range,
                (1 << 0) | (1 << 10), QueryTriggerInteraction.Ignore) && targetHit.collider.GetComponentInParent<EnglishTarget>() != null;
            combat.SetCrosshairOnTarget(onTarget);
            error.text = string.IsNullOrEmpty(session.SaveError) ?
                "Auto-save / " + new[] { "LOW", "MEDIUM", "HIGH" }[session.Data.settings.quality] + " / " + session.Data.settings.targetFps + " FPS" :
                "SAVE WARNING: " + session.SaveError;
        }
        void RefreshSafeArea()
        {
            Rect area = Screen.safeArea;
            if (lastSafe == area && lastW == Screen.width && lastH == Screen.height) return;
            lastSafe = area; lastW = Screen.width; lastH = Screen.height;
            if (lastW == 0 || lastH == 0) return;
            safe.anchorMin = new Vector2(area.x / lastW, area.y / lastH);
            safe.anchorMax = new Vector2(area.xMax / lastW, area.yMax / lastH);
        }
        public void HitMarker(bool killed) => combat.ShowHitMarker(killed);
        void OnPlayerDamaged(float amount) => combat.ShowDamageFlash();

        void BuildCombatHud()
        {
            combat = gameObject.AddComponent<CombatHud>();
            // Keep stable transform paths for existing PlayMode tests and any callers.
            // Backgrounds are decorative; the transparent look zone still owns drags.
            var hudBar = Panel("HudBar", safe, new Vector2(0, .915f), new Vector2(1, .993f), Color.clear);
            TacticalPalette.Decorate(hudBar.GetComponent<Image>());
            var leftChip = Panel("HudLeftChip", hudBar, new Vector2(.018f, .04f), new Vector2(.323f, .98f), TacticalPalette.Panel);
            TacticalPalette.Decorate(leftChip.GetComponent<Image>());
            var rightChip = Panel("HudMissionChip", hudBar, new Vector2(.336f, .04f), new Vector2(.913f, .98f), TacticalPalette.PanelSoft);
            TacticalPalette.Decorate(rightChip.GetComponent<Image>());
            var edge = Panel("MissionAccent", rightChip, Vector2.zero, new Vector2(.006f, 1), TacticalPalette.Cyan);
            TacticalPalette.Decorate(edge.GetComponent<Image>());

            var hp = Label("Health", hudBar, new Vector2(.035f, .42f), new Vector2(.18f, .93f), 23, TextAnchor.MiddleLeft);
            hp.fontStyle = FontStyle.Bold;
            var healthTrack = Panel("HealthTrack", hudBar, new Vector2(.035f, .16f), new Vector2(.302f, .31f), TacticalPalette.Track);
            TacticalPalette.Decorate(healthTrack.GetComponent<Image>());
            var fill = Panel("HealthFill", healthTrack, Vector2.zero, Vector2.one, TacticalPalette.Success).GetComponent<Image>();
            fill.sprite = SpriteForSolidFill(); fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal; TacticalPalette.Decorate(fill);
            var score = Label("Score", hudBar, new Vector2(.183f, .39f), new Vector2(.302f, .93f), 22, TextAnchor.MiddleRight);
            score.color = TacticalPalette.Cyan;
            var objective = Label("Objective", hudBar, new Vector2(.352f, .08f), new Vector2(.889f, .93f), 25, TextAnchor.MiddleCenter);
            objective.fontStyle = FontStyle.Bold;

            var ammoPanel = Panel("AmmoPanel", safe, new Vector2(.412f, .024f), new Vector2(.623f, .145f), TacticalPalette.Panel);
            TacticalPalette.Decorate(ammoPanel.GetComponent<Image>());
            var ammoEdge = Panel("AmmoAccent", ammoPanel, new Vector2(.03f, .92f), new Vector2(.97f, .96f), TacticalPalette.Cyan);
            TacticalPalette.Decorate(ammoEdge.GetComponent<Image>());
            var weapon = Label("WeaponName", ammoPanel, new Vector2(.05f, .68f), new Vector2(.95f, .94f), 18, TextAnchor.MiddleCenter);
            weapon.color = TacticalPalette.Muted;
            var ammo = Label("Ammo", ammoPanel, new Vector2(.05f, .24f), new Vector2(.95f, .75f), 34, TextAnchor.MiddleCenter);
            ammo.fontStyle = FontStyle.Bold;
            var reload = Label("ReloadStatus", ammoPanel, new Vector2(.05f, .01f), new Vector2(.95f, .28f), 18, TextAnchor.MiddleCenter);
            reload.color = TacticalPalette.Amber;

            var reticle = Panel("Crosshair", safe, new Vector2(.498f, .497f), new Vector2(.502f, .503f), TacticalPalette.Text).GetComponent<Image>();
            reticle.sprite = circleSprite; TacticalPalette.Decorate(reticle);
            // Marker is a small generated texture, not a font glyph or new imported asset.
            markerTex = new Texture2D(32, 32, TextureFormat.ARGB32, false);
            var pixels = new Color[32 * 32];
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                pixels[y * 32 + x] = Mathf.Abs(x - y) < 2 || Mathf.Abs(x + y - 31) < 2 ? Color.white : Color.clear;
            markerTex.SetPixels(pixels); markerTex.Apply();
            markerSprite = Sprite.Create(markerTex, new Rect(0, 0, 32, 32), new Vector2(.5f, .5f));
            var hit = Panel("HitMarker", safe, new Vector2(.49f, .482f), new Vector2(.51f, .518f), Color.white).GetComponent<Image>();
            hit.sprite = markerSprite; TacticalPalette.Decorate(hit);
            var damage = Panel("DamageFlash", safe, Vector2.zero, Vector2.one, new Color(.8f, .05f, .08f, .16f)).GetComponent<Image>();
            TacticalPalette.Decorate(damage);
            combat.Bind(objective, score, hp, fill, ammo, weapon, reload, reticle, hit, damage);
            combat.SetWeaponName(weaponDisplayName);
        }
        // A white UI sprite gives Image.Filled a real source without a new asset dependency.
        Sprite solidSprite;
        Texture2D solidTex;
        Sprite SpriteForSolidFill()
        {
            solidTex = new Texture2D(1, 1, TextureFormat.ARGB32, false);
            solidTex.SetPixel(0, 0, Color.white); solidTex.Apply();
            solidSprite = Sprite.Create(solidTex, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f));
            return solidSprite;
        }
        void BuildRadioPanel()
        {
            // Top-center communications card leaves the center sightline unobstructed.
            radio = Panel("Radio", safe, new Vector2(.25f, .748f), new Vector2(.75f, .901f), TacticalPalette.Panel);
            TacticalPalette.Decorate(radio.GetComponent<Image>());
            var signal = Panel("RadioSignal", radio, new Vector2(.015f, .94f), new Vector2(.985f, .965f), TacticalPalette.Cyan);
            TacticalPalette.Decorate(signal.GetComponent<Image>());
            listeningCard = radio.gameObject.AddComponent<ListeningCardUI>();
            var speaker = Label("RadioSpeaker", radio, new Vector2(.035f, .74f), new Vector2(.65f, .94f), 20, TextAnchor.MiddleLeft);
            speaker.color = TacticalPalette.Cyan; speaker.fontStyle = FontStyle.Bold;
            var en = Label("RadioEn", radio, new Vector2(.035f, .34f), new Vector2(.95f, .74f), 27, TextAnchor.MiddleLeft);
            en.color = TacticalPalette.Text; en.resizeTextForBestFit = true; en.resizeTextMinSize = 19; en.resizeTextMaxSize = 27;
            var zh = Label("RadioZh", radio, new Vector2(.035f, .055f), new Vector2(.65f, .35f), 18, TextAnchor.MiddleLeft);
            zh.color = TacticalPalette.Muted;
            var progress = Label("Progress", radio, new Vector2(.66f, .74f), new Vector2(.955f, .94f), 18, TextAnchor.MiddleRight);
            progress.color = TacticalPalette.Amber;
            var hint = CardButton("HintBtn", radio, new Vector2(.69f, .05f), new Vector2(.82f, .34f), "HINT", out var hintCaption);
            var replay = CardButton("ReplayBtn", radio, new Vector2(.835f, .05f), new Vector2(.985f, .34f), "REPLAY", out _);
            listeningCard.Bind(speaker, en, zh, progress, hintCaption, replay, hint);
            listeningCard.Hide();
        }

        void BuildAnswerFeedback()
        {
            // Visual-only overlay: no button, raycast, answering or XP bookkeeping.
            var feedback = Panel("AnswerFeedback", safe, new Vector2(.335f, .59f), new Vector2(.665f, .697f), TacticalPalette.Panel);
            answerSurface = feedback.GetComponent<Image>();
            TacticalPalette.Decorate(answerSurface);
            answerTitle = Label("FeedbackTitle", feedback, new Vector2(.05f, .49f), new Vector2(.95f, .96f), 28, TextAnchor.MiddleCenter);
            answerTitle.fontStyle = FontStyle.Bold;
            answerDetail = Label("FeedbackDetail", feedback, new Vector2(.04f, .03f), new Vector2(.96f, .5f), 19, TextAnchor.MiddleCenter);
            answerDetail.color = TacticalPalette.Text;
            answerGroup = feedback.gameObject.AddComponent<CanvasGroup>();
            answerGroup.blocksRaycasts = false;
            answerGroup.interactable = false;
            answerGroup.alpha = 0;
        }

        public void ShowAnswerFeedback(bool correct, string detail)
        {
            if (!answerGroup) return;
            answerSurface.color = correct ? new Color(.035f, .22f, .19f, .89f) : new Color(.27f, .13f, .08f, .89f);
            answerTitle.text = correct ? "CORRECT  +25 XP" : "TRY AGAIN";
            answerTitle.color = correct ? TacticalPalette.Success : TacticalPalette.Amber;
            answerDetail.text = detail ?? string.Empty;
            answerGroup.alpha = 1;
            answerUntil = Time.unscaledTime + 1.65f;
        }
        Button CardButton(string name, Transform parent, Vector2 min, Vector2 max, string caption, out Text text)
        {
            var root = Panel(name, parent, min, max, new Color(.12f, .32f, .41f, .98f));
            var button = root.gameObject.AddComponent<Button>(); button.targetGraphic = root.GetComponent<Image>();
            TacticalPalette.StyleButton(button, Color.white);
            text = Label("Label", root, Vector2.zero, Vector2.one, 16, TextAnchor.MiddleCenter);
            text.color = TacticalPalette.Cyan; text.fontStyle = FontStyle.Bold; text.text = caption;
            return button;
        }
        /// <summary>Learning assistance only. No button can submit an answer.</summary>
        public void ShowListeningRadio(string english, string chinese, Action onReplay, Action onHints, bool hints)
        {
            var model = session.listening ? session.listening.Model : null;
            listeningCard.ShowQuestion(english, chinese, model?.RoundIndex ?? 0, model?.RoundCount ?? 0, hints, onReplay, onHints);
        }
        public void HideRadio() { if (listeningCard) listeningCard.Hide(); }
        public void ShowCover()
        {
            if (layoutEditor) layoutEditor.CancelEditing();
            if (menu) menu.gameObject.SetActive(false);
            if (frontEnd) frontEnd.ShowCover();
        }
        public void ShowMenu(string title)
        {
            if (layoutEditor) layoutEditor.CancelEditing();
            if (frontEnd) frontEnd.Hide();
            if (menuTitle) menuTitle.text = title;
            if (title == "LISTENING TRAINING COMPLETE" && frontEnd)
            {
                if (menu) menu.gameObject.SetActive(false);
                frontEnd.ShowResults();
            }
            else if (title == "SUIT OFFLINE / RETRY CHECKPOINT" && frontEnd)
            {
                if (menu) menu.gameObject.SetActive(false);
                frontEnd.ShowDefeat();
            }
            else if (menu) menu.gameObject.SetActive(true);
        }
        public void HideMenu()
        {
            if (layoutEditor) layoutEditor.CancelEditing();
            if (menu) menu.gameObject.SetActive(false);
            if (frontEnd) frontEnd.Hide();
            session.Save();
        }
        void OnDestroy()
        {
            if (playerHealth) playerHealth.Damaged -= OnPlayerDamaged;
            if (markerSprite) Destroy(markerSprite);
            if (markerTex) Destroy(markerTex);
            if (solidSprite) Destroy(solidSprite);
            if (solidTex) Destroy(solidTex);
            if (circleSprite) Destroy(circleSprite);
            if (circleTex) Destroy(circleTex);
        }
        TouchControl Control(RectTransform rect, TouchControl.Mode mode)
        { var control = rect.gameObject.AddComponent<TouchControl>(); control.mode = mode; control.input = session.input; touch.Register(control); return control; }
        void Button(string title, Transform parent, float x1, float y1, float x2, float y2, Action action)
        {
            var rect = Panel(title, parent, new Vector2(x1, y1), new Vector2(x2, y2), new Color(.05f, .23f, .3f, .95f));
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>();
            TacticalPalette.StyleButton(button, Color.white);
            button.onClick.AddListener(() => action());
            Label(title + "Label", rect, Vector2.zero, Vector2.one, 24, TextAnchor.MiddleCenter).text = title;
        }
        void Slider(string title, float min, float max, float initial, float y, Action<float> change)
        {
            Label(title + "Label", menu, new Vector2(.09f, y), new Vector2(.32f, y + .07f), 22, TextAnchor.MiddleLeft).text = title;
            var root = Rect(title, menu, new Vector2(.35f, y + .01f), new Vector2(.87f, y + .06f));
            var bg = Panel("Background", root, new Vector2(0, .35f), new Vector2(1, .65f), new Color(.12f, .23f, .28f));
            var fillArea = Rect("FillArea", root, Vector2.zero, Vector2.one);
            var fill = Panel("Fill", fillArea, new Vector2(0, .35f), new Vector2(1, .65f), cyan);
            var handleArea = Rect("HandleArea", root, Vector2.zero, Vector2.one);
            var handle = Panel("Handle", handleArea, new Vector2(0, 0), new Vector2(0, 1), cyan);
            handle.sizeDelta = new Vector2(22, 0);
            var slider = root.gameObject.AddComponent<Slider>(); slider.minValue = min; slider.maxValue = max;
            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<Image>();
            slider.SetValueWithoutNotify(initial);
            slider.onValueChanged.AddListener(value => { change(value); session.ApplySettings(); session.Save(); });
        }
        Text Label(string name, Transform parent, Vector2 min, Vector2 max, int size, TextAnchor alignment)
        {
            var rect = Rect(name, parent, min, max); var text = rect.gameObject.AddComponent<Text>();
            text.font = font; text.fontSize = size; text.alignment = alignment; text.color = TacticalPalette.Text;
            text.raycastTarget = false; text.horizontalOverflow = HorizontalWrapMode.Wrap; return text;
        }
        RectTransform Panel(string name, Transform parent, Vector2 min, Vector2 max, Color color)
        { var rect = Rect(name, parent, min, max); rect.gameObject.AddComponent<Image>().color = color; return rect; }
        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform)); var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false); rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
        }
    }
}
