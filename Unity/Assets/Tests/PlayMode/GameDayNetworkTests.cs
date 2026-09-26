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
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Werewolf.Phase01;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class SceneVoteInteractionTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int count) => 0; }

        [UnityTest]
        public IEnumerator CameraMousePressCreatesAuthoritativeElectionBallot()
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
            Mouse mouse = null;
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < deadline)
                    { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                var clock = new Clock();
                typeof(GameRules).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, clock);
                typeof(GameRules).GetField("random", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, new Random());
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                clock.NowSeconds = 148; host.Pump(); yield return null;
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.CaptainElection));
                var menu = bootstrap.Menu;
                if (menu.ScreenName == "Carte") menu.SendMessage("Escape");
                if (menu.ScreenName == "Partie") menu.SendMessage("Escape");
                Assert.That(menu.ScreenName, Is.EqualTo("Vue"));
                var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
                var targetId = guests[0].LocalPlayerId;
                var target = ring.Seats.First(s => s.PlayerId == targetId.ToString("N"));
                var camera = Camera.main.transform;
                var bounds = target.Avatar.GetComponentsInChildren<Renderer>()
                    .Where(r => r.enabled).Select(r => r.bounds).ToArray();
                Assert.That(bounds.Length, Is.GreaterThan(0));
                var point = bounds[0].center;
                var direction = point - camera.position;
                var horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
                var seated = UnityEngine.Object.FindFirstObjectByType<SeatedView>();
                seated.SetOrientation(Vector3.SignedAngle(seated.SeatAnchor.forward, horizontal, Vector3.up),
                    -Mathf.Atan2(direction.y, horizontal.magnitude) * Mathf.Rad2Deg);
                yield return null;
                mouse = InputSystem.AddDevice<Mouse>();
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                InputSystem.Update();
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                InputSystem.Update();
                yield return null;
                Assert.That(host.LocalGameView.OwnVote, Is.EqualTo(targetId),
                    "A real camera aim and InputSystem mouse press must create the ballot");
            }
            finally
            {
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                foreach (var guest in guests) guest.Dispose(); host.Dispose();
            }
        }
    }

    public sealed class GameDayNetworkTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int count) => 0; }

        [UnityTest]
        public IEnumerator RealMenuElectsCaptainAndResolvesVillageTie()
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
                var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                var clock = new Clock();
                typeof(GameRules).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, clock);
                typeof(GameRules).GetField("random", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, new Random());
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                var menu = bootstrap.Menu;
                menu.SendMessage("Escape");
                clock.NowSeconds = 143; host.Pump(); yield return null;
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.NightEndTransition));
                var presenter = UnityEngine.Object.FindFirstObjectByType<GamePresenter>();
                Assert.That(presenter.GetComponentsInChildren<Text>().Any(t =>
                    t.text.Contains("La nuit se termine")), Is.True);
                clock.NowSeconds = 148; host.Pump(); yield return null;
                Assert.That(menu.ScreenName, Is.EqualTo("Partie"));
                menu.Preferences.SetTextScale(1.5f);
                Assert.That(menu.GetComponentsInChildren<Button>().First(b => b.gameObject.name.StartsWith("Choisir "))
                    .GetComponentInChildren<Text>().fontSize, Is.EqualTo(24));
                menu.Preferences.SetTextScale(1f);
                var self = host.LocalPlayerId;
                var chooseSelf = menu.GetComponentsInChildren<Button>().First(b => b.gameObject.name == "Choisir Hote");
                chooseSelf.onClick.Invoke();
                Assert.That(host.LocalGameView.OwnVote, Is.EqualTo(self));
                Assert.That(menu.GetComponentsInChildren<Button>().Any(b => b.gameObject.name ==
                    "Annuler mon choix pour Hote"), Is.True);
                menu.GetComponentsInChildren<Button>().First(b => b.gameObject.name ==
                    "Annuler mon choix pour Hote").onClick.Invoke();
                Assert.That(host.LocalGameView.OwnVote, Is.Null);
                menu.GetComponentsInChildren<Button>().First(b => b.gameObject.name == "Choisir Hote").onClick.Invoke();
                clock.NowSeconds = 328; host.Pump(); yield return null;
                Assert.That(host.LocalGameView.CaptainId, Is.EqualTo(self));
                Assert.That(menu.GetComponentsInChildren<Text>().Any(t => t.text == "Vote du village"), Is.True);
                Assert.That(menu.GetComponentsInChildren<Text>().Any(t => t.text == "Capitaine : Hote"), Is.True);
                var first = guests[0].LocalPlayerId;
                var second = guests[1].LocalPlayerId;
                menu.GetComponentsInChildren<Button>().First(b => b.gameObject.name == "Choisir Invite0").onClick.Invoke();
                var untilVote = DateTime.UtcNow.AddSeconds(10);
                while (guests[2].LocalGameView?.Phase != GamePhase.VillageVote && DateTime.UtcNow < untilVote)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(guests[2].TryVote(second, out _), Is.True);
                untilVote = DateTime.UtcNow.AddSeconds(10);
                while (host.LocalGameView.Ballots.Count != 2 && DateTime.UtcNow < untilVote)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(host.LocalGameView.Ballots.Count, Is.EqualTo(2));
                clock.NowSeconds = 508; host.Pump(); yield return null;
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.CaptainTieBreak));
                Assert.That(host.LocalGameView.EligibleTargets, Is.EquivalentTo(new[] { first, second }));
                Assert.That(menu.GetComponentsInChildren<Button>().Count(b => b.gameObject.name.StartsWith("Choisir ")),
                    Is.EqualTo(2));
                menu.GetComponentsInChildren<Button>().First(b => b.gameObject.name == "Choisir Invite1").onClick.Invoke();
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.NightAnnouncement));
                Assert.That(host.LocalGameView.Seats.First(s => s.PlayerId == second).Alive, Is.False);
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator TlsGuestsSeeSamePublicElectionAndVillageBallots()
        {
            using (var host = new LobbySession())
            {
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
                    var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                        BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                    var clock = new Clock();
                    typeof(GameRules).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, clock);
                    typeof(GameRules).GetField("random", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, new Random());
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    var all = new[] { host }.Concat(guests).ToArray();
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView == null) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(all.All(s => s.LocalGameView != null), Is.True);
                    clock.NowSeconds = 113; host.Pump();
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView?.Phase != GamePhase.Wolves) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    var wolf = all.First(s => s.LocalGameView.Role == GameRole.Wolf);
                    var victim = all.First(s => s.LocalGameView.Role == GameRole.Villager);
                    Assert.That(wolf.TryVote(victim.LocalPlayerId, out _), Is.True);
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (wolf.LocalGameView.OwnVote != victim.LocalPlayerId && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    clock.NowSeconds = 143; host.Pump();
                    Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.NightEndTransition));
                    Assert.That(host.LocalGameView.Seats.First(s => s.PlayerId == victim.LocalPlayerId).Alive, Is.True);
                    clock.NowSeconds = 148; host.Pump();
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView?.Phase != (GamePhase)9) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(all.All(s => s.LocalGameView?.Phase == (GamePhase)9), Is.True);
                    Assert.That(victim.LocalGameView.Seats.First(s => s.PlayerId == victim.LocalPlayerId).Alive, Is.False);
                    Assert.That(victim.LocalGameView.CanVote, Is.False);
                    Assert.That(victim.LocalGameView.CanObserveVote, Is.True);
                    Assert.That(victim.TryVote(host.LocalPlayerId, out _), Is.False);
                    var elector = all.First(s => s != victim && s.LocalGameView.CanVote);
                    var choice = all.First(s => s != victim && s != elector);
                    Assert.That(elector.TryVote(choice.LocalPlayerId, out _), Is.True);
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView?.Ballots.Count != 1) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(all.All(s => s.LocalGameView.Ballots.Count == 1), Is.True);
                    Assert.That(all.Select(s => s.LocalGameView.Ballots[0].TargetId).Distinct().Single(),
                        Is.EqualTo(choice.LocalPlayerId));
                    var bytes = GameWire.WriteView(victim.LocalGameView);
                    Assert.That(GameWire.ReadView(bytes).Ballots.Count, Is.EqualTo(1));
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }
    }
}
