using System.Collections.Generic;
using UnityEngine;
using IronFront.Core;

namespace IronFront.Inventory
{
    /// <summary>
    /// Backpack with real capacity rules. Items that do not fit are rejected
    /// (the UI shows "Backpack full") instead of silently disappearing.
    /// </summary>
    public class Inventory : MonoBehaviour
    {
        [Header("Backpack")]
        public int capacity = 200; // abstract space units
        public int UsedSpace { get; private set; }

        readonly List<LootItem> _items = new List<LootItem>();
        public IReadOnlyList<LootItem> Items => _items;

        public bool CanFit(LootItem item) => UsedSpace + item.spaceCost <= capacity;

        public bool TryAdd(LootItem item)
        {
            if (!CanFit(item))
            {
                Debug.LogWarning("[Inventory] No space for " + item.displayName + " (used " + UsedSpace + "/" + capacity + ")");
                return false;
            }
            _items.Add(item);
            UsedSpace += item.spaceCost;
            EventBus.Publish(new LootEvent { ItemId = item.itemId, Count = 1, PickedUp = true });
            return true;
        }

        public bool Remove(LootItem item)
        {
            if (!_items.Remove(item)) return false;
            UsedSpace -= item.spaceCost;
            return true;
        }

        public int CountOf(string itemId)
        {
            int n = 0;
            foreach (LootItem i in _items) if (i.itemId == itemId) n++;
            return n;
        }

        public void Clear()
        {
            _items.Clear();
            UsedSpace = 0;
        }
    }
}
