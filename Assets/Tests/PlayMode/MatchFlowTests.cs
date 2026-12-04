using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;

namespace IronFront.Tests.PlayMode
{
    /// <summary>
    /// PlayMode smoke tests: the Bootstrap scene must load, services must
    /// exist, and the Game scene must spawn fighters without errors.
    /// Run via Window -> General -> Test Runner -> PlayMode.
    /// </summary>
    public class MatchFlowTests
    {
        [UnityTest]
        public IEnumerator BootstrapSceneLoads()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            Assert.IsNotNull(Object.FindFirstObjectByType<Core.Bootstrap>());
            Assert.IsNotNull(Core.GameManager.Instance);
            Assert.IsNotNull(Core.IronFrontInput.Instance);
        }

        [UnityTest]
        public IEnumerator GameSceneSpawnsFighters()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return new WaitForSeconds(2f);
            var match = BattleRoyale.MatchManager.Instance;
            Assert.IsNotNull(match);
            Assert.Greater(match.AliveCount, 0);
        }
    }
}
