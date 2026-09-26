using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameDayNetworkTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int count) => 0; }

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
