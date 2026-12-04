using NUnit.Framework;
using UnityEngine;

namespace IronFront.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for pure logic (no scene needed). Fully-qualified type
    /// names are used deliberately: the class `Inventory` lives in namespace
    /// `IronFront.Inventory`, so inside `namespace IronFront.*` a bare
    /// `Inventory` binds to the NAMESPACE, not the class.
    /// </summary>
    public class InventoryTests
    {
        [Test]
        public void BackpackRejectsItemsThatDoNotFit()
        {
            var go = new GameObject("Inv");
            var inv = go.AddComponent<IronFront.Inventory.Inventory>();
            inv.capacity = 10;

            var small = ScriptableObject.CreateInstance<IronFront.Inventory.LootItem>();
            small.itemId = "ammo"; small.spaceCost = 6;
            var big = ScriptableObject.CreateInstance<IronFront.Inventory.LootItem>();
            big.itemId = "medkit"; big.spaceCost = 8;

            Assert.IsTrue(inv.TryAdd(small));
            Assert.IsFalse(inv.TryAdd(big), "Item exceeding capacity must be rejected");
            Assert.AreEqual(6, inv.UsedSpace);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void RemovingItemFreesSpace()
        {
            var go = new GameObject("Inv");
            var inv = go.AddComponent<IronFront.Inventory.Inventory>();
            var item = ScriptableObject.CreateInstance<IronFront.Inventory.LootItem>();
            item.spaceCost = 5;
            inv.TryAdd(item);
            Assert.IsTrue(inv.Remove(item));
            Assert.AreEqual(0, inv.UsedSpace);
            Object.DestroyImmediate(go);
        }
    }
}
