using UnityEngine;
using UnityEngine.EventSystems;

namespace EnglishStrike
{
    public sealed class TouchControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        public enum Mode { Joystick, Look, Button }
        public Mode mode;
        public InputRouter input;
        public string buttonId;
        public RectTransform knob;
        int pointer = int.MinValue;
        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != int.MinValue) return;
            pointer = e.pointerId;
            if (mode == Mode.Button) input.SetButton(buttonId, true);
            if (mode == Mode.Joystick) OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {
            if (pointer != e.pointerId) return;
            if (mode == Mode.Look) input.AddLook(e.delta);
            if (mode == Mode.Joystick)
            {
                var rect = (RectTransform)transform;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var local);
                float radius = rect.rect.width * .36f;
                var axis = Vector2.ClampMagnitude(local / radius, 1);
                input.SetMove(axis);
                if (knob) knob.anchoredPosition = axis * radius;
            }
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            ResetControl();
        }
        public void ResetControl()
        {
            pointer = int.MinValue;
            if (!input) return;
            if (mode == Mode.Joystick) { input.SetMove(Vector2.zero); if (knob) knob.anchoredPosition = Vector2.zero; }
            if (mode == Mode.Button) input.SetButton(buttonId, false);
        }
        void OnDisable() => ResetControl();
        void OnApplicationFocus(bool focus) { if (!focus) ResetControl(); }
    }
}
