using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using IronFront.Core;
using IronFront.Player;
using IronFront.Combat;
using IronFront.Loot;

namespace IronFront.AI
{
    /// <summary>
    /// Real bot brain (state machine): Loot -> Roam -> Engage -> Retreat.
    /// Distant bots think less often (staggered updates) to protect mobile FPS.
    /// If the NavMesh is unavailable the bot falls back to direct steering, so
    /// a bake failure never freezes the match.
    /// </summary>
    [RequireComponent(typeof(PlayerHealth))]
    public class BotController : MonoBehaviour
    {
        public enum BotState { Looting, Roaming, Engaging, Retreating, Dead }

        [Header("Senses")]
        public float sightRange = 60f;
        public float sightAngle = 120f;
        public float hearRange = 25f;

        [Header("Combat")]
        public float attackRange = 45f;
        public float burstSize = 5;
        public float burstPause = 0.8f;

        public BotState State { get; private set; } = BotState.Looting;
        public int TeamId { get; private set; }
        public BotDifficulty Difficulty { get; set; } = BotDifficulty.Normal;

        NavMeshAgent _agent;
        PlayerHealth _health;
        WeaponSystem _weapons;
        Transform _target;
        float _thinkTimer;
        float _stagger;
        float _fireTimer;
        Vector3 _roamTarget;
        bool _hasWeapon;
        bool _agentReady;

        void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _weapons = GetComponent<WeaponSystem>();
            _agent = GetComponent<NavMeshAgent>();
            _stagger = Random.Range(0f, 0.5f);
            EventBus.Subscribe<DeathEvent>(OnAnyDeath);
            if (_weapons == null)
            {
                _weapons = gameObject.AddComponent<WeaponSystem>();
                _weapons.primaryWeapon = WeaponCatalog.Create(WeaponData.WeaponCategory.AssaultRifle);
                _weapons.secondaryWeapon = WeaponCatalog.Create(WeaponData.WeaponCategory.Pistol);
            }
        }

        void OnDestroy() => EventBus.Unsubscribe<DeathEvent>(OnAnyDeath);

        void Start()
        {
            // NavMesh data registers during the first frame after the bake.
            StartCoroutine(EnableAgentSoon());
        }

        System.Collections.IEnumerator EnableAgentSoon()
        {
            yield return null;
            yield return null;
            // Parachuting bots enable their agent on landing instead.
            var parachute = GetComponent<BattleRoyale.Parachute>();
            if (parachute != null && parachute.IsFalling) yield break;
            if (transform.position.y > 5f) yield break;
            EnableAgent();
        }

        public void AssignTeam(int teamId) => TeamId = teamId;

        void Update()
        {
            if (!_health.IsAlive) { State = BotState.Dead; return; }

            // Staggered thinking: near bots update at ~10 Hz, far bots at ~4 Hz.
            float interval = IsNearPlayer() ? 0.1f : 0.25f;
            _thinkTimer -= Time.deltaTime;
            if (_thinkTimer <= 0f)
            {
                _thinkTimer = interval + _stagger * 0.05f;
                Think();
            }
            Act();
        }

        bool IsNearPlayer()
        {
            var player = GameRefs.Player;
            return player != null && Vector3.Distance(transform.position, player.transform.position) < 120f;
        }

        void Think()
        {
            _target = FindVisibleEnemy();
            _hasWeapon = _weapons != null && _weapons.HasWeapon;

            // Flee the zone first — survival beats loot.
            var zone = GameRefs.Zone;
            if (zone != null && !zone.IsInside(transform.position))
            {
                State = BotState.Retreating;
                _roamTarget = zone.Center;
                return;
            }

            if (_target != null)
            {
                float dist = Vector3.Distance(transform.position, _target.position);
                State = dist <= attackRange ? BotState.Engaging : BotState.Roaming;
                return;
            }

            State = (!_hasWeapon || _health.Current < 35f) ? BotState.Looting : BotState.Roaming;
        }

        void Act()
        {
            switch (State)
            {
                case BotState.Looting: SeekLoot(); break;
                case BotState.Roaming: Roam(); break;
                case BotState.Engaging: Engage(); break;
                case BotState.Retreating: MoveTo(_roamTarget, 6.5f); break;
            }
        }

        void SeekLoot()
        {
            var loot = FindNearestLoot();
            if (loot != null)
            {
                MoveTo(loot.transform.position, 4.5f);
                if (Vector3.Distance(transform.position, loot.transform.position) < 2f)
                    loot.TryPickup(gameObject);
            }
            else Roam();
        }

        void Roam()
        {
            bool arrived = _agentReady ? (!_agent.hasPath || _agent.remainingDistance < 2f)
                                       : Vector3.Distance(transform.position, _roamTarget) < 2f;
            if (arrived)
            {
                Vector3 random = transform.position + Random.insideUnitSphere * 80f;
                random.y = transform.position.y;
                if (TrySample(random, out Vector3 sampled)) _roamTarget = sampled;
            }
            MoveTo(_roamTarget, 3.8f);
        }

        void Engage()
        {
            if (_target == null) return;
            float dist = Vector3.Distance(transform.position, _target.position);
            FaceTarget(_target.position);

            if (dist > attackRange * 0.7f) MoveTo(_target.position, 4.5f);
            else if (dist < 8f) MoveTo(transform.position - transform.forward * 5f, 2.5f);

            _fireTimer -= Time.deltaTime;
            if (_weapons != null && _weapons.HasWeapon && dist <= attackRange && _fireTimer <= 0f)
            {
                _fireTimer = burstPause + Random.Range(0f, 0.4f);
                StartCoroutine(BurstRoutine(dist));
            }
        }

        IEnumerator BurstRoutine(float dist)
        {
            float hitChance = Difficulty switch
            {
                BotDifficulty.Easy => 0.35f,
                BotDifficulty.Hard => 0.75f,
                _ => 0.55f
            };
            // Damage scaled by difficulty so Easy bots are actually easier.
            float perHit = Mathf.Min(_weapons.CurrentWeapon.damage * 0.6f, 12f);

            for (int i = 0; i < burstSize; i++)
            {
                if (_target == null || !_health.IsAlive) yield break;
                var targetHealth = _target.GetComponent<PlayerHealth>();
                if (targetHealth != null && targetHealth.IsAlive && Random.value < hitChance)
                {
                    targetHealth.TakeDamage(perHit, gameObject, PlayerHealth.HitZone.Body, _target.position);
                    Combat.MuzzleFlash.Spawn(transform, 0.8f);
                }
                yield return new WaitForSeconds(0.12f);
            }
            yield return new WaitForSeconds(burstPause);
        }

        void MoveTo(Vector3 destination, float speed)
        {
            if (_agentReady)
            {
                if (!_agent.isOnNavMesh) return;
                _agent.speed = speed;
                if ((_agent.destination - destination).sqrMagnitude > 1f) _agent.SetDestination(destination);
            }
            else
            {
                // Fallback: direct steering when no NavMesh exists.
                Vector3 dir = destination - transform.position;
                dir.y = 0;
                if (dir.sqrMagnitude > 0.5f)
                {
                    transform.position += dir.normalized * speed * Time.deltaTime;
                    FaceTarget(destination);
                }
            }
        }

        bool TrySample(Vector3 around, out Vector3 result)
        {
            if (NavMesh.SamplePosition(around, out NavMeshHit hit, 30f, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }
            result = around;
            return false;
        }

        void FaceTarget(Vector3 targetPos)
        {
            Vector3 dir = targetPos - transform.position;
            dir.y = 0;
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
        }

        Transform FindVisibleEnemy()
        {
            var fighters = GameRefs.Match?.Fighters;
            if (fighters == null) return null;
            Transform best = null;
            float bestDist = sightRange;
            foreach (GameObject f in fighters)
            {
                if (f == null || f == gameObject) continue;
                var h = f.GetComponent<PlayerHealth>();
                if (h == null || !h.IsAlive) continue;
                var otherBot = f.GetComponent<BotController>();
                if (otherBot != null && otherBot.TeamId == TeamId) continue;

                float dist = Vector3.Distance(transform.position, f.transform.position);
                if (dist > sightRange) continue;
                Vector3 toTarget = (f.transform.position - transform.position).normalized;
                float angle = Vector3.Angle(transform.forward, toTarget);
                bool heard = dist < hearRange;
                if (angle > sightAngle * 0.5f && !heard) continue;
                if (dist < bestDist) { bestDist = dist; best = f.transform; }
            }
            return best;
        }

        LootPickup FindNearestLoot()
        {
            var loots = Object.FindObjectsByType<LootPickup>(FindObjectsSortMode.None);
            LootPickup best = null;
            float bestDist = 90f;
            Vector3 myPos = transform.position;
            foreach (LootPickup l in loots)
            {
                float d = (l.transform.position - myPos).sqrMagnitude;
                if (d < bestDist * bestDist) { bestDist = Mathf.Sqrt(d); best = l; }
            }
            return best;
        }

        /// <summary>
        /// Enables the NavMeshAgent once a NavMesh exists nearby. Safe to call
        /// repeatedly (spawn, landing, re-enable). Falls back to direct
        /// steering when no NavMesh is found, so a failed bake never freezes
        /// the bot.
        /// </summary>
        public void EnableAgent()
        {
            if (_agent == null) return;
            if (!_agent.enabled) _agent.enabled = true;

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 10f, NavMesh.AllAreas))
            {
                if (!_agent.isOnNavMesh) _agent.Warp(hit.position + Vector3.up * 0.15f);
                _agentReady = _agent.isOnNavMesh;
            }
            else _agentReady = false;
        }

        void OnAnyDeath(DeathEvent e)
        {
            if (e.Victim != gameObject) return;
            if (_agent != null) _agent.enabled = false;
            transform.rotation = Quaternion.Euler(90f, transform.rotation.eulerAngles.y, 0f);
            Destroy(gameObject, 6f);
        }
    }

    public enum BotDifficulty { Easy, Normal, Hard }
}
