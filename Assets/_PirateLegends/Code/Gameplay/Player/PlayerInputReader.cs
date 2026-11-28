using UnityEngine;
using UnityEngine.InputSystem;

namespace PirateLegends.Player
{
    [DefaultExecutionOrder(-200)]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private InputActionMap actions;
        private InputAction move, look, jump, sprint, fireAbility, pistolShoot, releaseCursor, captureCursor, interact, weather, freeLookHold;
        private bool interactPressed;
        private float jumpPressedAt = float.NegativeInfinity;
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool Sprint { get; private set; }
        public bool FreeLookHeld { get; private set; }
        public bool ToggleWeatherPressed { get; private set; }
        public bool AttackPressed { get; private set; }
        public bool BasicAttackPressed { get; private set; }
        public bool BlockHeld { get; private set; }
        public bool PistolPressed { get; private set; }

        private void Awake()
        {
            actions = new InputActionMap("LocalPlayer");
            move = actions.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            look = actions.AddAction("Look", InputActionType.Value, "<Mouse>/delta");
            weather = actions.AddAction("Weather", InputActionType.Button, "<Keyboard>/f6");
            interact = actions.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            jump = actions.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            sprint = actions.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            sprint.AddBinding("<Keyboard>/rightShift");
            fireAbility = actions.AddAction("FireAbility", InputActionType.Button, "<Keyboard>/1");
            fireAbility.AddBinding("<Keyboard>/numpad1");
            pistolShoot = actions.AddAction("PistolShoot", InputActionType.Button, "<Keyboard>/q");
            pistolShoot.AddBinding("<Keyboard>/tab");
            pistolShoot.AddBinding("<Keyboard>/f");
            releaseCursor = actions.AddAction("ReleaseCursor", InputActionType.Button, "<Keyboard>/escape");
            captureCursor = actions.AddAction("CaptureCursor", InputActionType.Button, "<Mouse>/leftButton");
            freeLookHold = actions.AddAction("FreeLookHold", InputActionType.Button, "<Mouse>/rightButton");
        }

        private void OnEnable() { actions.Enable(); SetCursor(true); }
        private void OnDisable()
        {
            actions?.Disable(); Move = Look = Vector2.zero; Sprint = FreeLookHeld = BlockHeld = false; AttackPressed = BasicAttackPressed = PistolPressed = interactPressed = ToggleWeatherPressed = false;
            jumpPressedAt = float.NegativeInfinity; SetCursor(false);
        }
        private void OnDestroy() { actions?.Dispose(); }
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) { SetCursor(false); jumpPressedAt = float.NegativeInfinity; }
        }
        private static void SetCursor(bool capture)
        {
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }
        private void Update()
        {
            bool wasLocked = Cursor.lockState == CursorLockMode.Locked;
            bool leftClicked = captureCursor.WasPressedThisFrame();
            if (releaseCursor.WasPressedThisFrame()) SetCursor(false);
            else if (leftClicked || freeLookHold.WasPressedThisFrame()) SetCursor(true);
            bool active = Cursor.lockState == CursorLockMode.Locked;
            ToggleWeatherPressed = weather.WasPressedThisFrame();
            interactPressed = active && interact.WasPressedThisFrame();
            Move = active ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f) : Vector2.zero;
            Look = active ? look.ReadValue<Vector2>() : Vector2.zero;
            Sprint = active && sprint.IsPressed();
            FreeLookHeld = active && freeLookHold.IsPressed();
            BlockHeld = active && freeLookHold.IsPressed();
            AttackPressed = active && fireAbility.WasPressedThisFrame();
            BasicAttackPressed = wasLocked && active && leftClicked;
            PistolPressed = active && pistolShoot.WasPressedThisFrame();
            if (active && jump.WasPressedThisFrame()) jumpPressedAt = Time.time;
        }
        public bool ConsumeInteract()
        {
            bool pressed = interactPressed;
            interactPressed = false;
            return pressed;
        }
        public bool ConsumeJump(float bufferSeconds)
        {
            if (Time.time - jumpPressedAt > bufferSeconds) return false;
            jumpPressedAt = float.NegativeInfinity;
            return true;
        }
    }
}
