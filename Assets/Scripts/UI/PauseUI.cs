using UnityEngine;
using UnityEngine.UI;
using IronFront.Core;

namespace IronFront.UI
{
    /// <summary>Pause menu: resume, settings, quit to menu. Time actually stops.</summary>
    public class PauseUI : MonoBehaviour
    {
        GameObject _panel;

        void Start()
        {
            var root = UIRoot.Instance != null ? UIRoot.Instance.Canvas.transform : transform;
            bool wasActive = UIFactory.BeginBuild(root);
            Build(root);
            UIFactory.EndBuild(root, wasActive);
        }

        void Build(Transform root)
        {
            var panel = UIFactory.Panel(root, "PausePanel", new Color(0.03f, 0.04f, 0.05f, 0.94f));
            UIFactory.Fill(panel.rectTransform);
            _panel = panel.gameObject; // starts hidden; children were built while active

            var title = UIFactory.Label(panel.transform, "Title", "PAUSED", 84, UITheme.Text);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 240f), new Vector2(900f, 100f));

            var resume = UIFactory.Button(panel.transform, "Resume", "RESUME", new Vector2(0.5f, 0.5f),
                new Vector2(0f, 80f), new Vector2(480f, 90f), UITheme.Accent, 36);
            resume.onClick.AddListener(TogglePause);

            var settings = UIFactory.Button(panel.transform, "Settings", "SETTINGS", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -40f), new Vector2(480f, 90f), UITheme.PanelSoft, 36);
            settings.onClick.AddListener(() => SettingsUI.Create(_panel.transform).Show());

            var quit = UIFactory.Button(panel.transform, "Quit", "QUIT TO MENU", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -160f), new Vector2(480f, 90f), new Color(0.4f, 0.13f, 0.11f, 0.95f), 32);
            quit.onClick.AddListener(() => { Time.timeScale = 1f; GameManager.Instance?.QuitToMenu(); });

            var fps = UIFactory.Label(panel.transform, "FPS", "", 22, UITheme.TextDim);
            UIFactory.Anchor(fps.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(600f, 30f));
            _fpsLabel = fps;

            _panel.SetActive(false);
        }

        Text _fpsLabel;

        void Update()
        {
            if (_fpsLabel == null) return;
            var pm = PerformanceMonitor.Instance;
            _fpsLabel.text = pm != null
                ? Mathf.RoundToInt(pm.AverageFps) + " FPS  ·  " + pm.AverageFrameMs.ToString("F1") + " ms  ·  GC " + pm.UsedMemoryMB + " MB"
                : "";
        }

        public void TogglePause()
        {
            bool paused = !_panel.activeSelf;
            _panel.SetActive(paused);
            GameManager.Instance?.Pause(paused);
        }
    }
}
