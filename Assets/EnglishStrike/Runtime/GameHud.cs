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
    public sealed partial class GameHud : MonoBehaviour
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
        public bool UsesDesktopLayout => desktopLayout;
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
            var ink = new Color(.052f, .059f, .062f, .80f);
            var ivory = new Color(.96f, .94f, .88f);
            var muted = new Color(.88f, .88f, .84f);
            var hud = (RectTransform)safe.Find("HudBar");
            Place(hud, Vector2.zero, new Vector2(42, 38), new Vector2(250, 112));
            hud.Find("HudLeftChip").gameObject.SetActive(false);
            hud.Find("HudMissionChip").gameObject.SetActive(false);
            var objective = StyleText(hud, "Objective", 17, ivory, TextAnchor.LowerLeft);
            objective.gameObject.SetActive(session.HasRouteCombat);
            Place((RectTransform)objective.transform, Vector2.zero, new Vector2(0, 69), new Vector2(250, 96));
            var health = StyleText(hud, "Health", 34, ivory, TextAnchor.LowerLeft);
            Place((RectTransform)health.transform, Vector2.zero, new Vector2(0, 16), new Vector2(117, 64));
            var score = StyleText(hud, "Score", 17, muted, TextAnchor.LowerRight);
            Place((RectTransform)score.transform, Vector2.zero, new Vector2(110, 18), new Vector2(189, 48));
            var track = (RectTransform)hud.Find("HealthTrack");
            Place(track, Vector2.zero, new Vector2(0, 3), new Vector2(189, 7));
            track.GetComponent<Image>().color = ink;
            track.Find("HealthFill").GetComponent<Image>().color = new Color(.76f, .87f, .77f);

            var ammo = (RectTransform)safe.Find("AmmoPanel");
            Place(ammo, Vector2.right, new Vector2(-238, 38), new Vector2(-42, 142));
            ammo.GetComponent<Image>().enabled = false;
            var ammoLine = (RectTransform)ammo.Find("AmmoAccent");
            Place(ammoLine, Vector2.zero, new Vector2(7, 3), new Vector2(196, 6));
            ammoLine.GetComponent<Image>().color = new Color(.96f, .94f, .88f, .65f);
            Place((RectTransform)StyleText(ammo, "WeaponName", 16, muted, TextAnchor.LowerRight).transform,
                Vector2.zero, new Vector2(0, 65), new Vector2(196, 90));
            Place((RectTransform)StyleText(ammo, "Ammo", 39, ivory, TextAnchor.LowerRight).transform,
                Vector2.zero, new Vector2(0, 14), new Vector2(196, 69));
            Place((RectTransform)StyleText(ammo, "ReloadStatus", 17, ivory, TextAnchor.LowerRight).transform,
                Vector2.zero, new Vector2(0, 89), new Vector2(196, 116));

            var top = new Vector2(.5f, 1);
            Place(radio, top, new Vector2(-242, -112), new Vector2(242, -25));
            radio.GetComponent<Image>().enabled = false;
            var radioShade = Panel("DesktopRadioShade", radio, new Vector2(.225f, -.03f), new Vector2(.775f, .99f), new Color(.045f, .052f, .056f, .74f));
            TacticalPalette.Decorate(radioShade.GetComponent<Image>());
            radioShade.SetAsFirstSibling();
            var signal = (RectTransform)radio.Find("RadioSignal");
            Place(signal, new Vector2(.5f, 1), new Vector2(-38, -3), new Vector2(38, -1));
            signal.GetComponent<Image>().color = ivory;
            Place((RectTransform)StyleText(radio, "RadioSpeaker", 17, ivory, TextAnchor.MiddleRight, false).transform,
                Vector2.zero, new Vector2(0, 58), new Vector2(231, 82));
            Place((RectTransform)StyleText(radio, "Progress", 17, ivory, TextAnchor.MiddleLeft, false).transform,
                Vector2.zero, new Vector2(250, 58), new Vector2(484, 82));
            var question = StyleText(radio, "RadioEn", 21, ivory, TextAnchor.MiddleCenter, false);
            question.resizeTextMinSize = 16;
            question.resizeTextMaxSize = 21;
            Place((RectTransform)question.transform, Vector2.zero, new Vector2(120, 28), new Vector2(364, 58));
            Place((RectTransform)StyleText(radio, "RadioZh", 18, muted, TextAnchor.MiddleCenter).transform,
                Vector2.zero, new Vector2(0, -29), new Vector2(484, -3));
            foreach (string name in new[] { "HintBtn", "ReplayBtn" })
            {
                radio.Find(name).GetComponent<Image>().color = new Color(.5f, .51f, .49f, .28f);
                StyleText(radio.Find(name), "Label", 15, muted, TextAnchor.MiddleCenter, false);
            }
            var replay = (RectTransform)radio.Find("ReplayBtn");
            Place(replay, Vector2.zero, new Vector2(245, 1), new Vector2(352, 24));
            replay.Find("Label").GetComponent<Text>().text = "T  Replay";
            var hint = (RectTransform)radio.Find("HintBtn");
            Place(hint, Vector2.zero, new Vector2(132, 1), new Vector2(239, 24));
            var centre = new Vector2(.5f, .5f);
            var reticle = (RectTransform)safe.Find("Crosshair");
            Place(reticle, centre, Vector2.one * -2.25f, Vector2.one * 2.25f);
            var rim = reticle.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color(0, 0, 0, .8f);
            rim.effectDistance = new Vector2(1, -1);
            combat.UseDesktopTypography();
            listeningCard.UseKeyboardLabels();
        }

        static Text StyleText(Transform parent, string name, int size, Color color, TextAnchor alignment, bool shadow = true)
        {
            var text = parent.Find(name).GetComponent<Text>();
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            if (shadow) AddTextShadow(text);
            return text;
        }

        static void AddTextShadow(Text text)
        {
            var shadow = text.gameObject.AddComponent<Outline>();
            shadow.effectColor = new Color(.02f, .023f, .027f, .92f);
            shadow.effectDistance = new Vector2(1.2f, -1.2f);
        }

        public Text CreateDesktopAnswerMarker()
        {
            var text = Label("DesktopAnswerMarker", safe, Vector2.zero, Vector2.zero, 23, TextAnchor.MiddleCenter);
            text.transform.SetSiblingIndex(0);
            var rect = (RectTransform)text.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(310, 36);
            text.fontStyle = FontStyle.Bold;
            text.color = new Color(.96f, .94f, .88f);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 16;
            text.resizeTextMaxSize = 23;
            AddTextShadow(text);
            return text;
        }

        public void PositionDesktopAnswerMarker(Text marker, Vector3 world)
        {
            var camera = session.player.viewCamera;
            var point = camera.WorldToViewportPoint(world);
            bool visible = !session.Paused && point.z > .3f && point.z < 32f &&
                point.x > .115f && point.x < .885f && point.y > .18f && point.y < .86f &&
                !Physics.Linecast(camera.transform.position, world, 1 << 0, QueryTriggerInteraction.Ignore);
            marker.enabled = visible;
            if (visible && RectTransformUtility.ScreenPointToLocalPointInRectangle(safe,
                    camera.ViewportToScreenPoint(point), null, out var local))
                marker.rectTransform.anchoredPosition = local;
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
            if (desktopLayout) { BuildDesktopPause(); return; }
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
                "Left stick moves. Drag the right side to aim. Hold the action buttons with your right thumb.";
            error = Label("SaveError", menu, new Vector2(.09f, .03f), new Vector2(.93f, .1f), 20, TextAnchor.MiddleLeft);
            error.color = new Color(1, .6f, .25f);
        }

        void BuildDesktopPause()
        {
            var ivory = new Color(.96f, .94f, .88f);
            menu = Panel("PauseMenu", safe, Vector2.zero, Vector2.one, new Color(.015f, .018f, .02f, .40f));
            var content = Panel("PauseOptions", menu, Vector2.zero, new Vector2(.405f, 1), new Color(.045f, .052f, .056f, .97f));
            var rule = Panel("PauseRule", content, new Vector2(.10f,.862f), new Vector2(.88f,.865f), new Color(.86f,.84f,.78f,.48f));
            TacticalPalette.Decorate(rule.GetComponent<Image>());
            menuTitle = Label("Title", content, new Vector2(.1f,.866f), new Vector2(.91f,.955f), 37, TextAnchor.MiddleLeft);
            menuTitle.fontStyle = FontStyle.Bold;
            menuTitle.color = ivory;
            menuTitle.resizeTextForBestFit = true;
            menuTitle.resizeTextMinSize = 24;
            menuTitle.resizeTextMaxSize = 37;
            Button("Resume", content, .10f, .747f, .88f, .822f, () => session.Continue());
            Button("Restart training", content, .10f, .662f, .48f, .727f, () => session.NewRun());
            Button("Home", content, .50f, .662f, .88f, .727f, ShowCover);
            if (session.HasGrade3Route)
            {
                BuildGrade3MenuButton("词汇本  J", content, .10f, .48f, ShowGrade3Book);
                BuildGrade3MenuButton("重开街区巡逻", content, .50f, .88f, session.RestartGrade3Route);
            }

            Slider("LOOK SENSITIVITY", .04f, .35f, .13f, .54f, value => session.Data.settings.sensitivity = value, content);
            Slider("EFFECTS VOLUME", 0, 1, .75f, .465f, value => session.Data.settings.effectsVolume = value, content);
            Slider("VOICE VOLUME", 0, 1, .85f, .39f, value => session.Data.settings.voiceVolume = value, content);
            Label("Quality", content, new Vector2(.10f,.285f), new Vector2(.29f,.348f), 20, TextAnchor.MiddleLeft).text = "Quality";
            for (int i = 0; i < 3; i++)
            {
                int quality = i;
                Button(new[] { "Low", "Medium", "High" }[i], content, .33f + i * .19f, .295f, .50f + i * .19f, .343f,
                    () => { session.Data.settings.quality = quality; session.ApplySettings(); session.Save(); });
            }
            Label("FrameRate", content, new Vector2(.10f,.223f), new Vector2(.29f,.279f), 20, TextAnchor.MiddleLeft).text = "Frame rate";
            Button("30 FPS", content, .33f, .23f, .59f, .275f, () => SetFps(30));
            Button("60 FPS", content, .62f, .23f, .88f, .275f, () => SetFps(60));
            Label("Desktop", content, new Vector2(.10f,.09f), new Vector2(.88f,.203f), 19, TextAnchor.MiddleLeft).text =
                "WASD  Move     Mouse  Look     RMB  Aim     LMB  Fire\nR  Reload     H  Hint     T  Replay     Esc  Pause" +
                (session.weapon.HasRotary ? "\n1  Rifle     2  Gatling" : "");
            error = Label("SaveError", content, new Vector2(.10f,.03f), new Vector2(.88f,.082f), 17, TextAnchor.MiddleLeft);
            error.color = new Color(.92f, .82f, .63f);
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
                if (keyboard.digit1Key.wasPressedThisFrame) session.weapon.Equip(false);
                if (keyboard.digit2Key.wasPressedThisFrame) session.weapon.Equip(true);
                if (keyboard.tKey.wasPressedThisFrame) listeningCard.Replay();
                if (keyboard.hKey.wasPressedThisFrame) listeningCard.ToggleHints();
                if (keyboard.jKey.wasPressedThisFrame && session.Grade3 != null) ShowGrade3Book();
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
            if (session.weapon.HasRotary)
                combat.SetWeaponName(session.weapon.IsRotary ? "GATLING  /  1 RIFLE" : "RIFLE 01  /  2 GATLING");
            string stage = model != null && model.State == ListeningCombatModel.Phase.VoicePrompt ? "LISTEN " :
                model != null && model.State == ListeningCombatModel.Phase.AudioUnavailable ? "VOICE NOT READY " :
                model != null && model.State == ListeningCombatModel.Phase.CorrectFeedback ? "CORRECT " : "SHOOT ";
            combat.SetMission(session.HasRouteCombat && UsesDesktopLayout
                ? session.RouteEnemiesRemaining == 0 ? "ROUTE CLEAR" : $"STREET PATROLS   {session.RouteEnemiesRemaining} LEFT"
                : model == null ? "LISTENING NOT READY" : session.Won ? "TRAINING COMPLETE" :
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
        public void ShowListeningRadio(string english, string chinese, Action onReplay, Action onHints, bool hints, bool textPrompt = false)
        {
            var model = session.listening ? session.listening.Model : null;
            listeningCard.ShowQuestion(english, chinese, model?.RoundIndex ?? 0, model?.RoundCount ?? 0, hints, onReplay, onHints, textPrompt);
        }
        public void HideRadio() { if (listeningCard) listeningCard.Hide(); }
        public void ShowRouteVocabulary(Phrase phrase, Grade3Lesson lesson, Action replay)
        {
            if (lesson != null && grade3Font) radio.Find("RadioZh").GetComponent<Text>().font = grade3Font;
            listeningCard.ShowVocabulary(phrase.english, lesson == null ? null : phrase.chinese, lesson?.theme, replay);
        }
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
            CloseGrade3Book();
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
        Button Button(string title, Transform parent, float x1, float y1, float x2, float y2, Action action)
        {
            var color = desktopLayout ? (title == "Resume" ? new Color(.81f, .80f, .74f) : new Color(.117f, .132f, .141f)) :
                new Color(.05f, .23f, .3f, .95f);
            var rect = Panel(title, parent, new Vector2(x1, y1), new Vector2(x2, y2), color);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>();
            TacticalPalette.StyleButton(button, Color.white);
            button.onClick.AddListener(() => action());
            var label = Label(title + "Label", rect, Vector2.zero, Vector2.one, desktopLayout ? 21 : 24, TextAnchor.MiddleCenter);
            label.text = title;
            if (desktopLayout && title == "Resume") label.color = new Color(.08f, .09f, .09f);
            return button;
        }
        void Slider(string title, float min, float max, float initial, float y, Action<float> change, RectTransform host = null)
        {
            if (!host) host = menu;
            var fillColor = desktopLayout ? new Color(.81f, .80f, .74f) : cyan;
            Label(title + "Label", host, new Vector2(.09f, y), new Vector2(desktopLayout ? .43f : .32f, y + .07f), desktopLayout ? 17 : 22, TextAnchor.MiddleLeft).text = title;
            var root = Rect(title, host, new Vector2(desktopLayout ? .45f : .35f, y + .01f), new Vector2(.87f, y + .06f));
            var trackMin = desktopLayout ? new Vector2(0, .44f) : new Vector2(0, .35f);
            var trackMax = desktopLayout ? new Vector2(1, .56f) : new Vector2(1, .65f);
            Panel("Background", root, trackMin, trackMax, desktopLayout ? new Color(.20f, .23f, .24f) : new Color(.12f, .23f, .28f));
            var fillArea = Rect("FillArea", root, desktopLayout ? trackMin : Vector2.zero, desktopLayout ? trackMax : Vector2.one);
            var fill = Panel("Fill", fillArea, new Vector2(0, .35f), new Vector2(1, .65f), fillColor);
            var handleArea = Rect("HandleArea", root, desktopLayout ? new Vector2(0, .29f) : Vector2.zero,
                desktopLayout ? new Vector2(1, .71f) : Vector2.one);
            var handle = Panel("Handle", handleArea, new Vector2(0, 0), new Vector2(0, 1), fillColor);
            handle.sizeDelta = new Vector2(desktopLayout ? 13 : 22, 0);
            if (desktopLayout)
            {
                var knob = handle.GetComponent<Image>();
                knob.sprite = circleSprite;
                knob.preserveAspect = true;
            }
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
