using System.Collections;
using UnityEngine;
using IronFront.Core;
using IronFront.Player;

namespace IronFront.Combat
{
    /// <summary>Thrown grenade: arc physics, fuse, radial damage + knockback.</summary>
    public class Grenade : MonoBehaviour
    {
        [Header("Explosion")]
        public float fuseTime = 2.5f;
        public float radius = 6f;
        public float damage = 90f;

        Vector3 _velocity;
        GameObject _owner;
        bool _exploded;

        public void Throw(Vector3 origin, Vector3 velocity, GameObject owner)
        {
            transform.position = origin;
            _velocity = velocity;
            _owner = owner;
            _exploded = false;
            gameObject.SetActive(true);
            StartCoroutine(FuseRoutine());
        }

        IEnumerator FuseRoutine()
        {
            yield return new WaitForSeconds(fuseTime);
            Explode();
        }

        void Update()
        {
            _velocity += Physics.gravity * Time.deltaTime;
            transform.position += _velocity * Time.deltaTime;
            transform.Rotate(Vector3.right, 180f * Time.deltaTime);
        }

        void Explode()
        {
            if (_exploded) return;
            _exploded = true;
            Vector3 center = transform.position;

            Collider[] hits = Physics.OverlapSphere(center, radius);
            foreach (Collider c in hits)
            {
                var health = c.GetComponentInParent<PlayerHealth>();
                if (health == null || health.gameObject == _owner) continue;
                float dist = Vector3.Distance(center, health.transform.position);
                float falloff = 1f - (dist / radius);
                health.TakeDamage(damage * falloff, _owner, PlayerHealth.HitZone.Body, health.transform.position);
            }

            ExplosionFX.Spawn(center, radius);
            Audio.AudioManager.Instance?.PlayExplosion(center);
            GrenadePool.Instance?.Release(this);
        }
    }

    public class GrenadePool : MonoBehaviour
    {
        public static GrenadePool Instance { get; private set; }
        ObjectPool<Grenade> _pool;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            GameObject prefab = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            prefab.transform.localScale = Vector3.one * 0.18f;
            prefab.AddComponent<Grenade>();
            Destroy(prefab.GetComponent<Collider>());
            _pool = new ObjectPool<Grenade>(prefab.GetComponent<Grenade>(), transform, 4);
            prefab.SetActive(false);
        }

        public void Spawn(Vector3 origin, Vector3 velocity, GameObject owner)
        {
            Grenade g = _pool.Get(origin, Quaternion.identity);
            g.Throw(origin, velocity, owner);
        }

        public void Release(Grenade g) => _pool.Release(g);
    }
}
