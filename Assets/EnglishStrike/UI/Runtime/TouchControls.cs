// English Strike: Touch controls (redesign per Art Reference 04).
// Left: floating virtual joystick (move). Right: large FIRE button with
// AIM / RELOAD / JUMP / CROUCH in an arc above it. Look = drag on right half.
// Exposes clean events + polled state so existing PlayerController / Weapon
// can subscribe without this file touching their logic.
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EnglishStrike.UI
{
    public sealed class TouchControls : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        [Header("Joystick (bottom-left, floating origin)")]
        [SerializeField] RectTransform joystickBase;
        [SerializeField] RectTransform joystickKnob;
        [SerializeField] float joystickRadius = 90f;

        [Header("Look area (right half, invisible)")]
        [SerializeField] RectTransform lookArea;
        [SerializeField] float lookSensitivity = 0.25f;

        // ---- Polled state (read by PlayerController each frame) ----
        public Vector2 MoveInput { get; private set; }      // -1..1, x=strafe, y=forward
        public Vector2 LookDelta { get; private set; }      // consumed then cleared by caller
        public bool IsFiring { get; private set; }
        public bool IsAiming { get; private set; }

        // ---- Events (subscribe from Weapon / PlayerController) ----
        public event Action OnReloadPressed;
        public event Action OnJumpPressed;
        public event Action OnCrouchPressed;
        public event Action<bool> OnAimChanged;

        int joystickPointerId = -1;
        int lookPointerId = -1;
        Vector2 joystickCenter;
        Vector2 lastLookPos;

        // ===== Joystick =====
        public void OnJoystickDown(PointerEventData e)
        {
            if (joystickPointerId != -1) return;
            joystickPointerId = e.pointerId;
            joystickCenter = e.position;
            joystickBase.position = e.position;
            joystickKnob.position = e.position;
            joystickBase.gameObject.SetActive(true);
        }

        public void OnJoystickDrag(PointerEventData e)
        {
            if (e.pointerId != joystickPointerId) return;
            var delta = e.position - joystickCenter;
            if (delta.magnitude > joystickRadius)
                delta = delta.normalized * joystickRadius;
            joystickKnob.position = joystickCenter + delta;
            MoveInput = delta / joystickRadius;
        }

        public void OnJoystickUp(PointerEventData e)
        {
            if (e.pointerId != joystickPointerId) return;
            joystickPointerId = -1;
            MoveInput = Vector2.zero;
            joystickKnob.position = joystickBase.position;
        }

        // ===== Look area (this component sits on the look RectTransform) =====
        public void OnPointerDown(PointerEventData e)
        {
            if (lookPointerId != -1) return;
            lookPointerId = e.pointerId;
            lastLookPos = e.position;
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != lookPointerId) return;
            var delta = e.position - lastLookPos;
            lastLookPos = e.position;
            LookDelta += delta * lookSensitivity;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId == lookPointerId) lookPointerId = -1;
        }

        /// <summary>PlayerController calls this after applying look each frame.</summary>
        public void ConsumeLookDelta() => LookDelta = Vector2.zero;

        // ===== Buttons (wire in Inspector: Button OnPointerDown/Up or UnityEvents) =====
        public void FireDown() => IsFiring = true;
        public void FireUp() => IsFiring = false;

        public void AimDown() { IsAiming = true; OnAimChanged?.Invoke(true); }
        public void AimUp() { IsAiming = false; OnAimChanged?.Invoke(false); }

        public void ReloadPressed() => OnReloadPressed?.Invoke();
        public void JumpPressed() => OnJumpPressed?.Invoke();
        public void CrouchPressed() => OnCrouchPressed?.Invoke();

        public void SetLookSensitivity(float value) => lookSensitivity = value;
    }
}
