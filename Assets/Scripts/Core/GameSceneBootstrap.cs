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

            EnsureRenderCamera();

            // Proof-of-life probe: draws with IMGUI so it cannot be affected by
            // canvases, fonts, shaders or the render pipeline.
            new GameObject("BootProbe").AddComponent<BootProbe>();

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

        /// <summary>
        /// Guarantees that a working camera exists from the very first frame,
        /// independent of the match flow.
        ///
        /// This is the fix for the black-world bug: the only camera in the
        /// project used to be created inside MatchManager.SpawnFighters, ~0.75 s
        /// into the coroutine chain. If that chain stalled, nothing drew the 3D
        /// scene at all while the Screen Space Overlay HUD kept rendering -
        /// exactly the reported symptom (full HUD over pure black).
        ///
        /// CharacterAssembler.CreatePlayer still builds its own third-person
        /// rig later; this camera simply steps aside (depth 0, disabled) once a
        /// real one appears.
        /// </summary>
        void EnsureRenderCamera()
        {
            var existing = Camera.main;
            if (existing != null)
            {
                Debug.Log("[GameSceneBootstrap] Camera already present: " + existing.name);
                return;
            }

            var go = new GameObject("BootstrapCamera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.depth = 0;
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1200f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.55f, 0.70f, 0.86f);
            cam.allowHDR = false;
            cam.allowMSAA = false;

            // Looking at the middle of the map from above: even with no player
            // yet, the world is visible instead of a black void.
            go.transform.position = new Vector3(0f, 120f, -180f);
            go.transform.rotation = Quaternion.Euler(28f, 0f, 0f);

            go.AddComponent<AudioListener>();
            go.AddComponent<BootstrapCameraFollow>();

            Debug.Log("[GameSceneBootstrap] Bootstrap camera created (depth 0).");
        }
    }
}
