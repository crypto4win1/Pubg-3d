using UnityEngine;

namespace IronFront.Core
{
    /// <summary>
    /// Three graphics tiers tuned for a mid-range device (Redmi Note 8 Pro).
    /// Balanced is the default and targets a stable 30 FPS.
    /// </summary>
    public class QualityManager : MonoBehaviour
    {
        public static QualityManager Instance { get; private set; }

        public enum Tier { Performance, Balanced, High }

        public Tier CurrentTier { get; private set; } = Tier.Balanced;

        [Header("Auto scaler (only lowers, never raises above user choice)")]
        public bool autoScale = true;
        public float lowFpsThreshold = 24f;
        public float checkInterval = 4f;

        float _timer;
        int _downgrades;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        Vector2Int _native;

        void Awake()
        {
            // Screen.width is already the render resolution, so capture the
            // device resolution once before any downscale is applied.
            _native = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
        }

        void Start() => Apply(CurrentTier);

        public void Apply(Tier tier)
        {
            CurrentTier = tier;
            Application.targetFrameRate = 30;
            switch (tier)
            {
                case Tier.Performance:
                    QualitySettings.SetQualityLevel(Mathf.Min(0, QualitySettings.count - 1), true);
                    QualitySettings.shadowDistance = 25f;
                    QualitySettings.pixelLightCount = 0;
                    QualitySettings.vSyncCount = 0;
                    Screen.SetResolution(_native.x / 2, _native.y / 2, Screen.fullScreenMode);
                    break;
                case Tier.Balanced:
                    QualitySettings.SetQualityLevel(Mathf.Min(1, QualitySettings.count - 1), true);
                    QualitySettings.shadowDistance = 45f;
                    QualitySettings.pixelLightCount = 1;
                    QualitySettings.vSyncCount = 0;
                    Screen.SetResolution(_native.x, _native.y, Screen.fullScreenMode);
                    break;
                case Tier.High:
                    QualitySettings.SetQualityLevel(Mathf.Min(2, QualitySettings.count - 1), true);
                    QualitySettings.shadowDistance = 70f;
                    QualitySettings.pixelLightCount = 2;
                    QualitySettings.vSyncCount = 0;
                    Screen.SetResolution(_native.x, _native.y, Screen.fullScreenMode);
                    break;
            }
            Debug.Log("[QualityManager] Tier -> " + tier);
        }

        void Update()
        {
            if (!autoScale || PerformanceMonitor.Instance == null) return;
            _timer += Time.unscaledDeltaTime;
            if (_timer < checkInterval) return;
            _timer = 0f;
            if (PerformanceMonitor.Instance.AverageFps < lowFpsThreshold && CurrentTier > Tier.Performance && _downgrades < 2)
            {
                _downgrades++;
                Apply(CurrentTier - 1);
                Debug.LogWarning("[QualityManager] FPS low (" + PerformanceMonitor.Instance.AverageFps.ToString("F1") + ") — auto downgrade to " + CurrentTier);
            }
        }
    }
}
