using UnityEngine;

namespace IronFront.DayNight
{
    /// <summary>
    /// Full day/night cycle driving sun, sky and ambient light.
    /// Ambient is computed here exclusively; NightVision only sets a static
    /// boost flag so the two systems never overwrite each other.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        [Header("Cycle")]
        public float dayLengthSeconds = 600f; // full 24h cycle (10 min)
        [Range(0f, 24f)] public float startHour = 17.5f; // late afternoon: night falls mid-match

        public Light sunLight;
        public float CurrentHour { get; private set; }

        // Moonlit minimum so night is dark but playable on a phone screen.
        static readonly Color NightAmbient = new Color(0.16f, 0.18f, 0.24f);
        static readonly Color DayAmbient = new Color(0.60f, 0.65f, 0.70f);

        void Awake()
        {
            if (sunLight == null) sunLight = Object.FindFirstObjectByType<Light>();
            CurrentHour = startHour;
        }

        void Update()
        {
            CurrentHour = (CurrentHour + Time.deltaTime * (24f / dayLengthSeconds)) % 24f;
            float sunAngle = (CurrentHour / 24f) * 360f - 90f;
            float daylight = Mathf.Clamp01(Mathf.Sin((sunAngle + 90f) * Mathf.Deg2Rad));

            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Euler(sunAngle, -30f, 0f);
                float intensity = Mathf.Lerp(0.08f, 1.2f, daylight);
                sunLight.intensity = NightVision.Active ? intensity * 1.6f : intensity;
                sunLight.color = Color.Lerp(new Color(1f, 0.62f, 0.42f), Color.white, daylight);
            }

            Color ambient = Color.Lerp(NightAmbient, DayAmbient, daylight);
            RenderSettings.ambientLight = NightVision.Active ? ambient * 2.1f : ambient;
        }

        public bool IsDaytime => CurrentHour > 6f && CurrentHour < 19f;
        public bool IsNight => CurrentHour >= 19f || CurrentHour <= 5f;
    }
}
