using NUnit.Framework;
using UnityEngine;

namespace IronFront.Tests.EditMode
{
    /// <summary>
    /// SaveData must survive a JsonUtility round-trip. Dictionaries are not
    /// serializable by JsonUtility, so the payload stores key/value arrays —
    /// this test locks that contract in.
    /// </summary>
    public class SaveDataTests
    {
        [Test]
        public void SaveDataRoundTripsThroughJson()
        {
            var data = new IronFront.SaveSystem.SaveData();
            data.playerLevel = 7;
            data.xp = 42;
            data.stats = new[] { new IronFront.SaveSystem.SaveData.IntPair { key = "kills", value = 3 } };
            data.buttonLayout = new[] { new IronFront.SaveSystem.SaveData.StringPair { key = "fire", value = "-320,-80" } };

            string json = JsonUtility.ToJson(data);
            var back = JsonUtility.FromJson<IronFront.SaveSystem.SaveData>(json);

            Assert.AreEqual(7, back.playerLevel);
            Assert.AreEqual(42, back.xp);
            Assert.AreEqual(1, back.stats.Length);
            Assert.AreEqual("kills", back.stats[0].key);
            Assert.AreEqual(3, back.stats[0].value);
            Assert.AreEqual("fire", back.buttonLayout[0].key);
        }

        [Test]
        public void XpCurveStartsAtOneHundred()
        {
            Assert.AreEqual(100, IronFront.SaveSystem.SaveSystem.XpForLevel(1));
            Assert.AreEqual(150, IronFront.SaveSystem.SaveSystem.XpForLevel(2));
            Assert.AreEqual(200, IronFront.SaveSystem.SaveSystem.XpForLevel(3));
        }
    }
}
