using UnityEngine;
using IronFront.Core;

namespace IronFront.Player
{
    /// <summary>Health, damage zones (head/body/limb multipliers) and death.</summary>
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Health")]
        public float maxHealth = 100f;
        public float Current { get; private set; } = 100f;
        public bool IsAlive => Current > 0f;

        [Header("Damage multipliers by hit zone")]
        public float headMultiplier = 2.0f;
        public float bodyMultiplier = 1.0f;
        public float limbMultiplier = 0.7f;

        public enum HitZone { Head, Body, Limb }

        GameObject _lastAttacker;
        float _lastDamageTime = -100f;

        void Awake() => Current = maxHealth;

        public void TakeDamage(float amount, GameObject attacker, HitZone zone = HitZone.Body, Vector3 hitPoint = default)
        {
            if (!IsAlive) return;
            float mult = zone == HitZone.Head ? headMultiplier : zone == HitZone.Limb ? limbMultiplier : bodyMultiplier;
            var equipment = GetComponent<Inventory.Equipment>();
            float armorScale = equipment != null ? 1f - equipment.DamageReduction * (zone == HitZone.Head ? 1f : 0.8f) : 1f;
            float final = amount * mult * Mathf.Clamp01(armorScale);
            Current = Mathf.Max(0f, Current - final);
            _lastAttacker = attacker;
            _lastDamageTime = Time.time;

            EventBus.Publish(new DamageEvent { Victim = gameObject, Attacker = attacker, Amount = final, IsHeadshot = zone == HitZone.Head, HitPoint = hitPoint });
            if (gameObject == Core.GameRefs.Player)
                EventBus.Publish(new HealthChangedEvent { Current = Current, Max = maxHealth });

            if (Current <= 0f) Die(attacker);
        }

        public void Heal(float amount)
        {
            if (!IsAlive) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            if (gameObject == Core.GameRefs.Player)
                EventBus.Publish(new HealthChangedEvent { Current = Current, Max = maxHealth });
        }

        void Die(GameObject killer)
        {
            EventBus.Publish(new DeathEvent { Victim = gameObject, Killer = killer, Cause = "combat" });
            Debug.Log("[PlayerHealth] " + name + " died. Killer: " + (killer ? killer.name : "zone/environment"));
            // MatchManager / BotController listen to DeathEvent and handle ragdoll/removal.
        }

        /// <summary>Seconds since last damage (used by bots to decide retreat).</summary>
        public float TimeSinceDamage => Time.time - _lastDamageTime;
        public GameObject LastAttacker => _lastAttacker;
    }
}
