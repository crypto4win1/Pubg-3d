using UnityEngine;
using UnityEngine.InputSystem;

namespace IronFront.Core
{
    /// <summary>
    /// Input System wrapper built fully in code — no .inputactions asset and
    /// no generated C# class is required. Keyboard/mouse + gamepad bindings
    /// live here; touch input is handled by UI/TouchControls.
    /// </summary>
    public class IronFrontInput : MonoBehaviour
    {
        public static IronFrontInput Instance { get; private set; }

        public InputAction Move { get; private set; }
        public InputAction Look { get; private set; }
        public InputAction Fire { get; private set; }
        public InputAction Aim { get; private set; }
        public InputAction Jump { get; private set; }
        public InputAction Crouch { get; private set; }
        public InputAction Prone { get; private set; }
        public InputAction Sprint { get; private set; }
        public InputAction Reload { get; private set; }
        public InputAction Interact { get; private set; }
        public InputAction Grenade { get; private set; }
        public InputAction Heal { get; private set; }
        public InputAction Zoom { get; private set; }
        public InputAction Map { get; private set; }
        public InputAction Pause { get; private set; }
        public InputAction Weapon1 { get; private set; }
        public InputAction Weapon2 { get; private set; }
        public InputAction ToggleInventory { get; private set; }

        /// <summary>Exposed so the touch menu can pause without a keyboard.</summary>
        public bool PausePressed => Pause != null && Pause.WasPressedThisFrame();
        public bool MapPressed => Map != null && Map.WasPressedThisFrame();

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildActions();
        }

        void BuildActions()
        {
            Move = new InputAction("Move", InputActionType.Value, "<Keyboard>/w,<Keyboard>/a,<Keyboard>/s,<Keyboard>/d,<Gamepad>/leftStick");
            Look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta,<Gamepad>/rightStick");
            Fire = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton,<Gamepad>/rightTrigger");
            Aim = new InputAction("Aim", InputActionType.Button, "<Mouse>/rightButton,<Gamepad>/leftTrigger");
            Jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space,<Gamepad>/button0");
            Crouch = new InputAction("Crouch", InputActionType.Button, "<Keyboard>/c,<Gamepad>/button1");
            Prone = new InputAction("Prone", InputActionType.Button, "<Keyboard>/z,<Gamepad>/button1");
            Sprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/shift,<Gamepad>/button3");
            Reload = new InputAction("Reload", InputActionType.Button, "<Keyboard>/r,<Gamepad>/button2");
            Interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/f,<Gamepad>/button2");
            Grenade = new InputAction("Grenade", InputActionType.Button, "<Keyboard>/g,<Gamepad>/button4");
            Heal = new InputAction("Heal", InputActionType.Button, "<Keyboard>/h,<Gamepad>/button5");
            Zoom = new InputAction("Zoom", InputActionType.Button, "<Keyboard>/v");
            Map = new InputAction("Map", InputActionType.Button, "<Keyboard>/m");
            Pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape,<Gamepad>/start");
            Weapon1 = new InputAction("Weapon1", InputActionType.Button, "<Keyboard>/1");
            Weapon2 = new InputAction("Weapon2", InputActionType.Button, "<Keyboard>/2");
            ToggleInventory = new InputAction("Inventory", InputActionType.Button, "<Keyboard>/tab,<Keyboard>/i");

            InputAction[] all = { Move, Look, Fire, Aim, Jump, Crouch, Prone, Sprint, Reload,
                                  Interact, Grenade, Heal, Zoom, Map, Pause, Weapon1, Weapon2, ToggleInventory };
            foreach (InputAction a in all) a.Enable();
        }

        void OnDestroy()
        {
            InputAction[] all = { Move, Look, Fire, Aim, Jump, Crouch, Prone, Sprint, Reload,
                                  Interact, Grenade, Heal, Zoom, Map, Pause, Weapon1, Weapon2, ToggleInventory };
            foreach (InputAction a in all) a?.Disable();
        }
    }
}
