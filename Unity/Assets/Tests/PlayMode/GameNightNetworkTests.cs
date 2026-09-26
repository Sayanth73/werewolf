using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameNightNetworkTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int upperBound) => 0; }
        sealed class VillagerHostRandom : IGameRandom
        { public int NextExclusive(int upperBound) => upperBound == 6 ? 0 : upperBound - 1; }

        [UnityTest]
        public IEnumerator HostWolfUsesRealMenuListAndSleeperSceneMask()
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
                var clock = new Clock();
                var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                typeof(GameRules).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, clock);
                typeof(GameRules).GetField("random", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, new Random());
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                Assert.That(host.LocalGameView.Role, Is.EqualTo(GameRole.Wolf));
                yield return null;
                var ring = UnityEngine.Object.FindFirstObjectByType<Werewolf.Phase01.SeatRing>();
                Assert.That(ring, Is.Not.Null);
                Assert.That(ring.Seats.Where(s => s.PlayerId != host.LocalPlayerId.ToString("N"))
                    .All(s => !s.Avatar.activeSelf), Is.True, "First night hides remote bodies immediately");
                var seated = UnityEngine.Object.FindFirstObjectByType<Werewolf.Phase01.SeatedView>();
                var seatAnchor = seated.transform.position;
                var menu = bootstrap.Menu;
                Assert.That(menu.ScreenName, Is.EqualTo("Carte"));
                menu.SendMessage("Escape");
                Assert.That(menu.ScreenName, Is.EqualTo("Vue"));
                clock.NowSeconds = 113; host.Pump(); yield return null;
                Assert.That(menu.ScreenName, Is.EqualTo("Partie"));
                Assert.That(Vector3.Distance(seated.transform.position, seatAnchor), Is.LessThan(.001f));
                Assert.That(ring.Seats.Where(s => s.PlayerId != host.LocalPlayerId.ToString("N"))
                    .All(s => s.Avatar.activeSelf), Is.True, "Awake wolf sees all living players");
                var targets = menu.GetComponentsInChildren<Button>()
                    .Where(b => b.gameObject.name.StartsWith("Choisir ")).ToArray();
                Assert.That(targets.Length, Is.EqualTo(6), "Self and ally remain selectable");
                targets[0].onClick.Invoke();
                Assert.That(host.LocalGameView.OwnVote.HasValue, Is.True);
                Assert.That(menu.GetComponentsInChildren<Button>().Any(b =>
                    b.gameObject.name.StartsWith("Annuler mon choix pour ")), Is.True);
                var cancel = menu.GetComponentsInChildren<Button>().First(b =>
                    b.gameObject.name.StartsWith("Annuler mon choix pour "));
                cancel.onClick.Invoke();
                Assert.That(host.LocalGameView.OwnVote, Is.Null);
                Assert.That(menu.GetComponentsInChildren<Text>().Any(t => t.text == "Aucun choix enregistré"), Is.True);
                menu.Preferences.SetTextScale(1.5f);
                var scaledTarget = menu.GetComponentsInChildren<Button>().First(b =>
                    b.gameObject.name.StartsWith("Choisir "));
                Assert.That(scaledTarget.GetComponentInChildren<Text>().fontSize, Is.EqualTo(24));
                menu.Preferences.SetTextScale(1f);
                var sleepingGuest = guests.First(g => rules.Project(g.LocalPlayerId).Role == GameRole.Villager);
                var untilView = DateTime.UtcNow.AddSeconds(10);
                while (sleepingGuest.LocalGameView?.Phase != GamePhase.Wolves && DateTime.UtcNow < untilView)
                { host.Pump(); sleepingGuest.Pump(); yield return null; }
                Assert.That(sleepingGuest.LocalGameView.IsAsleep, Is.True);
                Assert.That(sleepingGuest.LocalGameView.VisiblePlayerIds, Is.Empty);
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator SixTlsPeersReceiveDawnAfterHostClockAdvances()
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
                    var clock = new Clock();
                    var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                        BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                    typeof(GameRules).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic)
                        .SetValue(rules, clock);
                    typeof(GameRules).GetField("random", BindingFlags.Instance | BindingFlags.NonPublic)
                        .SetValue(rules, new VillagerHostRandom());
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    Assert.That(host.LocalGameView.Role, Is.EqualTo(GameRole.Villager));
                    clock.NowSeconds = 110; host.Pump();
                    clock.NowSeconds = 113; host.Pump();
                    Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.Wolves),
                        "Host Pump must move the public phase on its authority clock");
                    var untilViews = DateTime.UtcNow.AddSeconds(10);
                    while (guests.Any(g => g.LocalGameView?.Phase != GamePhase.Wolves) && DateTime.UtcNow < untilViews)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(guests.All(g => g.LocalGameView?.Phase == GamePhase.Wolves), Is.True);
                    var all = new[] { host }.Concat(guests).ToArray();
                    var wolf = all.First(s => s.LocalGameView.Role == GameRole.Wolf);
                    var victim = all.First(s => s.LocalGameView.Role == GameRole.Villager);
                    var sleeper = all.First(s => s != victim && s.LocalGameView.Role == GameRole.Villager);
                    var sleeperBefore = sleeper.LocalGameView;
                    var sleeperBytes = GameWire.WriteView(sleeperBefore);
                    Assert.That(wolf.TryVote(victim.LocalPlayerId, out _), Is.True);
                    var untilVote = DateTime.UtcNow.AddSeconds(10);
                    while (wolf.LocalGameView.OwnVote != victim.LocalPlayerId && DateTime.UtcNow < untilVote)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(wolf.LocalGameView.OwnVote, Is.EqualTo(victim.LocalPlayerId));
                    for (var i = 0; i < 5; i++) { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(sleeper.LocalGameView.Revision, Is.EqualTo(sleeperBefore.Revision));
                    Assert.That(GameWire.WriteView(sleeper.LocalGameView), Is.EqualTo(sleeperBytes));
                    Assert.That(victim.LocalGameView.Seats.First(s => s.PlayerId == victim.LocalPlayerId).Alive, Is.True);
                    var otherWolf = all.First(s => s != wolf && s.LocalGameView.Role == GameRole.Wolf);
                    Assert.That(otherWolf, Is.Not.SameAs(host));
                    var memberList = (System.Collections.IEnumerable)typeof(LobbySession)
                        .GetField("members", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                    TlsPeer receiverPeer = null;
                    foreach (var member in memberList)
                        if ((Guid)member.GetType().GetField("Id").GetValue(member) == otherWolf.LocalPlayerId)
                            receiverPeer = (TlsPeer)member.GetType().GetField("Peer").GetValue(member);
                    Assert.That(receiverPeer, Is.Not.Null);
                    var writer = (SemaphoreSlim)typeof(TlsPeer)
                        .GetField("writer", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(receiverPeer);
                    var leakedGaze = 0; otherWolf.GazeReceived += _ => leakedGaze++;
                    var sleepingHostGaze = 0; host.GazeReceived += _ => sleepingHostGaze++;
                    writer.Wait();
                    try
                    {
                        Assert.That(wolf.TrySendGaze(35, 0), Is.True);
                        for (var i = 0; i < 12; i++) { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                        Assert.That(sleepingHostGaze, Is.EqualTo(0),
                            "Sleeping host must not receive the authorized wolf's gaze locally");
                        clock.NowSeconds = 143; host.Pump();
                        Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.NightEndTransition));
                        clock.NowSeconds = 146; host.Pump();
                    }
                    finally { writer.Release(); }
                    var untilDawn = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView?.Phase != GamePhase.PreDay) && DateTime.UtcNow < untilDawn)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(all.All(s => s.LocalGameView?.Phase == GamePhase.PreDay), Is.True);
                    Assert.That(all.All(s => s.LocalGameView.Seats.First(p => p.PlayerId == victim.LocalPlayerId).Alive == false), Is.True);
                    Assert.That(all.All(s => s.LocalGameView.Seats.First(p => p.PlayerId == victim.LocalPlayerId).RevealedRole == GameRole.Villager), Is.True);
                    Assert.That(sleeper.LocalGameView.WolfResult, Is.Null);
                    Assert.That(wolf.LocalGameView.WolfResult, Is.EqualTo(victim.LocalPlayerId));
                    Assert.That(leakedGaze, Is.EqualTo(0), "Writer-held old-epoch gaze must be discarded");
                    Assert.That(otherWolf.State, Is.EqualTo(LobbyState.Joined));
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }
    }
}
