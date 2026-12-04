using UnityEngine;
using UnityEngine.UI;
using IronFront.Core;

namespace IronFront.UI
{
    /// <summary>
    /// Full-screen tactical map: zone circle, player marker, and the five
    /// named zones drawn as coloured blocks. Coordinates map world space
    /// (2400x1600) to the panel rect.
    /// </summary>
    public class MapUI : MonoBehaviour
    {
        GameObject _panel;
        RectTransform _zoneCircle, _playerMarker, _mapRect;
        public float mapWorldSize = 2400f;
        Player.PlayerCamera _playerCam;

        void Start()
        {
            var root = UIRoot.Instance != null ? UIRoot.Instance.Canvas.transform : transform;
            bool wasActive = UIFactory.BeginBuild(root);
            Build(root);
            UIFactory.EndBuild(root, wasActive);
        }

        void Build(Transform root)
        {
            var panel = UIFactory.Panel(root, "MapPanel", new Color(0.04f, 0.06f, 0.07f, 0.96f));
            UIFactory.Fill(panel.rectTransform);
            _panel = panel.gameObject;

            var title = UIFactory.Label(panel.transform, "Title", "TACTICAL MAP", 44, UITheme.Text);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(700f, 60f));

            // Map body: fixed aspect matching the world (3:2).
            var map = UIFactory.Panel(panel.transform, "MapBody", new Color(0.18f, 0.28f, 0.16f, 1f));
            UIFactory.Anchor(map.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(1080f, 720f));
            _mapRect = map.rectTransform;

            // Zone blocks (normalized positions inside the map).
            ZoneBlock(map.transform, "CITY", new Vector2(0.5f, 0.5f), new Vector2(0.3f, 0.34f), new Color(0.45f, 0.45f, 0.47f));
            ZoneBlock(map.transform, "MILITARY", new Vector2(0.155f, 0.175f), new Vector2(0.16f, 0.16f), new Color(0.4f, 0.42f, 0.3f));
            ZoneBlock(map.transform, "FOREST", new Vector2(0.82f, 0.8f), new Vector2(0.2f, 0.2f), new Color(0.15f, 0.32f, 0.14f));
            ZoneBlock(map.transform, "DESERT", new Vector2(0.84f, 0.16f), new Vector2(0.22f, 0.18f), new Color(0.62f, 0.54f, 0.34f));
            ZoneBlock(map.transform, "BRIDGE", new Vector2(0.94f, 0.5f), new Vector2(0.03f, 0.4f), new Color(0.25f, 0.4f, 0.55f));

            // Zone circle.
            var circle = UIFactory.Panel(map.transform, "ZoneCircle", new Color(0.2f, 0.6f, 1f, 0.18f), false);
            _zoneCircle = circle.rectTransform;
            _zoneCircle.anchorMin = _zoneCircle.anchorMax = new Vector2(0.5f, 0.5f);
            _zoneCircle.sizeDelta = new Vector2(360f, 360f);

            var player = UIFactory.Panel(map.transform, "PlayerMarker", new Color(1f, 0.85f, 0.1f), false);
            _playerMarker = player.rectTransform;
            _playerMarker.anchorMin = _playerMarker.anchorMax = new Vector2(0.5f, 0.5f);
            _playerMarker.sizeDelta = new Vector2(18f, 18f);

            var close = UIFactory.Button(panel.transform, "Close", "CLOSE", new Vector2(1f, 0f),
                new Vector2(-40f, 40f), new Vector2(220f, 64f), UITheme.PanelSoft, 26);
            close.onClick.AddListener(() => _panel.SetActive(false));

            _panel.SetActive(false);
        }

        void ZoneBlock(Transform map, string name, Vector2 anchor, Vector2 size, Color color)
        {
            var block = UIFactory.Panel(map, "Zone_" + name, color, false);
            block.rectTransform.anchorMin = block.rectTransform.anchorMax = anchor;
            block.rectTransform.sizeDelta = new Vector2(size.x * 1080f, size.y * 720f);

            var label = UIFactory.Label(block.transform, "Label", name, 20, new Color(1f, 1f, 1f, 0.75f));
            UIFactory.Fill(label.rectTransform);
        }

        void Update()
        {
            if (_panel == null || !_panel.activeSelf) return;
            var zone = GameRefs.Zone;
            var player = GameRefs.Player;
            if (zone != null && _zoneCircle != null)
            {
                float scale = (zone.Radius * 2f) / mapWorldSize;
                _zoneCircle.sizeDelta = new Vector2(1080f, 720f) * scale;
                _zoneCircle.anchoredPosition = WorldToMap(zone.Center);
            }
            if (player != null && _playerMarker != null)
            {
                _playerMarker.anchoredPosition = WorldToMap(player.transform.position);
                var cam = Camera.main;
                if (cam != null)
                    _playerMarker.localRotation = Quaternion.Euler(0, 0, -cam.transform.eulerAngles.y);
            }
        }

        Vector2 WorldToMap(Vector3 world)
        {
            return new Vector2(
                (world.x / mapWorldSize) * 1080f,
                (world.z / (mapWorldSize * (2f / 3f))) * 720f);
        }

        public void ToggleMap() => _panel.SetActive(!_panel.activeSelf);
    }
}
