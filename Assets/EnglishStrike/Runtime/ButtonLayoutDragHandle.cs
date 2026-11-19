using UnityEngine;
using UnityEngine.EventSystems;

namespace EnglishStrike
{
    // Active only while gameplay input is blocked by the paused layout editor.
    public sealed class ButtonLayoutDragHandle : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public ButtonLayoutEditor editor;
        public string buttonId;
        int pointer = int.MinValue;

        public void OnPointerDown(PointerEventData e)
        {
            if (!editor || !editor.IsEditing || pointer != int.MinValue || e.button != PointerEventData.InputButton.Left) return;
            pointer = e.pointerId;
            editor.Select(buttonId);
        }
        public void OnDrag(PointerEventData e)
        {
            if (editor && editor.IsEditing && pointer == e.pointerId)
                editor.MoveButton(buttonId, e.position, e.pressEventCamera);
        }
        public void OnPointerUp(PointerEventData e) { if (pointer == e.pointerId) pointer = int.MinValue; }
        public void ResetPointer() { pointer = int.MinValue; }
        void OnDisable() { pointer = int.MinValue; }
    }
}
