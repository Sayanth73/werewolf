using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Werewolf.Multiplayer.Tests
{
    public sealed class LobbyMenuTests
    {
        [UnityTest]
        public IEnumerator CampfireOffersRealLobbyControls()
        {
            SceneManager.LoadScene("Campfire");
            yield return null;
            var owner = GameObject.Find("MultiplayerBootstrap");
            Assert.IsNotNull(owner, "Campfire must serialize its multiplayer bootstrap");
            var bootstrap = owner.GetComponent("MultiplayerBootstrap");
            Assert.IsNotNull(bootstrap);
            bootstrap.SendMessage("StartMultiplayer");
            yield return null;
            var menu = GameObject.Find("LobbyMenu");
            Assert.IsNotNull(menu, "Player needs an actual lobby menu");
            var component = menu.GetComponent("LobbyMenu");
            Assert.IsNotNull(component);
            component.SendMessage("TryOpenCreate");
            Assert.IsTrue(GameObject.Find("Création") != null, "Create form should open through UI action");
        }
    }
}
