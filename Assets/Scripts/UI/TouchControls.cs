using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using IronFront.Core;
using IronFront.Player;

namespace IronFront.UI
{
    /// <summary>
    /// Builds and drives the full phone HUD controls at runtime:
    ///  - left virtual joystick (drag anywhere on the left half)
    ///  - right side = camera look drag area
    ///  - circular FIRE (hold) and AIM (toggle) buttons
    ///  - jump / crouch / prone / reload / grenade / weapon-switch buttons
    ///  - vehicle drive pedals appear automatically when seated
    /// Writes into PlayerController.ExternalMove / ExternalLook, so the same
    /// movement code serves keyboard, gamepad and touch.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        [Header("Joystick")]
        public RectTransform joystickBase;
        public RectTransform joystickKnob;
        public float joystickRadius = 110f;

        [Header("Action buttons")]
        public Button fireButton;
        public Button aimButton;
        public Button jumpButton;
        public Button crouchButton;
        public Button proneButton;
        public Button reloadButton;
        public Button grenadeButton;
        public Button weaponSwitchButton;
        public Button healButton;

        [Header("Vehicle pedals")]
        public Button gasButton;
        public Button brakeButton;
        public GameObject vehiclePedals;

        PlayerController _player;
        Combat.WeaponSystem _weapons;
        bool _fireHeld;
        bool _aimToggle;
        int _joystickTouchId = -1;

        // ------------------------------------------------------------ build
        void Start()
        {
            var root = UIRoot.Instance != null ? UIRoot.Instance.Canvas.transform : transform;
            Build(root);
            ResolvePlayer();
        }

        /// <summary>Constructs the whole control layer under the HUD canvas.</summary>
        void Build(Transform root)
        {
            // ---- Look area (right 60% of the screen, behind the buttons) ----
            var lookRt = UIFactory.Rect(root, "LookArea");
            lookRt.anchorMin = new Vector2(0.35f, 0f);
            lookRt.anchorMax = Vector2.one;
            lookRt.offsetMin = lookRt.offsetMax = Vector2.zero;
            var lookImg = lookRt.gameObject.AddComponent<Image>();
            lookImg.color = UITheme.Transparent;
            var lookDrag = lookRt.gameObject.AddComponent<LookDragArea>();
            lookDrag.onDragDelta = ApplyLookDelta;

            // ---- Joystick (left bottom) ----
            var baseImg = UIFactory.Panel(root, "JoystickBase", new Color(1f, 1f, 1f, 0.12f), false);
            joystickBase = baseImg.rectTransform;
            UIFactory.Anchor(joystickBase, new Vector2(0f, 0f), new Vector2(300f, 260f), new Vector2(340f, 340f));
            var ring = UIFactory.Panel(joystickBase, "Ring", new Color(1f, 1f, 1f, 0.10f), false);
            UIFactory.Fill(ring.rectTransform, 26, 26, 26, 26);

            var knobImg = UIFactory.Panel(joystickBase, "Knob", new Color(1f, 1f, 1f, 0.35f), false);
            joystickKnob = knobImg.rectTransform;
            UIFactory.Anchor(joystickKnob, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));

            // ---- Fire + Aim (right, thumb distance) ----
            fireButton = UIFactory.CircleButton(root, "FireButton", "FIRE", new Vector2(1f, 0f),
                new Vector2(-230f, 230f), 230f, new Color(0.85f, 0.25f, 0.18f, 0.85f), 40);
            WireHold(fireButton, held => _fireHeld = held);

            aimButton = UIFactory.CircleButton(root, "AimButton", "AIM", new Vector2(1f, 0f),
                new Vector2(-430f, 330f), 150f, new Color(0.2f, 0.45f, 0.65f, 0.8f), 32);
            aimButton.onClick.AddListener(ToggleAim);

            jumpButton = UIFactory.CircleButton(root, "JumpButton", "JUMP", new Vector2(1f, 0f),
                new Vector2(-860f, 170f), 130f, UITheme.PanelSoft, 28);
            jumpButton.onClick.AddListener(() => _player?.Jump());

            // ---- Left column: stance / reload / grenade / weapon ----
            crouchButton = UIFactory.CircleButton(root, "CrouchButton", "CROUCH", new Vector2(0f, 0f),
                new Vector2(180f, 600f), 130f, UITheme.PanelSoft, 24);
            crouchButton.onClick.AddListener(() =>
            {
                if (_player == null) return;
                _player.SetStance(_player.CurrentStance == PlayerController.Stance.Crouching
                    ? PlayerController.Stance.Standing : PlayerController.Stance.Crouching);
            });

            proneButton = UIFactory.CircleButton(root, "ProneButton", "PRONE", new Vector2(0f, 0f),
                new Vector2(330f, 660f), 130f, UITheme.PanelSoft, 24);
            proneButton.onClick.AddListener(() =>
            {
                if (_player == null) return;
                _player.SetStance(_player.CurrentStance == PlayerController.Stance.Prone
                    ? PlayerController.Stance.Standing : PlayerController.Stance.Prone);
            });

            reloadButton = UIFactory.CircleButton(root, "ReloadButton", "RELOAD", new Vector2(1f, 1f),
                new Vector2(-180f, -170f), 140f, UITheme.PanelSoft, 24);
            reloadButton.onClick.AddListener(() => _weapons?.StartReload());

            grenadeButton = UIFactory.CircleButton(root, "GrenadeButton", "GRENADE", new Vector2(1f, 1f),
                new Vector2(-360f, -170f), 130f, UITheme.PanelSoft, 22);
            grenadeButton.onClick.AddListener(() => _weapons?.ThrowGrenade());

            weaponSwitchButton = UIFactory.CircleButton(root, "SwitchButton", "SWAP", new Vector2(1f, 1f),
                new Vector2(-540f, -170f), 130f, UITheme.PanelSoft, 24);
            weaponSwitchButton.onClick.AddListener(() => _weapons?.NextWeapon());

            healButton = UIFactory.CircleButton(root, "HealButton", "HEAL", new Vector2(0f, 0f),
                new Vector2(480f, 600f), 130f, new Color(0.25f, 0.6f, 0.35f, 0.8f), 24);
            healButton.onClick.AddListener(() =>
            {
                var interaction = GameRefs.PlayerInteraction;
                interaction?.InteractHeal();
            });

            // ---- Vehicle pedals (hidden until seated) ----
            vehiclePedals = new GameObject("VehiclePedals", typeof(RectTransform));
            vehiclePedals.transform.SetParent(root, false);
            var pedalsRt = vehiclePedals.GetComponent<RectTransform>();
            UIFactory.Fill(pedalsRt);
            gasButton = UIFactory.CircleButton(pedalsRt, "GasButton", "GAS", new Vector2(1f, 0f),
                new Vector2(-230f, 230f), 200f, new Color(0.3f, 0.7f, 0.35f, 0.85f), 34);
            brakeButton = UIFactory.CircleButton(pedalsRt, "BrakeButton", "BRAKE", new Vector2(1f, 0f),
                new Vector2(-450f, 330f), 150f, new Color(0.8f, 0.3f, 0.25f, 0.85f), 26);
            vehiclePedals.SetActive(false);
        }

        void WireHold(Button btn, System.Action<bool> onHold)
        {
            var trigger = btn.gameObject.AddComponent<HoldButton>();
            trigger.onHold = onHold;
        }

        void OnDestroy()
        {
            if (_player != null) { _player.ExternalMove = Vector2.zero; _player.ExternalLook = Vector2.zero; }
        }

        // ------------------------------------------------------------- loop
        void Update()
        {
            if (_player == null) { ResolvePlayer(); if (_player == null) return; }
            if (_weapons == null) _weapons = GameRefs.PlayerWeapons;

            bool inVehicle = GameRefs.CurrentVehicle != null;
            if (vehiclePedals != null && vehiclePedals.activeSelf != inVehicle) vehiclePedals.SetActive(inVehicle);

            if (inVehicle)
            {
                var v = GameRefs.CurrentVehicle;
                float throttle = gasButton != null && gasButton.GetComponent<HoldButton>()?.Held == true ? 1f : 0f;
                float brake = brakeButton != null && brakeButton.GetComponent<HoldButton>()?.Held == true ? 1f : 0f;
                Vector2 stick = ReadJoystick();
                if (stick.sqrMagnitude > 0.01f) v.SetDriveInput(stick.y, stick.x, brake > 0f);
                else v.SetDriveInput(throttle - brake, 0f, brake > 0f);
                return; // no on-foot input while driving
            }

            _player.ExternalMove = ReadJoystick();
            _player.IsAiming = _aimToggle;
            if (_weapons != null && _fireHeld) _weapons.TryFire(_aimToggle);
        }

        Vector2 ReadJoystick()
        {
            Vector2 result = Vector2.zero;
            bool active = false;

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    if (t.fingerId == _joystickTouchId) _joystickTouchId = -1;
                    continue;
                }
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickBase, t.position, null, out local);
                bool onLeft = t.position.x < Screen.width * 0.42f && t.position.y < Screen.height * 0.75f;
                bool isMine = t.fingerId == _joystickTouchId;

                if (isMine || (_joystickTouchId == -1 && onLeft && local.magnitude < joystickRadius * 2.4f))
                {
                    if (!isMine && local.magnitude > joystickRadius * 2.4f) continue;
                    _joystickTouchId = t.fingerId;
                    result = Vector2.ClampMagnitude(local / joystickRadius, 1f);
                    active = true;
                    break;
                }
            }

            // Mouse fallback (Editor / Windows when touch simulation is on).
            if (!active && GameManager.TouchSimulation &&
                (Input.GetMouseButton(0) || Input.GetMouseButton(1)))
            {
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    joystickBase, Input.mousePosition, null, out local);
                if (local.magnitude < joystickRadius * 2.4f)
                    result = Vector2.ClampMagnitude(local / joystickRadius, 1f);
            }

            if (joystickKnob != null)
                joystickKnob.anchoredPosition = Vector2.Lerp(joystickKnob.anchoredPosition, result * joystickRadius, Time.unscaledDeltaTime * 18f);
            return result;
        }

        void ResolvePlayer()
        {
            _player = GameRefs.PlayerController;
            if (_player == null) _player = Object.FindFirstObjectByType<PlayerController>();
            if (_player != null)
            {
                _weapons = _player.GetComponent<Combat.WeaponSystem>();
                // Camera-owned instances find the fresh player automatically.
            }
        }

        void ToggleAim()
        {
            _aimToggle = !_aimToggle;
            var cam = GameRefs.Player != null ? GameRefs.Player.GetComponentInChildren<PlayerCamera>() : null;
            cam?.SetZoom(_aimToggle);
        }

        /// <summary>Look drag area calls this with screen-space delta.</summary>
        public void ApplyLookDelta(Vector2 delta)
        {
            if (_player != null) _player.ExternalLook += delta;
        }
    }

    /// <summary>Transparent drag surface that reports pointer deltas (mouse or touch).</summary>
    public class LookDragArea : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public System.Action<Vector2> onDragDelta;

        public void OnPointerDown(PointerEventData eventData) { }

        public void OnDrag(PointerEventData eventData)
        {
            onDragDelta?.Invoke(eventData.delta);
        }
    }

    /// <summary>Reports press / release (used by FIRE and vehicle pedals).</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public System.Action<bool> onHold;
        public bool Held { get; private set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            Held = true;
            onHold?.Invoke(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Held = false;
            onHold?.Invoke(false);
        }

        void OnDisable()
        {
            if (!Held) return;
            Held = false;
            onHold?.Invoke(false);
        }
    }
}
