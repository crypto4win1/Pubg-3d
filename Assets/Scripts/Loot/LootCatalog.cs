using UnityEngine;
using IronFront.Combat;
using IronFront.Core;

namespace IronFront.Loot
{
    /// <summary>
    /// Runtime loot catalog: every item the world can spawn, with effect
    /// values that LootPickup actually applies. Cached so pickups share one
    /// ScriptableObject instance per item type (tiny memory footprint).
    /// </summary>
    public static class LootCatalog
    {
        static System.Collections.Generic.List<Inventory.LootItem> _all;

        public static System.Collections.Generic.IReadOnlyList<Inventory.LootItem> All
        {
            get
            {
                if (_all == null) Build();
                return _all;
            }
        }

        static void Build()
        {
            _all = new System.Collections.Generic.List<Inventory.LootItem>();

            Add("AR Ammo", Inventory.LootItem.ItemType.Ammo, "5.56mm Ammo", space: 4, ammo: 60);
            Add("SMG Ammo", Inventory.LootItem.ItemType.Ammo, "9mm Ammo", space: 3, ammo: 80);
            Add("Sniper Ammo", Inventory.LootItem.ItemType.Ammo, "7.62mm Ammo", space: 3, ammo: 20);
            Add("Shotgun Ammo", Inventory.LootItem.ItemType.Ammo, "12ga Shells", space: 4, ammo: 24);

            Add("Bandage", Inventory.LootItem.ItemType.Bandage, "Bandage", space: 4, heal: 15);
            Add("Medkit", Inventory.LootItem.ItemType.Medkit, "Medkit", space: 12, heal: 75);
            Add("Painkiller", Inventory.LootItem.ItemType.Medical, "Painkiller", space: 6, heal: 35);

            Add("Helmet1", Inventory.LootItem.ItemType.Helmet, "Recon Helmet", space: 18, armor: 0.15f);
            Add("Helmet2", Inventory.LootItem.ItemType.Helmet, "Assault Helmet", space: 24, armor: 0.3f);
            Add("Vest1", Inventory.LootItem.ItemType.Vest, "Light Vest", space: 26, armor: 0.2f);
            Add("Vest2", Inventory.LootItem.ItemType.Vest, "Heavy Vest", space: 34, armor: 0.4f);

            Add("Backpack1", Inventory.LootItem.ItemType.Backpack, "Field Backpack", space: 6);
            Add("Grenade", Inventory.LootItem.ItemType.Grenade, "Frag Grenade", space: 8, grenades: 2);

            // Weapons: the world model carries a WeaponHolder with real stats.
            AddWeapon("Kestrel AR", WeaponData.WeaponCategory.AssaultRifle, space: 45, WeaponRarity.Common);
            AddWeapon("Viper SMG", WeaponData.WeaponCategory.SMG, space: 35, WeaponRarity.Common);
            AddWeapon("Makarov PT", WeaponData.WeaponCategory.Pistol, space: 20, WeaponRarity.Common);
            AddWeapon("Breacher SG", WeaponData.WeaponCategory.Shotgun, space: 45, WeaponRarity.Uncommon);
            AddWeapon("Bastion LMG", WeaponData.WeaponCategory.LMG, space: 55, WeaponRarity.Rare);
            AddWeapon("Longshot SR", WeaponData.WeaponCategory.Sniper, space: 55, WeaponRarity.Rare);
        }

        public enum WeaponRarity { Common, Uncommon, Rare }

        static Inventory.LootItem Add(string id, Inventory.LootItem.ItemType type, string name,
                                      int space = 5, int heal = 0, int ammo = 0, int grenades = 0, float armor = 0f)
        {
            var item = ScriptableObject.CreateInstance<Inventory.LootItem>();
            item.itemId = id;
            item.displayName = name;
            item.type = type;
            item.spaceCost = space;
            item.healAmount = heal;
            item.ammoAmount = ammo;
            item.grenadeAmount = grenades;
            item.armorValue = armor;
            _all.Add(item);
            return item;
        }

        static void AddWeapon(string name, WeaponData.WeaponCategory cat, int space, WeaponRarity rarity)
        {
            var item = Add("W_" + cat, Inventory.LootItem.ItemType.Weapon, name, space);
            item.rarity = rarity == WeaponRarity.Common ? 0 : rarity == WeaponRarity.Uncommon ? 1 : 2;

            // World model + real stats, so pickup equips a working weapon.
            var data = WeaponCatalog.Create(cat);
            GameObject model = data.viewModelPrefab;
            if (model != null)
            {
                var holder = model.AddComponent<WeaponHolder>();
                holder.weapon = data;
                item.worldPrefab = model;
            }
        }
    }
}
