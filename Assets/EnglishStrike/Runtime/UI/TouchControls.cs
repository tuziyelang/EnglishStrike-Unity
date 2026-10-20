using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EnglishStrike.UI
{
    /// <summary>One owner per pointer and per control. All gameplay still passes through InputRouter.</summary>
    public sealed class TouchControls : MonoBehaviour
    {
        readonly Dictionary<int, TouchControl> owners = new Dictionary<int, TouchControl>();
        readonly Dictionary<TouchControl, Vector2> homes = new Dictionary<TouchControl, Vector2>();
        InputRouter input;
        public Vector2 MoveInput { get; private set; }
        public bool IsFiring { get; private set; }
        public bool IsAiming { get; private set; }
        public int ActivePointerCount => owners.Count;

        public void Initialize(InputRouter router)
        {
            if (input) { ResetControls(); input.TouchCleared -= ResetControls; }
            input = router;
            if (isActiveAndEnabled && input) input.TouchCleared += ResetControls;
        }
        void OnEnable() { if (input) input.TouchCleared += ResetControls; }
        void OnDisable()
        {
            ResetControls();
            if (input) { input.TouchCleared -= ResetControls; input.ClearTouch(); }
        }
        public void Register(TouchControl control)
        {
            control.coordinator = this;
            homes[control] = ((RectTransform)control.transform).anchoredPosition;
        }
        public bool Begin(TouchControl control, PointerEventData e)
        {
            if (!isActiveAndEnabled || !control || !control.isActiveAndEnabled || !homes.ContainsKey(control) ||
                !input || input.Blocked || Time.timeScale == 0 ||
                e.button != PointerEventData.InputButton.Left || owners.ContainsKey(e.pointerId) || owners.ContainsValue(control)) return false;
            owners.Add(e.pointerId, control); // Mouse ID -1 is valid too; no sentinel collision.
            if (control.mode == TouchControl.Mode.Button) SetButton(control.buttonId, true);
            if (control.mode == TouchControl.Mode.Joystick)
            {
                var rect = (RectTransform)control.transform;
                if (control.floating && rect.parent is RectTransform parent &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out var local))
                {
                    var anchor = (rect.anchorMin + rect.anchorMax) * .5f;
                    rect.anchoredPosition = local - (parent.rect.min + Vector2.Scale(parent.rect.size, anchor));
                }
                Drag(control, e);
            }
            return true;
        }
        public void Drag(TouchControl control, PointerEventData e)
        {
            if (!input || input.Blocked || !owners.TryGetValue(e.pointerId, out var owner) || owner != control) return;
            if (control.mode == TouchControl.Mode.Look) input.AddLook(e.delta);
            if (control.mode != TouchControl.Mode.Joystick) return;
            var rect = (RectTransform)control.transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var local)) return;
            // Convert to Canvas units before applying a radius; independent of screen resolution/Canvas scale.
            float radius = Mathf.Max(1, Mathf.Min(rect.rect.width, rect.rect.height) * .36f);
            MoveInput = Vector2.ClampMagnitude((local - rect.rect.center) / radius, 1);
            input.SetMove(MoveInput);
            if (control.knob) control.knob.anchoredPosition = MoveInput * radius;
        }
        public void End(TouchControl control, PointerEventData e)
        {
            if (owners.TryGetValue(e.pointerId, out var owner) && owner == control) Release(control);
        }
        public void Release(TouchControl control)
        {
            int? pointer = null;
            foreach (var entry in owners) if (entry.Value == control) { pointer = entry.Key; break; }
            if (!pointer.HasValue) return;
            owners.Remove(pointer.Value);
            if (control.mode == TouchControl.Mode.Button) SetButton(control.buttonId, false);
            if (control.mode != TouchControl.Mode.Joystick) return;
            MoveInput = Vector2.zero;
            if (input) input.SetMove(Vector2.zero);
            if (control.knob) control.knob.anchoredPosition = Vector2.zero;
            if (control.floating && homes.TryGetValue(control, out var home)) ((RectTransform)control.transform).anchoredPosition = home;
        }
        void SetButton(string id, bool held)
        {
            if (id == "Fire") IsFiring = held;
            if (id == "Aim") IsAiming = held;
            if (input) input.SetButton(id, held);
        }
        public void ResetControls()
        {
            // Release mutates the dictionary; snapshot values before iterating.
            var controls = new List<TouchControl>(owners.Values);
            foreach (var control in controls) if (control) Release(control);
            owners.Clear(); MoveInput = Vector2.zero; IsFiring = IsAiming = false;
        }
        void OnApplicationFocus(bool focus) { if (!focus) ResetControls(); }
        void OnApplicationPause(bool paused) { if (paused) ResetControls(); }
    }
}
