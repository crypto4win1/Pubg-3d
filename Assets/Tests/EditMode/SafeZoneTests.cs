using NUnit.Framework;
using UnityEngine;

namespace IronFront.Tests.EditMode
{
    public class SafeZoneTests
    {
        [Test]
        public void CenterIsInsideZone()
        {
            var go = new GameObject("Zone");
            var zone = go.AddComponent<IronFront.SafeZone.SafeZone>();
            Assert.IsTrue(zone.IsInside(zone.Center));
            Assert.IsFalse(zone.IsInside(zone.Center + Vector3.right * (zone.Radius + 100f)));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void ZoneHasSevenPhases()
        {
            Assert.AreEqual(7, IronFront.SafeZone.SafeZone.PhaseCount);
        }
    }
}
