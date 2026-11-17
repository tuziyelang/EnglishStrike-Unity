using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EnglishStrike
{
    public sealed class ButtonLayoutEditor : MonoBehaviour
    {
        readonly Dictionary<string, RectTransform> controls = new Dictionary<string, RectTransform>();
        ButtonLayoutData layout;
        RectTransform safe, menu, panel;
        GameSession session;
        Font font;
        Text selection;
        Slider size, opacity;
        string selected;
        public bool IsEditing { get; private set; }

        public void Initialize(RectTransform safeArea, RectTransform pauseMenu, GameSession game, Font textFont)
        {
            safe = safeArea; menu = pauseMenu; session = game; font = textFont;
            layout = ButtonLayoutManager.Load();
            foreach (var control in safe.GetComponentsInChildren<TouchControl>(true))
            {
                if (control.mode != TouchControl.Mode.Button) continue;
                controls[control.buttonId] = (RectTransform)control.transform;
                var drag = control.gameObject.AddComponent<ButtonLayoutDragHandle>();
                drag.editor = this; drag.buttonId = control.buttonId;
            }
            Apply();
            AddButton("EDIT CONTROLS", menu, new Vector2(.78f, .56f), new Vector2(.95f, .66f), BeginEditing);
            panel = MakeRect("LayoutEditor", safe, new Vector2(.03f, .65f), new Vector2(.97f, .91f));
            panel.gameObject.AddComponent<Image>().color = new Color(.02f, .05f, .08f, .96f);
            selection = AddLabel("Selection", panel, new Vector2(.02f, .77f), new Vector2(.98f, .98f), 24);
            size = AddSlider("SIZE", .05f, .2f, new Vector2(.02f, .36f), new Vector2(.48f, .72f), value =>
            {
                var entry = Find(selected); if (entry == null || !IsEditing) return;
                entry.size = value; NormalizeAndApply();
            });
            opacity = AddSlider("OPACITY", .2f, 1, new Vector2(.52f, .36f), new Vector2(.98f, .72f), value =>
            {
                var entry = Find(selected); if (entry == null || !IsEditing) return;
                entry.alpha = value; Apply();
            });
            AddButton("NEXT BUTTON", panel, new Vector2(.02f, .04f), new Vector2(.24f, .29f), Next);
            AddButton("RESET", panel, new Vector2(.27f, .04f), new Vector2(.46f, .29f), ResetPreview);
            AddButton("CANCEL", panel, new Vector2(.49f, .04f), new Vector2(.70f, .29f), CancelEditing);
            AddButton("SAVE LAYOUT", panel, new Vector2(.73f, .04f), new Vector2(.98f, .29f), SaveEditing);
            panel.gameObject.SetActive(false);
        }

        public void BeginEditing()
        {
            if (!session.Paused || session.Won || session.player.GetComponent<Health>().Dead) return;
            layout = ButtonLayoutManager.Load(); Apply();
            IsEditing = true;
            session.input.Block(true);
            foreach (var control in safe.GetComponentsInChildren<TouchControl>(true)) control.ResetControl();
            foreach (var drag in safe.GetComponentsInChildren<ButtonLayoutDragHandle>(true)) drag.ResetPointer();
            menu.gameObject.SetActive(false); panel.gameObject.SetActive(true); panel.SetAsLastSibling();
            Select(layout.buttons[0].id);
        }

        public void Select(string id)
        {
            var entry = Find(id); if (entry == null || !IsEditing) return;
            selected = id;
            selection.text = id + " / drag to move; size and opacity below";
            size.SetValueWithoutNotify(entry.size); opacity.SetValueWithoutNotify(entry.alpha);
        }

        public void MoveButton(string id, Vector2 screenPosition, Camera eventCamera)
        {
            if (!IsEditing || !RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, screenPosition, eventCamera, out var local)) return;
            var entry = Find(id); if (entry == null || safe.rect.width <= 0 || safe.rect.height <= 0) return;
            entry.x = (local.x - safe.rect.xMin) / safe.rect.width;
            entry.y = (local.y - safe.rect.yMin) / safe.rect.height;
            NormalizeAndApply();
        }

        void NormalizeAndApply() { layout = ButtonLayoutManager.Sanitize(layout); Apply(); }
        ButtonLayoutData.ButtonEntry Find(string id) => layout?.buttons?.Find(b => b.id == id);
        void Apply()
        {
            foreach (var entry in layout.buttons)
            {
                if (!controls.TryGetValue(entry.id, out var rect)) continue;
                float half = entry.size / 2;
                rect.anchorMin = new Vector2(entry.x - half, entry.y - half);
                rect.anchorMax = new Vector2(entry.x + half, entry.y + half);
                rect.sizeDelta = rect.anchoredPosition = Vector2.zero;
                var image = rect.GetComponent<Image>(); var color = image.color; color.a = entry.alpha; image.color = color;
            }
        }
        void Next()
        {
            int index = layout.buttons.FindIndex(b => b.id == selected);
            Select(layout.buttons[(index + 1) % layout.buttons.Count].id);
        }
        public void ResetPreview()
        {
            if (!IsEditing) return;
            layout = ButtonLayoutManager.Defaults(); Apply(); Select(layout.buttons[0].id);
        }
        public void SaveEditing()
        {
            if (!IsEditing) return;
            ButtonLayoutManager.Save(layout); Close();
        }
        public void CancelEditing()
        {
            if (!IsEditing) return;
            layout = ButtonLayoutManager.Load(); Apply(); Close();
        }
        void Close()
        {
            IsEditing = false; panel.gameObject.SetActive(false); menu.gameObject.SetActive(true);
            foreach (var drag in safe.GetComponentsInChildren<ButtonLayoutDragHandle>(true)) drag.ResetPointer();
            // A menu close may also be part of Continue; preserve the session's state.
            session.input.Block(session.Paused);
        }

        RectTransform MakeRect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false); rect.anchorMin = min; rect.anchorMax = max;
            rect.sizeDelta = rect.anchoredPosition = Vector2.zero; return rect;
        }
        Text AddLabel(string name, Transform parent, Vector2 min, Vector2 max, int fontSize)
        {
            var label = MakeRect(name, parent, min, max).gameObject.AddComponent<Text>();
            label.font = font; label.fontSize = fontSize; label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; return label;
        }
        void AddButton(string title, Transform parent, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
        {
            var rect = MakeRect(title, parent, min, max);
            var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.05f, .23f, .3f, 1);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
            AddLabel("Label", rect, Vector2.zero, Vector2.one, 20).text = title;
        }
        Slider AddSlider(string title, float min, float max, Vector2 anchorMin, Vector2 anchorMax, UnityEngine.Events.UnityAction<float> onChange)
        {
            var rect = MakeRect(title, panel, anchorMin, anchorMax);
            AddLabel("Label", rect, new Vector2(0, .5f), Vector2.one, 20).text = title;
            var track = MakeRect("Track", rect, new Vector2(.02f, .1f), new Vector2(.98f, .4f));
            track.gameObject.AddComponent<Image>().color = new Color(.1f, .3f, .35f);
            var handle = MakeRect("Handle", track, Vector2.zero, new Vector2(0, 1)); handle.sizeDelta = new Vector2(24, 0);
            var image = handle.gameObject.AddComponent<Image>(); image.color = new Color(.2f, .84f, 1);
            var slider = track.gameObject.AddComponent<Slider>(); slider.minValue = min; slider.maxValue = max;
            slider.handleRect = handle; slider.targetGraphic = image; slider.onValueChanged.AddListener(onChange); return slider;
        }
    }
}
