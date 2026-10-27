using System;
using UnityEngine;
using UnityEngine.UI;

namespace EnglishStrike.UI
{
    /// <summary>
    /// Presentation-only Alpha front-end over the existing gameplay scene.
    /// Never edits save state, scores or listening answers. All actions forward
    /// to GameSession's existing Continue, Respawn and NewRun flows.
    /// </summary>
    public sealed class FrontEndScreens : MonoBehaviour
    {
        GameSession session;
        GameHud hud;
        Font font;
        RectTransform root, cover, home, briefing, results, defeat;
        Text homeStats, briefStats, resultStats, defeatStats;
        public string CurrentScreen { get; private set; } = string.Empty;
        public bool Visible => root && root.gameObject.activeSelf;

        public void Initialize(Transform safeArea, GameHud gameHud, GameSession gameSession, Font uiFont)
        {
            session = gameSession;
            hud = gameHud;
            font = uiFont;
            root = Panel("FrontEndScreens", safeArea, Vector2.zero, Vector2.one, new Color(.018f, .037f, .058f, .92f), true);
            BuildBackdrop(root);
            cover = MakeScreen("Cover");
            home = MakeScreen("Home");
            briefing = MakeScreen("MissionBrief");
            results = MakeScreen("TrainingResults");
            defeat = MakeScreen("Defeat");
            BuildCover();
            BuildHome();
            BuildBriefing();
            BuildResults();
            BuildDefeat();
            Hide();
        }

        RectTransform MakeScreen(string name)
        {
            return Rect(name, root, Vector2.zero, Vector2.one);
        }

        void BuildBackdrop(Transform parent)
        {
            // Deliberately a lightweight vector stand-in; photoreal Wuhan render
            // must be imported separately as actual scenery/art, not claimed here.
            for (int i = 0; i < 14; i++)
            {
                float left = i / 14f;
                float width = .046f + (i % 3) * .009f;
                float height = .13f + ((i * 7) % 9) * .025f;
                Panel("Skyline_" + i, parent, new Vector2(left, .01f),
                    new Vector2(Mathf.Min(.98f, left + width), height),
                    new Color(.055f, .13f, .17f, .67f), false);
            }
            Panel("HorizonGlow", parent, new Vector2(.02f, .22f), new Vector2(.98f, .227f),
                new Color(.15f, .71f, .77f, .55f), false);
            Panel("UpperRule", parent, new Vector2(.035f, .955f), new Vector2(.965f, .959f),
                TacticalPalette.Cyan, false);
            Label("Edition", parent, new Vector2(.64f, .966f), new Vector2(.96f, .995f),
                "ALPHA // TRAINING SYSTEM", 16, TacticalPalette.Muted, TextAnchor.MiddleRight);
        }

        void BuildCover()
        {
            Label("Title", cover, new Vector2(.075f, .56f), new Vector2(.80f, .82f),
                "ENGLISH STRIKE", 76, TacticalPalette.Text, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            Label("Subtitle", cover, new Vector2(.079f, .48f), new Vector2(.8f, .58f),
                "WUHAN / LISTEN · AIM · SHOOT", 27, TacticalPalette.Cyan, TextAnchor.MiddleLeft);
            Label("Tagline", cover, new Vector2(.08f, .35f), new Vector2(.83f, .46f),
                "A real-time English listening mission. Find the matching robot and shoot.", 24,
                TacticalPalette.Muted, TextAnchor.MiddleLeft);
            NavButton("Enter", cover, new Vector2(.08f, .18f), new Vector2(.34f, .29f),
                "ENTER TRAINING", ShowHome, true);
            NavButton("Continue", cover, new Vector2(.36f, .18f), new Vector2(.60f, .29f),
                "CONTINUE", ResumeTraining, false);
        }

        void BuildHome()
        {
            Header(home, "OPERATIONS CENTER", "MISSION CONTROL / UNIT 1");
            var stats = Panel("PlayerStats", home, new Vector2(.08f, .36f), new Vector2(.72f, .72f),
                TacticalPalette.Panel, false);
            homeStats = Label("PlayerProgress", stats, new Vector2(.06f, .1f), new Vector2(.94f, .90f),
                "", 28, TacticalPalette.Text, TextAnchor.MiddleLeft);
            NavButton("Resume", home, new Vector2(.08f, .19f), new Vector2(.31f, .30f),
                "CONTINUE", ResumeTraining, true);
            NavButton("Brief", home, new Vector2(.33f, .19f), new Vector2(.59f, .30f),
                "MISSION BRIEF", ShowBriefing, false);
            NavButton("Settings", home, new Vector2(.61f, .19f), new Vector2(.81f, .30f),
                "SETTINGS", OpenSettings, false);
            NavButton("Back", home, new Vector2(.08f, .07f), new Vector2(.28f, .14f),
                "BACK TO COVER", ShowCover, false);
        }

        void BuildBriefing()
        {
            Header(briefing, "MISSION BRIEF", "UNIT 1 / LISTENING COMBAT");
            var panel = Panel("MissionCard", briefing, new Vector2(.08f, .32f), new Vector2(.82f, .74f),
                TacticalPalette.Panel, false);
            briefStats = Label("BriefInfo", panel, new Vector2(.05f, .08f), new Vector2(.95f, .92f),
                "", 24, TacticalPalette.Text, TextAnchor.MiddleLeft);
            NavButton("Resume", briefing, new Vector2(.08f, .17f), new Vector2(.34f, .28f),
                "RESUME MISSION", ResumeTraining, true);
            NavButton("New", briefing, new Vector2(.36f, .17f), new Vector2(.66f, .28f),
                "START NEW RUN", () => session.NewRun(), false);
            NavButton("Back", briefing, new Vector2(.08f, .065f), new Vector2(.26f, .135f),
                "BACK", ShowHome, false);
        }

        void BuildResults()
        {
            Header(results, "TRAINING COMPLETE", "MISSION SUCCESS / WELL DONE");
            var panel = Panel("ResultCard", results, new Vector2(.12f, .37f), new Vector2(.82f, .73f),
                TacticalPalette.Panel, false);
            resultStats = Label("ResultStats", panel, new Vector2(.07f, .09f), new Vector2(.93f, .90f),
                "", 30, TacticalPalette.Success, TextAnchor.MiddleLeft);
            NavButton("Again", results, new Vector2(.14f, .18f), new Vector2(.43f, .29f),
                "NEW TRAINING", () => session.NewRun(), true);
            NavButton("Home", results, new Vector2(.45f, .18f), new Vector2(.73f, .29f),
                "MAIN MENU", ShowHome, false);
        }

        void BuildDefeat()
        {
            Header(defeat, "SUIT OFFLINE", "CHECKPOINT / RECOVERY");
            var panel = Panel("FailureCard", defeat, new Vector2(.12f, .40f), new Vector2(.82f, .72f),
                new Color(.19f, .06f, .075f, .85f), false);
            defeatStats = Label("FailureInfo", panel, new Vector2(.07f, .1f), new Vector2(.93f, .90f),
                "", 28, TacticalPalette.Text, TextAnchor.MiddleLeft);
            NavButton("Retry", defeat, new Vector2(.14f, .18f), new Vector2(.44f, .29f),
                "RETRY CHECKPOINT", () => session.Respawn(), true);
            NavButton("Home", defeat, new Vector2(.46f, .18f), new Vector2(.74f, .29f),
                "MAIN MENU", ShowHome, false);
        }

        void Header(Transform target, string title, string sub)
        {
            var text = Label("Header", target, new Vector2(.075f, .79f), new Vector2(.88f, .92f),
                title, 51, TacticalPalette.Text, TextAnchor.MiddleLeft);
            text.fontStyle = FontStyle.Bold;
            Label("HeaderSub", target, new Vector2(.078f, .745f), new Vector2(.87f, .79f),
                sub, 20, TacticalPalette.Cyan, TextAnchor.MiddleLeft);
        }

        void NavButton(string name, Transform parent, Vector2 min, Vector2 max,
            string title, Action click, bool prominent)
        {
            var normal = prominent ? new Color(.03f, .52f, .59f, 1) : new Color(.07f, .23f, .31f, 1);
            var rect = Panel(name, parent, min, max, normal, true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            TacticalPalette.StyleButton(button, Color.white);
            button.onClick.AddListener(() => click?.Invoke());
            var caption = Label("Caption", rect, new Vector2(.02f, .04f), new Vector2(.98f, .96f),
                title, 23, TacticalPalette.Text, TextAnchor.MiddleCenter);
            caption.fontStyle = FontStyle.Bold;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        static RectTransform Panel(string name, Transform parent, Vector2 min, Vector2 max,
            Color color, bool raycast)
        {
            var panel = Rect(name, parent, min, max);
            var image = panel.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return panel;
        }

        Text Label(string name, Transform parent, Vector2 min, Vector2 max,
            string value, int size, Color color, TextAnchor alignment)
        {
            var label = Rect(name, parent, min, max).gameObject.AddComponent<Text>();
            label.font = font;
            label.text = value;
            label.fontSize = size; label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = size;
            return label;
        }

        void Show(RectTransform screen, string name)
        {
            if (!root || !session || !session.Paused) return;
            // Keep all screens under one full-screen raycast shield so underlying
            // fire/aim controls cannot be touched while paused.
            cover.gameObject.SetActive(screen == cover);
            home.gameObject.SetActive(screen == home);
            briefing.gameObject.SetActive(screen == briefing);
            results.gameObject.SetActive(screen == results);
            defeat.gameObject.SetActive(screen == defeat);
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            CurrentScreen = name;
        }

        void ResumeTraining()
        {
            if (session) session.Continue();
            Hide();
        }

        void OpenSettings()
        {
            Hide();
            if (hud) hud.ShowMenu("MISSION PAUSED");
        }

        public void ShowCover()
        {
            Show(cover, "Cover");
        }

        public void ShowHome()
        {
            if (session && session.Data != null)
            {
                var model = session.listening ? session.listening.Model : null;
                int total = model != null ? model.RoundCount : 0;
                int complete = session.Data.listening?.completedQuestions?.Count ?? 0;
                homeStats.text = "PLAYER / RECRUIT\n\nTOTAL XP   " + session.Data.experience +
                    "\nLISTENING TASKS   " + Mathf.Min(complete, total) + " / " + total +
                    "\nBEST STREAK   " + session.Data.listening.bestStreak +
                    (string.IsNullOrEmpty(session.SaveError) ? "\nSAVE / READY" : "\nSAVE WARNING / CHECK SETTINGS");
            }
            Show(home, "Home");
        }

        public void ShowBriefing()
        {
            int count = session && session.listening && session.listening.Model != null
                ? session.listening.Model.RoundCount : 0;
            briefStats.text = "OBJECTIVE\nListen to Toby's English clue, then shoot the matching robot.\n\n" +
                "ROUNDS  " + count + "\nCORRECT SHOT  +25 XP\nWRONG SHOT  Replay and retry\n\n" +
                "Left stick moves / right side aims / FIRE shoots";
            Show(briefing, "MissionBrief");
        }

        public void ShowResults()
        {
            if (session && session.Data != null)
            {
                int count = session.listening && session.listening.Model != null
                    ? session.listening.Model.RoundCount : 0;
                int completed = session.Data.listening?.completedQuestions?.Count ?? 0;
                resultStats.text = "CORRECT ANSWERS   " + Mathf.Min(completed, count) + " / " + count +
                    "\nTOTAL XP   " + session.Data.experience +
                    "\nBEST STREAK   " + session.Data.listening.bestStreak;
            }
            Show(results, "TrainingResults");
        }

        public void ShowDefeat()
        {
            if (session && session.Data != null)
                defeatStats.text = "Training paused after your suit went offline.\n" +
                    "Return to the checkpoint without deleting your English learning records.\n" +
                    "TOTAL XP   " + session.Data.experience;
            Show(defeat, "Defeat");
        }

        public void Hide()
        {
            if (root) root.gameObject.SetActive(false);
            CurrentScreen = string.Empty;
        }

        void OnDestroy()
        {
            if (session == null) return;
        }
    }
}
