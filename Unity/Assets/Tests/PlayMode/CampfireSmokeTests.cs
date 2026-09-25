using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Werewolf.Phase01.Tests
{
    public class CampfireSmokeTests
    {
        [UnityTest]
        public IEnumerator CampfireSceneOpensWithAnActiveCamera()
        {
            const string path = "Assets/Scenes/Campfire.unity";
            Assert.GreaterOrEqual(SceneUtility.GetBuildIndexByScenePath(path), 0,
                "Campfire scene missing from Player build settings");

            yield return SceneManager.LoadSceneAsync("Campfire", LoadSceneMode.Single);
            yield return null;

            Assert.AreEqual("Campfire", SceneManager.GetActiveScene().name);
            Assert.IsNotNull(Camera.main, "Campfire must contain an active MainCamera");
        }
    }
}
