using UnityEngine;
using IronFront.Inventory;
using IronFront.Player;

namespace IronFront.Loot
{
    /// <summary>
    /// World loot. When the player is close, the HUD shows a pickup button
    /// (and a heal button for medical items). Pickup applies the item effect
    /// through the player's Inventory / WeaponSystem / Equipment.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class LootPickup : MonoBehaviour
    {
        public LootItem item;
        public float pickupRadius = 2.5f;

        public bool IsMedical => item != null && (item.type == LootItem.ItemType.Medical ||
                                                  item.type == LootItem.ItemType.Bandage ||
                                                  item.type == LootItem.ItemType.Medkit);

        public bool IsInRangeOf(Transform t) => t != null && Vector3.Distance(transform.position, t.position) <= pickupRadius;

        public bool TryPickup(GameObject picker)
        {
            if (item == null || picker == null) return false;

            var inventory = picker.GetComponent<Inventory.Inventory>();
            var weapons = picker.GetComponent<Combat.WeaponSystem>();
            var equipment = picker.GetComponent<Equipment>();
            var health = picker.GetComponent<PlayerHealth>();

            switch (item.type)
            {
                case LootItem.ItemType.Weapon:
                {
                    if (weapons == null) return false;
                    var holder = item.worldPrefab != null ? item.worldPrefab.GetComponent<WeaponHolder>() : null;
                    var data = holder != null ? holder.weapon : null;
                    if (data == null) return false;

                    // Fill the first free slot; if both are full, swap the
                    // secondary (the old one drops back as loot).
                    bool primaryFree = weapons.primaryWeapon == null;
                    if (primaryFree) weapons.primaryWeapon = data;
                    else if (weapons.secondaryWeapon == null) weapons.secondaryWeapon = data;
                    else
                    {
                        DropBack(weapons.secondaryWeapon, picker.transform.position);
                        weapons.secondaryWeapon = data;
                    }
                    weapons.SwitchWeapon(primaryFree ? 0 : 1);
                    break;
                }
                case LootItem.ItemType.Ammo:
                    if (weapons == null) return false;
                    weapons.AddAmmo(item.ammoAmount);
                    break;
                case LootItem.ItemType.Grenade:
                    if (weapons == null) return false;
                    weapons.AddGrenades(Mathf.Max(1, item.grenadeAmount));
                    break;
                case LootItem.ItemType.Helmet:
                case LootItem.ItemType.Vest:
                    if (equipment == null) return false;
                    equipment.EquipArmor(item);
                    break;
                case LootItem.ItemType.Backpack:
                    if (inventory == null) return false;
                    inventory.capacity = Mathf.Max(inventory.capacity, 300);
                    break;
                default:
                    if (inventory != null) { if (!inventory.TryAdd(item)) return false; }
                    break;
            }

            Debug.Log("[LootPickup] " + picker.name + " picked up " + item.displayName);
            Destroy(gameObject);
            return true;
        }

        /// <summary>Drops a replaced weapon back into the world as loot.</summary>
        static void DropBack(Combat.WeaponData data, Vector3 pos)
        {
            if (data == null || data.viewModelPrefab == null) return;
            var item = ScriptableObject.CreateInstance<LootItem>();
            item.itemId = "W_" + data.category;
            item.displayName = data.displayName;
            item.type = LootItem.ItemType.Weapon;
            item.spaceCost = 45;
            item.worldPrefab = data.viewModelPrefab;
            var go = new GameObject("Loot_" + item.itemId);
            go.transform.position = pos + Vector3.up * 0.3f;
            var pickup = go.AddComponent<LootPickup>();
            pickup.item = item;
            var visual = Object.Instantiate(item.worldPrefab, go.transform);
            visual.transform.localPosition = Vector3.zero;
            go.AddComponent<BoxCollider>().isTrigger = true;
        }

        /// <summary>Use a medical item from the backpack (called by the Heal button).</summary>
        public static bool UseMedical(GameObject player)
        {
            if (player == null) return false;
            var inventory = player.GetComponent<Inventory.Inventory>();
            var health = player.GetComponent<PlayerHealth>();
            if (inventory == null || health == null || !health.IsAlive) return false;

            // Prefer the strongest heal available.
            LootItem best = null;
            foreach (LootItem i in inventory.Items)
                if (i.healAmount > 0 && (best == null || i.healAmount > best.healAmount)) best = i;
            if (best == null) return false;

            inventory.Remove(best);
            health.Heal(best.healAmount);
            Debug.Log("[LootPickup] Healed +" + best.healAmount + " with " + best.displayName);
            return true;
        }
    }

    /// <summary>Helper component placed on weapon world models.</summary>
    public class WeaponHolder : MonoBehaviour
    {
        public Combat.WeaponData weapon;
    }
}
