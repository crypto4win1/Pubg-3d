using UnityEngine;
using UnityEngine.UI;
using IronFront.Core;
using IronFront.Inventory;

namespace IronFront.UI
{
    /// <summary>Backpack panel: lists items, shows used/total space, use-heal button.</summary>
    public class InventoryUI : MonoBehaviour
    {
        GameObject _panel;
        Text _itemsLabel, _spaceLabel;

        void Start()
        {
            var root = UIRoot.Instance != null ? UIRoot.Instance.Canvas.transform : transform;
            bool wasActive = UIFactory.BeginBuild(root);
            Build(root);
            UIFactory.EndBuild(root, wasActive);
        }

        void Build(Transform root)
        {
            var panel = UIFactory.Panel(root, "InventoryPanel", UITheme.Panel);
            UIFactory.Anchor(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 700f));
            _panel = panel.gameObject;

            var title = UIFactory.Label(panel.transform, "Title", "BACKPACK", 44, UITheme.Text);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(600f, 60f));

            var listPanel = UIFactory.Panel(panel.transform, "ListBg", UITheme.PanelSoft);
            UIFactory.Fill(listPanel.rectTransform, 30, 130, 30, 100);

            _itemsLabel = UIFactory.Label(listPanel.transform, "Items", "", 26, UITheme.Text, TextAnchor.UpperLeft);
            UIFactory.Fill(_itemsLabel.rectTransform, 16, 16, 16, 16);

            _spaceLabel = UIFactory.Label(panel.transform, "Space", "Space: 0 / 200", 26, UITheme.Accent, TextAnchor.MiddleLeft);
            UIFactory.Anchor(_spaceLabel.rectTransform, new Vector2(0f, 0f), new Vector2(34f, 84f), new Vector2(400f, 40f));

            var heal = UIFactory.Button(panel.transform, "HealButton", "USE HEAL", new Vector2(0f, 0f),
                new Vector2(34f, 20f), new Vector2(240f, 56f), new Color(0.25f, 0.6f, 0.35f, 0.9f), 26);
            heal.onClick.AddListener(() => { Loot.LootPickup.UseMedical(GameRefs.Player); Refresh(); });

            var close = UIFactory.Button(panel.transform, "Close", "CLOSE", new Vector2(1f, 0f),
                new Vector2(-34f, 20f), new Vector2(200f, 56f), UITheme.PanelSoft, 26);
            close.onClick.AddListener(() => _panel.SetActive(false));

            _panel.SetActive(false);
        }

        public void TogglePanel()
        {
            _panel.SetActive(!_panel.activeSelf);
            if (_panel.activeSelf) Refresh();
        }

        void Refresh()
        {
            var player = GameRefs.Player;
            var inventory = player != null ? player.GetComponent<Inventory.Inventory>() : null;
            if (inventory == null) return;

            string text = "";
            var equipment = player.GetComponent<Equipment>();
            if (equipment != null)
            {
                text += "HELMET: " + (equipment.helmet != null ? equipment.helmet.displayName : "—") + "\n";
                text += "VEST:   " + (equipment.vest != null ? equipment.vest.displayName : "—") + "\n";
                text += "──────────────────────\n";
            }
            foreach (LootItem item in inventory.Items)
                text += "· " + item.displayName + (item.healAmount > 0 ? "   (+" + item.healAmount + " HP)" : "") + "\n";
            if (inventory.Items.Count == 0) text += "(empty)\n";

            _itemsLabel.text = text;
            _spaceLabel.text = "Space: " + inventory.UsedSpace + " / " + inventory.capacity;
        }
    }
}
