using UnityEngine;
using UnityEngine.UI;
using IronFront.Core;
using IronFront.SaveSystem;

namespace IronFront.UI
{
    /// <summary>
    /// Audio / graphics / touch settings. Every control writes to the save
    /// file immediately — closing the game never loses settings.
    /// Built at runtime and mountable from the pause menu or the main menu.
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        public static SettingsUI Create(Transform parent)
        {
            var go = new GameObject("SettingsUI");
            go.transform.SetParent(parent, false);
            var ui = go.AddComponent<SettingsUI>();
            ui.Build(go.transform); // build under our own root, not the caller's panel
            return ui;
        }

        GameObject _panel;

        void Build(Transform root)
        {
            bool wasActive = UIFactory.BeginBuild(root);
            var panel = UIFactory.Panel(root, "SettingsPanel", UITheme.Panel);
            UIFactory.Anchor(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 780f));
            _panel = panel.gameObject;

            var title = UIFactory.Label(panel.transform, "Title", "SETTINGS", 50, UITheme.Text);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(800f, 66f));

            var data = SaveSystem.SaveSystem.Data;
            float y = -150f;

            y = SliderRow(panel.transform, "Master volume", 0f, 1f, data.masterVolume, y,
                v => { data.masterVolume = v; AudioListener.volume = v; SaveSystem.SaveSystem.Save(); });
            y = SliderRow(panel.transform, "SFX volume", 0f, 1f, data.sfxVolume, y,
                v => { data.sfxVolume = v; SaveSystem.SaveSystem.Save(); });
            y = SliderRow(panel.transform, "Camera sensitivity", 0.3f, 2.5f, data.cameraSensitivity, y,
                v => { data.cameraSensitivity = v; SaveSystem.SaveSystem.Save(); });
            y = SliderRow(panel.transform, "Button scale", 0.7f, 1.5f, data.buttonScale, y,
                v => { data.buttonScale = v; ApplyButtonScale(v); SaveSystem.SaveSystem.Save(); });
            y = SliderRow(panel.transform, "Button opacity", 0.3f, 1f, data.buttonOpacity, y,
                v => { data.buttonOpacity = v; ApplyButtonOpacity(v); SaveSystem.SaveSystem.Save(); });

            y = SliderRow(panel.transform, "Graphics  0 Perf · 1 Balanced · 2 High", 0f, 2f, data.graphicsTier, y,
                v =>
                {
                    data.graphicsTier = Mathf.RoundToInt(v);
                    QualityManager.Instance?.Apply((QualityManager.Tier)data.graphicsTier);
                    SaveSystem.SaveSystem.Save();
                }, wholeNumbers: true);

            var close = UIFactory.Button(panel.transform, "Close", "CLOSE", new Vector2(0.5f, 0f),
                new Vector2(0f, 40f), new Vector2(260f, 66f), UITheme.Accent, 28);
            close.onClick.AddListener(() => _panel.SetActive(false));

            _panel.SetActive(false);
            UIFactory.EndBuild(root, wasActive);
        }

        float SliderRow(Transform parent, string label, float min, float max, float value, float y,
                        UnityEngine.Events.UnityAction<float> onChange, bool wholeNumbers = false)
        {
            var text = UIFactory.Label(parent, "L_" + label, label, 26, UITheme.Text, TextAnchor.MiddleLeft);
            UIFactory.Anchor(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(-250f, y), new Vector2(420f, 40f));
            var slider = UIFactory.Slider(parent, "S_" + label, min, max, value,
                new Vector2(0.5f, 1f), new Vector2(220f, y), new Vector2(420f, 44f));
            slider.wholeNumbers = wholeNumbers;
            slider.onValueChanged.AddListener(onChange);
            return y - 88f;
        }

        void ApplyButtonScale(float scale)
        {
            var touch = Object.FindFirstObjectByType<TouchControls>();
            if (touch != null) touch.transform.localScale = Vector3.one * scale;
        }

        void ApplyButtonOpacity(float opacity)
        {
            var touch = Object.FindFirstObjectByType<TouchControls>();
            if (touch == null) return;
            foreach (var graphic in touch.GetComponentsInChildren<Graphic>())
                graphic.color = new Color(graphic.color.r, graphic.color.g, graphic.color.b, opacity);
        }

        public void Toggle() => _panel.SetActive(!_panel.activeSelf);
        public void Show() => _panel.SetActive(true);
        public void Hide() => _panel.SetActive(false);
    }
}
