using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace IronFront.Core
{
    /// <summary>
    /// On-device diagnostics overlay. The project is tested by sideloading an
    /// APK onto a phone with no adb/logcat access, so the only way to see what
    /// the renderer is doing is to draw it. This prints the active render
    /// pipeline, the resolved lit shader, camera state and how many renderers
    /// are actually visible - the four facts needed to tell "black world"
    /// (pipeline mismatch) apart from "nothing spawned".
    ///
    /// Visible for the first few seconds of a match, then hides itself. Tap the
    /// label three times to bring it back.
    /// </summary>
    public class RuntimeDiagnostics : MonoBehaviour
    {
        const float InitialVisibleSeconds = 12f;

        Text _label;
        float _hideAt;
        int _taps;

        void Start()
        {
            var canvasGo = new GameObject("DiagnosticsCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500; // above the HUD on purpose

            var textGo = new GameObject("DiagnosticsText");
            textGo.transform.SetParent(canvasGo.transform, false);
            _label = textGo.AddComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_label.font == null) _label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            _label.fontSize = 26;
            _label.alignment = TextAnchor.UpperLeft;
            _label.color = new Color(1f, 1f, 0.4f, 1f);
            _label.horizontalOverflow = HorizontalWrapMode.Overflow;
            _label.verticalOverflow = VerticalWrapMode.Overflow;

            var rt = _label.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(24f, -24f);
            rt.sizeDelta = new Vector2(1400f, 420f);

            // Dark plate so the text stays readable over a bright sky.
            var bg = textGo.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.55f);
            bg.raycastTarget = true;

            var btn = textGo.AddComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                _taps++;
                if (_taps >= 3)
                {
                    _taps = 0;
                    _hideAt = Time.unscaledTime + InitialVisibleSeconds;
                }
            });

            _hideAt = Time.unscaledTime + InitialVisibleSeconds;
            InvokeRepeating(nameof(Refresh), 0f, 0.5f);
        }

        void Refresh()
        {
            if (_label == null) return;

            if (Time.unscaledTime > _hideAt)
            {
                if (_label.enabled) _label.enabled = false;
                var img = _label.GetComponent<Image>();
                if (img != null) img.enabled = false;
                return;
            }
            if (!_label.enabled) _label.enabled = true;
            var image = _label.GetComponent<Image>();
            if (image != null) image.enabled = true;

            var sb = new StringBuilder(256);

            var rp = GraphicsSettings.currentRenderPipeline;
            sb.Append("Pipeline: ");
            sb.Append(rp != null ? rp.GetType().Name : "Built-in");
            sb.Append('\n');

            sb.Append("Lit shader: ");
            var lit = Mats.LitShader;
            sb.Append(lit != null ? lit.name : "NULL (materials will not draw!)");
            sb.Append("  |  isSupported: ");
            sb.Append(lit != null ? lit.isSupported.ToString() : "-");
            sb.Append('\n');

            var cam = Camera.main;
            if (cam != null)
            {
                sb.Append("Cam pos: ");
                sb.Append(cam.transform.position.ToString("F0"));
                sb.Append("  clear: ").Append(cam.clearFlags);
                sb.Append("  mask: ").Append(cam.cullingMask.ToString());
            }
            else
            {
                sb.Append("Cam pos: NO MAIN CAMERA");
            }
            sb.Append('\n');

            var rends = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            int enabledCount = 0;
            int firstVisible = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i].isVisible) { firstVisible++; }
                if (rends[i].enabled) enabledCount++;
            }
            sb.Append("Renderers: ").Append(rends.Length)
              .Append("  enabled: ").Append(enabledCount)
              .Append("  on-screen: ").Append(firstVisible);
            sb.Append('\n');

            sb.Append("Sun light: ");
            sb.Append(RenderSettings.sun != null
                ? RenderSettings.sun.intensity.ToString("F2") + " / " + RenderSettings.sun.enabled
                : "NONE");
            sb.Append("  skybox: ").Append(RenderSettings.skybox != null ? RenderSettings.skybox.shader.name : "NONE");
            sb.Append('\n');

            sb.Append("FPS: ").Append((1f / Mathf.Max(Time.unscaledDeltaTime, 1e-5f)).ToString("F0"));
            sb.Append("   (tap 3x to keep this open)");

            _label.text = sb.ToString();
        }
    }
}
