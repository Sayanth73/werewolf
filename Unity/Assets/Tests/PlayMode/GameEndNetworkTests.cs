using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameEndNetworkTests
    {
        [UnityTest]
        public IEnumerator ReceivedResultSurvivesLaterHostClosure()
        {
            var host = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var guests = new List<LobbySession>();
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                    var until = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                var deadline = DateTime.UtcNow.AddSeconds(10);
                while (guests.Any(g => g.LocalGameView == null) && DateTime.UtcNow < deadline)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                var losers = guests.Where(g => g.LocalGameView.Camp != host.LocalGameView.Camp).ToArray();
                var observer = guests.Except(losers).First();
                foreach (var loser in losers)
                {
                    var leave = loser.LeaveAsync();
                    while (!leave.IsCompleted) { host.Pump(); yield return null; }
                }
                deadline = DateTime.UtcNow.AddSeconds(10);
                while (observer.LocalGameView?.Phase != GamePhase.Result && DateTime.UtcNow < deadline)
                { host.Pump(); observer.Pump(); yield return null; }
                Assert.That(observer.LocalGameView?.Phase, Is.EqualTo(GamePhase.Result));
                var finalView = observer.LocalGameView;
                host.Dispose();
                deadline = DateTime.UtcNow.AddSeconds(10);
                while (observer.State != LobbyState.Failed && DateTime.UtcNow < deadline)
                { observer.Pump(); yield return null; }
                Assert.That(observer.Error, Is.EqualTo(LobbyError.HostClosed));
                Assert.That(observer.WasGameInterrupted, Is.False);
                Assert.That(observer.LocalGameView?.GameId, Is.EqualTo(finalView.GameId));
                Assert.That(observer.LocalGameView?.Outcome, Is.EqualTo(finalView.Outcome));
                Assert.That(observer.LocalGameView?.WinnerIds, Is.EquivalentTo(finalView.WinnerIds));
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator TlsHostLossLeavesNoInventedOutcome()
        {
            var host = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var guests = new List<LobbySession>();
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                    var until = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                var observer = guests[0]; var deadline = DateTime.UtcNow.AddSeconds(10);
                while (observer.LocalGameView == null && DateTime.UtcNow < deadline)
                { host.Pump(); observer.Pump(); yield return null; }
                Assert.That(observer.LocalGameView, Is.Not.Null);
                var unfinishedView = observer.LocalGameView;
                host.Dispose();
                deadline = DateTime.UtcNow.AddSeconds(10);
                while (observer.State != LobbyState.Failed && DateTime.UtcNow < deadline)
                { observer.Pump(); yield return null; }
                Assert.That(observer.Error, Is.EqualTo(LobbyError.HostClosed));
                Assert.That(observer.WasGameInterrupted, Is.True);
                Assert.That(observer.LocalGameView, Is.Null);
                Assert.That(unfinishedView.Outcome, Is.EqualTo(GameOutcome.None));
                Assert.That(unfinishedView.Phase, Is.Not.EqualTo(GamePhase.Result));
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator RealMenuShowsResultAndReturnsHostToLobby()
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var host = bootstrap.Session;
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var guests = new List<LobbySession>();
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                    var until = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                var untilView = DateTime.UtcNow.AddSeconds(10);
                while (guests.Any(g => g.LocalGameView == null) && DateTime.UtcNow < untilView)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                var menu = bootstrap.Menu;
                menu.GetComponentsInChildren<Button>().Single(b => b.gameObject.name == "Menu de la partie")
                    .onClick.Invoke();
                Assert.That(menu.ScreenName, Is.EqualTo("Partie"));
                menu.GetComponentsInChildren<Button>().Single(b => b.gameObject.name == "Quitter la partie")
                    .onClick.Invoke();
                Assert.That(menu.ScreenName, Is.EqualTo("ConfirmationPartie"));
                Assert.That(menu.GetComponentsInChildren<Text>().Any(t => t.text.Contains("Votre personnage sera éliminé")),
                    Is.True);
                menu.GetComponentsInChildren<Button>().Single(b => b.gameObject.name == "Rester dans la partie")
                    .onClick.Invoke();
                Assert.That(menu.ScreenName, Is.EqualTo("Partie"));
                var losers = guests.Where(g => g.LocalGameView.Camp != host.LocalGameView.Camp).ToArray();
                var ring = UnityEngine.Object.FindFirstObjectByType<LobbyScenePresenter>().Ring;
                var localSeat = ring.LocalSeat;
                foreach (var loser in losers)
                {
                    var departedId = loser.LocalPlayerId;
                    var leave = loser.LeaveAsync();
                    while (!leave.IsCompleted) { host.Pump(); yield return null; }
                    var untilDeath = DateTime.UtcNow.AddSeconds(10);
                    while (host.LocalGameView.Seats.Single(s => s.PlayerId == departedId).Connected &&
                        DateTime.UtcNow < untilDeath) { host.Pump(); yield return null; }
                    yield return null;
                    var emptyBench = ring.Seats.Single(s => s.PlayerId == departedId.ToString("N"));
                    Assert.That(emptyBench.Avatar.activeSelf, Is.False);
                    Assert.That(ring.LocalSeat, Is.EqualTo(localSeat));
                }
                untilView = DateTime.UtcNow.AddSeconds(10);
                while (host.LocalGameView?.Phase != GamePhase.Result && DateTime.UtcNow < untilView)
                { host.Pump(); yield return null; }
                Assert.That(menu.ScreenName, Is.EqualTo("Partie"));
                var texts = menu.GetComponentsInChildren<Text>().Select(t => t.text).ToArray();
                Assert.That(texts.Contains(host.LocalGameView.Outcome == GameOutcome.Village ?
                    "Victoire du Village" : "Victoire des Loups-Garous"), Is.True);
                Assert.That(texts.Contains("Gagnants"), Is.True);
                Assert.That(texts.Contains("Survivants"), Is.True);
                var returnButton = menu.GetComponentsInChildren<Button>()
                    .Single(b => b.gameObject.name == "Retourner au salon");
                returnButton.onClick.Invoke();
                Assert.That(host.LocalGameView, Is.Null);
                Assert.That(menu.ScreenName, Is.EqualTo("Salon"));
                Assert.That(menu.GetComponentsInChildren<Text>().Any(t => t.text.Contains("/12 joueurs présents")),
                    Is.True);
                Assert.That(UnityEngine.Object.FindFirstObjectByType<GamePresenter>().Current, Is.Null);
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator TlsResultReturnsToSameLobbyAndRematchUsesFreshGameId()
        {
            using (var host = new LobbySession())
            {
                SemaphoreSlim heldWriter = null;
                var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!opening.IsCompleted) yield return null;
                if (opening.IsFaulted) throw opening.Exception;
                var guests = new List<LobbySession>();
                try
                {
                    for (var i = 0; i < 5; i++)
                    {
                        var guest = new LobbySession(); guests.Add(guest);
                        var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                        var until = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                        Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                    }
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    var all = new[] { host }.Concat(guests).ToArray();
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView == null) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(all.All(s => s.LocalGameView != null), Is.True);
                    var firstGame = host.LocalGameView.GameId;
                    var losers = guests.Where(s => s.LocalGameView.Camp != host.LocalGameView.Camp).ToArray();
                    for (var index = 0; index < losers.Length; index++)
                    {
                        if (index == losers.Length - 1)
                        {
                            var survivor = guests.Except(losers).First();
                            var members = (IEnumerable)typeof(LobbySession).GetField("members",
                                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                            var member = members.Cast<object>().First(m => (Guid)m.GetType().GetField("Id").GetValue(m) ==
                                survivor.LocalPlayerId);
                            var peer = member.GetType().GetField("Peer").GetValue(member);
                            heldWriter = (SemaphoreSlim)peer.GetType().GetField("writer",
                                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(peer);
                            Assert.That(heldWriter.Wait(0), Is.True, "The test holds one TLS writer before terminal projection");
                        }
                        var loser = losers[index];
                        var leave = loser.LeaveAsync();
                        while (!leave.IsCompleted) { host.Pump(); yield return null; }
                    }
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (host.LocalGameView?.Phase != GamePhase.Result && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.Result));
                    Assert.That(host.TrySendGaze(14f, 0f), Is.False);
                    Assert.That(host.LocalGameView.Seats.Count(s => !s.Connected), Is.EqualTo(losers.Length));
                    var returnMethod = typeof(LobbySession).GetMethod("TryReturnToLobby");
                    Assert.That(returnMethod, Is.Not.Null, "Host must explicitly return to lobby over the same TLS session");
                    Assert.That((bool)returnMethod.Invoke(host, null), Is.True);
                    heldWriter?.Release(); heldWriter = null;
                    Assert.That(host.LocalGameView, Is.Null);
                    Assert.That(host.PublicSnapshot.Players.Count, Is.EqualTo(6 - losers.Length));
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    var survivors = guests.Except(losers).ToArray();
                    while (survivors.Any(s => s.LocalGameView != null) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(survivors.All(s => s.State == LobbyState.Joined && s.LocalGameView == null),
                        Is.True, "Survivors must retain the TLS lobby after reset: " +
                            string.Join(",", survivors.Select(s => s.State + "/" + s.Error + "/" +
                                s.LocalGameView?.Phase)));
                    for (var frame = 0; frame < 10; frame++)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(survivors.All(s => s.LocalGameView == null), Is.True,
                        "A retained old-game writer cannot resurrect the old projection after reset");
                    for (var i = 0; i < losers.Length; i++)
                    {
                        var replacement = new LobbySession(); guests.Add(replacement);
                        var joining = replacement.JoinAsync(host.HostInvitation, "Nouveau" + i, CancellationToken.None);
                        deadline = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < deadline) { host.Pump(); yield return null; }
                        Assert.That(replacement.State, Is.EqualTo(LobbyState.Joined));
                    }
                    var restarted = host.TryStartGame(Guid.NewGuid());
                    Assert.That(restarted, Is.True, "roster=" + host.PublicSnapshot?.Players.Count +
                        " result=" + host.LastGameResult?.Status + " host=" + host.State +
                        " guests=" + string.Join(",", guests.Select(g => g.State + "/" +
                            g.PublicSnapshot?.Players.Count)));
                    Assert.That(host.LocalGameView.GameId, Is.Not.EqualTo(firstGame));
                    var stale = new GameCommand(host.SessionId, firstGame, 1, Guid.NewGuid(), 100,
                        GameCommandKind.ToggleVote, host.LocalPlayerId);
                    Assert.That(host.TryGameCommand(stale), Is.False);
                }
                finally { heldWriter?.Release(); foreach (var guest in guests) guest.Dispose(); }
            }
        }
    }
}
