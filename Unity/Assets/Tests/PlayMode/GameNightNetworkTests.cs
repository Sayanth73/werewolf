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
    public sealed class GameNightNetworkTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }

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
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    clock.NowSeconds = 110; host.Pump();
                    clock.NowSeconds = 113; host.Pump();
                    Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.Wolves),
                        "Host Pump must move the public phase on its authority clock");
                    var untilViews = DateTime.UtcNow.AddSeconds(10);
                    while (guests.Any(g => g.LocalGameView?.Phase != GamePhase.Wolves) && DateTime.UtcNow < untilViews)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(guests.All(g => g.LocalGameView?.Phase == GamePhase.Wolves), Is.True);
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }
    }
}
