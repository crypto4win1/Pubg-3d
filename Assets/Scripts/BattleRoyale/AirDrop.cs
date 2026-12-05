using System.Collections;
using UnityEngine;
using IronFront.Loot;
using IronFront.Inventory;

namespace IronFront.BattleRoyale
{
    /// <summary>
    /// Air drop crate: parachutes down, lands, glows, and can be opened by
    /// walking up to it (PlayerInteraction) to spill guaranteed rare gear.
    /// </summary>
    public class AirDrop : MonoBehaviour
    {
        [Header("Descent")]
        public float descentSpeed = 9f;
        public float openRadius = 3f;

        public LootItem[] lootOverride;

        public bool HasLanded { get; private set; }
        public bool IsOpen { get; private set; }

        GameObject _canopy;

        public void DropFrom(Vector3 skyPosition)
        {
            transform.position = skyPosition;
            _canopy = transform.Find("Canopy")?.gameObject;
            StartCoroutine(DescentRoutine());
        }

        IEnumerator DescentRoutine()
        {
            while (transform.position.y > 0.8f)
            {
                transform.position += Vector3.down * descentSpeed * Time.deltaTime;
                yield return null;
            }
            Vector3 landed = transform.position;
            landed.y = 0.6f;
            transform.position = landed;
            if (_canopy != null) { Destroy(_canopy); _canopy = null; }
            HasLanded = true;
            Debug.Log("[AirDrop] Landed at " + transform.position);
        }

        /// <summary>Opens the crate and spills loot around it.</summary>
        public bool Open(GameObject opener)
        {
            if (!HasLanded || IsOpen) return false;
            IsOpen = true;

            LootItem[] items = lootOverride;
            if (items == null || items.Length == 0)
            {
                var catalog = LootCatalog.All;
                items = new LootItem[]
                {
                    catalog[Mathf.Min(catalog.Count - 1, 20)], // rare weapon
                    catalog[Mathf.Min(catalog.Count - 1, 5)],  // medkit
                    catalog[Mathf.Min(catalog.Count - 1, 9)]   // heavy vest
                };
            }

            var spawner = Object.FindFirstObjectByType<LootSpawner>();
            foreach (LootItem item in items)
            {
                if (item == null) continue;
                Vector3 pos = transform.position + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f));
                if (spawner != null) spawner.SpawnPickup(item, pos);
                else SimpleDrop(item, pos);
            }
            // Hide the crate shell; leaves the opened husk as cover.
            var renderer = GetComponentInChildren<Renderer>();
            if (renderer != null) renderer.material.color = new Color(0.35f, 0.3f, 0.25f);
            Debug.Log("[AirDrop] Opened by " + (opener != null ? opener.name : "unknown"));
            return true;
        }

        static void SimpleDrop(LootItem item, Vector3 pos)
        {
            var go = new GameObject("DropLoot_" + item.itemId);
            go.transform.position = pos + Vector3.up * 0.35f;
            var pickup = go.AddComponent<LootPickup>();
            pickup.item = item;
            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = Vector3.one * 0.3f;
            Object.Destroy(visual.GetComponent<Collider>());
            go.AddComponent<BoxCollider>().isTrigger = true;
        }
    }
}
