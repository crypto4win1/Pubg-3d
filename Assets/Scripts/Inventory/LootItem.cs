using UnityEngine;

namespace IronFront.Inventory
{
    /// <summary>Data-only loot definition (ScriptableObject).</summary>
    [CreateAssetMenu(fileName = "Item", menuName = "IRON FRONT/Loot Item")]
    public class LootItem : ScriptableObject
    {
        public string itemId = "ammo_556";
        public string displayName = "5.56mm Ammo";
        public ItemType type = ItemType.Ammo;
        public int spaceCost = 5;
        public int healAmount = 0;          // for medical items
        public int ammoAmount = 0;          // for ammo items
        public int grenadeAmount = 0;       // for grenade items
        public float armorValue = 0f;       // helmet/vest damage reduction 0..1
        [Range(0, 2)] public int rarity = 0; // 0 common, 1 uncommon, 2 rare (air drop)
        public GameObject worldPrefab;

        /// <summary>Rarity tint used by LootSpawner for visual variety.</summary>
        public UnityEngine.Color RarityColor =>
            rarity == 2 ? new UnityEngine.Color(0.95f, 0.75f, 0.2f) :
            rarity == 1 ? new UnityEngine.Color(0.35f, 0.6f, 0.95f) :
            new UnityEngine.Color(0.75f, 0.75f, 0.75f);

        public enum ItemType { Weapon, Ammo, Helmet, Vest, Backpack, Medical, Bandage, Medkit, Attachment, Grenade, Other }
    }
}
