using NUnit.Framework;
using UnityEngine;
using IronFront.Missions;

namespace IronFront.Tests.EditMode
{
    public class ChapterTests
    {
        [Test]
        public void SixtyStagesAcrossThreeChapters()
        {
            var go = new GameObject("Chapters");
            var chapters = go.AddComponent<ChapterManager>();
            Assert.AreEqual(60, ChapterManager.TotalStages);
            Assert.AreEqual(60, chapters.Stages.Count);
            Assert.AreEqual(3, ChapterManager.ChapterCount);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void FirstStageIsUnlocked()
        {
            var go = new GameObject("Chapters");
            var chapters = go.AddComponent<ChapterManager>();
            Assert.IsTrue(chapters.IsUnlocked(0));
            Object.DestroyImmediate(go);
        }
    }
}
