using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Werewolf.Multiplayer;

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
            var bootstrap = owner.GetComponent<MultiplayerBootstrap>();
            Assert.IsNotNull(bootstrap);
            bootstrap.StartMultiplayer();
            yield return null;
            var menu = UnityEngine.Object.FindFirstObjectByType<LobbyMenu>();
            Assert.IsNotNull(menu, "Player needs an actual lobby menu");
            Assert.AreEqual("Accueil", menu.ScreenName);
            Assert.IsTrue(menu.TryOpenCreate());
            Assert.AreEqual("Création", menu.ScreenName);
            Assert.IsTrue(menu.IsCameraSuspended);
        }

        [UnityTest]
        public IEnumerator CreateAndJoinThroughMenuShowsAuthoritativePresence()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var menu = bootstrap.Menu;
            Assert.IsTrue(menu.TryOpenCreate());
            menu.SetNickname("Host"); menu.SetAddress("127.0.0.1");
            var reserved = new TcpListener(IPAddress.Loopback, 0); reserved.Start();
            var port = ((IPEndPoint)reserved.LocalEndpoint).Port; reserved.Stop();
            menu.SetPort(port.ToString());
            Assert.IsTrue(menu.BeginHost());
            Assert.AreEqual("Attente", menu.ScreenName);
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (menu.ScreenName == "Attente" && DateTime.UtcNow < deadline) yield return null;
            Assert.AreEqual("Salon", menu.ScreenName);
            Assert.AreEqual(1, menu.VisiblePlayerCount);
            using (var guest = new LobbySession())
            {
                var join = guest.JoinAsync(bootstrap.Session.HostInvitation, "Guest", CancellationToken.None);
                deadline = DateTime.UtcNow.AddSeconds(12);
                while (!join.IsCompleted && DateTime.UtcNow < deadline) yield return null;
                Assert.IsTrue(join.IsCompleted);
                if (join.IsFaulted) throw join.Exception;
                deadline = DateTime.UtcNow.AddSeconds(8);
                while (menu.VisiblePlayerCount != 2 && DateTime.UtcNow < deadline) yield return null;
                Assert.AreEqual(2, menu.VisiblePlayerCount);
                Assert.AreEqual("Connecté", menu.VisibleStatus);
            }
            menu.LeaveLobby();
            Assert.AreEqual("Confirmation", menu.ScreenName);
            menu.LeaveLobby();
            deadline = DateTime.UtcNow.AddSeconds(8);
            while (menu.ScreenName != "Accueil" && DateTime.UtcNow < deadline) yield return null;
            Assert.AreEqual("Accueil", menu.ScreenName);
        }

        [UnityTest]
        public IEnumerator InvalidInvitationAndCanceledOpenStayNavigable()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var menu = bootstrap.Menu;
            Assert.IsTrue(menu.TryOpenJoin());
            menu.SetNickname("Guest"); menu.SetInvitation("broken");
            Assert.IsFalse(menu.BeginJoin());
            Assert.AreEqual("Rejoindre", menu.ScreenName);
            Assert.IsTrue(menu.VisibleStatus == "" || menu.VisiblePlayerCount == 0);
            menu.SendMessage("Escape");
            Assert.IsTrue(menu.TryOpenCreate());
            menu.SetNickname("Host"); menu.SetAddress("127.0.0.1");
            Assert.IsTrue(menu.BeginHost());
            menu.CancelPending();
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (menu.ScreenName == "Attente" && DateTime.UtcNow < deadline) yield return null;
            Assert.AreEqual("Création", menu.ScreenName);
            Assert.AreEqual(LobbyState.Idle, bootstrap.Session.State);
        }
    }
}
