using NUnit.Framework;
using UnityEngine;
using IronFront.Combat;

namespace IronFront.Tests.EditMode
{
    public class WeaponDataTests
    {
        [Test]
        public void DamageIsFullInsideFalloffStart()
        {
            var w = ScriptableObject.CreateInstance<WeaponData>();
            w.damage = 30f; w.falloffStart = 50f; w.falloffEnd = 200f; w.minDamageFactor = 0.4f;
            Assert.AreEqual(30f, w.DamageAt(10f));
            Assert.AreEqual(30f, w.DamageAt(50f));
        }

        [Test]
        public void DamageFallsOffWithDistance()
        {
            var w = ScriptableObject.CreateInstance<WeaponData>();
            w.damage = 30f; w.falloffStart = 50f; w.falloffEnd = 200f; w.minDamageFactor = 0.4f;
            float mid = w.DamageAt(125f);
            Assert.Greater(mid, 12f);
            Assert.Less(mid, 30f);
            Assert.AreEqual(12f, w.DamageAt(500f), 0.01f);
        }

        [Test]
        public void DamageNeverGoesNegative()
        {
            var w = ScriptableObject.CreateInstance<WeaponData>();
            w.damage = 10f; w.falloffStart = 0f; w.falloffEnd = 100f; w.minDamageFactor = 0f;
            Assert.GreaterOrEqual(w.DamageAt(1000f), 0f);
        }
    }
}
