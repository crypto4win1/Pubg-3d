using UnityEngine;
using IronFront.UI;

namespace IronFront.Core
{
    /// <summary>
    /// Self-sufficient entry point for the Game scene. Builds the map, zone,
    /// match, day/night cycle, chunk streaming, night vision and the whole UI
    /// at runtime — so the scene file itself is just an empty object with this
    /// component. Every service is created in dependency order and nothing
    /// depends on Inspector wiring (ideal for CI builds without an editor).
    /// </summary>
    public class GameSceneBootstrap : MonoBehaviour
    {
        [Header("Options")]
        public bool playFlightIntro = true;

        void Awake()
        {
            Debug.Log("[GameSceneBootstrap] Building match scene...");
            Time.timeScale = 1f;

            // --- Environment -------------------------------------------------
            var map = new GameObject("Map");
            var builder = map.AddComponent<MapBuilder>();
            GameRefs.Map = builder;

            // Sun for the day/night cycle.
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.intensity = 1.1f;
            sunGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.66f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 250f;
            RenderSettings.fogEndDistance = 900f;
            RenderSettings.fogColor = new Color(0.62f, 0.72f, 0.8f);

            var dayNight = sunGo.AddComponent<DayNight.DayNightCycle>();
            dayNight.sunLight = sun;

            // --- Safe zone ---------------------------------------------------
            var zoneGo = new GameObject("SafeZone");
            var zone = zoneGo.AddComponent<SafeZone.SafeZone>();
            GameRefs.Zone = zone;

            // --- Streaming ---------------------------------------------------
            new GameObject("ChunkManager").AddComponent<Optimization.ChunkManager>();

            // --- Match -------------------------------------------------------
            var matchGo = new GameObject("MatchManager");
            var match = matchGo.AddComponent<BattleRoyale.MatchManager>();
            match.playFlightIntro = playFlightIntro;

            // --- On-device diagnostics ---------------------------------------
            // Kept in the build on purpose: the only test device pipeline is
            // "install the APK and screenshot", so a self-reporting overlay is
            // how rendering problems get diagnosed without logcat.
            new GameObject("RuntimeDiagnostics").AddComponent<RuntimeDiagnostics>();

            // --- UI (canvas + HUD + touch + panels) --------------------------
            var uiGo = new GameObject("UI");
            uiGo.AddComponent<UIRoot>();

            Debug.Log("[GameSceneBootstrap] Scene ready.");
        }
    }
}
