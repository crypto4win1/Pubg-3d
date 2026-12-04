using System.Collections.Generic;
using UnityEngine;
using IronFront.Vehicles;

namespace IronFront.Optimization
{
    /// <summary>
    /// World streaming: the map is split into chunks. Far chunks hide their
    /// vegetation/props and put distant vehicles to sleep; near chunks wake up.
    /// </summary>
    public class ChunkManager : MonoBehaviour
    {
        [Header("Streaming")]
        public float chunkSize = 200f;
        public float viewDistance = 500f;

        readonly Dictionary<Vector2Int, List<GameObject>> _chunks = new Dictionary<Vector2Int, List<GameObject>>();
        Transform _focus;

        public void Register(GameObject obj)
        {
            Vector2Int key = ChunkKey(obj.transform.position);
            if (!_chunks.TryGetValue(key, out List<GameObject> list))
            {
                list = new List<GameObject>();
                _chunks[key] = list;
            }
            list.Add(obj);
        }

        Vector2Int ChunkKey(Vector3 pos) => new Vector2Int(
            Mathf.FloorToInt(pos.x / chunkSize),
            Mathf.FloorToInt(pos.z / chunkSize));

        float _timer;

        void Update()
        {
            // Streaming decisions at 2 Hz are indistinguishable to the player
            // and cost a fraction of a per-frame distance check.
            _timer += Time.deltaTime;
            if (_timer < 0.5f) return;
            _timer = 0f;

            var map = Core.GameRefs.Map;
            if (_chunks.Count == 0 && map != null)
            {
                foreach (var marker in map.GetComponentsInChildren<Weapons.NatureScatter.PropMarker>())
                    Register(marker.gameObject);
                foreach (var vehicle in map.GetComponentsInChildren<VehicleController>())
                    Register(vehicle.gameObject);
            }

            if (_focus == null)
            {
                var player = BattleRoyale.MatchManager.Instance?.Player;
                if (player != null) _focus = player.transform;
                else return;
            }
            foreach (var kv in _chunks)
            {
                Vector3 center = new Vector3((kv.Key.x + 0.5f) * chunkSize, 0, (kv.Key.y + 0.5f) * chunkSize);
                bool near = Vector3.Distance(center, _focus.position) < viewDistance;
                foreach (GameObject obj in kv.Value)
                {
                    if (obj == null) continue;
                    bool isProp = obj.GetComponent<Weapons.NatureScatter.PropMarker>() != null;
                    if (isProp && obj.activeSelf != near) obj.SetActive(near);
                    var vehicle = obj.GetComponent<VehicleController>();
                    if (vehicle != null) vehicle.SetSleeping(!near);
                }
            }
        }
    }
}
