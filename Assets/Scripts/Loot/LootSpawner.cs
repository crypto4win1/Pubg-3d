using System.Collections.Generic;
using UnityEngine;
using IronFront.Inventory;
using IronFront.Core;

namespace IronFront.Loot
{
    /// <summary>
    /// Distributes loot across building markers. Rarity weights make rare
    /// gear (snipers, medkits, heavy armour) scarcer. Falls back to the
    /// built-in <see cref="LootCatalog"/> when no catalog is assigned.
    /// </summary>
    public class LootSpawner : MonoBehaviour
    {
        [Header("Catalog (optional — LootCatalog is used when empty)")]
        public List<LootItem> catalog = new List<LootItem>();

        [Header("Distribution")]
        public int itemsPerPoint = 2;
        public float rareChance = 0.08f;

        readonly List<LootPickup> _spawned = new List<LootPickup>();
        public IReadOnlyList<LootPickup> Spawned => _spawned;

        public void ScatterLoot(IReadOnlyList<Transform> spawnPoints)
        {
            if (catalog == null || catalog.Count == 0)
                catalog = new List<LootItem>(LootCatalog.All);
            if (spawnPoints == null || spawnPoints.Count == 0)
            {
                Debug.LogWarning("[LootSpawner] No spawn points.");
                return;
            }

            int count = 0;
            foreach (Transform point in spawnPoints)
            {
                // Rotate colours so buildings are not identical.
                int perPoint = Mathf.Max(1, itemsPerPoint + Random.Range(0, 2));
                for (int i = 0; i < perPoint; i++)
                {
                    LootItem item = PickItem();
                    if (item == null) continue;
                    Vector3 pos = point.position + new Vector3(Random.Range(-1.2f, 1.2f), 0f, Random.Range(-1.2f, 1.2f));
                    SpawnPickup(item, pos);
                    count++;
                }
            }
            Debug.Log("[LootSpawner] Scattered " + count + " pickups at " + spawnPoints.Count + " points.");
        }

        LootItem PickItem()
        {
            bool wantRare = Random.value < rareChance;
            var pool = new List<LootItem>();
            foreach (LootItem i in catalog)
            {
                bool isRare = i.rarity == 2 || i.type == LootItem.ItemType.Medkit;
                if (isRare == wantRare) pool.Add(i);
            }
            if (pool.Count == 0) pool = catalog;
            return pool[Random.Range(0, pool.Count)];
        }

        public LootPickup SpawnPickup(LootItem item, Vector3 position)
        {
            GameObject go = new GameObject("Loot_" + item.itemId);
            go.transform.SetParent(transform, false);
            go.transform.position = position + Vector3.up * 0.35f;
            go.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
            var pickup = go.AddComponent<LootPickup>();
            pickup.item = item;

            GameObject visual;
            if (item.worldPrefab != null)
            {
                visual = Instantiate(item.worldPrefab, go.transform);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localScale = Vector3.one * 0.85f;
            }
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visual.name = "Visual";
                visual.transform.SetParent(go.transform, false);
                visual.transform.localScale = Vector3.one * 0.3f;
                visual.GetComponent<Renderer>().sharedMaterial = Mats.Cached(item.RarityColor);
                Destroy(visual.GetComponent<Collider>());
            }

            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = Vector3.one * 0.9f;
            _spawned.Add(pickup);
            return pickup;
        }

        /// <summary>Air-drop loot: guaranteed rare items.</summary>
        public LootItem[] RollAirDropLoot(int count = 3)
        {
            var source = (catalog != null && catalog.Count > 0) ? catalog : new List<LootItem>(LootCatalog.All);
            var rares = new List<LootItem>();
            foreach (LootItem i in source) if (i.rarity >= 1) rares.Add(i);
            if (rares.Count == 0) rares = source;

            var result = new LootItem[count];
            for (int i = 0; i < count; i++) result[i] = rares[Random.Range(0, rares.Count)];
            return result;
        }
    }
}
