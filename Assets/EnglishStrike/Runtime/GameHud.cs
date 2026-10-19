using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EnglishStrike
{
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
        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
            var look = Panel("LookZone", safe, new Vector2(.38f, 0), Vector2.one, new Color(0, 0, 0, 0));
            Control(look, TouchControl.Mode.Look);
            status = Label("Status", safe, new Vector2(.03f, .90f), new Vector2(.34f, .97f), 27, TextAnchor.MiddleLeft);
            ammo = Label("Ammo", safe, new Vector2(.72f, .07f), new Vector2(.91f, .13f), 31, TextAnchor.MiddleRight);
            objective = Label("Objective", safe, new Vector2(.29f, .87f), new Vector2(.74f, .96f), 25, TextAnchor.MiddleCenter);
            BuildRadioPanel();
            Label("Crosshair", safe, new Vector2(.48f, .47f), new Vector2(.52f, .53f), 35, TextAnchor.MiddleCenter).text = "+";
            hit = Label("HitMarker", safe, new Vector2(.47f, .44f), new Vector2(.53f, .56f), 40, TextAnchor.MiddleCenter);
            var joy = Panel("Move", safe, new Vector2(.04f, .08f), new Vector2(.18f, .33f), new Color(.13f, .25f, .3f, .5f));
            var knob = Panel("Knob", joy, new Vector2(.34f, .34f), new Vector2(.66f, .66f), new Color(.2f, .8f, 1, .6f));
            knob.GetComponent<Image>().raycastTarget = false;
            var joystick = Control(joy, TouchControl.Mode.Joystick); joystick.knob = knob;
            Hold("FIRE", "Fire", .83f, .34f, .95f, .53f);
            Hold("ADS", "Aim", .73f, .24f, .81f, .35f);
            Hold("RELOAD", "Reload", .83f, .19f, .95f, .29f);
            Hold("JUMP", "Jump", .88f, .60f, .97f, .71f);
            Hold("CROUCH", "Crouch", .74f, .09f, .82f, .18f);
            Hold("SPRINT", "Sprint", .08f, .38f, .18f, .48f);
            Button("PAUSE", safe, .91f, .9f, .985f, .97f, () => session.TogglePause());
            menu = Panel("PauseMenu", safe, Vector2.zero, Vector2.one, ink);
            menuTitle = Label("Title", menu, new Vector2(.09f, .81f), new Vector2(.91f, .9f), 38, TextAnchor.MiddleLeft);
            Label("Subtitle", menu, new Vector2(.09f, .70f), new Vector2(.87f, .81f), 22, TextAnchor.MiddleLeft).text =
                "Combat prototype / temporary art and sound\nEliminate 6 machines, then reach the cyan extraction beacon.";
            Button("CONTINUE / RETRY", menu, .09f, .56f, .39f, .66f, () => session.Continue());
            Button("NEW TRAINING RUN", menu, .43f, .56f, .76f, .66f, () => session.NewRun());
            Slider("LOOK SENSITIVITY", .04f, .35f, .13f, .45f, value => session.Data.settings.sensitivity = value);
            Slider("EFFECTS VOLUME", 0, 1, .75f, .35f, value => session.Data.settings.effectsVolume = value);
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
                "Desktop: WASD / mouse / LMB fire / RMB ADS / R reload / Space jump / Ctrl crouch / Shift sprint\nAndroid: left pad moves, right area looks; buttons support simultaneous touches.";
            error = Label("SaveError", menu, new Vector2(.09f, .03f), new Vector2(.93f, .1f), 20, TextAnchor.MiddleLeft);
            error.color = new Color(1, .6f, .25f);
            RefreshSafeArea();
        }
        void Start()
        {
            foreach (var slider in menu.GetComponentsInChildren<Slider>(true))
            {
                slider.SetValueWithoutNotify(slider.name == "LOOK SENSITIVITY" ? session.Data.settings.sensitivity : session.Data.settings.effectsVolume);
            }
        }
        void SetFps(int fps) { session.Data.settings.targetFps = fps; session.ApplySettings(); session.Save(); }
        void Update()
        {
            RefreshSafeArea();
            if (session.Data == null || session.weapon.Ammo == null) return;
            status.text = "SUIT " + Mathf.CeilToInt(session.player.GetComponent<Health>().Current) + "   /   XP " + session.Data.experience;
            var rounds = session.weapon.Ammo;
            ammo.text = rounds.Reloading ? "RELOAD " + Mathf.CeilToInt(session.weapon.ReloadProgress * 100) + "%" : rounds.Magazine + " / " + rounds.Reserve;
            int remaining = Mathf.Max(0, session.enemyCount - session.Data.defeated.Count);
            objective.text = remaining > 0 ? "HOSTILES REMAINING: " + remaining : "SECTOR CLEAR / REACH EXTRACTION";
            hit.text = Time.unscaledTime < hitUntil ? "×" : "";
            error.text = string.IsNullOrEmpty(session.SaveError) ?
                "Auto-save active / " + new[] { "LOW", "MEDIUM", "HIGH" }[session.Data.settings.quality] + " / " + session.Data.settings.targetFps + " FPS target" :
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
            radio = Panel("Radio", safe, new Vector2(.22f, .64f), new Vector2(.78f, .85f), new Color(.02f, .05f, .08f, .92f));
            radioSpeaker = Label("RadioSpeaker", radio, new Vector2(.04f, .82f), new Vector2(.96f, .98f), 20, TextAnchor.MiddleLeft);
            radioSpeaker.color = new Color(1, .75f, .25f);
            radioEn = Label("RadioEn", radio, new Vector2(.04f, .52f), new Vector2(.96f, .82f), 30, TextAnchor.MiddleCenter);
            radioEn.color = Color.white;
            radioZh = Label("RadioZh", radio, new Vector2(.04f, .30f), new Vector2(.96f, .52f), 22, TextAnchor.MiddleCenter);
            radioZh.color = new Color(.7f, .85f, .9f);
            radio.gameObject.SetActive(false);
        }
        /// <summary>Shows the radio panel with speaker name. Callbacks wire to MissionDirector.</summary>
        public void ShowRadio(string speaker, string english, string chinese, Action onRespond, Action onReplay)
        {
            radioSpeaker.text = speaker;
            radioEn.text = english; radioZh.text = chinese;
            // Rebuild buttons each time to avoid stale listeners.
            foreach (Transform child in radio.transform)
                if (child.name == "RespondBtn" || child.name == "ReplayBtn") Destroy(child.gameObject);
            var respond = Panel("RespondBtn", radio, new Vector2(.06f, .04f), new Vector2(.48f, .28f), new Color(.05f, .35f, .45f, .95f));
            var rb = respond.gameObject.AddComponent<Button>(); rb.targetGraphic = respond.GetComponent<Image>();
            rb.onClick.AddListener(() => onRespond?.Invoke());
            Label("RespondLbl", respond, Vector2.zero, Vector2.one, 22, TextAnchor.MiddleCenter).text = "RESPOND / 回应";
            var replay = Panel("ReplayBtn", radio, new Vector2(.52f, .04f), new Vector2(.94f, .28f), new Color(.1f, .2f, .26f, .95f));
            var pb = replay.gameObject.AddComponent<Button>(); pb.targetGraphic = replay.GetComponent<Image>();
            pb.onClick.AddListener(() => onReplay?.Invoke());
            Label("ReplayLbl", replay, Vector2.zero, Vector2.one, 22, TextAnchor.MiddleCenter).text = "REPLAY / 重播";
            radio.gameObject.SetActive(true);
        }
        public void HideRadio() { if (radio) radio.gameObject.SetActive(false); }
        public void ShowMenu(string title) { if (menuTitle) menuTitle.text = title; if (menu) menu.gameObject.SetActive(true); }
        public void HideMenu() { menu.gameObject.SetActive(false); session.Save(); }
        TouchControl Control(RectTransform rect, TouchControl.Mode mode)
        { var control = rect.gameObject.AddComponent<TouchControl>(); control.mode = mode; control.input = session.input; return control; }
        void Hold(string label, string id, float x1, float y1, float x2, float y2)
        {
            var rect = Panel(id, safe, new Vector2(x1, y1), new Vector2(x2, y2), new Color(.06f, .21f, .28f, .65f));
            Label(label, rect, Vector2.zero, Vector2.one, 23, TextAnchor.MiddleCenter).text = label;
            var control = Control(rect, TouchControl.Mode.Button); control.buttonId = id;
        }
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
