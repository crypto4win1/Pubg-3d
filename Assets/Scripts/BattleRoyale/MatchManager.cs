using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using IronFront.Core;
using IronFront.Player;
using IronFront.AI;
using IronFront.Loot;

namespace IronFront.BattleRoyale
{
    /// <summary>
    /// Owns the whole match: spawning 50 fighters, the flight plane,
    /// parachute drops, 4 air drops, loot scatter, win/lose detection and the
    /// results data. Offline: 1 player + 49 bots (count adjustable for weaker
    /// devices). SOLO / DUO / SQUAD change team assignment and bot behaviour.
    /// </summary>
    public class MatchManager : MonoBehaviour
    {
        public static MatchManager Instance { get; private set; }

        [Header("Match")]
        public int totalFighters = 50;
        public int airDropCount = 4;
        public float airDropInterval = 75f;
        [Tooltip("Enable plane + parachute intro. Disable for the fastest test loop.")]
        public bool playFlightIntro = true;

        public int AliveCount { get; private set; }
        public int PlayerKills { get; private set; }
        public bool MatchEnded { get; private set; }
        public bool PlayerWon { get; private set; }
        public int Placement { get; private set; }

        readonly List<GameObject> _fighters = new List<GameObject>();
        readonly Dictionary<GameObject, int> _killsByAttacker = new Dictionary<GameObject, int>();
        GameObject _player;
        SafeZone.SafeZone _zone;
        LootSpawner _lootSpawner;
        int _dropsDone;
        int _teams;

        public GameObject Player => _player;
        public IReadOnlyList<GameObject> Fighters => _fighters;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            GameRefs.Match = this;
        }

        void Start()
        {
            EventBus.Subscribe<DeathEvent>(OnFighterDied);
            _zone = Object.FindFirstObjectByType<SafeZone.SafeZone>();
            GameRefs.Zone = _zone;

            var gm = GameManager.Instance;
            int wanted = gm != null ? gm.totalFighters : totalFighters;
            totalFighters = Mathf.Clamp(wanted, 2, 50);

            StartCoroutine(MatchRoutine());
        }

        void OnDestroy()
        {
            EventBus.Unsubscribe<DeathEvent>(OnFighterDied);
            if (Instance == this) Instance = null;
        }

        IEnumerator MatchRoutine()
        {
            yield return new WaitForSeconds(0.25f);
            ScatterLoot();
            SpawnFighters();
            yield return new WaitForSeconds(0.5f);

            if (playFlightIntro) yield return StartCoroutine(FlightAndDropRoutine());
            else PlaceFightersOnGround();

            _zone?.Begin();
            StartCoroutine(AirDropRoutine());
        }

        // ------------------------------------------------------------- loot
        void ScatterLoot()
        {
            var map = Object.FindFirstObjectByType<MapBuilder>();
            _lootSpawner = Object.FindFirstObjectByType<LootSpawner>();
            if (_lootSpawner == null) _lootSpawner = gameObject.AddComponent<LootSpawner>();
            if (map != null && map.LootPoints.Count > 0) _lootSpawner.ScatterLoot(map.LootPoints);
            else Debug.LogWarning("[MatchManager] No loot points found — map builder missing?");
            GameRefs.Map = map;
        }

        // ---------------------------------------------------------- fighters
        void SpawnFighters()
        {
            var gm = GameManager.Instance;
            GameManager.MatchMode mode = gm != null ? gm.selectedMode : GameManager.MatchMode.Solo;
            _teams = mode == GameManager.MatchMode.Solo ? totalFighters
                   : mode == GameManager.MatchMode.Duo ? Mathf.CeilToInt(totalFighters / 2f)
                   : Mathf.CeilToInt(totalFighters / 4f);

            // Player
            Vector3 pPos = new Vector3(0, 1.2f, 0);
            _player = CharacterAssembler.CreatePlayer(pPos, Quaternion.identity);
            _fighters.Add(_player);
            GameRefs.Player = _player;

            // Bots
            int bots = totalFighters - 1;
            var map = GameRefs.Map;
            Vector3[] spawns = map != null ? SampleSpawns(map, bots) : null;

            Color[] uniforms =
            {
                new Color(0.45f, 0.28f, 0.2f), new Color(0.25f, 0.3f, 0.45f),
                new Color(0.35f, 0.4f, 0.22f), new Color(0.5f, 0.45f, 0.3f),
                new Color(0.3f, 0.25f, 0.35f), new Color(0.2f, 0.35f, 0.35f)
            };
            for (int i = 0; i < bots; i++)
            {
                Vector3 pos = spawns != null && spawns.Length > 0 ? spawns[i % spawns.Length] : RandomGround(i);
                int teamId = mode == GameManager.MatchMode.Solo ? 1000 + i : i % _teams;
                var difficulty = (BotDifficulty)Mathf.Clamp(i % 3, 0, 2); // mixed, deterministic
                var bot = CharacterAssembler.CreateBot(
                    pos, Quaternion.Euler(0, Random.Range(0, 360f), 0), teamId,
                    uniforms[i % uniforms.Length], uniforms[(i + 3) % uniforms.Length],
                    difficulty, "Bot_" + i);
                bot.GetComponent<PlayerHealth>().maxHealth = 100f;
                var controller = bot.GetComponent<BotController>();
                if (controller != null) StartCoroutine(EnableAgentNextFrame(controller));
                _fighters.Add(bot);
            }

            AliveCount = _fighters.Count;
            Debug.Log("[MatchManager] Spawned " + AliveCount + " fighters in " + mode + " mode.");
        }

        IEnumerator EnableAgentNextFrame(BotController bot)
        {
            yield return null; // let NavMesh data register + agents place
            bot.EnableAgent();
        }

        Vector3[] SampleSpawns(MapBuilder map, int count)
        {
            var result = new List<Vector3>(count);
            var points = map.SpawnPoints;
            for (int i = 0; i < count; i++)
            {
                Vector3 basePos = points.Count > 0
                    ? points[i % points.Count].position + Random.insideUnitSphere * 10f
                    : RandomGround(i);
                basePos.y = 2f;
                if (NavMesh.SamplePosition(basePos, out NavMeshHit hit, 12f, NavMesh.AllAreas))
                    basePos = hit.position + Vector3.up * 0.2f;
                result.Add(basePos);
            }
            return result.ToArray();
        }

        Vector3 RandomGround(int seed)
        {
            var rng = new System.Random(seed * 7919 + 13);
            float x = (float)(rng.NextDouble() * 1600 - 800);
            float z = (float)(rng.NextDouble() * 1100 - 550);
            return new Vector3(x, 2f, z);
        }

        // ----------------------------------------------------- plane + drop
        IEnumerator FlightAndDropRoutine()
        {
            GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plane.name = "TransportPlane";
            plane.transform.localScale = new Vector3(8f, 3f, 22f);
            plane.transform.position = new Vector3(-1250f, 300f, -200f);
            Destroy(plane.GetComponent<Collider>());

            var parachutes = new List<Parachute>(_fighters.Count);
            foreach (GameObject f in _fighters)
            {
                var p = f.AddComponent<Parachute>();
                p.enabled = false;
                parachutes.Add(p);
            }

            float planeSpeed = 85f;
            int jumpIndex = 0;
            float elapsed = 0f;
            float jumpDelay = 22f / Mathf.Max(1, parachutes.Count); // spread the whole load over the flight

            while (plane.transform.position.x < 1250f)
            {
                plane.transform.position += Vector3.right * planeSpeed * Time.deltaTime;
                elapsed += Time.deltaTime;

                while (jumpIndex < parachutes.Count && elapsed > jumpIndex * jumpDelay)
                {
                    GameObject f = _fighters[jumpIndex];
                    f.transform.position = plane.transform.position + Random.insideUnitSphere * 12f;
                    f.transform.position = new Vector3(f.transform.position.x, 260f, f.transform.position.z);
                    parachutes[jumpIndex].fallSpeed = 26f; // free-fall, canopy opens lower
                    parachutes[jumpIndex].BeginDrop();
                    jumpIndex++;
                }
                yield return null;
            }

            // Anyone still aboard jumps at the end of the path.
            while (jumpIndex < parachutes.Count)
            {
                _fighters[jumpIndex].transform.position = new Vector3(1250f, 260f, Random.Range(-400f, 400f));
                parachutes[jumpIndex].BeginDrop();
                jumpIndex++;
            }

            Destroy(plane);
            Debug.Log("[MatchManager] All fighters deployed by parachute.");
        }

        void PlaceFightersOnGround()
        {
            foreach (GameObject f in _fighters)
            {
                Vector3 pos = f.transform.position;
                if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 30f, NavMesh.AllAreas))
                    pos = hit.position + Vector3.up * 0.2f;
                f.transform.position = pos;
            }
        }

        // -------------------------------------------------------- air drops
        IEnumerator AirDropRoutine()
        {
            // First drop comes early so the mechanic is visible in short matches.
            yield return new WaitForSeconds(35f);
            for (int i = 0; i < airDropCount; i++)
            {
                if (MatchEnded) yield break;
                Vector3 center = _zone != null ? _zone.Center : Vector3.zero;
                float radius = _zone != null ? _zone.Radius : 500f;
                Vector2 flat = Random.insideUnitCircle * radius * 0.45f;
                Vector3 target = new Vector3(center.x + flat.x, 260f, center.z + flat.y);

                GameObject drop = new GameObject("AirDrop_" + (i + 1));
                drop.transform.position = target;
                var crate = drop.AddComponent<AirDrop>();
                var body = drop.AddComponent<BoxCollider>();
                body.isTrigger = true;
                body.size = Vector3.one * 1.6f;

                // Crate visual + parachute canopy.
                GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = "Crate";
                box.transform.SetParent(drop.transform, false);
                box.transform.localScale = Vector3.one * 1.2f;
                box.GetComponent<Renderer>().sharedMaterial = Mats.Cached(new Color(0.8f, 0.55f, 0.1f));
                Destroy(box.GetComponent<Collider>());

                GameObject canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                canopy.name = "Canopy";
                canopy.transform.SetParent(drop.transform, false);
                canopy.transform.localPosition = Vector3.up * 3f;
                canopy.transform.localScale = new Vector3(3.5f, 1f, 3.5f);
                canopy.GetComponent<Renderer>().sharedMaterial = Mats.Cached(new Color(0.9f, 0.25f, 0.2f));
                Destroy(canopy.GetComponent<Collider>());

                if (_lootSpawner != null) crate.lootOverride = _lootSpawner.RollAirDropLoot(3);
                crate.DropFrom(target);
                _dropsDone++;
                Debug.Log("[MatchManager] Air drop " + _dropsDone + "/" + airDropCount);
                yield return new WaitForSeconds(airDropInterval);
            }
        }

        // ------------------------------------------------------------ deaths
        void OnFighterDied(DeathEvent e)
        {
            if (MatchEnded) return;
            bool wasFighter = _fighters.Remove(e.Victim);
            if (!wasFighter) return;

            AliveCount = _fighters.Count;
            if (e.Killer != null)
            {
                _killsByAttacker.TryGetValue(e.Killer, out int k);
                _killsByAttacker[e.Killer] = k + 1;
                if (e.Killer == _player) PlayerKills++;
            }

            // Other fighters hear the shots — nudge bots toward the fight.
            if (e.Victim == _player)
            {
                EndMatch(false, AliveCount + 1);
                return;
            }
            if (AliveCount <= 1)
            {
                bool playerAlive = _player != null && _player.GetComponent<PlayerHealth>().IsAlive;
                EndMatch(playerAlive && _fighters.Count == 1, playerAlive ? 1 : AliveCount + 1);
            }
        }

        void EndMatch(bool won, int placement)
        {
            MatchEnded = true;
            PlayerWon = won;
            Placement = placement;
            PlayerKills = Mathf.Max(PlayerKills, _killsByAttacker.TryGetValue(_player, out int k) ? k : PlayerKills);
            EventBus.Publish(new MatchEndEvent { PlayerWon = won, Placement = placement, Kills = PlayerKills });
            GameManager.Instance?.SetState(GameManager.GameState.Results);
            Debug.Log("[MatchManager] Match ended. Won=" + won + " Placement=" + placement + " Kills=" + PlayerKills);
        }
    }
}
