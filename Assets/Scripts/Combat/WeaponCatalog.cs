using UnityEngine;
using IronFront.Weapons;

namespace IronFront.Combat
{
    /// <summary>
    /// Runtime weapon presets (balanced for 30 FPS bot fights) + weapon model
    /// construction. Used as a fallback when ScriptableObject assets are not
    /// assigned in the Inspector, so the game always has usable weapons.
    /// </summary>
    public static class WeaponCatalog
    {
        public static WeaponData Create(WeaponData.WeaponCategory category)
        {
            var w = ScriptableObject.CreateInstance<WeaponData>();
            w.category = category;
            switch (category)
            {
                case WeaponData.WeaponCategory.AssaultRifle:
                    Setup(w, "AR-01", "Kestrel AR", 26f, 300f, 9f, 30, 2.1f, 0.5f, 0.3f, 240f);
                    break;
                case WeaponData.WeaponCategory.SMG:
                    Setup(w, "SMG-02", "Viper SMG", 18f, 160f, 13f, 35, 1.8f, 0.9f, 0.22f, 180f);
                    break;
                case WeaponData.WeaponCategory.Sniper:
                    Setup(w, "SR-03", "Longshot SR", 85f, 600f, 0.9f, 5, 3.2f, 0.05f, 0.8f, 600f);
                    w.hitscan = true;
                    break;
                case WeaponData.WeaponCategory.Shotgun:
                    Setup(w, "SG-04", "Breacher SG", 70f, 60f, 1.1f, 6, 2.8f, 3.5f, 0.9f, 120f);
                    break;
                case WeaponData.WeaponCategory.Pistol:
                    Setup(w, "PT-05", "Makarov PT", 20f, 120f, 5f, 12, 1.5f, 0.7f, 0.25f, 200f);
                    break;
                case WeaponData.WeaponCategory.LMG:
                    Setup(w, "LMG-06", "Bastion LMG", 28f, 350f, 7.5f, 75, 4.2f, 1.4f, 0.4f, 260f);
                    break;
                default:
                    Setup(w, "AR-01", "Kestrel AR", 26f, 300f, 9f, 30, 2.1f, 0.5f, 0.3f, 240f);
                    break;
            }
            return w;
        }

        static void Setup(WeaponData w, string id, string name, float dmg, float range,
                          float fireRate, int mag, float reload, float spread, float recoil, float bulletSpeed)
        {
            w.weaponId = id;
            w.displayName = name;
            w.damage = dmg;
            w.range = range;
            w.fireRate = fireRate;
            w.magSize = mag;
            w.reloadTime = reload;
            w.baseSpread = spread;
            w.moveSpread = spread * 3f;
            w.recoilKick = recoil;
            w.bulletSpeed = bulletSpeed;
            w.automatic = fireRate >= 7f;
            w.falloffStart = range * 0.25f;
            w.falloffEnd = range * 0.9f;
            w.minDamageFactor = 0.45f;
            if (w.viewModelPrefab == null) w.viewModelPrefab = WeaponFactory.CreateWeaponModel(w.category);
        }
    }
}
