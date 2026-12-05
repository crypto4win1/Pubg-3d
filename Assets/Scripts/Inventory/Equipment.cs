using UnityEngine;
using IronFront.Player;

namespace IronFront.Inventory
{
    /// <summary>Helmet / vest slots with damage reduction.</summary>
    public class Equipment : MonoBehaviour
    {
        public LootItem helmet;
        public LootItem vest;

        public float DamageReduction => Mathf.Max(helmet?.armorValue ?? 0f, vest?.armorValue ?? 0f);

        public void EquipArmor(LootItem item)
        {
            if (item.type == LootItem.ItemType.Helmet) helmet = item;
            else if (item.type == LootItem.ItemType.Vest) vest = item;
            Debug.Log("[Equipment] Equipped " + item.displayName + " (reduction " + DamageReduction + ")");
        }

        /// <summary>Called by PlayerHealth wrappers to scale incoming damage.</summary>
        public float ApplyArmor(float damage) => damage * (1f - DamageReduction);
    }
}
