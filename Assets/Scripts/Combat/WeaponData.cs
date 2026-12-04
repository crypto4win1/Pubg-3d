using UnityEngine;

namespace IronFront.Combat
{
    /// <summary>
    /// Data-only weapon definition (ScriptableObject). Balance lives here,
    /// never hardcoded in the firing code. Assets live in
    /// Assets/ScriptableObjects/Weapons/.
    /// </summary>
    [CreateAssetMenu(fileName = "Weapon", menuName = "IRON FRONT/Weapon")]
    public class WeaponData : ScriptableObject
    {
        public string weaponId = "AR-01";
        public string displayName = "Assault Rifle";
        public WeaponCategory category = WeaponCategory.AssaultRifle;

        [Header("Damage & range")]
        public float damage = 25f;
        public float range = 300f;
        public float falloffStart = 60f;   // full damage until this distance
        public float falloffEnd = 250f;    // minimum damage at this distance
        public float minDamageFactor = 0.4f;

        [Header("Fire")]
        public float fireRate = 8f;        // shots per second
        public bool automatic = true;
        public int magSize = 30;
        public float reloadTime = 2.2f;

        [Header("Spread & recoil")]
        public float baseSpread = 0.6f;    // degrees
        public float moveSpread = 2.5f;
        public float recoilKick = 0.35f;
        public float recoilRecovery = 4f;

        [Header("Ballistics")]
        public float bulletSpeed = 220f;
        public bool hitscan = false;       // true = instant raycast (snipers), false = projectile

        [Header("Presentation")]
        public GameObject viewModelPrefab;
        public AudioClip fireSound;
        public float muzzleFlashScale = 1f;

        public enum WeaponCategory { AssaultRifle, SMG, Sniper, Shotgun, Pistol, LMG, Grenade, Melee }

        /// <summary>Damage at a given distance (linear falloff). Pure logic — unit tested.</summary>
        public float DamageAt(float distance)
        {
            if (distance <= falloffStart) return damage;
            if (distance >= falloffEnd) return damage * minDamageFactor;
            float t = (distance - falloffStart) / Mathf.Max(0.01f, falloffEnd - falloffStart);
            return Mathf.Lerp(damage, damage * minDamageFactor, t);
        }
    }
}
