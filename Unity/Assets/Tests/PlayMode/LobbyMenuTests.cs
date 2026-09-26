using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Collections.Generic;
using Werewolf.Multiplayer;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Werewolf.Multiplayer.Tests
{
    public sealed class LobbyMenuTests
    {
        [Test]
        public void AdvertisedDestinationAndLongCodeStaySafe()
        {
            foreach (var invalid in new[] { "0.0.0.0", "::", "255.255.255.255", "224.0.0.1", "ff02::1" })
                Assert.IsFalse(LobbyInvitation.IsRoutableDestination(invalid), invalid);
            Assert.IsTrue(LobbyInvitation.IsRoutableDestination("127.0.0.1"));
            Assert.IsTrue(LobbyInvitation.IsRoutableDestination("192.168.1.10"));
            Assert.IsTrue(LobbyInvitation.IsRoutableDestination("192.168.1.255"));
            var synthetic = "WW1" + new string('x', 500);
            var preview = LobbyMenu.InvitationPreview(synthetic);
            Assert.Less(preview.Length, 60);
            Assert.IsFalse(preview.Contains("WW1"));
        }

        [UnityTest]
        public IEnumerator NicknameFieldAcceptsValidUnicodeGraphemes()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var menu = bootstrap.Menu;
            menu.TryOpenCreate();
            var name = string.Concat(System.Linq.Enumerable.Repeat("🐺", 13));
            Assert.IsTrue(LobbyProtocol.TryNormalizeNickname(name, out _));
            var field = System.Array.Find(menu.GetComponentsInChildren<InputField>(), input => input.gameObject.name == "Votre pseudo");
            Assert.IsNotNull(field);
            field.text = name;
            Assert.AreEqual(name, field.text);
        }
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
            Assert.IsTrue(Application.runInBackground, "Host authority must pump while another Player is foreground");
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
            Assert.IsNotNull(System.Array.Find(menu.GetComponentsInChildren<Button>(),
                button => button.gameObject.name == "Annuler l’ouverture"));
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (menu.ScreenName == "Attente" && DateTime.UtcNow < deadline) yield return null;
            Assert.AreEqual("Salon", menu.ScreenName);
            Assert.AreEqual(1, menu.VisiblePlayerCount);
            var copy = System.Array.Find(menu.GetComponentsInChildren<Button>(),
                button => button.gameObject.name == "Copier l'invitation");
            Assert.IsNotNull(copy);
            var clipboard = GUIUtility.systemCopyBuffer;
            try
            {
                copy.onClick.Invoke();
                Assert.AreEqual(bootstrap.Session.HostInvitation, GUIUtility.systemCopyBuffer);
                Assert.IsTrue(copy.gameObject.activeInHierarchy, "Copy feedback should not rebuild controls");
                Assert.AreEqual("Invitation copiée", menu.VisibleStatus);
            }
            finally { GUIUtility.systemCopyBuffer = clipboard; }
            var accessibility = System.Array.Find(menu.GetComponentsInChildren<Button>(),
                button => button.gameObject.name == "Réglages");
            Assert.IsNotNull(accessibility);
            EventSystem.current.SetSelectedGameObject(accessibility.gameObject);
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
                Assert.AreEqual("Réglages", EventSystem.current.currentSelectedGameObject.name,
                    "A new presence must not reset the reader's keyboard focus");
                var feedbackDeadline = DateTime.UtcNow.AddSeconds(4);
                while (menu.VisibleStatus != "Connecté" && DateTime.UtcNow < feedbackDeadline) yield return null;
                Assert.AreEqual("Connecté", menu.VisibleStatus, "Copy feedback must expire");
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
            Assert.AreEqual("Code ou invitation", EventSystem.current.currentSelectedGameObject.name,
                "A malformed invitation returns focus to the field that needs correction");
            Assert.IsTrue(menu.VisibleStatus == "" || menu.VisiblePlayerCount == 0);
            menu.SendMessage("Escape");
            Assert.IsTrue(menu.TryOpenCreate());
            menu.SetNickname("Host"); menu.SetAddress("adresse invalide avec espaces");
            Assert.IsFalse(menu.BeginHost());
            Assert.AreEqual(LobbyState.Idle, bootstrap.Session.State);
            menu.SetAddress("127.0.0.1");
            Assert.IsTrue(menu.BeginHost());
            menu.CancelPending();
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (menu.ScreenName == "Attente" && DateTime.UtcNow < deadline) yield return null;
            Assert.AreEqual("Création", menu.ScreenName);
            Assert.AreEqual(LobbyState.Idle, bootstrap.Session.State);
        }

        [UnityTest]
        public IEnumerator AccessibilityReturnsToItsTriggerAfterScaling()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var menu = bootstrap.Menu;
            menu.TryOpenJoin();
            var trigger = System.Array.Find(menu.GetComponentsInChildren<Button>(),
                button => button.gameObject.name == "Retour");
            Assert.IsNotNull(trigger);
            // Open from the landing page to preserve the actual accessibility trigger.
            trigger.onClick.Invoke();
            trigger = System.Array.Find(menu.GetComponentsInChildren<Button>(),
                button => button.gameObject.name == "Accessibilité");
            EventSystem.current.SetSelectedGameObject(trigger.gameObject);
            menu.ShowAccessibility();
            var original = menu.Preferences.TextScale;
            menu.Preferences.SetTextScale(1.5f);
            yield return null;
            var back = System.Array.Find(menu.GetComponentsInChildren<Button>(),
                button => button.gameObject.name == "Retour");
            back.onClick.Invoke();
            yield return null;
            Assert.AreEqual("Accueil", menu.ScreenName);
            Assert.AreEqual("Accessibilité", EventSystem.current.currentSelectedGameObject.name);
            menu.Preferences.SetTextScale(original);
        }

        [UnityTest]
        public IEnumerator CanceledJoinCanRetrySameHost()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            using (var host = new LobbySession())
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                var until = DateTime.UtcNow.AddSeconds(12);
                while (!opening.IsCompleted && DateTime.UtcNow < until) yield return null;
                Assert.IsTrue(opening.IsCompleted); if (opening.IsFaulted) throw opening.Exception;
                LobbyInvitation.TryParse(host.HostInvitation, out var parsed);
                var unreachable = new LobbyInvitation(parsed.Endpoint, 1, parsed.LobbyId,
                    parsed.Secret, parsed.Fingerprint).Encode();
                var menu = bootstrap.Menu;
                menu.TryOpenJoin(); menu.SetNickname("Guest"); menu.SetInvitation(unreachable);
                Assert.IsTrue(menu.BeginJoin()); menu.CancelPending();
                until = DateTime.UtcNow.AddSeconds(10);
                while (menu.ScreenName != "Rejoindre" && DateTime.UtcNow < until) yield return null;
                Assert.AreEqual("Rejoindre", menu.ScreenName);
                menu.SetInvitation(host.HostInvitation);
                Assert.IsTrue(menu.BeginJoin());
                until = DateTime.UtcNow.AddSeconds(12);
                while (menu.ScreenName == "Attente" && DateTime.UtcNow < until)
                { host.Pump(); yield return null; }
                Assert.AreEqual("Salon", menu.ScreenName,
                    "Retry ended in " + menu.ScreenName + " / " + bootstrap.Session.State + " / " + bootstrap.Session.Error);
                Assert.AreEqual(2, host.PublicSnapshot.Players.Count);
                Assert.AreEqual("Discussion", EventSystem.current.currentSelectedGameObject.name,
                    "The guest's initial focus must be an available fixed action");
                Assert.IsTrue(EventSystem.current.currentSelectedGameObject.GetComponent<Button>().interactable);
                for (var i = 0; i < 6; i++)
                {
                    menu.SendMessage("MoveFocus", 1);
                    Assert.AreNotEqual("Lancer la partie", EventSystem.current.currentSelectedGameObject.name,
                        "Unavailable launch must stay outside keyboard navigation");
                }
            }
        }

        [UnityTest]
        public IEnumerator UnreachableHostOffersExplicitRetry()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var menu = bootstrap.Menu;
            var code = new LobbyInvitation("127.0.0.1", 1, Guid.NewGuid(),
                new byte[32], new byte[32]).Encode();
            menu.TryOpenJoin(); menu.SetNickname("Invité"); menu.SetInvitation(code);
            Assert.IsTrue(menu.BeginJoin());
            var until = DateTime.UtcNow.AddSeconds(12);
            while (menu.ScreenName == "Attente" && DateTime.UtcNow < until) yield return null;
            Assert.AreEqual("Rejoindre", menu.ScreenName);
            Assert.IsNotNull(System.Array.Find(menu.GetComponentsInChildren<Button>(),
                button => button.gameObject.name == "Réessayer la connexion"));
            Assert.AreEqual("Code ou invitation", EventSystem.current.currentSelectedGameObject.name);
        }

        [UnityTest]
        public IEnumerator FullLobbyReturnsGuestToWelcomeWithReason()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            using (var host = new LobbySession())
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Hôte", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                var until = DateTime.UtcNow.AddSeconds(12);
                while (!opening.IsCompleted && DateTime.UtcNow < until) yield return null;
                Assert.IsTrue(opening.IsCompleted); if (opening.IsFaulted) throw opening.Exception;
                var guests = new List<LobbySession>();
                try
                {
                    for (var i = 0; i < 11; i++)
                    {
                        var guest = new LobbySession(); guests.Add(guest);
                        var joined = guest.JoinAsync(host.HostInvitation, "Ami " + i, CancellationToken.None);
                        until = DateTime.UtcNow.AddSeconds(8);
                        while (!joined.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                        Assert.IsTrue(joined.IsCompleted); if (joined.IsFaulted) throw joined.Exception;
                        Assert.AreEqual(LobbyState.Joined, guest.State);
                    }
                    Assert.AreEqual(12, host.PublicSnapshot.Players.Count);
                    var menu = bootstrap.Menu;
                    menu.TryOpenJoin(); menu.SetNickname("En trop"); menu.SetInvitation(host.HostInvitation);
                    Assert.IsTrue(menu.BeginJoin());
                    until = DateTime.UtcNow.AddSeconds(10);
                    while (menu.ScreenName == "Attente" && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                    Assert.AreEqual("Accueil", menu.ScreenName);
                    Assert.AreEqual(LobbyError.Full, bootstrap.Session.Error);
                    Assert.IsNotNull(System.Array.Find(menu.GetComponentsInChildren<Text>(),
                        label => label.text.Contains("12 joueurs")));
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }

        [UnityTest]
        public IEnumerator AccessibilityFocusScrollsToReturnAtOneHundredFiftyPercent()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var menu = bootstrap.Menu;
            var originalScale = menu.Preferences.TextScale;
            menu.ShowAccessibility(); menu.Preferences.SetTextScale(1.5f);
            yield return null;
            var scroll = menu.GetComponentInChildren<ScrollRect>();
            Assert.IsNotNull(scroll);
            // Audio devices and listening volume add controls before Return; traverse the
            // actual focus order so every newly added control remains keyboard reachable.
            for (var i = 0; i < 32 && EventSystem.current.currentSelectedGameObject
                ?.GetComponentInChildren<Text>()?.text != "Retour"; i++)
                menu.SendMessage("MoveFocus", 1);
            yield return null;
            var selected = EventSystem.current.currentSelectedGameObject;
            Assert.IsNotNull(selected);
            Assert.AreEqual("Retour", selected.GetComponentInChildren<Text>().text);
            Canvas.ForceUpdateCanvases();
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                scroll.viewport, selected.GetComponent<RectTransform>());
            var viewport = scroll.viewport.rect;
            Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(viewport.yMin - 2));
            Assert.That(bounds.max.y, Is.LessThanOrEqualTo(viewport.yMax + 2),
                "The focused return action must remain visible at 150%, with or without scrolling");
            menu.Preferences.SetTextScale(originalScale);
        }
    }
}
