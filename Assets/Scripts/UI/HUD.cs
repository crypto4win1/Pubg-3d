using UnityEngine;
using UnityEngine.UI;
using IronFront.Core;
using IronFront.Player;

namespace IronFront.UI
{
    /// <summary>
    /// In-match HUD: health bar, ammo, alive counter, kill feed, zone banner,
    /// FPS counter, compass and the contextual action buttons (pickup / heal /
    /// door / air-drop / enter-vehicle / exit) plus map / night-vision /
    /// inventory / pause. Every button calls a real gameplay method.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        Image _healthFill;
        Text _healthText, _ammoText, _aliveText, _killFeed, _zoneText, _fpsText, _compass;

        Button _pickupBtn, _doorBtn, _vehicleBtn, _airDropBtn;

        PlayerInteraction _interaction;
        DayNight.NightVision _nightVision;
        float _killFeedTimer;
        float _bannerTimer;

        void Start()
        {
            Build(UIRoot.Instance != null ? UIRoot.Instance.Canvas.transform : transform);
            EventBus.Subscribe<HealthChangedEvent>(OnHealth);
            EventBus.Subscribe<AmmoChangedEvent>(OnAmmo);
            EventBus.Subscribe<DeathEvent>(OnDeath);
            EventBus.Subscribe<ZonePhaseEvent>(OnZone);
        }

        void OnDestroy()
        {
            EventBus.Unsubscribe<HealthChangedEvent>(OnHealth);
            EventBus.Unsubscribe<AmmoChangedEvent>(OnAmmo);
            EventBus.Unsubscribe<DeathEvent>(OnDeath);
            EventBus.Unsubscribe<ZonePhaseEvent>(OnZone);
        }

        // ------------------------------------------------------------- build
        void Build(Transform root)
        {
            _healthFill = UIFactory.Bar(root, "HealthBar", UITheme.Success, new Vector2(0.5f, 0f),
                new Vector2(-260f, 46f), new Vector2(600f, 34f));
            _healthText = UIFactory.Label(root, "HealthText", "100", 26, UITheme.Text, TextAnchor.MiddleLeft);
            UIFactory.Anchor(_healthText.rectTransform, new Vector2(0.5f, 0f), new Vector2(-560f, 46f), new Vector2(90f, 34f));

            _ammoText = UIFactory.Label(root, "AmmoText", "30 / 90", 40, UITheme.Text, TextAnchor.MiddleRight);
            UIFactory.Anchor(_ammoText.rectTransform, new Vector2(1f, 0f), new Vector2(-60f, 64f), new Vector2(320f, 60f));

            _aliveText = UIFactory.Label(root, "AliveText", "Alive: 50", 34, UITheme.Text, TextAnchor.MiddleLeft);
            UIFactory.Anchor(_aliveText.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -46f), new Vector2(300f, 50f));

            _compass = UIFactory.Label(root, "Compass", "▲ N", 26, UITheme.TextDim);
            UIFactory.Anchor(_compass.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(700f, 36f));

            _zoneText = UIFactory.Label(root, "ZoneText", "", 30, UITheme.Info);
            UIFactory.Anchor(_zoneText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(1100f, 40f));

            _killFeed = UIFactory.Label(root, "KillFeed", "", 26, UITheme.Danger, TextAnchor.MiddleRight);
            UIFactory.Anchor(_killFeed.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(760f, 50f));

            _fpsText = UIFactory.Label(root, "FPS", "30 FPS", 20, UITheme.TextDim, TextAnchor.MiddleRight);
            UIFactory.Anchor(_fpsText.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -96f), new Vector2(200f, 28f));

            _vehicleBtn = ActionButton(root, "VehicleButton", "ENTER VEHICLE", new Vector2(1f, 0.5f), new Vector2(-200f, -30f), UITheme.Success);
            _vehicleBtn.onClick.AddListener(() => _interaction?.InteractVehicle());
            _airDropBtn = ActionButton(root, "AirDropButton", "OPEN CRATE", new Vector2(1f, 0.5f), new Vector2(-200f, -140f), new Color(0.85f, 0.6f, 0.2f));
            _airDropBtn.onClick.AddListener(() => _interaction?.InteractAirDrop());
            _pickupBtn = ActionButton(root, "PickupButton", "PICK UP", new Vector2(0.5f, 0f), new Vector2(-400f, 150f), UITheme.Info);
            _pickupBtn.onClick.AddListener(() => _interaction?.InteractPickup());
            _doorBtn = ActionButton(root, "DoorButton", "DOOR", new Vector2(0.5f, 0f), new Vector2(-180f, 150f), UITheme.AccentDim);
            _doorBtn.onClick.AddListener(() => _interaction?.InteractDoor());

            var mapBtn = UIFactory.Button(root, "MapButton", "MAP", new Vector2(0f, 1f), new Vector2(50f, -128f), new Vector2(150f, 70f), UITheme.PanelSoft, 28);
            mapBtn.onClick.AddListener(() => Object.FindFirstObjectByType<MapUI>()?.ToggleMap());

            var nvBtn = UIFactory.Button(root, "NVButton", "NIGHT", new Vector2(0f, 1f), new Vector2(50f, -212f), new Vector2(150f, 70f), UITheme.PanelSoft, 26);
            nvBtn.onClick.AddListener(() =>
            {
                var nv = _nightVision != null ? _nightVision : Object.FindFirstObjectByType<DayNight.NightVision>();
                if (nv == null && Camera.main != null) nv = Camera.main.gameObject.AddComponent<DayNight.NightVision>();
                nv?.Toggle();
            });

            var invBtn = UIFactory.Button(root, "InvButton", "BAG", new Vector2(0f, 1f), new Vector2(50f, -296f), new Vector2(150f, 70f), UITheme.PanelSoft, 28);
            invBtn.onClick.AddListener(() => Object.FindFirstObjectByType<InventoryUI>()?.TogglePanel());

            var pauseBtn = UIFactory.Button(root, "PauseButton", "II", new Vector2(1f, 1f), new Vector2(-56f, -56f), new Vector2(90f, 90f), UITheme.PanelSoft, 34);
            pauseBtn.onClick.AddListener(() => Object.FindFirstObjectByType<PauseUI>()?.TogglePause());
        }

        Button ActionButton(Transform root, string name, string label, Vector2 anchor, Vector2 offset, Color color)
        {
            var btn = UIFactory.Button(root, name, label, anchor, offset, new Vector2(300f, 78f), color, 28);
            btn.gameObject.SetActive(false);
            return btn;
        }

        // -------------------------------------------------------------- loop
        void Update()
        {
            if (_interaction == null) _interaction = GameRefs.PlayerInteraction;
            if (_nightVision == null) _nightVision = Object.FindFirstObjectByType<DayNight.NightVision>();

            UpdateActionButtons();

            if (_fpsText != null && PerformanceMonitor.Instance != null)
                _fpsText.text = Mathf.RoundToInt(PerformanceMonitor.Instance.AverageFps) + " FPS";

            if (_aliveText != null && GameRefs.Match != null)
                _aliveText.text = "Alive: " + GameRefs.Match.AliveCount;

            if (_killFeedTimer > 0f)
            {
                _killFeedTimer -= Time.unscaledDeltaTime;
                if (_killFeedTimer <= 0f && _killFeed != null) _killFeed.text = "";
            }
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= Time.unscaledDeltaTime;
                if (_bannerTimer <= 0f && _zoneText != null) _zoneText.text = "";
            }

            UpdateCompass();
        }

        void UpdateActionButtons()
        {
            if (_interaction == null || _pickupBtn == null) return;
            bool inVehicle = GameRefs.CurrentVehicle != null;

            _pickupBtn.gameObject.SetActive(!inVehicle && _interaction.NearestLoot != null);
            if (_interaction.NearestLoot != null)
            {
                var t = _pickupBtn.GetComponentInChildren<Text>();
                if (t != null) t.text = "PICK: " + _interaction.NearestLoot.item.displayName;
            }

            _doorBtn.gameObject.SetActive(!inVehicle && _interaction.NearestDoor != null);
            bool crateVisible = !inVehicle && _interaction.NearestAirDrop != null && _interaction.NearestAirDrop.HasLanded;
            _airDropBtn.gameObject.SetActive(crateVisible);
            _vehicleBtn.gameObject.SetActive(inVehicle || _interaction.NearestVehicle != null);
            var vt = _vehicleBtn.GetComponentInChildren<Text>();
            if (vt != null) vt.text = inVehicle ? "EXIT" : "ENTER VEHICLE";
        }

        void UpdateCompass()
        {
            if (_compass == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            float yaw = cam.transform.eulerAngles.y;
            string dir = yaw < 22.5f || yaw >= 337.5f ? "N" :
                         yaw < 67.5f ? "NE" : yaw < 112.5f ? "E" : yaw < 157.5f ? "SE" :
                         yaw < 202.5f ? "S" : yaw < 247.5f ? "SW" : yaw < 292.5f ? "W" : "NW";
            _compass.text = "▲ " + dir + "    " + Mathf.RoundToInt(yaw) + "°";
        }

        // ------------------------------------------------------------ events
        void OnHealth(HealthChangedEvent e)
        {
            if (_healthFill != null)
            {
                float ratio = e.Max > 0f ? e.Current / e.Max : 0f;
                _healthFill.fillAmount = ratio;
                _healthFill.color = ratio < 0.3f ? UITheme.Danger : ratio < 0.6f ? new Color(0.9f, 0.7f, 0.2f) : UITheme.Success;
            }
            if (_healthText != null) _healthText.text = Mathf.RoundToInt(e.Current).ToString();
        }

        void OnAmmo(AmmoChangedEvent e)
        {
            if (_ammoText != null) _ammoText.text = e.Mag + " / " + e.Reserve;
        }

        void OnDeath(DeathEvent e)
        {
            if (_killFeed == null) return;
            string killer = e.Killer != null ? e.Killer.name : "ZONE";
            string victim = e.Victim != null ? e.Victim.name : "?";
            _killFeed.text = killer + "  ☠  " + victim;
            _killFeedTimer = 4f;
        }

        void OnZone(ZonePhaseEvent e)
        {
            if (_zoneText == null) return;
            _zoneText.text = "ZONE SHRINKING — PHASE " + (e.Phase + 1) + " / 7";
            _zoneText.color = e.Phase >= 4 ? UITheme.Danger : UITheme.Info;
            _bannerTimer = 5f;
        }
    }
}
