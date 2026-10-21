using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EnglishStrike
{
    /// <summary>
    /// Redesigned mobile FPS HUD: circular floating joystick, icon buttons,
    /// slim top bar, bottom subtitle radio. CoD-Mobile style layout.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        public GameSession session;
        RectTransform safe, menu;
        Text status, ammo, objective, hit, menuTitle, error;
        RectTransform radio;
        Text radioSpeaker, radioEn, radioZh;
        Font font;
        float hitUntil;
        readonly Color cyan = new Color(.2f, .84f, 1), ink = new Color(.025f, .055f, .08f, .94f);
        Rect lastSafe;
        int lastW, lastH;
        Texture2D circleTex;
        Sprite circleSprite;
        ButtonLayoutEditor layoutEditor;

        void Awake()
        {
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
            // Look zone: right side of screen (drag to aim)
            var look = Panel("LookZone", safe, new Vector2(.38f, 0), Vector2.one, new Color(0, 0, 0, 0));
            Control(look, TouchControl.Mode.Look);

            // Slim top HUD bar
            var hudBar = Panel("HudBar", safe, new Vector2(0, .92f), new Vector2(1, 1), new Color(.02f, .05f, .08f, .75f));
            status = Label("Status", hudBar, new Vector2(.02f, .1f), new Vector2(.30f, .9f), 24, TextAnchor.MiddleLeft);
            objective = Label("Objective", hudBar, new Vector2(.32f, .1f), new Vector2(.68f, .9f), 22, TextAnchor.MiddleCenter);
            ammo = Label("Ammo", hudBar, new Vector2(.70f, .1f), new Vector2(.98f, .9f), 24, TextAnchor.MiddleRight);

            BuildRadioPanel();
            // Small crosshair
            Label("Crosshair", safe, new Vector2(.492f, .478f), new Vector2(.508f, .522f), 28, TextAnchor.MiddleCenter).text = "+";
            hit = Label("HitMarker", safe, new Vector2(.485f, .46f), new Vector2(.515f, .54f), 32, TextAnchor.MiddleCenter);

            // Circular floating joystick (bottom-left)
            var joyBase = CirclePanel("MoveBase", safe, new Vector2(.03f, .06f), new Vector2(.17f, .30f), new Color(.13f, .25f, .3f, .35f));
            var knob = CirclePanel("Knob", joyBase, new Vector2(.32f, .32f), new Vector2(.68f, .68f), new Color(.2f, .8f, 1, .5f));
            knob.GetComponent<Image>().raycastTarget = false;
            var joystick = Control(joyBase, TouchControl.Mode.Joystick);
            joystick.knob = knob;
            joystick.floating = true; // floating: base appears where thumb lands

            // Right thumb cluster: circular icon buttons
            IconButton("Fire", "◉", .865f, .30f, .115f, "Fire");       // big fire button
            IconButton("ADS", "◎", .745f, .22f, .075f, "Aim");          // aim down sights
            IconButton("JUMP", "▲", .885f, .55f, .070f, "Jump");        // jump
            IconButton("CROUCH", "▼", .755f, .08f, .070f, "Crouch");    // crouch
            IconButton("RELOAD", "↻", .865f, .13f, .070f, "Reload");    // reload
            IconButton("SPRINT", "»", .195f, .34f, .065f, "Sprint");    // sprint near joystick

            // Pause: small icon top-right
            var pauseBtn = CirclePanel("PauseBtn", safe, new Vector2(.935f, .92f), new Vector2(.985f, .995f), new Color(.05f, .23f, .3f, .8f));
            var pb = pauseBtn.gameObject.AddComponent<Button>(); pb.targetGraphic = pauseBtn.GetComponent<Image>();
            pb.onClick.AddListener(() => session.TogglePause());
            Label("PauseIcon", pauseBtn, Vector2.zero, Vector2.one, 26, TextAnchor.MiddleCenter).text = "II";

            BuildPauseMenu();
            layoutEditor = gameObject.AddComponent<ButtonLayoutEditor>();
            layoutEditor.Initialize(safe, menu, session, font);
            RefreshSafeArea();
            menu.gameObject.SetActive(false); // start hidden
            // Ensure look zone is below all buttons (prevents camera rotation when tapping buttons)
            var lookZone = safe.Find("LookZone");
            if (lookZone) lookZone.SetAsFirstSibling();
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
            img.color = color;
            return rect;
        }

        void IconButton(string name, string icon, float cx, float cy, float size, string buttonId)
        {
            float half = size / 2f;
            var rect = CirclePanel(name, safe,
                new Vector2(cx - half, cy - half), new Vector2(cx + half, cy + half),
                new Color(.06f, .21f, .28f, .55f));
            Label(name + "Icon", rect, Vector2.zero, Vector2.one, 40, TextAnchor.MiddleCenter).text = icon;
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
                "Desktop: WASD / mouse / LMB fire / RMB ADS / R reload / Space jump / Ctrl crouch / Shift sprint\nAndroid: left stick moves, right area aims; buttons support simultaneous touches.";
            error = Label("SaveError", menu, new Vector2(.09f, .03f), new Vector2(.93f, .1f), 20, TextAnchor.MiddleLeft);
            error.color = new Color(1, .6f, .25f);
        }

        void Start()
        {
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
            if (session.Data == null || session.weapon.Ammo == null) return;
            status.text = "🛡" + Mathf.CeilToInt(session.player.GetComponent<Health>().Current) + "  XP " + session.Data.experience;
            var rounds = session.weapon.Ammo;
            ammo.text = rounds.Reloading ? "↻ " + Mathf.CeilToInt(session.weapon.ReloadProgress * 100) + "%" : rounds.Magazine + " / " + rounds.Reserve;
            var model = session.listening ? session.listening.Model : null;
            string stage = model != null && model.State == ListeningCombatModel.Phase.VoicePrompt ? "LISTEN " :
                model != null && model.State == ListeningCombatModel.Phase.AudioUnavailable ? "VOICE NOT READY " :
                model != null && model.State == ListeningCombatModel.Phase.CorrectFeedback ? "CORRECT " : "SHOOT ";
            objective.text = model == null ? "LISTENING NOT READY" : session.Won ? "TRAINING COMPLETE" :
                stage + (model.RoundIndex + 1) + "/" + model.RoundCount + "  STREAK " + session.Data.listening.streak;
            hit.text = Time.unscaledTime < hitUntil ? "×" : "";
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
        public void HitMarker(bool killed) { hit.color = killed ? new Color(1, .6f, .15f) : Color.white; hitUntil = Time.unscaledTime + .16f; }

        void BuildRadioPanel()
        {
            // Slim bottom subtitle bar (does not block center/crosshair)
            radio = Panel("Radio", safe, new Vector2(.25f, .02f), new Vector2(.75f, .12f), new Color(.02f, .05f, .08f, .85f));
            radioSpeaker = Label("RadioSpeaker", radio, new Vector2(.02f, .55f), new Vector2(.20f, .95f), 18, TextAnchor.MiddleLeft);
            radioSpeaker.color = new Color(1, .75f, .25f);
            radioEn = Label("RadioEn", radio, new Vector2(.20f, .50f), new Vector2(.98f, .95f), 22, TextAnchor.MiddleLeft);
            radioEn.color = Color.white;
            radioZh = Label("RadioZh", radio, new Vector2(.20f, .05f), new Vector2(.98f, .50f), 18, TextAnchor.MiddleLeft);
            radioZh.color = new Color(.7f, .85f, .9f);
            radio.gameObject.SetActive(false);
        }
        /// <summary>Learning assistance only. No button can submit an answer.</summary>
        public void ShowListeningRadio(string english, string chinese, Action onReplay, Action onHints, bool hints)
        {
            radioSpeaker.text = "TOBY";
            radioEn.text = english; radioZh.text = chinese;
            foreach (Transform child in radio.transform)
                if (child.name == "HintBtn" || child.name == "ReplayBtn") { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            var hint = Panel("HintBtn", radio, new Vector2(.02f, .05f), new Vector2(.09f, .45f), new Color(.05f, .35f, .45f, .95f));
            var hb = hint.gameObject.AddComponent<Button>(); hb.targetGraphic = hint.GetComponent<Image>();
            hb.onClick.AddListener(() => onHints?.Invoke());
            Label("HintLbl", hint, Vector2.zero, Vector2.one, 14, TextAnchor.MiddleCenter).text = hints ? "? ON" : "? OFF";
            var replay = Panel("ReplayBtn", radio, new Vector2(.10f, .05f), new Vector2(.19f, .45f), new Color(.1f, .2f, .26f, .95f));
            var pb = replay.gameObject.AddComponent<Button>(); pb.targetGraphic = replay.GetComponent<Image>();
            pb.onClick.AddListener(() => onReplay?.Invoke());
            Label("ReplayLbl", replay, Vector2.zero, Vector2.one, 16, TextAnchor.MiddleCenter).text = "↻";
            radio.gameObject.SetActive(true);
        }
        public void HideRadio() { if (radio) radio.gameObject.SetActive(false); }
        public void ShowMenu(string title) { if (layoutEditor) layoutEditor.CancelEditing(); if (menuTitle) menuTitle.text = title; if (menu) menu.gameObject.SetActive(true); }
        public void HideMenu() { if (layoutEditor) layoutEditor.CancelEditing(); menu.gameObject.SetActive(false); session.Save(); }
        void OnDestroy()
        {
            if (circleSprite) Destroy(circleSprite);
            if (circleTex) Destroy(circleTex);
        }
        TouchControl Control(RectTransform rect, TouchControl.Mode mode)
        { var control = rect.gameObject.AddComponent<TouchControl>(); control.mode = mode; control.input = session.input; return control; }
        void Button(string title, Transform parent, float x1, float y1, float x2, float y2, Action action)
        {
            var rect = Panel(title, parent, new Vector2(x1, y1), new Vector2(x2, y2), new Color(.05f, .23f, .3f, .95f));
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>();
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
            text.font = font; text.fontSize = size; text.alignment = alignment; text.color = cyan;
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
