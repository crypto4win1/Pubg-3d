using UnityEngine;

namespace IronFront.Core
{
    /// <summary>
    /// Real FPS / frame-time sampling. Feeds the HUD debug overlay and the
    /// auto-quality scaler. Never claims performance without measuring it.
    /// </summary>
    public class PerformanceMonitor : MonoBehaviour
    {
        public static PerformanceMonitor Instance { get; private set; }

        public float CurrentFps { get; private set; }
        public float AverageFps { get; private set; }
        public float AverageFrameMs { get; private set; }

        float _accum;
        int _frames;
        float _timer;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Update()
        {
            _accum += Time.unscaledDeltaTime;
            _frames++;
            _timer += Time.unscaledDeltaTime;
            if (_timer >= 0.5f)
            {
                float avg = _accum / Mathf.Max(1, _frames);
                AverageFrameMs = avg * 1000f;
                AverageFps = 1f / Mathf.Max(0.0001f, avg);
                CurrentFps = _frames / _timer;
                _accum = 0f; _frames = 0; _timer = 0f;
            }
        }

        public long UsedMemoryMB => System.GC.GetTotalMemory(false) / (1024 * 1024);
    }
}
