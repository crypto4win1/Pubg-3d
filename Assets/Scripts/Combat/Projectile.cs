using UnityEngine;
using IronFront.Core;
using IronFront.Player;

namespace IronFront.Combat
{
    /// <summary>Fast pooled projectile with range + damage falloff.</summary>
    public class Projectile : MonoBehaviour
    {
        WeaponData _weapon;
        GameObject _owner;
        Vector3 _velocity;
        float _travelled;
        float _life;

        public void Launch(Vector3 origin, Vector3 direction, WeaponData weapon, GameObject owner)
        {
            transform.position = origin;
            _weapon = weapon;
            _owner = owner;
            _velocity = direction.normalized * weapon.bulletSpeed;
            _travelled = 0f;
            _life = weapon.range / weapon.bulletSpeed;
            gameObject.SetActive(true);
        }

        void Update()
        {
            float step = _velocity.magnitude * Time.deltaTime;
            Vector3 from = transform.position;
            Vector3 to = from + _velocity * Time.deltaTime;
            if (Physics.Linecast(from, to, out RaycastHit hit))
            {
                float dist = Vector3.Distance(from, hit.point);
                var health = hit.collider.GetComponentInParent<PlayerHealth>();
                if (health != null && health.gameObject != _owner)
                {
                    float relY = (hit.point.y - health.transform.position.y) / 1.8f;
                    var zone = relY > 0.75f ? PlayerHealth.HitZone.Head : PlayerHealth.HitZone.Body;
                    health.TakeDamage(_weapon.DamageAt(_travelled + dist), _owner, zone, hit.point);
                }
                ImpactFX.Spawn(hit.point, hit.normal);
                Despawn();
                return;
            }
            transform.position = to;
            transform.rotation = Quaternion.LookRotation(_velocity);
            _travelled += step;
            _life -= Time.deltaTime;
            if (_life <= 0f || _travelled >= _weapon.range) Despawn();
        }

        void Despawn() => ProjectilePool.Instance?.Release(this);
    }

    public class ProjectilePool : MonoBehaviour
    {
        public static ProjectilePool Instance { get; private set; }
        ObjectPool<Projectile> _pool;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            GameObject prefab = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            prefab.transform.localScale = Vector3.one * 0.08f;
            prefab.AddComponent<Projectile>();
            Destroy(prefab.GetComponent<Collider>());
            _pool = new ObjectPool<Projectile>(prefab.GetComponent<Projectile>(), transform, 24);
            prefab.SetActive(false);
        }

        public void Spawn(Vector3 origin, Vector3 dir, WeaponData weapon, GameObject owner = null)
        {
            Projectile p = _pool.Get(origin, Quaternion.LookRotation(dir));
            p.Launch(origin, dir, weapon, owner);
        }

        public void Release(Projectile p) => _pool.Release(p);
    }
}
