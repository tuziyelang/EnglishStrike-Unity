using UnityEngine;
using UnityEngine.InputSystem;

namespace EnglishStrike
{
    [DefaultExecutionOrder(-90)]
    public sealed class InputRouter : MonoBehaviour
    {
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool Fire { get; private set; }
        public bool Aim { get; private set; }
        public bool Sprint { get; private set; }
        public bool Crouch { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool ReloadPressed { get; private set; }
        public bool PausePressed { get; private set; }
        public bool Blocked { get; private set; }
        public event System.Action TouchCleared;
        Vector2 touchMove, touchLook;
        bool touchFire, touchAim, touchSprint, touchCrouch, touchJump, touchReload;
        InputActionMap actions;
        InputAction move, look, fire, aim, sprint, crouch, jump, reload, pause;
        void Awake()
        {
            actions = new InputActionMap("FPS");
            move = actions.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");
            look = actions.AddAction("Look", InputActionType.Value, "<Mouse>/delta");
            fire = Button("Fire", "<Mouse>/leftButton");
            aim = Button("Aim", "<Mouse>/rightButton");
            sprint = Button("Sprint", "<Keyboard>/leftShift");
            crouch = Button("Crouch", "<Keyboard>/leftCtrl");
            jump = Button("Jump", "<Keyboard>/space");
            reload = Button("Reload", "<Keyboard>/r");
            pause = Button("Pause", "<Keyboard>/escape");
        }
        InputAction Button(string name, string path) => actions.AddAction(name, InputActionType.Button, path);
        void OnEnable() => actions?.Enable();
        void OnDisable() { actions?.Disable(); ClearTouch(); }
        void OnDestroy() => actions?.Dispose();
        void Update()
        {
            // Mobile pause comes only from the dedicated HUD button. Do not consume
            // keyboard/Android Back emulation as a gameplay pause request.
            PausePressed = !Application.isMobilePlatform && pause.WasPressedThisFrame();
            bool desktop = !Application.isMobilePlatform;
            Move = Blocked ? Vector2.zero : Vector2.ClampMagnitude(touchMove + (desktop ? move.ReadValue<Vector2>() : Vector2.zero), 1);
            Look = Blocked ? Vector2.zero : touchLook + (desktop && Cursor.lockState == CursorLockMode.Locked ? look.ReadValue<Vector2>() : Vector2.zero);
            Fire = !Blocked && (touchFire || desktop && fire.IsPressed());
            Aim = !Blocked && (touchAim || desktop && aim.IsPressed());
            Sprint = !Blocked && (touchSprint || desktop && sprint.IsPressed());
            Crouch = !Blocked && (touchCrouch || desktop && crouch.IsPressed());
            JumpPressed = !Blocked && (touchJump || desktop && jump.WasPressedThisFrame());
            ReloadPressed = !Blocked && (touchReload || desktop && reload.WasPressedThisFrame());
            touchLook = Vector2.zero; touchJump = touchReload = false;
        }
        public void Block(bool value) { Blocked = value; ClearTouch(); }
        public void SetMove(Vector2 value) => touchMove = Blocked ? Vector2.zero : Vector2.ClampMagnitude(value, 1);
        public void AddLook(Vector2 delta) { if (!Blocked) touchLook += delta * (1080f / Mathf.Max(1, Screen.height)); }
        public void SetButton(string id, bool held)
        {
            if (Blocked && held) return;
            switch (id)
            {
                case "Fire": touchFire = held; break;
                case "Aim": touchAim = held; break;
                case "Sprint": touchSprint = held; break;
                case "Crouch": touchCrouch = held; break;
                case "Jump": if (held) touchJump = true; break;
                case "Reload": if (held) touchReload = true; break;
            }
        }
        public void ClearTouch()
        {
            touchMove = touchLook = Vector2.zero;
            touchFire = touchAim = touchSprint = touchCrouch = touchJump = touchReload = false;
            Move = Look = Vector2.zero;
            Fire = Aim = Sprint = Crouch = JumpPressed = ReloadPressed = PausePressed = false;
            TouchCleared?.Invoke();
        }
        void OnApplicationFocus(bool focus) { if (!focus) ClearTouch(); }
        void OnApplicationPause(bool paused) { if (paused) ClearTouch(); }
    }
}
