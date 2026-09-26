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
                    clock.NowSeconds = 145; host.Pump();
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView?.Phase != (GamePhase)9) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(all.All(s => s.LocalGameView?.Phase == (GamePhase)9), Is.True);
                    Assert.That(host.TryVote(guests[0].LocalPlayerId, out _), Is.True);
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView?.Ballots.Count != 1) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(all.All(s => s.LocalGameView.Ballots.Count == 1), Is.True);
                    Assert.That(all.Select(s => s.LocalGameView.Ballots[0].TargetId).Distinct().Single(),
                        Is.EqualTo(guests[0].LocalPlayerId));
                    var bytes = GameWire.WriteView(guests[4].LocalGameView);
                    Assert.That(GameWire.ReadView(bytes).Ballots.Count, Is.EqualTo(1));
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }
    }
}
