using UnityEngine;
using UnityEngine.Rendering;

namespace IronFront.Core
{
    /// <summary>
    /// Absolute-minimum on-device probe.
    ///
    /// The match HUD renders (it is a ScreenSpaceOverlay canvas), but the 3D
    /// world comes out pure black. Everything that could explain that has been
    /// audited in code: pipeline assignment, material shaders, camera rig,
    /// render settings, bootstrap ordering. Rather than guess again, this
    /// component reports the actual runtime facts in the one way that cannot
    /// be blocked by a missing canvas, a missing EventSystem, a missing font,
    /// or a missing camera: IMGUI (OnGUI), which Unity draws on top of
    /// everything with the built-in GUI skin.
    ///
    /// If this text does NOT appear on the device, the problem is not
    /// rendering at all - it is that this component (and therefore the scene
    /// bootstrap) never runs. That alone removes half the search space.
    ///
    /// Self-contained on purpose: no helper classes, no fonts, no UI factory,
    /// nothing that can fail independently.
    /// </summary>
    public class BootProbe : MonoBehaviour
    {
        static readonly Rect Box = new Rect(12f, 12f, 900f, 420f);

        GUIStyle _style;
        float _shownAt;
        bool _hidden;

        void Awake()
        {
            // PlayerPrefs is the only storage guaranteed to work on a locked
            // down device. Writing proof-of-life here means the next launch
            // can confirm this code ran at all.
            PlayerPrefs.SetString("probe.boot", "ok:" + Application.unityVersion);
            PlayerPrefs.Save();

            _shownAt = Time.unscaledTime;

            Debug.Log("[BootProbe] Awake. Unity " + Application.unityVersion +
                      " / " + SystemInfo.graphicsDeviceType +
                      " / " + SystemInfo.graphicsDeviceName);
        }

        void Update()
        {
            // Auto-hide after 20 s so it never blocks gameplay, but any tap
            // brings it back.
            if (!_hidden && Time.unscaledTime - _shownAt > 20f) _hidden = true;
            if (Input.GetMouseButtonDown(0)) { _hidden = false; _shownAt = Time.unscaledTime; }
        }

        void OnGUI()
        {
            if (_hidden) return;

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 26,
                    wordWrap = false,
                    richText = false,
                    alignment = TextAnchor.UpperLeft
                };
                _style.normal.textColor = Color.white;
            }

            // Solid background first: proves OnGUI runs even if no texture or
            // font ends up working.
            GUI.color = new Color(0f, 0f, 0f, 0.86f);
            GUI.DrawTexture(Box, Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(Box.x + 14f, Box.y + 12f, Box.width - 28f, Box.height - 24f),
                      BuildReport(), _style);
        }

        string BuildReport()
        {
            var sb = new System.Text.StringBuilder(1024);

            sb.Append("=== IRON FRONT BOOT PROBE ===\n");

            // 1. Is anything rendering at all?
            var cams = Camera.allCameras;
            sb.Append("Cameras: ").Append(cams.Length).Append('\n');
            for (int i = 0; i < cams.Length && i < 3; i++)
            {
                var c = cams[i];
                if (c == null) continue;
                sb.Append("  [").Append(i).Append("] ").Append(c.name)
                  .Append(" en=").Append(c.enabled)
                  .Append(" act=").Append(c.gameObject.activeInHierarchy)
                  .Append(" depth=").Append(c.depth)
                  .Append(" mask=").Append(c.cullingMask)
                  .Append(" clear=").Append(c.clearFlags)
                  .Append('\n');
                sb.Append("      pos=").Append(c.transform.position.ToString("F1"))
                  .Append(" fov=").Append(c.fieldOfView.ToString("F0"))
                  .Append(" far=").Append(c.farClipPlane.ToString("F0"))
                  .Append('\n');
            }
            if (cams.Length == 0)
                sb.Append("  *** NO CAMERA EXISTS - nothing can draw the world ***\n");

            // 2. Render pipeline + the shader the world actually uses.
            var rp = GraphicsSettings.currentRenderPipeline;
            sb.Append("Pipeline: ").Append(rp != null ? rp.GetType().Name : "Built-in").Append('\n');

            var lit = Mats.LitShader;
            sb.Append("Lit shader: ").Append(lit != null ? lit.name : "NULL").Append('\n');

            // 3. Are there renderers, and does the camera see any of them?
            var rends = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            int enabledCount = 0, visibleCount = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null) continue;
                if (r.enabled) enabledCount++;
                if (r.isVisible) visibleCount++;
            }
            sb.Append("Renderers: ").Append(rends.Length)
              .Append(" enabled=").Append(enabledCount)
              .Append(" visible=").Append(visibleCount).Append('\n');

            // First few renderer names + bounds help tell "nothing spawned"
            // apart from "spawned far away".
            int shown = 0;
            for (int i = 0; i < rends.Length && shown < 4; i++)
            {
                var r = rends[i];
                if (r == null) continue;
                sb.Append("  ").Append(r.name)
                  .Append(" @").Append(r.bounds.center.ToString("F0"))
                  .Append(" size=").Append(r.bounds.size.ToString("F0"))
                  .Append('\n');
                shown++;
            }

            // 4. Player + match state.
            sb.Append("Player: ").Append(GameRefs.Player != null ? GameRefs.Player.name : "NULL").Append('\n');
            sb.Append("Match: ").Append(GameRefs.Match != null
                ? "alive=" + GameRefs.Match.AliveCount
                : "NULL").Append('\n');

            // 5. Device.
            sb.Append("GPU: ").Append(SystemInfo.graphicsDeviceType)
              .Append(" | ").Append(SystemInfo.graphicsDeviceName).Append('\n');
            sb.Append("Screen: ").Append(Screen.width).Append('x').Append(Screen.height)
              .Append(" dpi=").Append(Screen.dpi).Append('\n');
            sb.Append("Unity: ").Append(Application.unityVersion)
              .Append(" | fps~").Append(Mathf.RoundToInt(1f / Mathf.Max(1e-4f, Time.unscaledDeltaTime)))
              .Append('\n');

            sb.Append("(tap to keep open)");
            return sb.ToString();
        }
    }
}
