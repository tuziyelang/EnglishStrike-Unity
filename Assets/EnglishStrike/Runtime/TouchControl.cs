using UnityEngine;
using UnityEngine.EventSystems;

namespace EnglishStrike
{
    public sealed class TouchControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, ICancelHandler
    {
        public enum Mode { Joystick, Look, Button }
        public Mode mode;
        public InputRouter input;
        public string buttonId;
        public RectTransform knob;
        public bool floating = false; // floating joystick: base follows initial touch
        public UI.TouchControls coordinator;
        RectTransform baseRect;
        Vector2 baseHome; // original anchored position
        int pointer = int.MinValue;

        void Awake()
        {
            baseRect = (RectTransform)transform;
            baseHome = baseRect.anchoredPosition;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (coordinator) { coordinator.Begin(this, e); return; }
            if (!input || input.Blocked || e.button != PointerEventData.InputButton.Left) return;
            if (pointer != int.MinValue) return;
            if (Debug.isDebugBuild) Debug.Log("ES_TOUCH: control=" + name + " mode=" + mode + " frame=" + Time.frameCount);
            pointer = e.pointerId;
            if (mode == Mode.Button) input.SetButton(buttonId, true);
            if (mode == Mode.Joystick)
            {
                if (floating)
                {
                    // Move joystick base to touch point
                    RectTransform parent = (RectTransform)baseRect.parent;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out var parentLocal);
                    // anchoredPosition is relative to the anchor reference, not parent pivot.
                    var anchor = (baseRect.anchorMin + baseRect.anchorMax) * .5f;
                    var reference = parent.rect.min + Vector2.Scale(parent.rect.size, anchor);
                    baseRect.anchoredPosition = parentLocal - reference;
                }
                OnDrag(e);
            }
        }
        public void OnDrag(PointerEventData e)
        {
            if (coordinator) { coordinator.Drag(this, e); return; }
            if (pointer != e.pointerId) return;
            if (mode == Mode.Look) input.AddLook(e.delta);
            if (mode == Mode.Joystick)
            {
                var rect = baseRect;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var local);
                float radius = rect.rect.width * .36f;
                var axis = Vector2.ClampMagnitude(local / radius, 1);
                input.SetMove(axis);
                if (knob) knob.anchoredPosition = axis * radius;
            }
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (coordinator) { coordinator.End(this, e); return; }
            if (e.pointerId != pointer) return;
            ResetControl();
        }
        public void ResetControl()
        {
            if (coordinator) { coordinator.Release(this); return; }
            pointer = int.MinValue;
            if (floating && baseRect) baseRect.anchoredPosition = baseHome;
            if (!input) return;
            if (mode == Mode.Joystick) { input.SetMove(Vector2.zero); if (knob) knob.anchoredPosition = Vector2.zero; }
            if (mode == Mode.Button) input.SetButton(buttonId, false);
        }
        void OnDisable() => ResetControl();
        public void OnCancel(BaseEventData e) => ResetControl();
        void OnApplicationFocus(bool focus) { if (!focus) ResetControl(); }
    }
}
